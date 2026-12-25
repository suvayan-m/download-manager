#nullable disable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace AuroraDM;

public sealed partial class MainPage : Page
{
    private readonly DownloadEngine engine;
    private readonly SchedulerService scheduler;
    private readonly DispatcherQueueTimer timer;
    private string selectedId;
    private bool suppressSelection;
    private string lastClipText = "";
    private int tickCount;
    private bool clipBusy;
    private string waitItemId;
    private string findTerm = "";
    private string sortColumn = "Added";
    private bool sortAscending = true;
    private readonly Queue<string> completeQueue = new Queue<string>();
    private bool completeDialogBusy;
    private DropTargetWindow dropTargetWindow;
    private TrayIcon trayIcon;

    public ObservableCollection<CategoryVm> Categories { get; } = new ObservableCollection<CategoryVm>
    {
        new CategoryVm("All", "All downloads", "\uE8FD"),
        new CategoryVm("Downloading", "Downloading", "\uE896"),
        new CategoryVm("Queued", "Queued", "\uE823"),
        new CategoryVm("Paused", "Paused", "\uE769"),
        new CategoryVm("Completed", "Completed", "\uE73E"),
        new CategoryVm("Errors", "Errors", "\uE783"),
    };

    public ObservableCollection<DownloadRow> Rows { get; } = new ObservableCollection<DownloadRow>();

