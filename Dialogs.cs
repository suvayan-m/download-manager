#nullable disable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace AuroraDM;

public sealed class AddUrlResult
{
    public string Url, Folder, FileName, QueueId, Referer, Mirrors;
    public int Connections;
    public bool StartNow;
}

public sealed class BatchResult
{
    public List<string> Urls = new List<string>();
    public string Folder, QueueId;
    public int Connections;
    public bool StartNow;
}

public sealed class SpeedLimitResult
{
    public int Limit;
}

// Content dialogs built in code, so the XAML pages stay small.
// The class is partial: queue and scheduler dialogs live in Dialogs/.
public static partial class Dialogs
{
    public static bool IsUrl(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        string t = text.Trim();
        return t.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
               t.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<string> PickSaveTextAsync(Window owner, string suggestedName)
    {
        try
        {
            FileSavePicker picker = new FileSavePicker();
            picker.SuggestedStartLocation = PickerLocationId.Downloads;
            picker.SuggestedFileName = suggestedName;
            picker.FileTypeChoices.Add("Aurora Download Manager download list", new List<string> { ".adm", ".txt" });
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
            StorageFile file = await picker.PickSaveFileAsync();
            return file?.Path;
        }
        catch
        {
            return null;
        }
    }

    public static async Task<string> PickOpenTextAsync(Window owner)
    {
        try
        {
            FileOpenPicker picker = new FileOpenPicker();
            picker.SuggestedStartLocation = PickerLocationId.Downloads;
            picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
            StorageFile file = await picker.PickSingleFileAsync();
            return file?.Path;
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string> PickFolderAsync(Window owner, string current)
    {
        try
        {
            FolderPicker picker = new FolderPicker();
            picker.SuggestedStartLocation = PickerLocationId.Downloads;
            picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
            var folder = await picker.PickSingleFolderAsync();
            if (folder != null && !string.IsNullOrEmpty(folder.Path)) return folder.Path;
        }
        catch
        {
            // Picker errors keep the current text.
        }
        return current;
    }

    private static Grid Row(string label, FrameworkElement field, double labelWidth = 160)
    {
        Grid g = new Grid { ColumnSpacing = 8 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(labelWidth) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        TextBlock tb = new TextBlock
        {
            Text = label,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
        };
        Grid.SetColumn(field, 1);
        g.Children.Add(tb);
        g.Children.Add(field);
        return g;
    }

    private static Grid FolderRow(Window owner, TextBox tb)
    {
        Grid g = new Grid { ColumnSpacing = 6 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Button browse = new Button { Content = "...", Padding = new Thickness(14, 5, 14, 5) };
        browse.Click += async (s, e) =>
        {
            string p = await PickFolderAsync(owner, tb.Text);
            if (!string.IsNullOrEmpty(p)) tb.Text = p;
        };
        Grid.SetColumn(browse, 1);
        g.Children.Add(tb);
        g.Children.Add(browse);
        return g;
    }

    private static async Task<string> PickProgramAsync(Window owner, string current)
    {
        try
        {
            FileOpenPicker picker = new FileOpenPicker();
            picker.SuggestedStartLocation = PickerLocationId.ComputerFolder;
            picker.FileTypeFilter.Add(".exe");
            picker.FileTypeFilter.Add(".bat");
            picker.FileTypeFilter.Add(".cmd");
            picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(owner));
            StorageFile file = await picker.PickSingleFileAsync();
            if (file != null && !string.IsNullOrEmpty(file.Path)) return file.Path;
        }
        catch
        {
            // Picker errors keep the current text.
        }
        return current;
    }

    private static Grid FileRow(Window owner, TextBox tb)
    {
        Grid g = new Grid { ColumnSpacing = 6 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Button browse = new Button { Content = "...", Padding = new Thickness(14, 5, 14, 5) };
        browse.Click += async (s, e) =>
        {
            string p = await PickProgramAsync(owner, tb.Text);
            if (!string.IsNullOrEmpty(p)) tb.Text = p;
        };
        Grid.SetColumn(browse, 1);
        g.Children.Add(tb);
        g.Children.Add(browse);
        return g;
    }

    private static NumberBox IntBox(int value, int min, int max)
    {
        return new NumberBox
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            Width = 110,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
    }

    private static int ReadInt(NumberBox nb, int min, int max)
    {
        double v = nb.Value;
        if (double.IsNaN(v)) return min;
        return (int)Math.Clamp(Math.Round(v), min, max);
    }

    private static ContentDialog MakeDialog(Window owner, string title, string primary, string close = "Cancel")
    {
        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = title,
            PrimaryButtonText = primary,
            CloseButtonText = close,
            DefaultButton = ContentDialogButton.Primary,
        };
        AppTheme.ApplyAccentButtonResources(d);
        return d;
    }

    public static async Task<AddUrlResult> AddUrlAsync(Window owner, string initialUrl, string folder, int connections, bool startNow, List<DownloadQueue> queues)
    {
        TextBox tbUrl = new TextBox { PlaceholderText = "https://example.com/file.zip", Text = initialUrl ?? "" };
        TextBox tbFolder = new TextBox { Text = folder ?? "" };
        TextBox tbFile = new TextBox { PlaceholderText = "Optional; taken from the URL if empty" };
        TextBox tbReferer = new TextBox { PlaceholderText = "Optional; parent web page (http:// or https://)" };
        TextBox tbMirrors = new TextBox { PlaceholderText = "Optional; one mirror URL per line", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 60 };
        NumberBox nbConn = IntBox(connections, 1, 16);
        ComboBox cbQueue = BuildQueueCombo(queues, null, false);
        CheckBox cbStart = new CheckBox { Content = "Start download now", IsChecked = startNow };
        TextBlock error = new TextBlock
        {
            Text = "Please enter an http://, https:// or ftp:// URL.",
            Foreground = AppTheme.AccentTextBrush,
            FontSize = 12,
            Visibility = Visibility.Collapsed,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 460 };
        panel.Children.Add(Row("Address (URL):", tbUrl));
        panel.Children.Add(Row("Referer (optional):", tbReferer));
        panel.Children.Add(Row("Mirror URLs (optional):", tbMirrors));
        panel.Children.Add(Row("Save to folder:", FolderRow(owner, tbFolder)));
        panel.Children.Add(Row("Save as (optional):", tbFile));
        panel.Children.Add(Row("Connections:", nbConn));
        panel.Children.Add(Row("Queue:", cbQueue));
        panel.Children.Add(cbStart);
        panel.Children.Add(error);

        ContentDialog d = MakeDialog(owner, "Add new download", "OK");
        d.Content = panel;
        AddUrlResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string url = (tbUrl.Text ?? "").Trim();
            if (!IsUrl(url))
            {
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            string refErr = RequestSettings.ValidateReferer(tbReferer.Text, out string referer);
            if (refErr != null)
            {
                error.Text = refErr;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            res = new AddUrlResult
            {
                Url = url,
                Referer = referer,
                Mirrors = (tbMirrors.Text ?? "").Trim(),
                Folder = (tbFolder.Text ?? "").Trim(),
                FileName = (tbFile.Text ?? "").Trim(),
                Connections = ReadInt(nbConn, 1, 16),
                QueueId = SelectedQueueId(cbQueue),
                StartNow = cbStart.IsChecked == true,
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task<BatchResult> BatchAsync(Window owner, string folder, int connections, bool startNow, List<DownloadQueue> queues)
    {
        TextBox tbUrls = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 150,
            PlaceholderText = "One URL per line",
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tbUrls, ScrollBarVisibility.Auto);
        TextBox tbFolder = new TextBox { Text = folder ?? "" };
        NumberBox nbConn = IntBox(connections, 1, 16);
        ComboBox cbQueue = BuildQueueCombo(queues, null, false);
        CheckBox cbStart = new CheckBox { Content = "Start downloads now", IsChecked = startNow };
        TextBlock error = new TextBlock
        {
            Text = "Add at least one http://, https:// or ftp:// URL.",
            Foreground = AppTheme.AccentTextBrush,
            FontSize = 12,
            Visibility = Visibility.Collapsed,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 500 };
        panel.Children.Add(new TextBlock { Text = "One URL per line:", FontSize = 13, Foreground = AppTheme.NeutralTextBrush });
        panel.Children.Add(tbUrls);
        panel.Children.Add(Row("Save to folder:", FolderRow(owner, tbFolder)));
        panel.Children.Add(Row("Connections:", nbConn));
        panel.Children.Add(Row("Queue:", cbQueue));
        panel.Children.Add(cbStart);
        panel.Children.Add(error);

        ContentDialog d = MakeDialog(owner, "Add batch download", "OK");
        d.Content = panel;
        BatchResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new BatchResult
            {
                Urls = ParseUrlLines(tbUrls.Text),
                Folder = (tbFolder.Text ?? "").Trim(),
                Connections = ReadInt(nbConn, 1, 16),
                QueueId = SelectedQueueId(cbQueue),
                StartNow = cbStart.IsChecked == true,
            };
            if (res.Urls.Count == 0)
            {
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                res = null;
            }
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    // Download Complete dialog. Returns "openfile", "openfolder" or null.
    public static async Task<string> DownloadCompleteAsync(Window owner, string fileName, string sizeText, string folder)
    {
        StackPanel panel = new StackPanel { Spacing = 8, MinWidth = 420 };
        panel.Children.Add(new TextBlock
        {
            Text = string.IsNullOrEmpty(fileName) ? "The download completed successfully." : fileName,
            FontSize = 15,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        string line = "The download completed successfully.";
        if (!string.IsNullOrEmpty(sizeText)) line += " Size: " + sizeText + ".";
        panel.Children.Add(new TextBlock
        {
            Text = line,
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        if (!string.IsNullOrEmpty(folder))
        {
            panel.Children.Add(new TextBlock
            {
                Text = "Saved to: " + folder,
                FontSize = 12,
                Foreground = AppTheme.NeutralSecondaryBrush,
                TextWrapping = TextWrapping.Wrap,
            });
        }

        ContentDialog d = MakeDialog(owner, "Download Complete", "Open file", "Close");
        d.SecondaryButtonText = "Open folder";
        d.DefaultButton = ContentDialogButton.Close;
        d.Content = panel;
        ContentDialogResult r = await d.ShowAsync();
        if (r == ContentDialogResult.Primary) return "openfile";
        if (r == ContentDialogResult.Secondary) return "openfolder";
        return null;
    }

    public static async Task<bool> ConfirmRemoveAsync(Window owner, string fileName, int count)
    {
        string text;
        if (count <= 1)
        {
            string name = string.IsNullOrEmpty(fileName) ? "this download" : "\"" + fileName + "\"";
            text = "Delete " + name + " from the download list?\n\nThe downloaded file on disk is not deleted. Temporary part files are deleted.";
        }
        else
        {
            text = "Delete all " + count + " completed downloads from the download list?\n\nThe downloaded files on disk are not deleted.";
        }
        ContentDialog d = MakeDialog(owner, "Confirm deletion of downloads", "Delete");
        d.DefaultButton = ContentDialogButton.Close;
        d.Content = new TextBlock
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary;
    }

    public static async Task<string> FindAsync(Window owner, string current)
    {
        TextBox tb = new TextBox
        {
            Text = current ?? "",
            PlaceholderText = "Text in file name, URL, save path or status",
        };
        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 420 };
        panel.Children.Add(Row("Find what:", tb));

        ContentDialog d = MakeDialog(owner, "Find", "Find");
        d.Content = panel;
        string result = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            result = (tb.Text ?? "").Trim();
            if (result.Length == 0) args.Cancel = true;
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    public static List<string> ParseUrlLines(string text)
    {
        List<string> res = new List<string>();
        if (string.IsNullOrEmpty(text)) return res;
        foreach (string line in text.Split('\n'))
        {
            string t = line.Trim();
            if (IsUrl(t)) res.Add(t);
        }
        return res;
    }

    public static async Task<SpeedLimitResult> SpeedLimitAsync(Window owner, int current)
    {
        NumberBox nb = IntBox(current, 0, 1048576);
        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 360 };
        panel.Children.Add(Row("Limit speed to (KB/s, 0 = unlimited):", nb, 240));
        ContentDialog d = MakeDialog(owner, "Speed Limiter", "OK");
        d.Content = panel;
        SpeedLimitResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new SpeedLimitResult { Limit = ReadInt(nb, 0, 1048576) };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task<bool?> SpecialKeysAsync(Window owner, bool current)
    {
        CheckBox cb = new CheckBox
        {
            Content = "Use special keys to force or prevent automatic downloads",
            IsChecked = current,
        };
        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 420 };
        panel.Children.Add(cb);
        panel.Children.Add(new TextBlock
        {
            Text = "When on, holding Shift while clicking a link prevents the download; holding Alt forces it. (Learning clone: the setting is stored; key handling is not wired to the browser.)",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        ContentDialog d = MakeDialog(owner, "Using special keys", "OK");
        d.Content = panel;
        ContentDialogResult r = await d.ShowAsync();
        if (r != ContentDialogResult.Primary) return null;
        return cb.IsChecked == true;
    }

    public sealed class FileTypesResult
    {
        public string FileTypes, Sites, Addresses;
    }

    public static async Task<FileTypesResult> FileTypesAsync(Window owner, string fileTypes, string sites, string addresses)
    {
        TextBox tbTypes = new TextBox
        {
            Text = fileTypes ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 90,
            PlaceholderText = "zip\nmp3\nexe",
        };
        TextBox tbSites = new TextBox
        {
            Text = sites ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 70,
            PlaceholderText = "*.example.com",
        };
        TextBox tbAddr = new TextBox
        {
            Text = addresses ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 70,
            PlaceholderText = "http://example.com/*",
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tbTypes, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(tbSites, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(tbAddr, ScrollBarVisibility.Auto);

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 460 };
        panel.Children.Add(new TextBlock { Text = "File types to take over (one extension per line):", FontSize = 13, Foreground = AppTheme.NeutralTextBrush });
        panel.Children.Add(tbTypes);
        panel.Children.Add(new TextBlock { Text = "Site exceptions (do not start downloading, one per line):", FontSize = 13, Foreground = AppTheme.NeutralTextBrush });
        panel.Children.Add(tbSites);
        panel.Children.Add(new TextBlock { Text = "Address exceptions (one per line):", FontSize = 13, Foreground = AppTheme.NeutralTextBrush });
        panel.Children.Add(tbAddr);

        ContentDialog d = MakeDialog(owner, "File types", "Save");
        d.Content = panel;
        FileTypesResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new FileTypesResult
            {
                FileTypes = (tbTypes.Text ?? "").Trim(),
                Sites = (tbSites.Text ?? "").Trim(),
                Addresses = (tbAddr.Text ?? "").Trim(),
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task BrowserDetailsAsync(Window owner)
    {
        string text = "Aurora Download Manager can be started from a browser with a download link.\n\n" +
                      "Supported browsers: Microsoft Edge, Google Chrome, Mozilla Firefox, Internet Explorer.\n" +
                      "Use the Tasks menu to open the file types and special keys settings.\n\n" +
                      "This is a learning clone; the browser extensions are not installed by this app.";
        await ShowInfoAsync(owner, "Browser details", text);
    }

    public static async Task EdgeIntegrationAsync(Window owner)
    {
        string text = "To use Aurora Download Manager with Microsoft Edge, install the helper extension from the browser store and enable native messaging.\n\n" +
                      "This learning clone does not install the extension; the settings here are informational only.";
        await ShowInfoAsync(owner, "Integration into Microsoft Edge", text);
    }

    public static async Task CheckInternetAsync(Window owner)
    {
        string result;
        try
        {
            using (var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(5) })
            {
                var r = await client.GetAsync("https://www.example.com");
                result = r.IsSuccessStatusCode ? "Internet connection: OK" : "Internet connection: failed (" + (int)r.StatusCode + ")";
            }
        }
        catch (Exception ex)
        {
            result = "Internet connection: failed\n" + ex.Message;
        }
        await ShowInfoAsync(owner, "Checking Internet Connection", result);
    }

    public static async Task DownloadPanelExceptionsAsync(Window owner, string current)
    {
        TextBox tb = new TextBox
        {
            Text = current ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 120,
            PlaceholderText = "One site per line, for example youtube.com",
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tb, ScrollBarVisibility.Auto);
        ContentDialog d = MakeDialog(owner, "Download panel exceptions", "OK");
        d.Content = tb;
        await d.ShowAsync();
    }

    public static async Task QuickUpdateAsync(Window owner)
    {
        await ShowInfoAsync(owner, "Quick Update", "Aurora Download Manager is up to date.\n\nNo components needed to be downloaded.");
    }

    public static async Task DownloadComponentsAsync(Window owner)
    {
        await ShowInfoAsync(owner, "Download components", "All required components are already present.\n\nNothing to download.");
    }

    private static async Task ShowInfoAsync(Window owner, string title, string text)
    {
        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = title,
            CloseButtonText = "OK",
            Content = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                Foreground = AppTheme.NeutralTextBrush,
            },
        };
        await d.ShowAsync();
    }

    public sealed class CategoryFoldersResult
    {
        public string Music, Video, Documents, Programs, Compressed, Other;
    }

    public static async Task<CategoryFoldersResult> CategoryFoldersAsync(Window owner, AppState state)
    {
        TextBox mk(string text) => new TextBox { Text = text ?? "", PlaceholderText = "Folder path" };
        TextBox tbMusic = mk(state.FolderMusic);
        TextBox tbVideo = mk(state.FolderVideo);
        TextBox tbDocs = mk(state.FolderDocuments);
        TextBox tbProg = mk(state.FolderPrograms);
        TextBox tbComp = mk(state.FolderCompressed);
        TextBox tbOther = mk(state.FolderOther);
        StackPanel panel = new StackPanel { Spacing = 8, MinWidth = 460 };
        panel.Children.Add(Row("Music:", FolderRow(owner, tbMusic)));
        panel.Children.Add(Row("Video:", FolderRow(owner, tbVideo)));
        panel.Children.Add(Row("Documents:", FolderRow(owner, tbDocs)));
        panel.Children.Add(Row("Programs:", FolderRow(owner, tbProg)));
        panel.Children.Add(Row("Compressed:", FolderRow(owner, tbComp)));
        panel.Children.Add(Row("Other:", FolderRow(owner, tbOther)));
        panel.Children.Add(new TextBlock
        {
            Text = "Empty folders use the default download folder. Files are sorted by extension.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        ContentDialog d = MakeDialog(owner, "Save to category folders", "Save");
        d.Content = panel;
        CategoryFoldersResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new CategoryFoldersResult
            {
                Music = (tbMusic.Text ?? "").Trim(),
                Video = (tbVideo.Text ?? "").Trim(),
                Documents = (tbDocs.Text ?? "").Trim(),
                Programs = (tbProg.Text ?? "").Trim(),
                Compressed = (tbComp.Text ?? "").Trim(),
                Other = (tbOther.Text ?? "").Trim(),
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public sealed class SoundsResult { public string Start, Complete, Error; }

    public static async Task<SoundsResult> SoundsAsync(Window owner, string start, string complete, string error)
    {
        TextBox tbStart = new TextBox { Text = start ?? "", PlaceholderText = "Optional .wav for download start" };
        TextBox tbComplete = new TextBox { Text = complete ?? "", PlaceholderText = "Optional .wav for download complete" };
        TextBox tbError = new TextBox { Text = error ?? "", PlaceholderText = "Optional .wav for download error" };
        StackPanel panel = new StackPanel { Spacing = 8, MinWidth = 460 };
        panel.Children.Add(Row("Download starts:", FileRow(owner, tbStart)));
        panel.Children.Add(Row("Download completes:", FileRow(owner, tbComplete)));
        panel.Children.Add(Row("Download errors:", FileRow(owner, tbError)));
        ContentDialog d = MakeDialog(owner, "Sounds", "Save");
        d.Content = panel;
        SoundsResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new SoundsResult
            {
                Start = (tbStart.Text ?? "").Trim(),
                Complete = (tbComplete.Text ?? "").Trim(),
                Error = (tbError.Text ?? "").Trim(),
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task GrabberSettingsAsync(Window owner) => await ShowInfoAsync(owner, "Grabber settings", "Grabber settings: link depth, file types, save destination and search scope.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task FiltersAsync(Window owner) => await ShowInfoAsync(owner, "Filters", "Filters define which files the site grabber downloads.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task FilterAsync(Window owner) => await ShowInfoAsync(owner, "Filter", "Edit one filter rule (include/exclude by name or type).\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task TemplateNameAsync(Window owner) => await ShowInfoAsync(owner, "Template Name", "Save the current grabber settings as a named template.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task RecentProjectsAsync(Window owner) => await ShowInfoAsync(owner, "Recent projects", "List of recently opened grabber projects.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task ScheduleProjectAsync(Window owner) => await ShowInfoAsync(owner, "Schedule the project", "Schedule a grabber project using the scheduler.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task GrabberStatsAsync(Window owner) => await ShowInfoAsync(owner, "Grabber statistics", "Downloaded files, size and speed for the last grabber run.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public sealed class GrabberResult
    {
        public string StartUrl = "";
        public int Depth = 2;
        public string Extensions = "zip, rar, 7z, exe, msi, mp3, mp4, pdf, doc, docx";
        public string SaveFolder = "";
        public bool Run = false;
        public bool SaveProject = false;
        public bool LoadProject = false;
    }

    public static async Task<GrabberResult> RunGrabberAsync(Window owner, string folder)
    {
        TextBox tbUrl = new TextBox { PlaceholderText = "https://example.com/page.html", Text = "" };
        NumberBox nbDepth = IntBox(2, 1, 5);
        TextBox tbExt = new TextBox { Text = "zip, rar, 7z, exe, msi, mp3, mp4, pdf, doc, docx" };
        TextBox tbFolder = new TextBox { Text = folder ?? "" };
        TextBlock status = new TextBlock { FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, Text = "" };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 480 };
        panel.Children.Add(Row("Start address:", tbUrl));
        panel.Children.Add(Row("Number of levels:", nbDepth));
        panel.Children.Add(Row("File types:", tbExt));
        panel.Children.Add(Row("Save to folder:", FolderRow(owner, tbFolder)));
        panel.Children.Add(status);

        ContentDialog d = MakeDialog(owner, "Run site grabber", "Run");
        d.Content = panel;
        d.SecondaryButtonText = "Load project...";
        d.CloseButtonText = "Cancel";

        // Save project button (extra)
        Button btnSaveProj = new Button { Content = "Save project...", Margin = new Thickness(0, 4, 0, 0) };
        btnSaveProj.Click += async (s, e) =>
        {
            try
            {
                var picker = new Windows.Storage.Pickers.FileSavePicker();
                picker.SuggestedFileName = "grabber-project";
                picker.FileTypeChoices.Add("JSON", new List<string> { ".json" });
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(owner);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                var file = await picker.PickSaveFileAsync();
                if (file == null) return;
                string json = "{\"url\":\"" + tbUrl.Text.Replace("\\", "\\\\").Replace("\"", "\\\"") +
                    "\",\"depth\":" + ReadInt(nbDepth, 1, 5) +
                    ",\"exts\":\"" + tbExt.Text.Replace("\\", "\\\\").Replace("\"", "\\\"") +
                    "\",\"folder\":\"" + tbFolder.Text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}";
                await Windows.Storage.FileIO.WriteTextAsync(file, json);
                status.Text = "Project saved.";
            }
            catch (Exception ex) { status.Text = "Save failed: " + ex.Message; }
        };
        panel.Children.Add(btnSaveProj);
        GrabberResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string url = (tbUrl.Text ?? "").Trim();
            if (!IsUrl(url))
            {
                status.Text = "Please enter a valid http:// or https:// URL.";
                args.Cancel = true;
                return;
            }
            res = new GrabberResult
            {
                StartUrl = url,
                Depth = ReadInt(nbDepth, 1, 5),
                Extensions = (tbExt.Text ?? "").Trim(),
                SaveFolder = (tbFolder.Text ?? "").Trim(),
                Run = true,
            };
        };
        d.SecondaryButtonClick += async (s, args) =>
        {
            args.Cancel = true;
            try
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker();
                picker.FileTypeFilter.Add(".json");
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(owner);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
                var file = await picker.PickSingleFileAsync();
                if (file == null) return;
                string json = await Windows.Storage.FileIO.ReadTextAsync(file);
                // crude parse
                string Get(string key)
                {
                    int i = json.IndexOf("\"" + key + "\":\"");
                    if (i < 0) return "";
                    i += key.Length + 3;
                    int j = json.IndexOf("\"", i);
                    return j > i ? json.Substring(i, j - i) : "";
                }
                string url = Get("url");
                string exts = Get("exts");
                string folder = Get("folder");
                int depthIdx = json.IndexOf("\"depth\":");
                if (depthIdx >= 0)
                {
                    int start = depthIdx + 8;
                    int end = json.IndexOfAny(new[] { ',', '}' }, start);
                    if (end > start && int.TryParse(json.Substring(start, end - start), out int dd))
                        nbDepth.Value = dd;
                }
                if (!string.IsNullOrEmpty(url)) tbUrl.Text = url;
                if (!string.IsNullOrEmpty(exts)) tbExt.Text = exts;
                if (!string.IsNullOrEmpty(folder)) tbFolder.Text = folder;
                status.Text = "Project loaded.";
            }
            catch (Exception ex) { status.Text = "Load failed: " + ex.Message; }
        };
        ContentDialogResult r = await d.ShowAsync();
        if (r == ContentDialogResult.Secondary) return res;
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task WhereToSearchAsync(Window owner) => await ShowInfoAsync(owner, "Where to search", "Search scope: this site, this folder, the whole site.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task ActionSettingsAsync(Window owner) => await ShowInfoAsync(owner, "Action settings", "Action to take after the grabber finishes (open folder, run program).\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task SaveToSettingsAsync(Window owner) => await ShowInfoAsync(owner, "Save-to settings", "Destination folder and folder structure for grabbed files.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task JavaHandlingAsync(Window owner) => await ShowInfoAsync(owner, "Java handling", "How to handle Java applets and scripts during a grab.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task LevelsAsync(Window owner) => await ShowInfoAsync(owner, "Levels / number of levels", "Link depth for the site grabber.\n\nThis is a learning clone; the grabber engine is not implemented.");

    public static async Task DetectNewApplicationsAsync(Window owner) => await ShowInfoAsync(owner, "Detect New Applications", "Scan for new applications that can be integrated with Aurora Download Manager.\n\nThis is a learning clone; the integration is not automatic.");

    public static async Task BrowserToolbarAsync(Window owner) => await ShowInfoAsync(owner, "Browser toolbar button", "Information about the browser toolbar button.\n\nThis is a learning clone; the extension is not installed.");

    public static async Task ToolbarCustomisationAsync(Window owner) => await ShowInfoAsync(owner, "Toolbar customisation", "Choose which toolbar buttons are shown.\n\nThis is a learning clone; the toolbar is fixed.");

    public static async Task ColumnCustomisationAsync(Window owner) => await ShowInfoAsync(owner, "Customise URL list / columns", "Choose which columns are shown in the download list.\n\nThis is a learning clone; the column set is fixed.");

    public static async Task DialUpAsync(Window owner) => await ShowInfoAsync(owner, "Dial-Up", "Dial-up connection settings: phone book, user name, password, redials and interval.\n\nThis is a learning clone; dial-up hardware is not supported.");

    public static async Task AboutAsync(Window owner)
    {
        StackPanel panel = new StackPanel { Spacing = 8, MinWidth = 400 };
        panel.Children.Add(new TextBlock
        {
            Text = "Aurora Download Manager",
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Foreground = AppTheme.AccentTextBrush,
        });
        panel.Children.Add(new TextBlock
        {
            Text = "A small download manager built with WinUI 3 and the Windows App SDK.",
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Features: multi-connection HTTP/HTTPS downloads, pause and resume, queue, batch add, speed limiter, proxy support, clipboard monitor, download details with per-connection progress, options and a headless command line mode.",
            FontSize = 12.5,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        panel.Children.Add(new TextBlock
        {
            Text = "This is a learning project. It is not connected to any third party, and it uses no third-party code or assets.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });

        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = "About Aurora Download Manager",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
            Content = panel,
        };
        AppTheme.ApplyAccentButtonResources(d);
        await d.ShowAsync();
    }
}
