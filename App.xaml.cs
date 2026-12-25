#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.UI.Xaml;

namespace AuroraDM;

public partial class App : Application
{
    public static DownloadEngine Engine { get; private set; }
    public static Window MainWindow { get; private set; }
    public static bool QuitAfter { get; private set; }
    public static string WaitItemId { get; private set; }
    public static readonly Dictionary<string, DetailsWindow> DetailsWindows = new Dictionary<string, DetailsWindow>();

    public App()
    {
        InitializeComponent();

        // State lives in %LOCALAPPDATA%\AuroraDM\data\state.xml.
        // AURORADM_STATE overrides it (used by tests).
        string stateOverride = Environment.GetEnvironmentVariable("AURORADM_STATE");
        string statePath = !string.IsNullOrEmpty(stateOverride)
            ? stateOverride
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AuroraDM", "data", "state.xml");
        Engine = new DownloadEngine(statePath);
        AppTheme.Apply(Engine.State);
    }

    // Apply a new theme or accent choice: close details windows and rebuild the main page.
    public static void ApplyThemeAndReload()
    {
        AppTheme.Apply(Engine.State);
        foreach (DetailsWindow w in new List<DetailsWindow>(DetailsWindows.Values))
        {
            try { w.Close(); } catch { }
        }
        DetailsWindows.Clear();
        if (MainWindow is AuroraDM.MainWindow mw) mw.ReloadContent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        string[] argv = Environment.GetCommandLineArgs();
        string url = null, folder = null, fileName = null;
        bool startQueue = false, addOnly = false, quitAfter = false;

        for (int i = 1; i < argv.Length; i++)
        {
            string a = argv[i].ToLowerInvariant();
            if ((a == "/d" || a == "-d") && i + 1 < argv.Length) url = argv[++i];
            else if ((a == "/p" || a == "-p") && i + 1 < argv.Length) folder = argv[++i];
            else if ((a == "/f" || a == "-f") && i + 1 < argv.Length) fileName = argv[++i];
            else if (a == "/s" || a == "-s") startQueue = true;
            else if (a == "/a" || a == "-a") addOnly = true;
            else if (a == "/q" || a == "-q") quitAfter = true;
            else if (a == "/n" || a == "-n") { /* silent: no dialogs in this app */ }
            else if (a == "/h" || a == "-h") { /* modem hang-up is not supported */ }
        }

        if (startQueue) Engine.StartQueued();

        DownloadItem waitItem = null;
        if (!string.IsNullOrEmpty(url))
        {
            waitItem = Engine.AddDownload(url, folder, fileName, !addOnly, Engine.State.DefaultConnections);
        }

        if (quitAfter && waitItem == null)
        {
            Exit();
            return;
        }

        QuitAfter = quitAfter;
        WaitItemId = waitItem?.Id;

        MainWindow window = new MainWindow();
        MainWindow = window;
        try
        {
            string iconPath = System.IO.Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Assets", "AppIcon.ico");
            window.AppWindow.SetIcon(iconPath);
        }
        catch { }
        window.Closed += (s, e) =>
        {
            Engine.PauseAll();
            Engine.Save();
        };
        window.Activate();
        if (quitAfter) window.AppWindow.Hide();
    }
}
