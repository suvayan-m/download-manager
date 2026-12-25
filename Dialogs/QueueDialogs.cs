#nullable disable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AuroraDM;

public sealed class QueuesResult
{
    public string Command;   // "new" or "rename"; the main page opens Enter queue name
    public string QueueId;   // queue to rename
}

public sealed class QueueRowVm
{
    public string Id;
    public string Name;
    public string Display;
    public bool IsDefault;
    public int Total;
    public int Queued;
    public int Downloading;
    public override string ToString() => Display ?? Name;
}

// Queue dialogs: Aurora Queues, Enter queue name, and Move to queue.
public static partial class Dialogs
{
    // Queue picker used by Add URL, Batch, and Move to queue. Empty id means All queues when includeAll is true.
    private static ComboBox BuildQueueCombo(List<DownloadQueue> queues, string selectedId, bool includeAll)
    {
        ComboBox cb = new ComboBox { MinWidth = 240, HorizontalAlignment = HorizontalAlignment.Left };
        ComboBoxItem selected = null;
        if (includeAll)
        {
            ComboBoxItem all = new ComboBoxItem { Content = "All queues", Tag = "" };
            cb.Items.Add(all);
            selected = all;
        }
        if (queues != null)
        {
            foreach (DownloadQueue q in queues)
            {
                if (q == null) continue;
                ComboBoxItem item = new ComboBoxItem { Content = q.Name, Tag = q.Id };
                cb.Items.Add(item);
                if (!string.IsNullOrEmpty(selectedId) && q.Id == selectedId) selected = item;
            }
        }
        if (selected == null && cb.Items.Count > 0) selected = cb.Items[0] as ComboBoxItem;
        cb.SelectedItem = selected;
        return cb;
    }

