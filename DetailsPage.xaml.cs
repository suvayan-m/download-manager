#nullable disable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LocalIDM;

public sealed partial class DetailsPage : Page
{
    private DownloadEngine engine;
    private string itemId;
    private Window hostWindow;
    private DispatcherQueueTimer timer;

    public ObservableCollection<SegRow> Segments { get; } = new ObservableCollection<SegRow>();

    private int curPct;
    private long lastChartTicks = -1;
    private int lastChartCount = -1;

    public DetailsPage()
    {
        InitializeComponent();
    }

    public void Attach(DownloadEngine eng, string id, Window host)
    {
        engine = eng;
        itemId = id;
        hostWindow = host;
        SegList.ItemsSource = Segments;

        // One accent colour for the header, card strips, bar and buttons.
        RequestedTheme = AppTheme.CurrentElementTheme;
        AppTheme.ApplyAccentButtonResources(this);
        HeaderBar.Background = AppTheme.HeaderGradientBrush;
        Card1Header.Background = AppTheme.AccentSoftBrush;
        Card2Header.Background = AppTheme.AccentSoftBrush;
        Card1Title.Foreground = AppTheme.AccentTextBrush;
        Card2Title.Foreground = AppTheme.AccentTextBrush;
        SegHeaderBar.Background = AppTheme.AccentSoftBrush;
        BarFill.Background = AppTheme.AccentBrush;

        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(400);
        timer.Tick += (s, e) => UpdateView();
        timer.Start();

        UpdateView();
    }

    public void Detach()
    {
        if (timer != null)
        {
            timer.Stop();
            timer = null;
        }
    }

    private static void SetText(TextBlock tb, string text)
    {
        if (tb.Text != text) tb.Text = text;
    }

    private void UpdateBar()
    {
        if (BarHost == null || BarFill == null) return;
        double w = BarHost.ActualWidth * Math.Max(0, Math.Min(100, curPct)) / 100.0;
        if (Math.Abs(BarFill.Width - w) > 0.01) BarFill.Width = w;
    }

