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

namespace LocalIDM;

public sealed class AddUrlResult
{
    public string Url, Folder, FileName, QueueId;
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

public sealed class OptionsResult
{
    public string Folder;
    public int Connections;
    public bool StartAutomatically, Clipboard;
    public int SpeedLimit;
    public string Theme, Accent;
    public bool UseProxy, ProxyBypassLocal;
    public string ProxyHost, ProxyUser, ProxyPassword;
    public int ProxyPort;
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
            picker.FileTypeChoices.Add("Local IDM download list", new List<string> { ".txt" });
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
            res = new AddUrlResult
            {
                Url = url,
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

    public static async Task<OptionsResult> OptionsAsync(Window owner, AppState state, string currentDir)
    {
        TextBox tbFolder = new TextBox
        {
            Text = string.IsNullOrEmpty(state.DefaultSaveDir) ? currentDir : state.DefaultSaveDir,
        };
        NumberBox nbConn = IntBox(state.DefaultConnections, 1, 16);
        CheckBox cbStart = new CheckBox
        {
            Content = "Start downloads automatically when they are added",
            IsChecked = state.StartDownloadsAutomatically,
        };
        CheckBox cbClip = new CheckBox
        {
            Content = "Monitor the clipboard for download links",
            IsChecked = state.ClipboardMonitor,
        };
        NumberBox nbLimit = IntBox(state.SpeedLimitKBps, 0, 1048576);

        CheckBox cbUseProxy = new CheckBox { Content = "Use a proxy server", IsChecked = state.UseProxy };
        TextBox tbProxyHost = new TextBox
        {
            Text = state.ProxyHost ?? "",
            PlaceholderText = "proxy.example.com",
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        NumberBox nbProxyPort = IntBox(state.ProxyPort > 0 ? state.ProxyPort : 8080, 1, 65535);
        TextBox tbProxyUser = new TextBox
        {
            Text = state.ProxyUser ?? "",
            PlaceholderText = "Optional",
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        PasswordBox pbProxyPass = new PasswordBox
        {
            Password = state.ProxyPassword ?? "",
            PlaceholderText = "Optional",
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        CheckBox cbProxyBypass = new CheckBox
        {
            Content = "Do not use the proxy for local addresses",
            IsChecked = state.ProxyBypassLocal,
        };

        StackPanel proxy = new StackPanel { Spacing = 10 };
        proxy.Children.Add(cbUseProxy);
        proxy.Children.Add(Row("Proxy host:", tbProxyHost));
        proxy.Children.Add(Row("Port:", nbProxyPort));
        proxy.Children.Add(Row("User name (optional):", tbProxyUser));
        proxy.Children.Add(Row("Password (optional):", pbProxyPass));
        proxy.Children.Add(cbProxyBypass);
        proxy.Children.Add(new TextBlock
        {
            Text = "The proxy user name and password are saved in the local state.xml file.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });

        TextBlock error = new TextBlock
        {
            FontSize = 12,
            Foreground = AppTheme.AccentTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed,
        };

        StackPanel general = new StackPanel { Spacing = 10 };
        general.Children.Add(Row("Default download folder:", FolderRow(owner, tbFolder)));
        general.Children.Add(Row("Default connections:", nbConn));
        general.Children.Add(new TextBlock { Text = "1 to 16 connections per download.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, Margin = new Thickness(0, -4, 0, 2) });
        general.Children.Add(cbStart);
        general.Children.Add(cbClip);

        StackPanel limits = new StackPanel { Spacing = 10 };
        limits.Children.Add(Row("Limit speed to (KB/s, 0 = unlimited):", nbLimit, 240));

        // Appearance: theme and one accent colour for the whole app.
        ComboBox cbTheme = new ComboBox { MinWidth = 240, HorizontalAlignment = HorizontalAlignment.Left };
        int themeIdx = 0;
        for (int i = 0; i < AppTheme.ThemeChoices.Length; i++)
        {
            var tc = AppTheme.ThemeChoices[i];
            cbTheme.Items.Add(new ComboBoxItem { Content = tc.Name, Tag = tc.Key });
            if (tc.Key == AppTheme.ThemeKey) themeIdx = i;
        }
        cbTheme.SelectedIndex = themeIdx;

        ComboBox cbAccent = new ComboBox { MinWidth = 240, HorizontalAlignment = HorizontalAlignment.Left };
        int accentIdx = 0;
        List<AccentChoice> choices = AppTheme.GetAccentChoices();
        for (int i = 0; i < choices.Count; i++)
        {
            AccentChoice ch = choices[i];
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            sp.Children.Add(new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(ch.Color),
                VerticalAlignment = VerticalAlignment.Center,
            });
            sp.Children.Add(new TextBlock { Text = ch.Name, VerticalAlignment = VerticalAlignment.Center });
            cbAccent.Items.Add(new ComboBoxItem { Content = sp, Tag = ch.Key });
            if (ch.Key == AppTheme.AccentKey) accentIdx = i;
        }
        cbAccent.SelectedIndex = accentIdx;

        StackPanel appearance = new StackPanel { Spacing = 10 };
        appearance.Children.Add(Row("Theme:", cbTheme));
        appearance.Children.Add(Row("Accent colour:", cbAccent));

        StackPanel panel = new StackPanel { Spacing = 12, MinWidth = 480 };
        panel.Children.Add(new TextBlock { Text = "Appearance", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush });
        panel.Children.Add(appearance);
        panel.Children.Add(new TextBlock { Text = "General", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(general);
        panel.Children.Add(new TextBlock { Text = "Speed Limiter", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(limits);
        panel.Children.Add(new TextBlock { Text = "Proxy", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(proxy);
        panel.Children.Add(error);

        ScrollViewer scroll = new ScrollViewer
        {
            Content = panel,
            MaxHeight = 460,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(0, 0, 10, 0),
        };

        ContentDialog d = MakeDialog(owner, "Options", "OK");
        d.Content = scroll;
        OptionsResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            bool useProxy = cbUseProxy.IsChecked == true;
            string proxyHost = (tbProxyHost.Text ?? "").Trim();
            int proxyPort = ReadInt(nbProxyPort, 1, 65535);
            if (useProxy)
            {
                string h = proxyHost;
                if (h.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) h = h.Substring(7);
                else if (h.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) h = h.Substring(8);
                h = h.Trim().TrimEnd('/');
                if (h.Length == 0 || !Uri.TryCreate("http://" + h + ":" + proxyPort + "/", UriKind.Absolute, out Uri _))
                {
                    error.Text = "Enter a valid proxy host name or IP address, for example proxy.example.com.";
                    error.Visibility = Visibility.Visible;
                    args.Cancel = true;
                    return;
                }
            }
            error.Visibility = Visibility.Collapsed;
            res = new OptionsResult
            {
                Folder = (tbFolder.Text ?? "").Trim(),
                Connections = ReadInt(nbConn, 1, 16),
                StartAutomatically = cbStart.IsChecked == true,
                Clipboard = cbClip.IsChecked == true,
                SpeedLimit = ReadInt(nbLimit, 0, 1048576),
                Theme = (cbTheme.SelectedItem as ComboBoxItem)?.Tag as string ?? "system",
                Accent = (cbAccent.SelectedItem as ComboBoxItem)?.Tag as string ?? "system",
                UseProxy = useProxy,
                ProxyHost = proxyHost,
                ProxyPort = proxyPort,
                ProxyUser = (tbProxyUser.Text ?? "").Trim(),
                ProxyPassword = pbProxyPass.Password ?? "",
                ProxyBypassLocal = cbProxyBypass.IsChecked == true,
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    public static async Task AboutAsync(Window owner)
    {
        StackPanel panel = new StackPanel { Spacing = 8, MinWidth = 400 };
        panel.Children.Add(new TextBlock
        {
            Text = "Local IDM - Learning Clone",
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
            Text = "This is a learning project. It is not connected to Tonec Inc. or Internet Download Manager, and it uses no IDM code or assets.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });

        ContentDialog d = new ContentDialog
        {
            XamlRoot = owner.Content.XamlRoot,
            RequestedTheme = AppTheme.CurrentElementTheme,
            Title = "About Local IDM",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
            Content = panel,
        };
        AppTheme.ApplyAccentButtonResources(d);
        await d.ShowAsync();
    }
}