    private static string SelectedQueueId(ComboBox cb)
    {
        return (cb.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
    }

    private static QueueRowVm ToQueueRow(QueueSummary s)
    {
        List<string> parts = new List<string>();
        if (s.Queued > 0) parts.Add(s.Queued + " queued");
        if (s.Downloading > 0) parts.Add(s.Downloading + " downloading");
        if (s.Paused > 0) parts.Add(s.Paused + " paused");
        if (s.Completed > 0) parts.Add(s.Completed + " completed");
        if (s.Error > 0) parts.Add(s.Error + " error");
        string counts = parts.Count > 0 ? " (" + string.Join(", ", parts) + ")" : "";
        return new QueueRowVm
        {
            Id = s.Id,
            Name = s.Name,
            IsDefault = s.IsDefault,
            Total = s.Total,
            Queued = s.Queued,
            Downloading = s.Downloading,
            Display = s.Name + (s.IsDefault ? " [default]" : "") + " - " + s.Total + " download(s)" + counts,
        };
    }

    public static async Task<string> QueueNameAsync(Window owner, string initialName, QueueService queues, string ignoreId)
    {
        TextBox tb = new TextBox
        {
            Text = initialName ?? "",
            PlaceholderText = "Queue name",
            MaxLength = QueueService.MaxNameLength,
        };
        TextBlock error = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 380 };
        panel.Children.Add(Row("Queue name:", tb));
        panel.Children.Add(error);

        ContentDialog d = MakeDialog(owner, "Enter queue name", "OK");
        d.Content = panel;
        string result = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string name = (tb.Text ?? "").Trim();
            string err = queues.ValidateName(name, ignoreId);
            if (err != null)
            {
                error.Text = err;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            result = name;
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    public static async Task<string> PickQueueAsync(Window owner, List<DownloadQueue> queues, string currentQueueId)
    {
        ComboBox cb = BuildQueueCombo(queues, currentQueueId, false);
        TextBlock hint = new TextBlock
        {
            Text = "Select the queue for the selected download.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 400 };
        panel.Children.Add(hint);
        panel.Children.Add(Row("Queue:", cb));

        ContentDialog d = MakeDialog(owner, "Move to queue", "Move");
        d.Content = panel;
        string result = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string id = SelectedQueueId(cb);
            if (string.IsNullOrEmpty(id)) { args.Cancel = true; return; }
            result = id;
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? result : null;
    }

    // Aurora Queues dialog. New and Rename close the dialog and return a command, so the
    // main page can open "Enter queue name" without stacking two ContentDialogs.
    public static async Task<QueuesResult> QueuesAsync(Window owner, DownloadEngine engine)
    {
        ObservableCollection<QueueRowVm> rows = new ObservableCollection<QueueRowVm>();
        ListView list = new ListView
        {
            ItemsSource = rows,
            DisplayMemberPath = "Display",
            SelectionMode = ListViewSelectionMode.Single,
            Height = 220,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);

        Button btnNew = new Button { Content = "New queue...", Padding = new Thickness(10, 4, 10, 4) };
        Button btnRename = new Button { Content = "Rename...", Padding = new Thickness(10, 4, 10, 4) };
        Button btnDelete = new Button { Content = "Delete queue", Padding = new Thickness(10, 4, 10, 4) };
        Button btnStart = new Button { Content = "Start queue", Padding = new Thickness(10, 4, 10, 4) };
        Button btnStop = new Button { Content = "Stop queue", Padding = new Thickness(10, 4, 10, 4) };
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        buttons.Children.Add(btnNew);
        buttons.Children.Add(btnRename);
        buttons.Children.Add(btnDelete);
        buttons.Children.Add(btnStart);
        buttons.Children.Add(btnStop);

        TextBlock hint = new TextBlock
        {
            Text = "Queues group downloads. Start queue starts queued downloads in the selected queue. Stop queue pauses active and queued downloads in it. Deleting a queue moves its downloads to the Main queue; downloaded files are not deleted.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        TextBlock status = new TextBlock
        {
            Text = "",
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 34,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 510 };
        panel.Children.Add(hint);
        panel.Children.Add(list);
        panel.Children.Add(buttons);
        panel.Children.Add(status);

        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = "Aurora Queues",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
            Content = panel,
        };
        AppTheme.ApplyAccentButtonResources(d);

        string selectedId = QueueService.DefaultQueueId;
        QueuesResult result = null;

        void UpdateButtons()
        {
            QueueRowVm row = list.SelectedItem as QueueRowVm;
            bool has = row != null;
            bool custom = has && !row.IsDefault;
            btnRename.IsEnabled = custom;
            btnDelete.IsEnabled = custom;
            btnStart.IsEnabled = has && row.Queued > 0;
            btnStop.IsEnabled = has && (row.Queued + row.Downloading) > 0;
        }

        void RefreshList(string selectId)
        {
            List<QueueSummary> summaries = engine.Queues.Summaries();
            rows.Clear();
            QueueRowVm match = null;
            foreach (QueueSummary s in summaries)
            {
                QueueRowVm row = ToQueueRow(s);
                rows.Add(row);
                if (s.Id == selectId) match = row;
            }
            if (match == null && rows.Count > 0) match = rows[0];
            list.SelectedItem = match;
            selectedId = match?.Id ?? QueueService.DefaultQueueId;
            UpdateButtons();
        }

        list.SelectionChanged += (s, e) =>
        {
            QueueRowVm row = list.SelectedItem as QueueRowVm;
            if (row != null) selectedId = row.Id;
            UpdateButtons();
        };

        btnNew.Click += (s, e) =>
        {
            result = new QueuesResult { Command = "new" };
            d.Hide();
        };
        btnRename.Click += (s, e) =>
        {
            QueueSummary q = engine.Queues.Find(selectedId);
            if (q == null || q.IsDefault) return;
            result = new QueuesResult { Command = "rename", QueueId = q.Id };
            d.Hide();
        };
        btnDelete.Click += (s, e) =>
        {
            QueueSummary q = engine.Queues.Find(selectedId);
            if (q == null || q.IsDefault) return;
            string name = q.Name;
            if (engine.Queues.Delete(q.Id))
            {
                RefreshList(QueueService.DefaultQueueId);
                status.Text = "Queue \"" + name + "\" deleted. Its downloads are now in " + QueueService.DefaultQueueName + ".";
            }
        };
        btnStart.Click += (s, e) =>
        {
            QueueSummary q = engine.Queues.Find(selectedId);
            if (q == null) return;
            int count = engine.Queues.Start(q.Id);
            RefreshList(q.Id);
            status.Text = count > 0
                ? "Started " + count + " queued download(s) in \"" + q.Name + "\"."
                : "No queued downloads to start in \"" + q.Name + "\".";
        };
        btnStop.Click += (s, e) =>
        {
            QueueSummary q = engine.Queues.Find(selectedId);
            if (q == null) return;
            int count = engine.Queues.Stop(q.Id);
            RefreshList(q.Id);
            status.Text = count > 0
                ? "Stopped " + count + " download(s) in \"" + q.Name + "\"."
                : "No active or queued downloads to stop in \"" + q.Name + "\".";
        };

        RefreshList(QueueService.DefaultQueueId);
        await d.ShowAsync();
        return result;
    }
}
