#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace AuroraDM;

public sealed class OptionsResult
{
    public string Folder, TempDir;
    public bool RememberLastSavePath;
    public int Connections;
    public bool StartAutomatically, Clipboard, ShowCompleteDialog;
    public bool ShowStartDialog, ShowProgressDialog;
    public bool StartWithWindows;
    public bool ShutdownAfterComplete;
    public string CompleteSoundFile;
    public string TrayIconStyle;
    public bool IgnoreFileModification, ShowTipOfDay;
    public int SpeedLimit;
    public string Theme, Accent;
    public string ListFont;
    public int ListFontSize;
    public bool UseProxy, ProxyBypassLocal;
    public string ProxyHost, ProxyUser, ProxyPassword;
    public string ConnectionType;
    public int ProxyPort;
    public string UserAgent;
    public int ConnectTimeoutSeconds, ReadTimeoutSeconds;
    public string ProxyExceptions;
    public string ServerConnectionExceptions;
    public bool QuotaEnabled;
    public int QuotaMB, QuotaHours;
    public string AntivirusProgram;
}

// Options dialog, separated from the other dialogs.
public static partial class Dialogs
{
    public static async Task<OptionsResult> OptionsAsync(Window owner, AppState state, string currentDir)
    {
        TextBox tbFolder = new TextBox
        {
            Text = string.IsNullOrEmpty(state.DefaultSaveDir) ? currentDir : state.DefaultSaveDir,
        };
        TextBox tbTempDir = new TextBox
        {
            Text = state.TempDir ?? "",
            PlaceholderText = "Optional; empty = .aurora-temp in the save folder",
        };
        NumberBox nbConn = IntBox(state.DefaultConnections, 1, 16);
        ComboBox cbConnType = new ComboBox { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (string ct in new[] { "Dial-up", "DSL", "Cable", "LAN" })
            cbConnType.Items.Add(new ComboBoxItem { Content = ct, Tag = ct });
        cbConnType.SelectedItem = cbConnType.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == (state.ConnectionType ?? "LAN")) ?? cbConnType.Items.Last();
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
        CheckBox cbComplete = new CheckBox
        {
            Content = "Show the Download Complete dialog when a download finishes",
            IsChecked = state.ShowCompleteDialog,
        };
        CheckBox cbStartDialog = new CheckBox
        {
            Content = "Show the file info dialog when adding a download",
            IsChecked = state.ShowStartDialog,
        };
        CheckBox cbProgressDialog = new CheckBox
        {
            Content = "Open the details window for new downloads",
            IsChecked = state.ShowProgressDialog,
        };
        CheckBox cbStartWindows = new CheckBox
        {
            Content = "Start Aurora Download Manager with Windows",
            IsChecked = state.StartWithWindows,
        };
        CheckBox cbShutdown = new CheckBox
        {
            Content = "Shut down the computer after a download completes",
            IsChecked = state.ShutdownAfterComplete,
        };
        TextBox tbSound = new TextBox
        {
            Text = state.CompleteSoundFile ?? "",
            PlaceholderText = "Optional .wav file played when a download completes",
            MaxLength = 260,
        };
        ComboBox cbTray = new ComboBox { MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (string s in new[] { "3d", "classic", "hidden" })
        {
            cbTray.Items.Add(new ComboBoxItem { Content = s, Tag = s });
        }
        cbTray.SelectedItem = cbTray.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == (state.TrayIconStyle ?? "3d")) ?? cbTray.Items[0];
        NumberBox nbLimit = IntBox(state.SpeedLimitKBps, 0, 1048576);

        // Network: User-Agent presets/custom value and connect/read timeouts.
        string currentUa = RequestSettings.ResolveUserAgent(state.UserAgent);
        TextBox tbUserAgent = new TextBox
        {
            Text = currentUa,
            MaxLength = RequestSettings.MaxUserAgentLength,
            Width = 420,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        ComboBox cbUaPreset = new ComboBox { MinWidth = 260, HorizontalAlignment = HorizontalAlignment.Left };
        ComboBoxItem customUa = new ComboBoxItem { Content = "Custom", Tag = "" };
        ComboBoxItem selectedUa = customUa;
        foreach (UserAgentPreset preset in RequestSettings.Presets())
        {
            ComboBoxItem item = new ComboBoxItem { Content = preset.Name, Tag = preset.Value };
            cbUaPreset.Items.Add(item);
            if (string.Equals(currentUa, preset.Value, StringComparison.Ordinal)) selectedUa = item;
        }
        cbUaPreset.Items.Add(customUa);
        cbUaPreset.SelectedItem = selectedUa;
        cbUaPreset.SelectionChanged += (s, e) =>
        {
            string value = (cbUaPreset.SelectedItem as ComboBoxItem)?.Tag as string;
            if (!string.IsNullOrEmpty(value)) tbUserAgent.Text = value;
        };

        NumberBox nbConnect = IntBox(state.ConnectTimeoutSeconds, RequestSettings.MinTimeoutSeconds, RequestSettings.MaxTimeoutSeconds);
        NumberBox nbRead = IntBox(state.ReadTimeoutSeconds, RequestSettings.MinTimeoutSeconds, RequestSettings.MaxTimeoutSeconds);

        TextBox tbServerExceptions = new TextBox
        {
            Text = state.ServerConnectionExceptions ?? "",
            PlaceholderText = "example.com=2",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 64,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tbServerExceptions, ScrollBarVisibility.Auto);

        StackPanel network = new StackPanel { Spacing = 10 };
        network.Children.Add(Row("Preset:", cbUaPreset, 160));
        network.Children.Add(Row("User-Agent:", tbUserAgent, 160));
        network.Children.Add(Row("Connect timeout (seconds):", nbConnect, 220));
        network.Children.Add(Row("Read timeout (seconds):", nbRead, 220));
        network.Children.Add(new TextBlock
        {
            Text = "Timeouts: 1 to 600 seconds. Choose a browser preset or edit the User-Agent text. An empty User-Agent uses the default Chrome value.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        network.Children.Add(new TextBlock
        {
            Text = "Server connection exceptions (host=connections, one rule per line):",
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
            TextWrapping = TextWrapping.Wrap,
        });
        network.Children.Add(tbServerExceptions);
        network.Children.Add(new TextBlock
        {
            Text = "For example example.com=2 or *.example.com=1. Use 1 to 16 connections. Matching downloads use the lower number of connections.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });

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
        TextBox tbProxyExceptions = new TextBox
        {
            Text = state.ProxyExceptions ?? "",
            PlaceholderText = "*.example.com",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 70,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(tbProxyExceptions, ScrollBarVisibility.Auto);

        StackPanel proxy = new StackPanel { Spacing = 10 };
        Button btnFindProxy = new Button { Content = "Find proxy", HorizontalAlignment = HorizontalAlignment.Left };
        btnFindProxy.Click += (s, e) =>
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                {
                    if (key == null) return;
                    object enable = key.GetValue("ProxyEnable");
                    object server = key.GetValue("ProxyServer");
                    if (enable is int ei && ei == 1 && server is string ps && !string.IsNullOrWhiteSpace(ps))
                    {
                        cbUseProxy.IsChecked = true;
                        string host = ps;
                        int port = 8080;
                        if (host.Contains(":"))
                        {
                            string[] parts = host.Split(':');
                            host = parts[0];
                            if (parts.Length > 1) int.TryParse(parts[1], out port);
                        }
                        tbProxyHost.Text = host;
                        nbProxyPort.Value = port > 0 ? port : 8080;
                    }
                }
            }
            catch { }
        };
        proxy.Children.Add(cbUseProxy);
        proxy.Children.Add(btnFindProxy);
        proxy.Children.Add(Row("Proxy host:", tbProxyHost));
        proxy.Children.Add(Row("Port:", nbProxyPort));
        proxy.Children.Add(Row("User name (optional):", tbProxyUser));
        proxy.Children.Add(Row("Password (optional):", pbProxyPass));
        proxy.Children.Add(cbProxyBypass);
        proxy.Children.Add(new TextBlock
        {
            Text = "Proxy exceptions (one host or URL pattern per line):",
            FontSize = 13,
            Foreground = AppTheme.NeutralTextBrush,
        });
        proxy.Children.Add(tbProxyExceptions);
        proxy.Children.Add(new TextBlock
        {
            Text = "Host patterns match the host name, for example *.example.com or intranet.local. Full URL patterns such as http://example.com/* also work. Use * as a wildcard.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });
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

        TextBox tbAv = new TextBox
        {
            Text = state.AntivirusProgram ?? "",
            PlaceholderText = "Optional; full path to a program or script",
            MaxLength = PostDownload.MaxProgramPathLength,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        CheckBox cbRemember = new CheckBox
        {
            Content = "Remember the last folder used in Add URL as the default folder",
            IsChecked = state.RememberLastSavePath,
        };
        CheckBox cbIgnoreMod = new CheckBox
        {
            Content = "Ignore file modification time when resuming",
            IsChecked = state.IgnoreFileModification,
        };
        CheckBox cbTip = new CheckBox
        {
            Content = "Show the Tip of the Day when the app starts",
            IsChecked = state.ShowTipOfDay,
        };

        StackPanel general = new StackPanel { Spacing = 10 };
        general.Children.Add(Row("Default download folder:", FolderRow(owner, tbFolder)));
        general.Children.Add(Row("Temporary folder:", FolderRow(owner, tbTempDir)));
        general.Children.Add(new TextBlock { Text = "Part files go to <temporary folder>\\AuroraDM\\<download id>. Leave this empty to keep them in the .aurora-temp folder next to the downloaded file. Changing this does not move parts of downloads that are already paused.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -4, 0, 2) });
        general.Children.Add(Row("Default connections:", nbConn));
        general.Children.Add(Row("Connection type:", cbConnType));
        general.Children.Add(new TextBlock { Text = "1 to 16 connections per download.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, Margin = new Thickness(0, -4, 0, 2) });
        general.Children.Add(cbStart);
        general.Children.Add(cbClip);
        general.Children.Add(cbComplete);
        general.Children.Add(cbStartDialog);
        general.Children.Add(cbProgressDialog);
        general.Children.Add(cbStartWindows);
        general.Children.Add(cbShutdown);
        general.Children.Add(Row("Complete sound:", FileRow(owner, tbSound)));
        general.Children.Add(new TextBlock { Text = "Optional .wav file played when a download completes. Leave empty to turn the sound off.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -4, 0, 2) });
        general.Children.Add(Row("Tray icon style:", cbTray));
        general.Children.Add(cbRemember);
        general.Children.Add(cbIgnoreMod);
        general.Children.Add(new TextBlock { Text = "By default, Aurora Download Manager tests the URL before resuming and starts again from 0 when the server file changed (ETag, Last-Modified or size). Turn this on for servers that change file times and keep the old parts.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -4, 0, 2) });
        general.Children.Add(cbTip);
        general.Children.Add(Row("Run after download:", FileRow(owner, tbAv)));
        general.Children.Add(new TextBlock { Text = "The full path of the finished download is passed as an argument. Useful for an antivirus scan. Leave empty to turn this off.", FontSize = 12, Foreground = AppTheme.NeutralSecondaryBrush, TextWrapping = TextWrapping.Wrap });

        StackPanel limits = new StackPanel { Spacing = 10 };
        limits.Children.Add(Row("Limit speed to (KB/s, 0 = unlimited):", nbLimit, 240));

        CheckBox cbQuota = new CheckBox
        {
            Content = "Limit downloaded data with a download quota",
            IsChecked = state.QuotaEnabled,
        };
        NumberBox nbQuotaMB = IntBox(state.QuotaMB < QuotaService.MinMB ? QuotaService.MinMB : state.QuotaMB, QuotaService.MinMB, QuotaService.MaxMB);
        NumberBox nbQuotaHours = IntBox(state.QuotaHours < QuotaService.MinHours ? QuotaService.MinHours : state.QuotaHours, QuotaService.MinHours, QuotaService.MaxHours);
        StackPanel quota = new StackPanel { Spacing = 10 };
        quota.Children.Add(cbQuota);
        quota.Children.Add(Row("Quota limit (MB):", nbQuotaMB, 180));
        quota.Children.Add(Row("Quota period (hours):", nbQuotaHours, 180));
        quota.Children.Add(new TextBlock
        {
            Text = "When the quota is reached, active downloads pause and queued downloads wait. They start again when the next period begins. The used bytes and period start are saved in state.xml.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
        });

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

        TextBox tbFont = new TextBox
        {
            Text = state.ListFont ?? "",
            PlaceholderText = "Empty = Segoe UI Variable Text",
            MaxLength = 64,
            Width = 260,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        NumberBox nbFontSize = IntBox(state.ListFontSize >= 9 && state.ListFontSize <= 24 ? state.ListFontSize : 13, 9, 24);

        StackPanel appearance = new StackPanel { Spacing = 10 };
        appearance.Children.Add(Row("Theme:", cbTheme));
        appearance.Children.Add(Row("Accent colour:", cbAccent));
        appearance.Children.Add(Row("Download list font:", tbFont));
        appearance.Children.Add(Row("Download list font size:", nbFontSize));
        appearance.Children.Add(new TextBlock
        {
            Text = "Type the name of an installed font, for example Consolas or Arial. The size is 9 to 24 points and applies to the download list only.",
            FontSize = 12,
            Foreground = AppTheme.NeutralSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, -4, 0, 2),
        });

        StackPanel panel = new StackPanel { Spacing = 12, MinWidth = 480 };
        panel.Children.Add(new TextBlock { Text = "Appearance", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush });
        panel.Children.Add(appearance);
        panel.Children.Add(new TextBlock { Text = "General", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(general);
        panel.Children.Add(new TextBlock { Text = "Network", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(network);
        panel.Children.Add(new TextBlock { Text = "Speed Limiter", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(limits);
        panel.Children.Add(new TextBlock { Text = "Download Quota", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(quota);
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
            string excErr = RequestSettings.ValidateProxyExceptions(tbProxyExceptions.Text ?? "", out string proxyExceptions);
            if (excErr != null)
            {
                error.Text = excErr;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            string serverErr = ServerConnectionRules.Validate(tbServerExceptions.Text ?? "", out string serverRules);
            if (serverErr != null)
            {
                error.Text = serverErr;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            string avProgram = PostDownload.NormalizeProgram(tbAv.Text);
            string avErr = PostDownload.ValidateProgram(avProgram);
            if (avErr != null)
            {
                error.Text = avErr;
                error.Visibility = Visibility.Visible;
                args.Cancel = true;
                return;
            }
            string tempDir = (tbTempDir.Text ?? "").Trim();
            if (tempDir.Length > 0)
            {
                if (!Path.IsPathRooted(tempDir))
                {
                    error.Text = "Enter a full path for the temporary folder, or leave it empty.";
                    error.Visibility = Visibility.Visible;
                    args.Cancel = true;
                    return;
                }
                if (!Directory.Exists(tempDir))
                {
                    error.Text = "The temporary folder was not found: " + tempDir;
                    error.Visibility = Visibility.Visible;
                    args.Cancel = true;
                    return;
                }
            }
            error.Visibility = Visibility.Collapsed;
            res = new OptionsResult
            {
                Folder = (tbFolder.Text ?? "").Trim(),
                TempDir = tempDir,
                RememberLastSavePath = cbRemember.IsChecked == true,
                Connections = ReadInt(nbConn, 1, 16),
                ConnectionType = (cbConnType.SelectedItem as ComboBoxItem)?.Tag as string ?? "LAN",
                StartAutomatically = cbStart.IsChecked == true,
                Clipboard = cbClip.IsChecked == true,
                ShowCompleteDialog = cbComplete.IsChecked == true,
                ShowStartDialog = cbStartDialog.IsChecked == true,
                ShowProgressDialog = cbProgressDialog.IsChecked == true,
                StartWithWindows = cbStartWindows.IsChecked == true,
                ShutdownAfterComplete = cbShutdown.IsChecked == true,
                CompleteSoundFile = (tbSound.Text ?? "").Trim(),
                TrayIconStyle = (cbTray.SelectedItem as ComboBoxItem)?.Tag as string ?? "3d",
                IgnoreFileModification = cbIgnoreMod.IsChecked == true,
                ShowTipOfDay = cbTip.IsChecked == true,
                SpeedLimit = ReadInt(nbLimit, 0, 1048576),
                Theme = (cbTheme.SelectedItem as ComboBoxItem)?.Tag as string ?? "system",
                Accent = (cbAccent.SelectedItem as ComboBoxItem)?.Tag as string ?? "system",
                ListFont = (tbFont.Text ?? "").Trim(),
                ListFontSize = ReadInt(nbFontSize, 9, 24),
                UseProxy = useProxy,
                ProxyHost = proxyHost,
                ProxyPort = proxyPort,
                ProxyUser = (tbProxyUser.Text ?? "").Trim(),
                ProxyPassword = pbProxyPass.Password ?? "",
                ProxyBypassLocal = cbProxyBypass.IsChecked == true,
                UserAgent = RequestSettings.NormalizeUserAgent(tbUserAgent.Text),
                ConnectTimeoutSeconds = ReadInt(nbConnect, RequestSettings.MinTimeoutSeconds, RequestSettings.MaxTimeoutSeconds),
                ReadTimeoutSeconds = ReadInt(nbRead, RequestSettings.MinTimeoutSeconds, RequestSettings.MaxTimeoutSeconds),
                ProxyExceptions = proxyExceptions,
                ServerConnectionExceptions = serverRules,
                QuotaEnabled = cbQuota.IsChecked == true,
                QuotaMB = ReadInt(nbQuotaMB, QuotaService.MinMB, QuotaService.MaxMB),
                QuotaHours = ReadInt(nbQuotaHours, QuotaService.MinHours, QuotaService.MaxHours),
                AntivirusProgram = avProgram,
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }
}
