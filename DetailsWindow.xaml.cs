#nullable disable
using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace AuroraDM;

public sealed partial class DetailsWindow : Window
{
    public DetailsWindow(DownloadEngine eng, DownloadItem item)
    {
        InitializeComponent();
        Root.RequestedTheme = AppTheme.CurrentElementTheme;
        try { AppWindow.SetIcon(System.IO.Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Assets", "AppIcon.ico")); } catch { }
        AppTheme.StyleCaptionBar(AppWindow);

        int w = 820, h = 740;
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        int x = area.WorkArea.X + Math.Max(0, (area.WorkArea.Width - w) / 2);
        int y = area.WorkArea.Y + Math.Max(0, (area.WorkArea.Height - h) / 2);
        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));

        RootFrame.Navigate(typeof(DetailsPage));
        DetailsPage page = (DetailsPage)RootFrame.Content;
        page.Attach(eng, item.Id, this);

        Closed += (s, e) =>
        {
            page.Detach();
            if (App.DetailsWindows.TryGetValue(item.Id, out var win) && ReferenceEquals(win, this))
                App.DetailsWindows.Remove(item.Id);
        };
    }
}
