#nullable disable
using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace LocalIDM;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        try { AppWindow.SetIcon("Assets/AppIcon.ico"); } catch { }

        Title = "Local IDM - Learning Clone";
        int w = 1180, h = 740;
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        int x = area.WorkArea.X + Math.Max(0, (area.WorkArea.Width - w) / 2);
        int y = area.WorkArea.Y + Math.Max(0, (area.WorkArea.Height - h) / 2);
        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));

        ReloadContent();
    }

    public void ReloadContent()
    {
        Root.RequestedTheme = AppTheme.CurrentElementTheme;
        RootFrame.Navigate(typeof(MainPage));
        RootFrame.BackStack.Clear();
    }
}
