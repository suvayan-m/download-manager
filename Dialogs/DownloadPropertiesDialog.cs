#nullable disable
using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AuroraDM;

public sealed class DownloadPropertiesInfo
{
    public string FileName, Url, Folder, Queue, Status, Size, Added, Completed, Description, LastTry, Referer, Mirrors;

    // Copy the item data under the engine lock, so the dialog shows a stable view.
    public static DownloadPropertiesInfo From(DownloadEngine engine, DownloadItem it)
    {
        DownloadPropertiesInfo info = new DownloadPropertiesInfo();
        if (engine == null || it == null) return info;
        lock (engine.Sync)
        {
            info.FileName = string.IsNullOrEmpty(it.FileName) ? "(resolving)" : it.FileName;
            info.Url = it.Url ?? "";
            info.Folder = it.SaveDir ?? "";
            info.Queue = engine.Queues.NameOf(QueueService.ResolveQueueIdLocked(engine.State, it.QueueId));
            info.Status = it.Status ?? "";
            info.Size = it.FileSize > 0 ? DownloadEngine.FormatSize(it.FileSize) : "Unknown";
            info.Added = it.AddedTicks > 0 ? new DateTime(it.AddedTicks).ToString("yyyy-MM-dd HH:mm:ss") : "-";
            info.Completed = it.CompletedTicks > 0 ? new DateTime(it.CompletedTicks).ToString("yyyy-MM-dd HH:mm:ss") : "-";
            info.LastTry = it.LastTryTicks > 0 ? new DateTime(it.LastTryTicks).ToString("yyyy-MM-dd HH:mm:ss") : "-";
            info.Referer = it.Referer ?? "";
            info.Mirrors = it.Mirrors ?? "";
            info.Description = it.Description ?? "";
        }
        return info;
    }
}

public sealed class DownloadPropertiesResult
{
    public string Description;
}

// Download Properties dialog: read-only download information and an editable description.
public static partial class Dialogs
{
    private static Grid InfoRow(string label, string value)
    {
        TextBlock val = new TextBlock
        {
            Text = string.IsNullOrEmpty(value) ? "-" : value,
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
            IsTextSelectionEnabled = true,
        };
        ToolTipService.SetToolTip(val, string.IsNullOrEmpty(value) ? "-" : value);
        return Row(label, val, 130);
    }

    public static async Task<DownloadPropertiesResult> DownloadPropertiesAsync(Window owner, DownloadPropertiesInfo info)
    {
        info = info ?? new DownloadPropertiesInfo();
        StackPanel details = new StackPanel { Spacing = 6 };
        details.Children.Add(InfoRow("File name:", info.FileName));
        details.Children.Add(InfoRow("Address (URL):", info.Url));
        details.Children.Add(InfoRow("Save to folder:", info.Folder));
        details.Children.Add(InfoRow("Queue:", info.Queue));
        details.Children.Add(InfoRow("Status:", info.Status));
        details.Children.Add(InfoRow("File size:", info.Size));
        details.Children.Add(InfoRow("Date added:", info.Added));
        details.Children.Add(InfoRow("Date completed:", info.Completed));
        details.Children.Add(InfoRow("Last try date:", info.LastTry));
        details.Children.Add(InfoRow("Referer:", info.Referer));
        details.Children.Add(InfoRow("Mirrors:", info.Mirrors));

        TextBox tbDescription = new TextBox
        {
            Text = info.Description ?? "",
            PlaceholderText = "Optional note for this download",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 110,
            MinWidth = 460,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tbDescription, ScrollBarVisibility.Auto);

        TextBlock counter = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        TextBlock error = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };

        void UpdateCounter()
        {
            int n = (tbDescription.Text ?? "").Length;
            counter.Text = n + " / " + DownloadProperties.MaxDescriptionLength + " characters";
            counter.Foreground = n > DownloadProperties.MaxDescriptionLength
                ? AppTheme.AccentTextBrush
                : AppTheme.NeutralSecondaryBrush;
        }
        tbDescription.TextChanged += (s, e) => UpdateCounter();
        UpdateCounter();

        StackPanel props = new StackPanel { Spacing = 10 };
        props.Children.Add(new TextBlock
        {
            Text = "Description",
            FontSize = 14,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = AppTheme.AccentTextBrush,
        });
        props.Children.Add(tbDescription);
        props.Children.Add(counter);
        props.Children.Add(error);

        StackPanel panel = new StackPanel { Spacing = 12, MinWidth = 480 };
        panel.Children.Add(new TextBlock
        {
            Text = "Download information",
            FontSize = 14,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = AppTheme.AccentTextBrush,
        });
        panel.Children.Add(details);
        panel.Children.Add(props);

        ScrollViewer scroll = new ScrollViewer
        {
            Content = panel,
            MaxHeight = 460,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 10, 0),
        };

        ContentDialog d = MakeDialog(owner, "Download Properties", "Save");
        d.Content = scroll;
        DownloadPropertiesResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            string err = DownloadProperties.ValidateDescription(tbDescription.Text, out string description);
            if (err != null)
            {
                error.Text = err;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            error.Visibility = Visibility.Collapsed;
            res = new DownloadPropertiesResult { Description = description };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }
}