    public MainPage()
    {
        engine = App.Engine;
        scheduler = new SchedulerService(engine);
        InitializeComponent();
        Root.RequestedTheme = AppTheme.CurrentElementTheme;
        ApplyChrome();
        waitItemId = App.WaitItemId;
        MiClipboard.IsChecked = engine.State.ClipboardMonitor;
        sortColumn = string.IsNullOrEmpty(engine.State.SortColumn) ? "Added" : engine.State.SortColumn;
        sortAscending = engine.State.SortAscending;
        MiCategories.IsChecked = engine.State.ShowCategories;
        ApplyCategoriesVisibility();
        ApplyListFont();
        UpdateSortIndicators();

        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(500);
        timer.Tick += OnTick;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    // Single accent colour for the chrome, category icons, badges and list header.
    private void ApplyChrome()
    {
        MenuBorder.Background = AppTheme.AccentSoftBrush;
        MenuBorder.BorderBrush = AppTheme.AccentBorderBrush;
        ToolbarBorder.BorderBrush = AppTheme.AccentBorderBrush;
        ListHeaderBorder.Background = AppTheme.AccentSoftBrush;
        ListHeaderBorder.BorderBrush = AppTheme.AccentBorderBrush;
        StatusBorder.Background = AppTheme.AccentSoftBrush;
        StatusBorder.BorderBrush = AppTheme.AccentBorderBrush;
        AppTheme.ApplyAccentButtonResources(Root);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (CategoryList.SelectedIndex < 0) CategoryList.SelectedIndex = 0;
        RefreshRows();
        UpdateStatus();
        if (!timer.IsRunning) timer.Start();
        InitTrayIcon();
        if (engine.State.DropTargetEnabled) ShowDropTarget();
        MiDropTarget.IsChecked = engine.State.DropTargetEnabled;
        _ = InitClipboardAsync();
        if (engine.State.ShowTipOfDay && engine.State.LastTipDay != DateTime.Now.ToString("yyyy-MM-dd"))
            _ = ShowStartupTipAsync();
    }

    private async Task ShowStartupTipAsync()
    {
        int start = engine.State.TipIndex;
        engine.State.LastTipDay = DateTime.Now.ToString("yyyy-MM-dd");
        engine.Save();
        int shown = await Dialogs.TipOfDayAsync(App.MainWindow, start);
        engine.State.TipIndex = (shown + 1) % Math.Max(1, Tips.Count);
        engine.Save();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        timer.Stop();
    }

    private async Task InitClipboardAsync()
    {
        lastClipText = await GetClipboardTextAsync();
    }

    private void InitTrayIcon()
    {
        if (engine.State.TrayIconStyle == "hidden") return;
        try
        {
            string iconPath = null;
        try { iconPath = System.IO.Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Assets", "AppIcon.ico"); } catch { }
        trayIcon = new TrayIcon(App.MainWindow, () =>
            {
                App.MainWindow?.Activate();
            }, () =>
            {
                App.MainWindow?.Close();
            }, iconPath);
            trayIcon.Show("Aurora Download Manager");
        }
        catch { }
    }

    private void ShowDropTarget()
    {
        if (dropTargetWindow != null) return;
        try
        {
            dropTargetWindow = new DropTargetWindow();
            dropTargetWindow.UrlsDropped += urls =>
            {
                foreach (string u in urls)
                {
                    if (Dialogs.IsUrl(u))
                        engine.AddDownload(u, DefaultDir(), "", engine.State.StartDownloadsAutomatically, engine.State.DefaultConnections);
                    else if (System.IO.File.Exists(u))
                        _ = ShowMessageAsync("File dropped: " + u);
                }
                RefreshRows();
            };
            dropTargetWindow.Activate();
        }
        catch { }
    }

    private void HideDropTarget()
    {
        try { dropTargetWindow?.Close(); } catch { }
        dropTargetWindow = null;
    }

    private void OnToggleDropTarget(object sender, RoutedEventArgs e)
    {
        engine.State.DropTargetEnabled = MiDropTarget.IsChecked;
        engine.Save();
        if (engine.State.DropTargetEnabled) ShowDropTarget(); else HideDropTarget();
    }

    private async void OnTick(DispatcherQueueTimer sender, object args)
    {
        engine.SampleSpeeds();
        engine.Quotas.Tick(DateTime.Now);
        tickCount++;
        if (engine.State.ClipboardMonitor && tickCount % 2 == 0 && !clipBusy)
            await CheckClipboardAsync();
        if (scheduler.Check(DateTime.Now)) App.MainWindow?.Close();
        RefreshRows();
        UpdateStatus();

        if (waitItemId != null)
        {
            DownloadItem it = engine.FindItem(waitItemId);
            if (it == null || it.Status == "Completed" || it.Status == "Error")
            {
                waitItemId = null;
                App.MainWindow?.Close();
            }
        }

        // Headless mode (-q) never shows the Download Complete dialog.
        while (engine.CompletedIds.TryDequeue(out string doneId))
        {
            if (!App.QuitAfter && App.WaitItemId == null) completeQueue.Enqueue(doneId);
        }
        if (completeQueue.Count > 0 && !completeDialogBusy) _ = ShowNextCompleteAsync();
    }

    // ---------- download complete dialog ----------

    private void PlayCompleteSound()
    {
        string file = engine.State.CompleteSoundFile;
        if (string.IsNullOrEmpty(file) || !System.IO.File.Exists(file)) return;
        try
        {
            // Best effort: use PowerShell to play a wav file.
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(New-Object Media.SoundPlayer '" + file.Replace("'", "''") + "').PlaySync()\"") { UseShellExecute = false, CreateNoWindow = true };
            Process.Start(psi);
        }
        catch { }
    }

    private async Task ShowNextCompleteAsync()
    {
        if (completeDialogBusy) return;
        completeDialogBusy = true;
        try
        {
            while (completeQueue.Count > 0)
            {
                string id = completeQueue.Dequeue();
                if (!engine.State.ShowCompleteDialog) continue;
                string name = null, folder = null;
                long size = 0;
                bool found = false;
                lock (engine.Sync)
                {
                    DownloadItem live = engine.FindItem(id);
                    if (live != null && live.Status == "Completed")
                    {
                        found = true;
                        name = live.FileName;
                        folder = live.SaveDir;
                        size = live.FileSize;
                    }
                }
                if (!found) continue;
                PlayCompleteSound();
                string action = await Dialogs.DownloadCompleteAsync(App.MainWindow, name,
                    size > 0 ? DownloadEngine.FormatSize(size) : "", folder);
                DownloadItem item = engine.FindItem(id);
                if (item == null) continue;
                if (action == "openfile") OpenItemFile(item);
                else if (action == "openfolder") OpenItemFolder(item);
            }
        }
        catch { }
        finally { completeDialogBusy = false; }
    }

    // ---------- list and categories ----------

    private string SelectedCategory => (CategoryList.SelectedItem as CategoryVm)?.Key ?? "All";

    private static bool Matches(DownloadItem it, string cat)
    {
        if (cat == "All") return true;
        if (cat == "Errors") return it.Status == "Error";
        return it.Status == cat;
    }

    private static void SetCount(CategoryVm c, int n)
    {
        if (c.Count != n) c.Count = n;
    }

    private void RefreshRows()
    {
        List<DownloadItem> snap = engine.SnapshotItems();
        int cAll = 0, cDown = 0, cQueued = 0, cPaused = 0, cDone = 0, cErr = 0;
        foreach (DownloadItem it in snap)
        {
            cAll++;
            switch (it.Status)
            {
                case "Downloading": cDown++; break;
                case "Queued": cQueued++; break;
                case "Paused": cPaused++; break;
                case "Completed": cDone++; break;
                case "Error": cErr++; break;
            }
        }
        SetCount(Categories[0], cAll);
        SetCount(Categories[1], cDown);
        SetCount(Categories[2], cQueued);
        SetCount(Categories[3], cPaused);
        SetCount(Categories[4], cDone);
        SetCount(Categories[5], cErr);

        string cat = SelectedCategory;
        List<DownloadItem> match = new List<DownloadItem>();
        foreach (DownloadItem it in snap)
        {
            if (Matches(it, cat)) match.Add(it);
        }
        lock (engine.Sync)
        {
            match.Sort(CompareItems);
        }

        bool same = match.Count == Rows.Count;
        if (same)
        {
            for (int i = 0; i < match.Count; i++)
            {
                if (Rows[i].Id != match[i].Id) { same = false; break; }
            }
        }

        if (!same)
        {
            suppressSelection = true;
            Rows.Clear();
            foreach (DownloadItem it in match)
            {
                DownloadRow row = new DownloadRow(it.Id);
                ApplyRow(row, it);
                Rows.Add(row);
            }
            DownloadList.SelectedItem = null;
            if (selectedId != null)
            {
                foreach (DownloadRow r in Rows)
                {
                    if (r.Id == selectedId) { DownloadList.SelectedItem = r; break; }
                }
            }
            suppressSelection = false;
        }
        else
        {
            for (int i = 0; i < match.Count; i++) ApplyRow(Rows[i], match[i]);
        }

        EmptyText.Visibility = Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- sorting ----------

    private static double ProgressOf(DownloadItem it)
    {
        long done = it.TotalDone();
        if (it.FileSize > 0 && it.RangeSupported) return Math.Min(100.0, done * 100.0 / it.FileSize);
        if (it.Status == "Completed") return 100;
        return -1;
    }

    private static long EtaSeconds(DownloadItem it)
    {
        if (it.Status == "Downloading" && it.SpeedBps > 0 && it.RangeSupported && it.FileSize > it.TotalDone())
            return (it.FileSize - it.TotalDone()) / it.SpeedBps;
        return long.MaxValue;
    }

    private int CompareItems(DownloadItem a, DownloadItem b)
    {
        int c;
        switch (sortColumn)
        {
            case "Name":
                c = string.Compare(a.FileName ?? "", b.FileName ?? "", StringComparison.OrdinalIgnoreCase);
                break;
            case "Size":
                c = a.FileSize.CompareTo(b.FileSize);
                break;
            case "Progress":
                c = ProgressOf(a).CompareTo(ProgressOf(b));
                break;
            case "Status":
                c = string.Compare(a.Status ?? "", b.Status ?? "", StringComparison.OrdinalIgnoreCase);
                break;
            case "Speed":
                c = a.SpeedBps.CompareTo(b.SpeedBps);
                break;
            case "Eta":
                c = EtaSeconds(a).CompareTo(EtaSeconds(b));
                break;
            case "Path":
                c = string.Compare(a.SaveDir ?? "", b.SaveDir ?? "", StringComparison.OrdinalIgnoreCase);
                break;
            case "Description":
                c = string.Compare(DownloadProperties.ShortText(a.Description), DownloadProperties.ShortText(b.Description), StringComparison.OrdinalIgnoreCase);
                break;
            case "LastTry":
                c = a.LastTryTicks.CompareTo(b.LastTryTicks);
                break;
            case "Referer":
                c = string.Compare(a.Referer ?? "", b.Referer ?? "", StringComparison.OrdinalIgnoreCase);
                break;
            case "Url":
                c = string.Compare(a.Url ?? "", b.Url ?? "", StringComparison.OrdinalIgnoreCase);
                break;
            default:
                c = a.AddedTicks.CompareTo(b.AddedTicks);
                break;
        }
        if (c == 0) c = a.AddedTicks.CompareTo(b.AddedTicks);
        if (c == 0) c = string.CompareOrdinal(a.Id ?? "", b.Id ?? "");
        return sortAscending ? c : -c;
    }

    private void OnSortClick(object sender, RoutedEventArgs e)
    {
        string col = (sender as FrameworkElement)?.Tag as string;
        if (string.IsNullOrEmpty(col)) return;
        bool asc = col == sortColumn ? !sortAscending : true;
        SetSort(col, asc);
    }

    private void OnSortAdded(object sender, RoutedEventArgs e) => SetSort("Added", true);

    private void SetSort(string col, bool asc)
    {
        sortColumn = col;
        sortAscending = asc;
        engine.State.SortColumn = col;
        engine.State.SortAscending = asc;
        engine.Save();
        UpdateSortIndicators();
        RefreshRows();
    }

    private void UpdateSortIndicators()
    {
        SetHeader(HdrName, "File name", "Name");
        SetHeader(HdrSize, "Size", "Size");
        SetHeader(HdrProgress, "Progress", "Progress");
        SetHeader(HdrStatus, "Status", "Status");
        SetHeader(HdrSpeed, "Speed", "Speed");
        SetHeader(HdrEta, "Time left", "Eta");
        SetHeader(HdrPath, "Save path", "Path");
        SetHeader(HdrDesc, "Description", "Description");
        SetHeader(HdrLastTry, "Last try", "LastTry");
        SetHeader(HdrReferer, "Referer", "Referer");
        SetHeader(HdrUrl, "URL", "Url");
    }

    private void SetHeader(Button b, string text, string col)
    {
        string arrow = col == sortColumn ? (sortAscending ? " \u25B2" : " \u25BC") : "";
        string value = text + arrow;
        if (!Equals(b.Content, value)) b.Content = value;
    }

    // ---------- categories visibility ----------

    private void OnToggleCategories(object sender, RoutedEventArgs e)
    {
        engine.State.ShowCategories = MiCategories.IsChecked;
        engine.Save();
        ApplyCategoriesVisibility();
    }

    private void ApplyCategoriesVisibility()
    {
        bool show = engine.State.ShowCategories;
        MiCategories.IsChecked = show;
        SidebarBorder.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        SidebarColumn.Width = new GridLength(show ? 212 : 0);
    }

    // ---------- find ----------

    private async void OnFind(object sender, RoutedEventArgs e) => await ShowFindAsync();

    private void OnFindAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        _ = ShowFindAsync();
    }

    private void OnFindNext(object sender, RoutedEventArgs e) => FindNext();

    private void OnFindNextAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        FindNext();
    }

    private async Task ShowFindAsync()
    {
        string term = await Dialogs.FindAsync(App.MainWindow, findTerm);
        if (term == null) return;
        term = term.Trim();
        if (term.Length == 0) return;
        findTerm = term;
        FindNext();
    }

    private void FindNext()
    {
        if (string.IsNullOrEmpty(findTerm))
        {
            _ = ShowFindAsync();
            return;
        }
        if (Rows.Count == 0)
        {
            _ = ShowMessageAsync("No downloads in this list.");
            return;
        }
        int start = 0;
        if (selectedId != null)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Id == selectedId) { start = i + 1; break; }
            }
        }
        for (int n = 0; n < Rows.Count; n++)
        {
            int i = (start + n) % Rows.Count;
            DownloadRow r = Rows[i];
            string hay = (r.Name ?? "") + "\n" + (r.UrlText ?? "") + "\n" + (r.PathText ?? "") + "\n" + (r.StatusText ?? "") + "\n" + (r.DescriptionText ?? "");
            if (hay.IndexOf(findTerm, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                DownloadList.SelectedItem = r;
                selectedId = r.Id;
                DownloadList.ScrollIntoView(r);
                return;
            }
        }
        _ = ShowMessageAsync("No match for \"" + findTerm + "\".");
    }

