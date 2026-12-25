#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AuroraDM;

    public sealed class SchedulerResult
    {
        public bool Enabled, StartEnabled, StopEnabled, UseTaskScheduler;
        public string StartTime, StopTime, Days, StopAction, QueueId;
    }

// Scheduler dialog, separated from the other dialogs.
public static partial class Dialogs
{
    private static bool TryTime(string text, out string normalized)
    {
        normalized = "";
        string[] formats = { "H:mm", "HH:mm" };
        if (DateTime.TryParseExact((text ?? "").Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
        {
            normalized = dt.ToString("HH:mm", CultureInfo.InvariantCulture);
            return true;
        }
        return false;
    }

    public static async Task<SchedulerResult> SchedulerAsync(Window owner, AppState state, List<DownloadQueue> queues)
    {
        CheckBox cbEnabled = new CheckBox { Content = "Enable scheduler", IsChecked = state.SchedulerEnabled };
        CheckBox cbTask = new CheckBox { Content = "Run scheduler even when the app is closed (Windows Task Scheduler)", IsChecked = state.SchedulerUseTaskScheduler };
        TextBlock hint = new TextBlock
        {
            Text = "Times use the 24-hour clock, for example 23:30. The queue choice applies to both start and stop. If the app is closed at a scheduled time, the latest missed action runs once at the next app start.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        };

        TextBox tbStart = new TextBox
        {
            Text = string.IsNullOrEmpty(state.ScheduleStartTime) ? "01:00" : state.ScheduleStartTime,
            PlaceholderText = "HH:mm",
            Width = 84,
        };
        CheckBox cbStart = new CheckBox { Content = "Start queued downloads at", IsChecked = state.ScheduleStart };
        StackPanel startRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        startRow.Children.Add(cbStart);
        startRow.Children.Add(tbStart);

        TextBox tbStop = new TextBox
        {
            Text = string.IsNullOrEmpty(state.ScheduleStopTime) ? "06:00" : state.ScheduleStopTime,
            PlaceholderText = "HH:mm",
            Width = 84,
        };
        CheckBox cbStop = new CheckBox { Content = "Stop downloads at", IsChecked = state.ScheduleStop };
        StackPanel stopRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        stopRow.Children.Add(cbStop);
        stopRow.Children.Add(tbStop);

        ComboBox cbQueue = BuildQueueCombo(queues, state.ScheduleQueueId, true);

        ComboBox cbAction = new ComboBox { MinWidth = 220, HorizontalAlignment = HorizontalAlignment.Left };
        ComboBoxItem actStop = new ComboBoxItem { Content = "Stop all downloads", Tag = "Stop" };
        ComboBoxItem actExit = new ComboBoxItem { Content = "Exit Aurora Download Manager", Tag = "Exit" };
        ComboBoxItem actShutdown = new ComboBoxItem { Content = "Shut down the computer", Tag = "Shutdown" };
        ComboBoxItem actReboot = new ComboBoxItem { Content = "Reboot the computer", Tag = "Reboot" };
        cbAction.Items.Add(actStop);
        cbAction.Items.Add(actExit);
        cbAction.Items.Add(actShutdown);
        cbAction.Items.Add(actReboot);
        cbAction.SelectedItem = string.Equals(state.ScheduleStopAction, "Exit", StringComparison.OrdinalIgnoreCase) ? actExit : actStop;

        (string Key, string Name)[] dayDefs =
        {
            ("1", "Mon"), ("2", "Tue"), ("3", "Wed"), ("4", "Thu"),
            ("5", "Fri"), ("6", "Sat"), ("7", "Sun"),
        };
        string[] selectedDays = (state.ScheduleDays ?? "").Split(',');
        HashSet<string> daySet = new HashSet<string>();
        foreach (string sd in selectedDays) daySet.Add(sd.Trim());
        List<CheckBox> dayBoxes = new List<CheckBox>();
        StackPanel daysPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var dd in dayDefs)
        {
            CheckBox day = new CheckBox { Content = dd.Name, Tag = dd.Key, IsChecked = daySet.Contains(dd.Key), MinWidth = 0 };
            dayBoxes.Add(day);
            daysPanel.Children.Add(day);
        }

        TextBlock error = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 500 };
        panel.Children.Add(cbEnabled);
        panel.Children.Add(cbTask);
        panel.Children.Add(hint);
        panel.Children.Add(startRow);
        panel.Children.Add(stopRow);
        panel.Children.Add(Row("Queue:", cbQueue, 160));
        panel.Children.Add(Row("When stopping:", cbAction, 160));
        panel.Children.Add(new TextBlock { Text = "Days:", FontSize = 13, Foreground = AppTheme.NeutralTextBrush });
        panel.Children.Add(daysPanel);
        panel.Children.Add(error);

        ContentDialog d = MakeDialog(owner, "Scheduler", "OK");
        d.Content = panel;
        SchedulerResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            bool enabled = cbEnabled.IsChecked == true;
            bool startOn = cbStart.IsChecked == true;
            bool stopOn = cbStop.IsChecked == true;
            string startNorm = string.IsNullOrEmpty(state.ScheduleStartTime) ? "01:00" : state.ScheduleStartTime;
            string stopNorm = string.IsNullOrEmpty(state.ScheduleStopTime) ? "06:00" : state.ScheduleStopTime;
            string err = null;

            if (enabled && !startOn && !stopOn)
                err = "Select at least one action: start queued downloads or stop downloads.";
            if (err == null && startOn && !TryTime(tbStart.Text, out startNorm))
                err = "Enter the start time as HH:mm, for example 23:30.";
            if (err == null && stopOn && !TryTime(tbStop.Text, out stopNorm))
                err = "Enter the stop time as HH:mm, for example 06:00.";

            List<string> days = new List<string>();
            foreach (CheckBox day in dayBoxes)
            {
                if (day.IsChecked == true) days.Add(day.Tag as string);
            }
            string daysText = string.Join(",", days);
            if (err == null && enabled && days.Count == 0)
                err = "Select at least one day.";

            if (err != null)
            {
                error.Text = err;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            res = new SchedulerResult
            {
                Enabled = enabled,
                StartEnabled = startOn,
                StopEnabled = stopOn,
                UseTaskScheduler = cbTask.IsChecked == true,
                StartTime = startNorm,
                StopTime = stopNorm,
                Days = daysText,
                StopAction = (cbAction.SelectedItem as ComboBoxItem)?.Tag as string ?? "Stop",
                QueueId = SelectedQueueId(cbQueue),
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }
}
