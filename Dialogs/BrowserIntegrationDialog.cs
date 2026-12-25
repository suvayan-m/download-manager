#nullable disable
using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AuroraDM;

public sealed class BrowserIntegrationResult
{
    public string Mode;
    public bool Edge, Chrome, Firefox, IE;
    public string CustomBrowserPath;
}

public static partial class Dialogs
{
    public static async Task<BrowserIntegrationResult> BrowserIntegrationAsync(Window owner, string mode, bool edge, bool chrome, bool firefox, bool ie, string customPath)
    {
        RadioButton rbBasic = new RadioButton { Content = "Basic integration (clipboard and drag-and-drop)", GroupName = "bi", IsChecked = (mode != "advanced") };
        RadioButton rbAdvanced = new RadioButton { Content = "Advanced integration (browser extensions and click monitoring)", GroupName = "bi", IsChecked = (mode == "advanced") };

        CheckBox cbEdge = new CheckBox { Content = "Microsoft Edge", IsChecked = edge };
        CheckBox cbChrome = new CheckBox { Content = "Google Chrome", IsChecked = chrome };
        CheckBox cbFirefox = new CheckBox { Content = "Mozilla Firefox", IsChecked = firefox };
        CheckBox cbIE = new CheckBox { Content = "Internet Explorer", IsChecked = ie };
        TextBox tbCustom = new TextBox { Text = customPath ?? "", PlaceholderText = "Optional: path to a browser exe" };

        Button btnAdd = new Button { Content = "Add Browser..." };
        btnAdd.Click += (s, e) =>
        {
            // Simple: open a folder picker for the browser exe via FileOpenPicker.
            var picker = new Windows.Storage.Pickers.FileOpenPicker();
            picker.FileTypeFilter.Add(".exe");
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(owner);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            // Fire-and-forget open; result handled in a separate task.
            _ = PickBrowserAsync(owner, tbCustom);
        };

        StackPanel panel = new StackPanel { Spacing = 10, MinWidth = 460 };
        panel.Children.Add(new TextBlock { Text = "Integration level", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush });
        panel.Children.Add(rbBasic);
        panel.Children.Add(rbAdvanced);
        panel.Children.Add(new TextBlock { Text = "Browsers to capture", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = AppTheme.AccentTextBrush, Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(cbEdge);
        panel.Children.Add(cbChrome);
        panel.Children.Add(cbFirefox);
        panel.Children.Add(cbIE);
        panel.Children.Add(Row("Custom browser:", tbCustom));
        panel.Children.Add(btnAdd);

        ContentDialog d = MakeDialog(owner, "Browser integration", "OK");
        d.Content = panel;
        BrowserIntegrationResult res = null;
        d.PrimaryButtonClick += (s, args) =>
        {
            res = new BrowserIntegrationResult
            {
                Mode = (rbAdvanced.IsChecked == true) ? "advanced" : "basic",
                Edge = cbEdge.IsChecked == true,
                Chrome = cbChrome.IsChecked == true,
                Firefox = cbFirefox.IsChecked == true,
                IE = cbIE.IsChecked == true,
                CustomBrowserPath = (tbCustom.Text ?? "").Trim(),
            };
        };
        ContentDialogResult r = await d.ShowAsync();
        return r == ContentDialogResult.Primary ? res : null;
    }

    private static async Task PickBrowserAsync(Window owner, TextBox target)
    {
        var picker = new Windows.Storage.Pickers.FileOpenPicker();
        picker.FileTypeFilter.Add(".exe");
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(owner);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        if (file != null) target.Text = file.Path;
    }
}