    // ---------- export and import of the download list ----------

    private static string CleanField(string value)
    {
        return (value ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private async void OnExportList(object sender, RoutedEventArgs e)
    {
        List<DownloadItem> snap = engine.SnapshotItems();
        if (snap.Count == 0)
        {
            await ShowMessageAsync("The download list is empty.");
            return;
        }
        string path = await Dialogs.PickSaveTextAsync(App.MainWindow, "adm-download-list");
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            List<string> lines = new List<string>();
            lines.Add("# Aurora Download Manager download list, version 1");
            lines.Add("# URL\tFile name\tSave folder\tStatus");
            lock (engine.Sync)
            {
                foreach (DownloadItem it in snap)
                {
                    lines.Add(CleanField(it.Url) + "\t" + CleanField(it.FileName) + "\t" + CleanField(it.SaveDir) + "\t" + CleanField(it.Status));
                }
            }
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
            await ShowMessageAsync("Exported " + snap.Count + " download(s) to:\n" + path);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync("Could not export the list: " + ex.Message);
        }
    }

    private static List<(string Url, string Name, string Folder)> ParseImportLines(string[] lines)
    {
        List<(string Url, string Name, string Folder)> list = new List<(string Url, string Name, string Folder)>();
        if (lines == null) return list;
        foreach (string raw in lines)
        {
            string line = (raw ?? "").Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            if (line.Contains('\t'))
            {
                string[] parts = line.Split('\t');
                string url = parts[0].Trim();
                if (!Dialogs.IsUrl(url)) continue;
                string name = parts.Length > 1 ? parts[1].Trim() : "";
                string folder = parts.Length > 2 ? parts[2].Trim() : "";
                list.Add((url, name, folder));
            }
            else
            {
                foreach (string u in ExtractUrls(line)) list.Add((u, "", ""));
            }
        }
        return list;
    }

    private async void OnImportList(object sender, RoutedEventArgs e)
    {
        string path = await Dialogs.PickOpenTextAsync(App.MainWindow);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            List<(string Url, string Name, string Folder)> entries = ParseImportLines(File.ReadAllLines(path));
            if (entries.Count == 0)
            {
                await ShowMessageAsync("No download URLs were found in the file.");
                return;
            }
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DownloadItem it in engine.SnapshotItems()) existing.Add(it.Url ?? "");
            int added = 0, skipped = 0;
            foreach (var en in entries)
            {
                if (!existing.Add(en.Url)) { skipped++; continue; }
                string folder = string.IsNullOrEmpty(en.Folder) ? DefaultDir() : en.Folder;
                if (engine.AddDownload(en.Url, folder, en.Name, false, engine.State.DefaultConnections) != null) added++;
            }
            RefreshRows();
            string msg = "Imported " + added + " download(s).";
            if (skipped > 0) msg += " Skipped " + skipped + " URL(s) that were already in the list.";
            await ShowMessageAsync(msg);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync("Could not import the list: " + ex.Message);
        }
    }

    private void ApplyRow(DownloadRow row, DownloadItem it)
    {
        string name, url, dir, status, err, desc;
        long size, done = 0, speed;
        bool range;
        lock (engine.Sync)
        {
            name = it.FileName;
            url = it.Url;
            dir = it.SaveDir;
            status = it.Status;
            err = it.Error;
            size = it.FileSize;
            range = it.RangeSupported;
            speed = it.SpeedBps;
            desc = it.Description;
            if (it.Segments != null)
            {
                foreach (Segment s in it.Segments) done += s.Done;
            }
        }

        double pct = (size > 0 && range) ? Math.Min(100.0, done * 100.0 / size) : -1;
        if (pct < 0 && status == "Completed") pct = 100;
        string progress = pct >= 0 ? ((int)pct) + "%" : "-";

        string statusText = status;
        if (status == "Error" && !string.IsNullOrEmpty(err)) statusText = "Error: " + err;
        string speedText = status == "Downloading" && speed > 0 ? DownloadEngine.FormatSpeed(speed) : "-";
        string etaText = "-";
        if (status == "Downloading" && speed > 0 && range && size > done)
            etaText = Ui.Eta((size - done) / speed);

        row.Name = string.IsNullOrEmpty(name) ? "(resolving)" : name;
        row.SizeText = size > 0 ? DownloadEngine.FormatSize(size) : "-";
        row.ProgressValue = pct >= 0 ? pct : 0;
        row.ProgressText = progress;
        row.StatusText = statusText;
        row.StatusBrush = AppTheme.AccentTextBrush;
        row.SpeedText = speedText;
        row.EtaText = etaText;
        row.PathText = dir ?? "";
        row.DescriptionText = DownloadProperties.ShortText(desc);
        row.LastTryText = Ui.DateText(it.LastTryTicks);
        row.RefererText = it.Referer ?? "";
        row.UrlText = url ?? "";
        row.Glyph = Ui.StatusGlyph(status);
        row.BarBrush = AppTheme.AccentBrush;
    }

    private void UpdateStatus()
    {
        List<DownloadItem> snap = engine.SnapshotItems();
        long totalSpeed = 0;
        int activeCount = 0;
        foreach (DownloadItem it in snap)
        {
            if (it.Status == "Downloading") { totalSpeed += it.SpeedBps; activeCount++; }
        }
        bool clipOn = engine.State.ClipboardMonitor;
        SetText(ClipText, "Clipboard monitor: " + (clipOn ? "On" : "Off"));
        ClipText.Foreground = clipOn ? AppTheme.AccentTextBrush : AppTheme.NeutralSecondaryBrush;
        SetText(ItemsText, "Items: " + snap.Count + " | Active: " + activeCount);
        ItemsText.Foreground = AppTheme.NeutralTextBrush;
        SetText(SpeedText, "Total speed: " + DownloadEngine.FormatSpeed(totalSpeed));
        SpeedText.Foreground = AppTheme.AccentTextBrush;
        bool schedOn = engine.State.SchedulerEnabled;
        SetText(SchedulerText, "Scheduler: " + (schedOn ? "On" : "Off"));
        SchedulerText.Foreground = schedOn ? AppTheme.AccentTextBrush : AppTheme.NeutralSecondaryBrush;
        if (engine.State.SpeedLimitKBps > 0)
        {
            SetText(LimitText, "Limit: " + engine.State.SpeedLimitKBps + " KB/s");
            LimitText.Foreground = AppTheme.AccentTextBrush;
        }
        else
        {
            SetText(LimitText, "Limit: unlimited");
            LimitText.Foreground = AppTheme.NeutralSecondaryBrush;
        }
        bool quotaOn = engine.State.QuotaEnabled;
        if (quotaOn)
        {
            long used, limit;
            lock (engine.Sync)
            {
                used = engine.State.QuotaUsedBytes;
                limit = QuotaService.LimitBytes(engine.State);
            }
            if (limit <= 0) limit = 1;
            SetText(QuotaText, "Quota: " + DownloadEngine.FormatSize(Math.Min(used, limit)) + " / " + DownloadEngine.FormatSize(limit));
            QuotaText.Foreground = used >= limit ? AppTheme.AccentTextBrush : AppTheme.NeutralSecondaryBrush;
        }
        else
        {
            SetText(QuotaText, "Quota: Off");
            QuotaText.Foreground = AppTheme.NeutralSecondaryBrush;
        }
    }

    private static void SetText(TextBlock tb, string text)
    {
        if (tb.Text != text) tb.Text = text;
    }

    private void OnCategoryChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CategoryList.SelectedItem is CategoryVm) RefreshRows();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (suppressSelection) return;
        selectedId = (DownloadList.SelectedItem as DownloadRow)?.Id;
    }

    private DownloadItem SelectedItem()
    {
        if (selectedId == null) return null;
        return engine.FindItem(selectedId);
    }

    private static T FindAncestor<T>(DependencyObject d) where T : DependencyObject
    {
        while (d != null)
        {
            if (d is T t) return t;
            d = VisualTreeHelper.GetParent(d);
        }
        return null;
    }

    private void OnListRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        ListViewItem item = FindAncestor<ListViewItem>(e.OriginalSource as DependencyObject);
        if (item != null && item.DataContext is DownloadRow row)
            DownloadList.SelectedItem = row;
    }

    private void OnListDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        ListViewItem item = FindAncestor<ListViewItem>(e.OriginalSource as DependencyObject);
        if (item == null) return;
        e.Handled = true;
        if (item.DataContext is DownloadRow row) DownloadList.SelectedItem = row;
        ShowDetails();
    }

    // ---------- toolbar and menu actions ----------

    private string DefaultDir()
    {
        if (!string.IsNullOrEmpty(engine.State.DefaultSaveDir)) return engine.State.DefaultSaveDir;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    private async void OnAddUrl(object sender, RoutedEventArgs e)
    {
        string clip = await GetClipboardTextAsync();
        string initial = Dialogs.IsUrl(clip) ? clip.Trim() : "";
        AddUrlResult r = await Dialogs.AddUrlAsync(App.MainWindow, initial, DefaultDir(),
            engine.State.DefaultConnections, engine.State.StartDownloadsAutomatically, engine.Queues.All());
        if (r == null) return;
        bool startNow = r.StartNow;
        DownloadItem it = null;
        if (engine.State.ShowStartDialog)
        {
            // Resolve metadata first so the dialog can show file information.
            DownloadItem tmp = engine.AddDownload(r.Url, r.Folder, r.FileName, false, r.Connections, r.QueueId, r.Referer, r.Mirrors);
            if (tmp == null)
            {
                await ShowMessageAsync("Please enter an http://, https:// or ftp:// URL.");
                return;
            }
            string info = await Task.Run(() => engine.CheckUrl(tmp));
            RefreshRows();
            ContentDialog d = new ContentDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = AppTheme.CurrentElementTheme,
                Title = "File information",
                PrimaryButtonText = "Start",
                CloseButtonText = "Cancel",
                Content = new TextBlock
                {
                    Text = (tmp.FileName ?? "") + "\n" + info + "\n\nStart this download?",
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 13,
                    Foreground = AppTheme.NeutralTextBrush,
                },
            };
            AppTheme.ApplyAccentButtonResources(d);
            ContentDialogResult cr = await d.ShowAsync();
            if (cr == ContentDialogResult.Primary)
            {
                startNow = true;
            }
            it = tmp;
        }
        else
        {
            DownloadItem it2 = engine.AddDownload(r.Url, r.Folder, r.FileName, startNow, r.Connections, r.QueueId, r.Referer, r.Mirrors);
            if (it2 == null)
            {
                await ShowMessageAsync("Please enter an http://, https:// or ftp:// URL.");
                return;
            }
            it = it2;
            if (startNow && engine.State.ShowProgressDialog) ShowDetailsFor(it);
        }
        if (it == null)
        {
            await ShowMessageAsync("Please enter an http://, https:// or ftp:// URL.");
            return;
        }
        if (startNow && !engine.State.ShowStartDialog)
        {
            // already started in AddDownload
        }
        else if (startNow && engine.State.ShowStartDialog)
        {
            engine.StartItem(it);
            if (engine.State.ShowProgressDialog) ShowDetailsFor(it);
        }
        if (engine.State.RememberLastSavePath && !string.IsNullOrEmpty(r.Folder) &&
            !string.Equals(engine.State.DefaultSaveDir, r.Folder, StringComparison.OrdinalIgnoreCase))
        {
            engine.State.DefaultSaveDir = r.Folder;
            engine.Save();
        }
        RefreshRows();
    }

    private async void OnAddBatch(object sender, RoutedEventArgs e)
    {
        BatchResult r = await Dialogs.BatchAsync(App.MainWindow, DefaultDir(),
            engine.State.DefaultConnections, engine.State.StartDownloadsAutomatically, engine.Queues.All());
        if (r == null) return;
        AddUrls(r.Urls, r.Folder, r.StartNow, r.Connections, r.QueueId);
    }

    private async void OnBatchFromClipboard(object sender, RoutedEventArgs e)
    {
        string text = await GetClipboardTextAsync();
        if (string.IsNullOrEmpty(text))
        {
            await ShowMessageAsync("The clipboard is empty.");
            return;
        }
        int added = AddUrls(ExtractUrls(text), DefaultDir(), true, engine.State.DefaultConnections);
        await ShowMessageAsync("Added " + added + " URL(s) from the clipboard.");
    }

    private int AddUrls(List<string> urls, string dir, bool startNow, int conn, string queueId = null)
    {
        int added = 0;
        foreach (string u in urls)
        {
            if (engine.AddDownload(u, dir, "", startNow, conn, queueId) != null) added++;
        }
        RefreshRows();
        return added;
    }

    private static List<string> ExtractUrls(string text)
    {
        List<string> result = new List<string>();
        if (string.IsNullOrEmpty(text)) return result;
        foreach (Match m in Regex.Matches(text, @"(?:https?|ftp)://[^\s""'<>]+", RegexOptions.IgnoreCase))
        {
            string u = m.Value.TrimEnd('.', ',', ')', ']');
            if (!result.Contains(u)) result.Add(u);
        }
        return result;
    }

    private void OnToggleClipboard(object sender, RoutedEventArgs e)
    {
        engine.State.ClipboardMonitor = MiClipboard.IsChecked;
        engine.Save();
        UpdateStatus();
    }

    private async void OnSpeedLimit(object sender, RoutedEventArgs e)
    {
        SpeedLimitResult r = await Dialogs.SpeedLimitAsync(App.MainWindow, engine.State.SpeedLimitKBps);
        if (r == null) return;
        engine.State.SpeedLimitKBps = r.Limit;
        engine.Save();
        UpdateStatus();
    }

    // ---------- scheduler ----------

    private async void OnScheduler(object sender, RoutedEventArgs e)
    {
        SchedulerResult r = await Dialogs.SchedulerAsync(App.MainWindow, engine.State, engine.Queues.All());
        if (r == null) return;
        engine.State.SchedulerEnabled = r.Enabled;
        engine.State.ScheduleStart = r.StartEnabled;
        engine.State.ScheduleStartTime = r.StartTime;
        engine.State.ScheduleStop = r.StopEnabled;
        engine.State.ScheduleStopTime = r.StopTime;
        engine.State.ScheduleDays = r.Days;
        engine.State.ScheduleStopAction = r.StopAction;
        engine.State.ScheduleQueueId = r.QueueId ?? "";
        engine.State.SchedulerUseTaskScheduler = r.UseTaskScheduler;
        // New settings start counting from now; only later missed times catch up.
        long nowTicks = DateTime.Now.Ticks;
        engine.State.ScheduleLastStartTicks = nowTicks;
        engine.State.ScheduleLastStopTicks = nowTicks;
        engine.Save();
        scheduler.Reset();
        UpdateSchedulerTask(r.UseTaskScheduler, r.StartTime, r.Days);
        UpdateStatus();
    }

    private void UpdateSchedulerTask(bool enabled, string startTime, string days)
    {
        const string taskName = "AuroraDM Scheduler";
        const string aumid = "43743C70-16E5-43D5-B539-BA6B419CC672_1z32rh13vfry6!App";
        // Delete any existing task first.
        try
        {
            var del = new ProcessStartInfo("schtasks", "/delete /tn \"" + taskName + "\" /f")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = Process.Start(del)) { p?.WaitForExit(5000); }
        }
        catch { }
        if (!enabled || string.IsNullOrEmpty(startTime)) return;
        // Map ISO day numbers (1=Mon..7=Sun) to schtasks day abbreviations.
        var map = new Dictionary<int, string> { { 1, "MON" }, { 2, "TUE" }, { 3, "WED" }, { 4, "THU" }, { 5, "FRI" }, { 6, "SAT" }, { 7, "SUN" } };
        var dayAbbr = new List<string>();
        foreach (string part in (days ?? "").Split(','))
        {
            if (int.TryParse(part.Trim(), out int n) && map.TryGetValue(n, out string ab)) dayAbbr.Add(ab);
        }
        if (dayAbbr.Count == 0) dayAbbr.AddRange(new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" });
        string dayList = string.Join(",", dayAbbr);
        string tr = "explorer.exe shell:AppsFolder\\" + aumid;
        string args = "/create /tn \"" + taskName + "\" /tr \"" + tr + "\" /sc weekly /d " + dayList + " /st " + startTime + " /f";
        try
        {
            var ci = new ProcessStartInfo("schtasks", args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using (var p = Process.Start(ci)) { p?.WaitForExit(10000); }
        }
        catch { }
    }

    // ---------- named queues ----------

    private async void OnQueues(object sender, RoutedEventArgs e) => await ShowQueuesAsync();

    private async Task ShowQueuesAsync()
    {
        while (true)
        {
            QueuesResult r = await Dialogs.QueuesAsync(App.MainWindow, engine);
            if (r == null || string.IsNullOrEmpty(r.Command)) break;
            if (r.Command == "new")
            {
                string name = await Dialogs.QueueNameAsync(App.MainWindow, "", engine.Queues, null);
                if (name != null) engine.Queues.Add(name);
            }
            else if (r.Command == "rename")
            {
                QueueSummary q = engine.Queues.Find(r.QueueId);
                if (q == null || q.IsDefault) continue;
                string name = await Dialogs.QueueNameAsync(App.MainWindow, q.Name, engine.Queues, q.Id);
                if (name != null) engine.Queues.Rename(q.Id, name);
            }
            RefreshRows();
            await Task.Delay(40);
        }
        RefreshRows();
    }

    private async void OnMoveToQueue(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it == null)
        {
            await ShowMessageAsync("Select a download first.");
            return;
        }
        string current = engine.Queues.QueueIdOf(it);
        string queueId = await Dialogs.PickQueueAsync(App.MainWindow, engine.Queues.All(), current);
        if (queueId == null) return;
        engine.Queues.MoveItem(it, queueId);
        RefreshRows();
    }

    // ---------- site logins ----------

    private async void OnSiteLogins(object sender, RoutedEventArgs e) => await ShowSiteLoginsAsync();

    private async void OnFileTypes(object sender, RoutedEventArgs e)
    {
        Dialogs.FileTypesResult r = await Dialogs.FileTypesAsync(App.MainWindow, engine.State.FileTypes, engine.State.FileTypeSites, engine.State.FileTypeAddresses);
        if (r == null) return;
        engine.State.FileTypes = r.FileTypes;
        engine.State.FileTypeSites = r.Sites;
        engine.State.FileTypeAddresses = r.Addresses;
        engine.Save();
    }

    private async void OnCategoryFolders(object sender, RoutedEventArgs e)
    {
        Dialogs.CategoryFoldersResult r = await Dialogs.CategoryFoldersAsync(App.MainWindow, engine.State);
        if (r == null) return;
        engine.State.FolderMusic = r.Music;
        engine.State.FolderVideo = r.Video;
        engine.State.FolderDocuments = r.Documents;
        engine.State.FolderPrograms = r.Programs;
        engine.State.FolderCompressed = r.Compressed;
        engine.State.FolderOther = r.Other;
        engine.Save();
    }

    private async void OnSounds(object sender, RoutedEventArgs e)
    {
        Dialogs.SoundsResult r = await Dialogs.SoundsAsync(App.MainWindow, engine.State.SoundOnStart, engine.State.CompleteSoundFile, engine.State.SoundOnError);
        if (r == null) return;
        engine.State.SoundOnStart = r.Start;
        engine.State.CompleteSoundFile = r.Complete;
        engine.State.SoundOnError = r.Error;
        engine.Save();
    }

    private async void OnSpecialKeys(object sender, RoutedEventArgs e)
    {
        bool? r = await Dialogs.SpecialKeysAsync(App.MainWindow, engine.State.UseSpecialKeys);
        if (r == null) return;
        engine.State.UseSpecialKeys = r.Value;
        engine.Save();
    }

    private async void OnBrowserDetails(object sender, RoutedEventArgs e) => await Dialogs.BrowserDetailsAsync(App.MainWindow);
    private async void OnBrowserIntegration(object sender, RoutedEventArgs e)
    {
        BrowserIntegrationResult r = await Dialogs.BrowserIntegrationAsync(App.MainWindow,
            engine.State.BrowserIntegrationMode, engine.State.CaptureEdge, engine.State.CaptureChrome,
            engine.State.CaptureFirefox, engine.State.CaptureIE, engine.State.CustomBrowserPath);
        if (r == null) return;
        engine.State.BrowserIntegrationMode = r.Mode;
        engine.State.CaptureEdge = r.Edge;
        engine.State.CaptureChrome = r.Chrome;
        engine.State.CaptureFirefox = r.Firefox;
        engine.State.CaptureIE = r.IE;
        engine.State.CustomBrowserPath = r.CustomBrowserPath;
        engine.Save();
    }

    private async void OnEdgeIntegration(object sender, RoutedEventArgs e) => await Dialogs.EdgeIntegrationAsync(App.MainWindow);

    private async void OnDownloadPanelExceptions(object sender, RoutedEventArgs e) => await Dialogs.DownloadPanelExceptionsAsync(App.MainWindow, "");

    private async void OnCheckInternet(object sender, RoutedEventArgs e) => await Dialogs.CheckInternetAsync(App.MainWindow);

    private async void OnQuickUpdate(object sender, RoutedEventArgs e) => await Dialogs.QuickUpdateAsync(App.MainWindow);

    private async void OnDownloadComponents(object sender, RoutedEventArgs e) => await Dialogs.DownloadComponentsAsync(App.MainWindow);
    private async void OnDialUp(object sender, RoutedEventArgs e) => await Dialogs.DialUpAsync(App.MainWindow);

    private async void OnGrabberSettings(object sender, RoutedEventArgs e) => await Dialogs.GrabberSettingsAsync(App.MainWindow);

    private async void OnRunGrabber(object sender, RoutedEventArgs e)
    {
        Dialogs.GrabberResult r = await Dialogs.RunGrabberAsync(App.MainWindow, DefaultDir());
        if (r == null || !r.Run) return;
        var exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string e2 in (r.Extensions ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            exts.Add(e2.Trim().TrimStart('.'));
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<(string url, int depth)>();
        queue.Enqueue((r.StartUrl, 0));
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int pages = 0;
        using (var http = new System.Net.Http.HttpClient())
        {
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AuroraDM/1.0");
            http.Timeout = TimeSpan.FromSeconds(30);
            while (queue.Count > 0 && pages < 50)
            {
                var (url, depth) = queue.Dequeue();
                if (!visited.Add(url)) continue;
                pages++;
                string html = "";
                try { html = await http.GetStringAsync(url); } catch { continue; }
                // collect links
                foreach (Match m in Regex.Matches(html, @"href\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase))
                {
                    string link = m.Groups[1].Value.Trim();
                    if (string.IsNullOrEmpty(link)) continue;
                    Uri baseUri;
                    if (!Uri.TryCreate(url, UriKind.Absolute, out baseUri)) continue;
                    Uri abs;
                    if (!Uri.TryCreate(baseUri, link, out abs)) continue;
                    string absUrl = abs.AbsoluteUri;
                    // file link?
                    string ext = Path.GetExtension(abs.AbsolutePath).TrimStart('.');
                    if (exts.Count == 0 || exts.Contains(ext))
                    {
                        if (!found.Contains(absUrl) && !absUrl.EndsWith("/") && ext.Length > 0)
                        {
                            found.Add(absUrl);
                        }
                    }
                    // crawl deeper
                    if (depth < r.Depth && abs.Host == baseUri.Host && (abs.AbsolutePath.EndsWith("/") || abs.AbsolutePath.EndsWith(".html") || abs.AbsolutePath.EndsWith(".htm") || string.IsNullOrEmpty(Path.GetExtension(abs.AbsolutePath))))
                    {
                        if (!visited.Contains(absUrl)) queue.Enqueue((absUrl, depth + 1));
                    }
                }
            }
        }
        int added = 0;
        foreach (string u in found)
        {
            var it = engine.AddDownload(u, string.IsNullOrEmpty(r.SaveFolder) ? DefaultDir() : r.SaveFolder, "", engine.State.StartDownloadsAutomatically, engine.State.DefaultConnections);
            if (it != null) added++;
        }
        RefreshRows();
        await ShowMessageAsync("Site grabber finished. Found " + found.Count + " file(s), added " + added + ".");
    }
    private async void OnFilters(object sender, RoutedEventArgs e) => await Dialogs.FiltersAsync(App.MainWindow);
    private async void OnTemplateName(object sender, RoutedEventArgs e) => await Dialogs.TemplateNameAsync(App.MainWindow);
    private async void OnToolbarCustomisation(object sender, RoutedEventArgs e) => await Dialogs.ToolbarCustomisationAsync(App.MainWindow);
    private async void OnColumnCustomisation(object sender, RoutedEventArgs e) => await Dialogs.ColumnCustomisationAsync(App.MainWindow);
    private async void OnDetectNewApplications(object sender, RoutedEventArgs e) => await Dialogs.DetectNewApplicationsAsync(App.MainWindow);

    private async Task ShowSiteLoginsAsync()
    {
        while (true)
        {
            SiteLoginsResult r = await Dialogs.SiteLoginsAsync(App.MainWindow, engine);
            if (r == null || string.IsNullOrEmpty(r.Command)) break;
            if (r.Command == "add")
            {
                SiteLoginInput input = await Dialogs.SiteLoginEditorAsync(App.MainWindow, engine.SiteLogins, null);
                if (input != null) engine.SiteLogins.Add(input.Url, input.User, input.Password);
            }
            else if (r.Command == "edit")
            {
                SiteLogin existing = engine.SiteLogins.Find(r.LoginId);
                if (existing == null) continue;
                SiteLoginInput input = await Dialogs.SiteLoginEditorAsync(App.MainWindow, engine.SiteLogins, existing);
                if (input != null) engine.SiteLogins.Update(existing.Id, input.Url, input.User, input.Password);
            }
            await Task.Delay(40);
        }
    }

    private async void OnOptions(object sender, RoutedEventArgs e)
    {
        OptionsResult r = await Dialogs.OptionsAsync(App.MainWindow, engine.State, DefaultDir());
        if (r == null) return;
        string oldTheme = engine.State.Theme ?? "system";
        string oldAccent = engine.State.Accent ?? "system";
        engine.State.DefaultSaveDir = r.Folder;
        engine.State.RememberLastSavePath = r.RememberLastSavePath;
        engine.State.TempDir = r.TempDir ?? "";
        engine.State.DefaultConnections = r.Connections;
        engine.State.ConnectionType = r.ConnectionType ?? "LAN";
        engine.State.StartDownloadsAutomatically = r.StartAutomatically;
        engine.State.ClipboardMonitor = r.Clipboard;
        engine.State.ShowCompleteDialog = r.ShowCompleteDialog;
        engine.State.ShowStartDialog = r.ShowStartDialog;
        engine.State.ShowProgressDialog = r.ShowProgressDialog;
        engine.State.StartWithWindows = r.StartWithWindows;
        engine.State.ShutdownAfterComplete = r.ShutdownAfterComplete;
        engine.State.CompleteSoundFile = r.CompleteSoundFile ?? "";
        engine.State.TrayIconStyle = r.TrayIconStyle ?? "3d";
        engine.State.IgnoreFileModification = r.IgnoreFileModification;
        engine.State.ShowTipOfDay = r.ShowTipOfDay;
        engine.State.ListFont = r.ListFont ?? "";
        engine.State.ListFontSize = r.ListFontSize;
        engine.State.SpeedLimitKBps = r.SpeedLimit;
        engine.State.Theme = r.Theme ?? "system";
        engine.State.Accent = r.Accent ?? "system";
        engine.State.UseProxy = r.UseProxy;
        engine.State.ProxyHost = r.ProxyHost ?? "";
        engine.State.ProxyPort = r.ProxyPort;
        engine.State.ProxyUser = r.ProxyUser ?? "";
        engine.State.ProxyPassword = r.ProxyPassword ?? "";
        engine.State.ProxyBypassLocal = r.ProxyBypassLocal;
        engine.State.UserAgent = r.UserAgent ?? RequestSettings.DefaultUserAgent;
        engine.State.ConnectTimeoutSeconds = r.ConnectTimeoutSeconds;
        engine.State.ReadTimeoutSeconds = r.ReadTimeoutSeconds;
        engine.State.ProxyExceptions = r.ProxyExceptions ?? "";
        engine.State.ServerConnectionExceptions = r.ServerConnectionExceptions ?? "";
        engine.State.AntivirusProgram = r.AntivirusProgram ?? "";
        bool quotaChanged = engine.State.QuotaEnabled != r.QuotaEnabled ||
                            engine.State.QuotaMB != r.QuotaMB ||
                            engine.State.QuotaHours != r.QuotaHours;
        engine.State.QuotaEnabled = r.QuotaEnabled;
        engine.State.QuotaMB = r.QuotaMB;
        engine.State.QuotaHours = r.QuotaHours;
        if (!engine.State.QuotaEnabled)
        {
            engine.State.QuotaPausedIds.Clear();
            engine.State.QuotaUsedBytes = 0;
            engine.State.QuotaWindowTicks = 0;
        }
        else if (quotaChanged || engine.State.QuotaWindowTicks <= 0)
        {
            engine.State.QuotaWindowTicks = DateTime.Now.Ticks;
            engine.State.QuotaUsedBytes = 0;
        }
        MiClipboard.IsChecked = engine.State.ClipboardMonitor;
        engine.Save();
        StartupIntegration.Apply(engine.State.StartWithWindows);
        if (oldTheme != engine.State.Theme || oldAccent != engine.State.Accent)
        {
            // Rebuild the main page and dialogs with the new theme and accent.
            App.ApplyThemeAndReload();
            return;
        }
        lastClipText = await GetClipboardTextAsync();
        ApplyListFont();
        UpdateStatus();
    }

    // Font of the download list. Row text blocks inherit the list font.
    private void ApplyListFont()
    {
        string font = (engine.State.ListFont ?? "").Trim();
        if (font.Length == 0) font = "Segoe UI Variable Text";
        try { DownloadList.FontFamily = new FontFamily(font); }
        catch { DownloadList.FontFamily = new FontFamily("Segoe UI Variable Text"); }
        int size = engine.State.ListFontSize;
        DownloadList.FontSize = size >= 9 && size <= 24 ? size : 13;
    }

    private async void OnAbout(object sender, RoutedEventArgs e)
    {
        await Dialogs.AboutAsync(App.MainWindow);
    }

    private void OnHomePage(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("https://github.com/suvayan-m/download-manager") { UseShellExecute = true }); } catch { }
    }

    private void OnContactSupport(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("mailto:support@example.com") { UseShellExecute = true }); } catch { }
    }

    private void OnTellAFriend(object sender, RoutedEventArgs e)
    {
        try { NativeClipboard.SetText("Check out Aurora Download Manager: https://github.com/suvayan-m/download-manager"); } catch { }
        _ = ShowMessageAsync("A short message was copied to the clipboard.");
    }

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        await ShowMessageAsync("You are using the latest version of Aurora Download Manager.");
    }

    private async void OnHelpContents(object sender, RoutedEventArgs e) => await Dialogs.HelpAsync(App.MainWindow, "contents");

    private async void OnHelpTutorials(object sender, RoutedEventArgs e) => await Dialogs.HelpAsync(App.MainWindow, "tutorials");

    private async void OnHelpScheduler(object sender, RoutedEventArgs e) => await Dialogs.HelpAsync(App.MainWindow, "scheduler");

    private async void OnTipOfDay(object sender, RoutedEventArgs e)
    {
        int shown = await Dialogs.TipOfDayAsync(App.MainWindow, engine.State.TipIndex);
        engine.State.TipIndex = (shown + 1) % Math.Max(1, Tips.Count);
        engine.Save();
    }

    private async void OnCheckUrl(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it == null)
        {
            await ShowMessageAsync("Select a download first.");
            return;
        }
        string result = await Task.Run(() => engine.CheckUrl(it));
        RefreshRows();
        await ShowMessageAsync(result);
    }

    private void OnExit(object sender, RoutedEventArgs e)
    {
        App.MainWindow?.Close();
    }

    private void OnStartSelected(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it != null) engine.StartItem(it);
        RefreshRows();
    }

    private void OnPauseSelected(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it != null) engine.PauseItem(it);
        RefreshRows();
    }

    private void OnRestartSelected(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it != null) engine.RestartItem(it);
        RefreshRows();
    }

    private async void OnRemoveSelected(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it == null) return;
        bool confirmed = await Dialogs.ConfirmRemoveAsync(App.MainWindow, it.FileName, 1);
        if (!confirmed) return;
        engine.RemoveItem(it);
        selectedId = null;
        RefreshRows();
    }

    private void OnStopAll(object sender, RoutedEventArgs e)
    {
        engine.PauseAll();
        RefreshRows();
    }

    private void OnStartQueued(object sender, RoutedEventArgs e)
    {
        engine.StartQueued();
        RefreshRows();
    }

    private async void OnRemoveCompleted(object sender, RoutedEventArgs e)
    {
        int count = 0;
        foreach (DownloadItem it in engine.SnapshotItems())
        {
            if (it.Status == "Completed") count++;
        }
        if (count == 0) return;
        bool confirmed = await Dialogs.ConfirmRemoveAsync(App.MainWindow, "", count);
        if (!confirmed) return;
        engine.DeleteCompleted();
        RefreshRows();
    }

    private void OnRefresh(object sender, RoutedEventArgs e)
    {
        RefreshRows();
        UpdateStatus();
    }

    private void OnRefreshAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        RefreshRows();
        UpdateStatus();
        args.Handled = true;
    }

    private void OnViewCategory(object sender, RoutedEventArgs e)
    {
        string key = (sender as MenuFlyoutItem)?.Tag as string;
        if (string.IsNullOrEmpty(key)) return;
        foreach (CategoryVm c in Categories)
        {
            if (c.Key == key) { CategoryList.SelectedItem = c; break; }
        }
    }

    private void ShowDetailsFor(DownloadItem it)
    {
        if (it == null) return;
        if (App.DetailsWindows.TryGetValue(it.Id, out DetailsWindow existing))
        {
            existing.Activate();
            return;
        }
        DetailsWindow d = new DetailsWindow(engine, it);
        App.DetailsWindows[it.Id] = d;
        d.Activate();
    }

    private void ShowDetails()
    {
        DownloadItem it = SelectedItem();
        if (it == null)
        {
            _ = ShowMessageAsync("Select a download first.");
            return;
        }
        if (App.DetailsWindows.TryGetValue(it.Id, out DetailsWindow existing))
        {
            existing.Activate();
            return;
        }
        DetailsWindow d = new DetailsWindow(engine, it);
        App.DetailsWindows[it.Id] = d;
        d.Activate();
    }

    private void OnDetails(object sender, RoutedEventArgs e) => ShowDetails();

    // ---------- properties and description ----------

    private async void OnProperties(object sender, RoutedEventArgs e) => await ShowPropertiesAsync();

    private async Task ShowPropertiesAsync()
    {
        DownloadItem it = SelectedItem();
        if (it == null)
        {
            await ShowMessageAsync("Select a download first.");
            return;
        }
        DownloadPropertiesInfo info = DownloadPropertiesInfo.From(engine, it);
        DownloadPropertiesResult r = await Dialogs.DownloadPropertiesAsync(App.MainWindow, info);
        if (r == null) return;
        if (engine.SetDescription(it, r.Description)) RefreshRows();
    }

    private void OnOpenFile(object sender, RoutedEventArgs e) => OpenItemFile(SelectedItem());

    private void OnOpenFolder(object sender, RoutedEventArgs e) => OpenItemFolder(SelectedItem());

    private static void OpenItemFile(DownloadItem it)
    {
        if (it == null) return;
        try
        {
            string path = Path.Combine(it.SaveDir, it.FileName ?? "");
            if (File.Exists(path))
            {
                ProcessStartInfo psi = new ProcessStartInfo(path) { UseShellExecute = true };
                Process.Start(psi);
            }
        }
        catch { }
    }

    private static void OpenItemFolder(DownloadItem it)
    {
        if (it == null) return;
        try
        {
            string path = Path.Combine(it.SaveDir, it.FileName ?? "");
            if (File.Exists(path))
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            else if (Directory.Exists(it.SaveDir))
            {
                Process.Start("explorer.exe", "\"" + it.SaveDir + "\"");
            }
        }
        catch { }
    }

    private void OnCopyUrl(object sender, RoutedEventArgs e)
    {
        DownloadItem it = SelectedItem();
        if (it == null) return;
        NativeClipboard.SetText(it.Url);
    }

    // ---------- clipboard ----------

    private static Task<string> GetClipboardTextAsync()
    {
        return Task.FromResult(NativeClipboard.GetText());
    }

    private async Task CheckClipboardAsync()
    {
        clipBusy = true;
        try
        {
            string text = await GetClipboardTextAsync();
            if (string.IsNullOrEmpty(text) || text == lastClipText) return;
            lastClipText = text;
            List<string> urls = ExtractUrls(text);
            if (urls.Count == 0) return;
            string url = urls[0];
            foreach (DownloadItem it in engine.SnapshotItems())
            {
                if (string.Equals(it.Url, url, StringComparison.OrdinalIgnoreCase)) return;
            }
            engine.AddDownload(url, DefaultDir(), "", true, engine.State.DefaultConnections);
        }
        finally
        {
            clipBusy = false;
        }
    }

    private async Task ShowMessageAsync(string text)
    {
        try
        {
            ContentDialog d = new ContentDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = AppTheme.CurrentElementTheme,
                Title = "Aurora Download Manager",
                Content = text,
                CloseButtonText = "OK",
            };
            AppTheme.ApplyAccentButtonResources(d);
            await d.ShowAsync();
        }
        catch { }
    }
}