    private void OnBarSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateBar();
    }

    private static string SegStatusText(string itemStatus, bool complete, bool hasLen)
    {
        if (complete && hasLen) return "Done";
        if (itemStatus == "Downloading") return "Active";
        if (itemStatus == "Paused") return "Paused";
        if (itemStatus == "Error") return "Error";
        if (itemStatus == "Completed") return "Done";
        return "Waiting";
    }

    private void UpdateView()
    {
        if (engine == null) return;

        string status = "Removed";
        string err = "";
        string name = "";
        string url = "";
        string folder = "";
        string desc = "";
        string queueId = QueueService.DefaultQueueId;
        long size = 0;
        long addedT = 0;
        long compT = 0;
        long speedBps = 0;
        bool range = false;
        bool liveExists = false;
        long lastTryT = 0;
        string referer = "";
        int maxConn = 1;
        List<Segment> segs = new List<Segment>();
        long done = 0;

        lock (engine.Sync)
        {
            DownloadItem live = engine.FindItem(itemId);
            if (live != null)
            {
                liveExists = true;
                status = live.Status;
                err = live.Error;
                name = live.FileName;
                url = live.Url;
                folder = live.SaveDir;
                desc = live.Description;
                queueId = QueueService.ResolveQueueIdLocked(engine.State, live.QueueId);
                size = live.FileSize;
                range = live.RangeSupported;
                maxConn = ServerConnectionRules.Apply(engine.State.ServerConnectionExceptions, live.Url, live.MaxConnections);
                addedT = live.AddedTicks;
                compT = live.CompletedTicks;
                lastTryT = live.LastTryTicks;
                referer = live.Referer ?? "";
                speedBps = live.SpeedBps;
                if (live.Segments != null)
                {
                    foreach (Segment s in live.Segments)
                    {
                        Segment c = new Segment();
                        c.Start = s.Start;
                        c.End = s.End;
                        c.Done = s.Done;
                        c.PartFile = s.PartFile;
                        segs.Add(c);
                        done += s.Done;
                    }
                }
            }
        }

        HeaderIcon.Glyph = Ui.StatusGlyph(status);
        HeaderName.Text = string.IsNullOrEmpty(name) ? "(resolving)" : name;
        string statusText = status;
        if (status == "Error" && !string.IsNullOrEmpty(err)) statusText = "Error: " + err;
        SetText(HeaderStatus, statusText);
        HeaderStatus.Foreground = AppTheme.OnAccentBrush;

        int pct = -1;
        if (size > 0 && range) pct = (int)Math.Min(100, done * 100 / size);
        else if (status == "Completed") pct = 100;
        curPct = pct >= 0 ? pct : 0;
        UpdateBar();
        SetText(ProgressText, pct >= 0 ? pct + "%" : "-");

        SetText(ValUrl, liveExists ? url : "-");
        SetText(ValFolder, liveExists ? folder : "-");
        SetText(ValQueue, liveExists ? engine.Queues.NameOf(queueId) : "-");
        SetText(ValSize, size > 0 ? DownloadEngine.FormatSize(size) : "Unknown");
        string doneText = DownloadEngine.FormatSize(done);
        if (size > 0) doneText += " / " + DownloadEngine.FormatSize(size);
        if (pct >= 0) doneText += " (" + pct + "%)";
        SetText(ValDownloaded, doneText);
        SetText(ValSpeed, status == "Downloading" && speedBps > 0 ? DownloadEngine.FormatSpeed(speedBps) : "-");
        string eta = "-";
        if (status == "Downloading" && speedBps > 0 && range && size > done)
            eta = Ui.Eta((size - done) / speedBps);
        SetText(ValEta, eta);

        int active = 0;
        foreach (Segment s in segs)
        {
            long segLen = s.End >= s.Start ? (s.End - s.Start + 1) : -1;
            bool complete = segLen >= 0 && s.Done >= segLen;
            if (status == "Downloading" && !complete) active++;
        }
        SetText(ValConn, active + " active / " + segs.Count + " segment(s), max " + maxConn + " connection(s)");
        SetText(ValRange, range ? "Yes" : "No (single stream)");
        SetText(ValAdded, addedT > 0 ? new DateTime(addedT).ToString("yyyy-MM-dd HH:mm:ss") : "-");
        SetText(ValCompleted, compT > 0 ? new DateTime(compT).ToString("yyyy-MM-dd HH:mm:ss") : "-");
        SetText(ValDesc, string.IsNullOrEmpty(desc) ? "-" : DownloadProperties.ShortText(desc));
        SetText(ValLastTry, Ui.DateText(lastTryT));
        SetText(ValReferer, string.IsNullOrEmpty(referer) ? "-" : referer);

        List<ProgressSample> samples = engine.History.Get(itemId);
        long sampleTick = samples.Count > 0 ? samples[samples.Count - 1].Ticks : 0;
        if (samples.Count != lastChartCount || sampleTick != lastChartTicks)
        {
            lastChartCount = samples.Count;
            lastChartTicks = sampleTick;
            ProgressChart.Draw(ChartCanvas, samples, AppTheme.AccentBrush, AppTheme.NeutralSecondaryBrush,
                AppTheme.NeutralSecondaryBrush, AppTheme.AccentBrush);
        }

        BtnStart.IsEnabled = liveExists && status != "Downloading" && status != "Completed";
        BtnStartText.Text = (status == "Paused" || status == "Error" || status == "Queued") ? "Resume" : "Start";
        BtnStop.IsEnabled = liveExists && (status == "Downloading" || status == "Queued");
        bool fileExists = !string.IsNullOrEmpty(name) && File.Exists(Path.Combine(folder, name));
        BtnOpenFile.IsEnabled = liveExists && status == "Completed" && fileExists;
        BtnOpenFolder.IsEnabled = liveExists && !string.IsNullOrEmpty(folder) && Directory.Exists(folder);
        BtnCopy.IsEnabled = liveExists;
        BtnClose.IsEnabled = true;

        UpdateSegments(segs, status);
    }

    private void UpdateSegments(List<Segment> segs, string itemStatus)
    {
        bool same = segs.Count == Segments.Count;
        if (same)
        {
            for (int i = 0; i < segs.Count; i++)
            {
                if (Segments[i].Key != SegKey(segs[i])) { same = false; break; }
            }
        }
        if (!same)
        {
            Segments.Clear();
            for (int i = 0; i < segs.Count; i++)
            {
                SegRow row = new SegRow(SegKey(segs[i]));
                ApplySeg(row, segs[i], i, itemStatus);
                Segments.Add(row);
            }
        }
        else
        {
            for (int i = 0; i < segs.Count; i++) ApplySeg(Segments[i], segs[i], i, itemStatus);
        }
        SegEmpty.Visibility = Segments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string SegKey(Segment s) => (s.PartFile ?? "") + "|" + s.Start + "-" + s.End;

    private static void ApplySeg(SegRow row, Segment s, int index, string itemStatus)
    {
        long segLen = s.End >= s.Start ? (s.End - s.Start + 1) : -1;
        bool hasLen = segLen >= 0;
        bool complete = hasLen && s.Done >= segLen;
        string st = SegStatusText(itemStatus, complete, hasLen);
        int pct = -1;
        if (hasLen && segLen > 0) pct = (int)Math.Min(100, s.Done * 100 / segLen);
        else if (st == "Done") pct = 100;

        row.NumberText = (index + 1).ToString();
        row.RangeText = s.End >= s.Start ? (s.Start + " - " + s.End) : "whole file";
        row.SizeText = hasLen ? DownloadEngine.FormatSize(segLen) : "-";
        row.DoneText = DownloadEngine.FormatSize(s.Done);
        row.ProgressValue = pct >= 0 ? pct : 0;
        row.ProgressText = pct >= 0 ? pct + "%" : "-";
        row.StatusText = st;
        row.StatusBrush = AppTheme.AccentTextBrush;
        row.PartText = s.PartFile ?? "";
        row.BarBrush = AppTheme.AccentBrush;
    }

    private void OnStart(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it != null) engine.StartItem(it);
        UpdateView();
    }

    private void OnStop(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it != null) engine.PauseItem(it);
        UpdateView();
    }

    private void OnOpenFile(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it == null) return;
        try
        {
            string path = Path.Combine(it.SaveDir, it.FileName);
            if (File.Exists(path))
            {
                ProcessStartInfo psi = new ProcessStartInfo(path) { UseShellExecute = true };
                Process.Start(psi);
            }
        }
        catch { }
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it == null) return;
        try
        {
            string path = Path.Combine(it.SaveDir, it.FileName);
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

    private async void OnProperties(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it == null) return;
        DownloadPropertiesInfo info = DownloadPropertiesInfo.From(engine, it);
        DownloadPropertiesResult r = await Dialogs.DownloadPropertiesAsync(hostWindow, info);
        if (r == null) return;
        engine.SetDescription(it, r.Description);
        UpdateView();
    }

    private void OnCopyUrl(object sender, RoutedEventArgs e)
    {
        DownloadItem it = engine?.FindItem(itemId);
        if (it == null) return;
        NativeClipboard.SetText(it.Url);
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        if (hostWindow != null) hostWindow.Close();
    }
}
