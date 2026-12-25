#nullable disable
using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AuroraDM;

// Tip of the Day texts.
public static class Tips
{
    public static readonly string[] Items =
    {
        "Use up to 16 connections per download to get more speed from fast servers. Set the default in Options > General.",
        "Pause and resume keeps the bytes already downloaded in part files, so a download continues where it stopped.",
        "Named queues group downloads. Open Tasks > Queues... to add a queue, then choose it in Add URL or Downloads > Move to queue.",
        "The scheduler can start queued downloads, stop downloads or exit at a set time and day. A missed time runs once at the next app start.",
        "Set a download quota in Options > Download Quota to pause downloads after a data limit per period and resume them later.",
        "Use Options > Proxy to set a manual proxy, proxy exceptions and site logins for protected web sites.",
        "Double-click a download to open the Details window. It shows the connections, progress chart and description.",
        "Add a description in Downloads > Properties.... The text is saved in state.xml and is shown in the Description column.",
        "Set a temporary folder in Options > General to keep part files in another folder or on another drive.",
        "Press F5 to refresh the list, Ctrl+F to find downloads and F3 to find the next match.",
        "Use Tasks > Scheduler... to start or stop downloads at a set time, on chosen days and for one queue or all queues.",
        "Downloads > Check URL tests the address again and shows if the file on the server changed.",
    };
    public static int Count => Items.Length;
    public static string Text(int index)
    {
        if (Items.Length == 0) return "";
        int i = ((index % Items.Length) + Items.Length) % Items.Length;
        return Items[i];
    }
}

// In-app Help window content and the Tip of the Day dialog.
public static partial class Dialogs
{
    private static readonly (string Key, string Name)[] HelpTopics =
    {
        ("contents", "Contents"),
        ("tutorials", "Tutorials"),
        ("scheduler", "Scheduler and queues"),
        ("details", "Download details"),
    };

    private static string HelpText(string key)
    {
        switch (key)
        {
            case "tutorials":
                return "TUTORIALS\r\n\r\n" +
                    "1. Add a download\r\nClick Add URL on the toolbar (or Tasks > Add new download...). Enter the address, choose a folder and click OK. The download starts at once unless you clear \"Start download now\".\r\n\r\n" +
                    "2. Batch downloads\r\nUse Add Batch for one URL per line, or Tasks > Add batch download from clipboard.\r\n\r\n" +
                    "3. Pause, resume and restart\r\nSelect a download and use Start / Resume, Pause / Stop or Restart in the Downloads menu, the toolbar or the right-click menu. Restart deletes the old part files and starts again.\r\n\r\n" +
                    "4. Organise\r\nUse Tasks > Queues... for named queues and Downloads > Move to queue... to assign a download. Use View > Find... (Ctrl+F) and click column headers to sort.\r\n\r\n" +
                    "5. Schedule\r\nOpen Tasks > Scheduler... to start or stop downloads at a set time and day. If the app was closed at that time, the latest missed action runs once at the next start.\r\n\r\n" +
                    "6. Details and properties\r\nDouble-click a download for the Details window (progress chart, connections, description). Use Downloads > Properties... to edit the description.\r\n\r\n" +
                    "7. Settings\r\nTasks > Options... has appearance, default and temporary folder, connections, the complete dialog, a post-download program, User-Agent and timeouts, server connection limits, speed limiter, download quota, proxy and proxy exceptions.\r\n\r\n" +
                    "8. Command line\r\nAuroraDM.exe -d URL -p folder -f name -q downloads without showing the window and exits when done.";
            case "scheduler":
                return "SCHEDULER AND QUEUES\r\n\r\n" +
                    "Queues\r\nTasks > Queues... opens Aurora Queues. The built-in Main queue cannot be renamed or deleted. New queue and Rename check the name. Delete queue moves its downloads to the Main queue and keeps files. Start queue starts queued downloads in the selected queue; Stop queue pauses active and queued downloads in it. Choose a queue in Add URL, Add Batch or Downloads > Move to queue....\r\n\r\n" +
                    "Scheduler\r\nTasks > Scheduler... lets you enable the scheduler, set \"Start queued downloads at\" and/or \"Stop downloads at\" in 24-hour HH:mm local time, pick days (Mon-Sun), pick All queues or one named queue, and pick the stop action: Stop all downloads or Exit Aurora Download Manager. The queue choice applies to both start and stop.\r\n\r\n" +
                    "Checks\r\nThe dialog needs at least one action and one day and checks the times. Settings are saved in state.xml. The status bar shows Scheduler: On or Off.\r\n\r\n" +
                    "Missed times\r\nThe scheduler runs while the app is open. If a scheduled start or stop passed while the app was closed, the latest missed occurrence runs once at the next app start. The same time does not run twice. Saving scheduler settings starts counting from the save time.\r\n\r\n" +
                    "Catch-up and exit\r\nWith stop action Exit, a caught-up stop also closes the app after pausing.";
            case "details":
                return "DOWNLOAD DETAILS\r\n\r\n" +
                    "The Details window opens with a double-click, the Downloads menu or the Details toolbar button. The header shows the status. The Download information card shows URL, save folder, queue, file size, downloaded bytes, speed, time left, connections, range support, dates and description, with a progress chart of downloaded bytes against time (samples every 0.8 s, kept while the app runs).\r\n\r\n" +
                    "The Connections card lists each segment with its byte range, size, downloaded bytes, progress, status and part file.\r\n\r\n" +
                    "Buttons: Start/Resume, Stop, Open File, Open Folder, Copy URL, Properties and Close. Properties opens the Download Properties dialog, which shows read-only information and edits the description (up to 1000 characters).\r\n\r\n" +
                    "Downloads > Check URL tests the address and shows if the server file changed. Before a paused or queued download resumes, Aurora Download Manager tests the URL too: by default a changed server file restarts the download from 0; turn on \"Ignore file modification time when resuming\" in Options > General to keep the old parts.";
            default:
                return "AURORA DOWNLOAD MANAGER HELP\r\n\r\n" +
                    "Aurora Download Manager is a learning download manager for Windows. It supports HTTP and HTTPS downloads with up to 16 connections per file, pause and resume, queues, a scheduler, speed limits, download quotas, a proxy with exceptions, site logins, custom User-Agent and timeouts, a temporary folder, and a program to run after each download.\r\n\r\n" +
                    "Main window\r\nMenu bar (Tasks, Downloads, View, Help), toolbar, category list on the left, download list on the right and a status bar. Click a column header to sort. Double-click a download for details.\r\n\r\n" +
                    "Topics\r\nUse the list on the left to read Tutorials, Scheduler and queues, or Download details.\r\n\r\n" +
                    "Check URL\r\nDownloads > Check URL tests the selected address again, updates the file size, range support and redirect address, and reports if the file on the server changed.\r\n\r\n" +
                    "This is a learning project. It is not connected to any third party, and it uses no third-party code or assets.";
        }
    }

    public static async Task HelpAsync(Window owner, string topicKey)
    {
        ListView list = new ListView
        {
            Width = 180,
            Height = 380,
            SelectionMode = ListViewSelectionMode.Single,
        };
        foreach (var topic in HelpTopics) list.Items.Add(topic.Name);
        TextBlock text = new TextBlock
        {
            Text = "",
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Top,
        };
        ScrollViewer scroll = new ScrollViewer
        {
            Content = text,
            Width = 460,
            Height = 380,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 10, 0),
        };
        Grid grid = new Grid { ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(460) });
        Grid.SetColumn(scroll, 1);
        grid.Children.Add(list);
        grid.Children.Add(scroll);

        int start = 0;
        for (int i = 0; i < HelpTopics.Length; i++)
        {
            if (HelpTopics[i].Key == topicKey) { start = i; break; }
        }
        list.SelectionChanged += (s, e) =>
        {
            int idx = list.SelectedIndex;
            if (idx >= 0 && idx < HelpTopics.Length) text.Text = HelpText(HelpTopics[idx].Key);
        };
        list.SelectedIndex = start;
        text.Text = HelpText(HelpTopics[start].Key);

        ContentDialog d = MakeDialog(owner, "Aurora Download Manager Help", "", "Close");
        d.PrimaryButtonText = "";
        d.DefaultButton = ContentDialogButton.Close;
        d.Content = grid;
        await d.ShowAsync();
    }

    public static async Task<int> TipOfDayAsync(Window owner, int startIndex)
    {
        int count = Math.Max(1, Tips.Count);
        int idx = ((startIndex % count) + count) % count;
        TextBlock tip = new TextBlock
        {
            Text = "",
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 80,
            Width = 420,
        };
        TextBlock counter = new TextBlock
        {
            Text = "",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
        };
        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 420 };
        panel.Children.Add(tip);
        panel.Children.Add(counter);
        void Update()
        {
            tip.Text = Tips.Text(idx);
            counter.Text = "Tip " + (idx + 1) + " of " + Tips.Count;
        }
        Update();
        ContentDialog d = MakeDialog(owner, "Tip of the Day", "Next tip", "Close");
        d.DefaultButton = ContentDialogButton.Close;
        d.Content = panel;
        d.PrimaryButtonClick += (s, args) =>
        {
            args.Cancel = true;
            idx = (idx + 1) % Math.Max(1, Tips.Count);
            Update();
        };
        try { await d.ShowAsync(); } catch { }
        return idx;
    }
}
