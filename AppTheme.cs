#nullable disable
using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace AuroraDM;

public sealed class AccentChoice
{
    public string Key { get; }
    public string Name { get; }
    public Color Color { get; }

    public AccentChoice(string key, string name, Color color)
    {
        Key = key;
        Name = name;
        Color = color;
    }
}

// One accent colour for the whole app, chosen by the user (or the Windows accent),
// plus a light/dark/system theme choice. Neutral surfaces and text come from the
// theme dictionaries in App.xaml; accent elements use the brushes below.
public static class AppTheme
{
    public static readonly (string Key, string Name)[] ThemeChoices =
    {
        ("system", "Use Windows setting"),
        ("light", "Light"),
        ("dark", "Dark"),
    };

    private static readonly (string Key, string Name, string Hex)[] AccentDefs =
    {
        ("system", "System accent", ""),
        ("blue", "Blue", "#1A6FC4"),
        ("teal", "Teal", "#0E8C87"),
        ("green", "Green", "#2E9E44"),
        ("purple", "Purple", "#7A4FD0"),
        ("magenta", "Magenta", "#C2418A"),
        ("orange", "Orange", "#D9730D"),
        ("red", "Red", "#C8372D"),
        ("slate", "Slate", "#4A5C73"),
    };

    public static Color AccentColor { get; private set; } = Hex("#1A6FC4");
    public static SolidColorBrush AccentBrush { get; private set; } = Solid(Hex("#1A6FC4"));
    public static SolidColorBrush AccentTextBrush { get; private set; } = Solid(Hex("#155CA5"));
    public static SolidColorBrush AccentSoftBrush { get; private set; } = Solid(Hex("#E8EDF4"));
    public static SolidColorBrush AccentBorderBrush { get; private set; } = Solid(Hex("#B9C5D4"));
    public static SolidColorBrush AccentHoverBrush { get; private set; } = Solid(Hex("#1763B0"));
    public static SolidColorBrush AccentPressedBrush { get; private set; } = Solid(Hex("#134F8E"));
    public static SolidColorBrush OnAccentBrush { get; private set; } = Solid(Color.FromArgb(255, 255, 255, 255));
    public static SolidColorBrush NeutralTextBrush { get; private set; } = Solid(Color.FromArgb(255, 35, 42, 51));
    public static SolidColorBrush NeutralSecondaryBrush { get; private set; } = Solid(Color.FromArgb(255, 94, 106, 120));
    public static LinearGradientBrush HeaderGradientBrush { get; private set; } = BuildHeaderGradient(Hex("#1A6FC4"));
    public static ElementTheme CurrentElementTheme { get; private set; } = ElementTheme.Default;
    public static bool IsDark { get; private set; }
    public static string ThemeKey { get; private set; } = "system";
    public static string AccentKey { get; private set; } = "system";

    public static List<AccentChoice> GetAccentChoices()
    {
        List<AccentChoice> list = new List<AccentChoice>();
        foreach (var d in AccentDefs)
        {
            Color c = d.Key == "system" ? GetSystemAccent() : Hex(d.Hex);
            list.Add(new AccentChoice(d.Key, d.Name, c));
        }
        return list;
    }

    public static Color Hex(string hex)
    {
        try
        {
            if (!string.IsNullOrEmpty(hex))
            {
                string h = hex.Trim().TrimStart('#');
                if (h.Length == 8)
                {
                    return Color.FromArgb(
                        Convert.ToByte(h.Substring(0, 2), 16),
                        Convert.ToByte(h.Substring(2, 2), 16),
                        Convert.ToByte(h.Substring(4, 2), 16),
                        Convert.ToByte(h.Substring(6, 2), 16));
                }
                if (h.Length == 6)
                {
                    return Color.FromArgb(
                        255,
                        Convert.ToByte(h.Substring(0, 2), 16),
                        Convert.ToByte(h.Substring(2, 2), 16),
                        Convert.ToByte(h.Substring(4, 2), 16));
                }
            }
        }
        catch { }
        return Color.FromArgb(255, 26, 111, 196);
    }

    public static SolidColorBrush Solid(Color c) => new SolidColorBrush(c);

    public static Color Blend(Color a, Color b, double amountB)
    {
        amountB = Math.Max(0, Math.Min(1, amountB));
        return Color.FromArgb(
            (byte)Math.Round(a.A + (b.A - a.A) * amountB),
            (byte)Math.Round(a.R + (b.R - a.R) * amountB),
            (byte)Math.Round(a.G + (b.G - a.G) * amountB),
            (byte)Math.Round(a.B + (b.B - a.B) * amountB));
    }

    public static Color GetSystemAccent()
    {
        try
        {
            var ui = new Windows.UI.ViewManagement.UISettings();
            Color c = ui.GetColorValue(Windows.UI.ViewManagement.UIColorType.Accent);
            return Color.FromArgb(255, c.R, c.G, c.B);
        }
        catch { }
        try
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
            {
                object v = key?.GetValue("AccentColor");
                if (v is int i)
                {
                    uint u = unchecked((uint)i);
                    return Color.FromArgb(255, (byte)(u & 0xFF), (byte)((u >> 8) & 0xFF), (byte)((u >> 16) & 0xFF));
                }
            }
        }
        catch { }
        return Hex("#1A6FC4");
    }

    private static string NormalizeTheme(string t)
    {
        t = (t ?? "system").Trim().ToLowerInvariant();
        return t == "light" || t == "dark" ? t : "system";
    }

    private static string NormalizeAccent(string a)
    {
        a = (a ?? "system").Trim().ToLowerInvariant();
        foreach (var d in AccentDefs)
        {
            if (d.Key == a) return a;
        }
        return "system";
    }

    private static Color ColorForAccent(string key)
    {
        if (key == "system") return GetSystemAccent();
        foreach (var d in AccentDefs)
        {
            if (d.Key == key) return Hex(d.Hex);
        }
        return Hex("#1A6FC4");
    }

    private static LinearGradientBrush BuildHeaderGradient(Color accent)
    {
        Color white = Color.FromArgb(255, 255, 255, 255);
        Color black = Color.FromArgb(255, 0, 0, 0);
        LinearGradientBrush b = new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(0, 1),
        };
        b.GradientStops.Add(new GradientStop { Color = Blend(accent, white, 0.18), Offset = 0 });
        b.GradientStops.Add(new GradientStop { Color = Blend(accent, black, 0.28), Offset = 1 });
        return b;
    }

    public static void Apply(AppState state)
    {
        ThemeKey = NormalizeTheme(state?.Theme);
        AccentKey = NormalizeAccent(state?.Accent);

        CurrentElementTheme = ThemeKey == "light" ? ElementTheme.Light :
                              ThemeKey == "dark" ? ElementTheme.Dark : ElementTheme.Default;

        bool appDark = false;
        try { appDark = Application.Current?.RequestedTheme == ApplicationTheme.Dark; } catch { }
        IsDark = CurrentElementTheme == ElementTheme.Dark ||
                 (CurrentElementTheme == ElementTheme.Default && appDark);

        Color accent = ColorForAccent(AccentKey);
        Color white = Color.FromArgb(255, 255, 255, 255);
        Color black = Color.FromArgb(255, 0, 0, 0);
        Color surface = IsDark ? Hex("#242930") : white;

        Color accentText = IsDark ? Blend(accent, white, 0.35) : Blend(accent, black, 0.15);
        Color soft = Blend(surface, accent, IsDark ? 0.20 : 0.12);
        Color hover = IsDark ? Blend(accent, white, 0.12) : Blend(accent, black, 0.10);
        Color pressed = IsDark ? Blend(accent, black, 0.12) : Blend(accent, black, 0.24);

        AccentColor = accent;
        AccentBrush = Solid(accent);
        AccentTextBrush = Solid(accentText);
        AccentSoftBrush = Solid(soft);
        AccentBorderBrush = Solid(Blend(soft, accent, 0.35));
        AccentHoverBrush = Solid(hover);
        AccentPressedBrush = Solid(pressed);
        OnAccentBrush = Solid(white);
        NeutralTextBrush = Solid(IsDark ? Hex("#ECEEF1") : Hex("#232A33"));
        NeutralSecondaryBrush = Solid(IsDark ? Hex("#A9B3BF") : Hex("#5E6A78"));
        HeaderGradientBrush = BuildHeaderGradient(accent);

        ApplyFrameworkAccent(accent, accentText, hover, pressed);
    }

    // WinUI controls (primary buttons, check boxes, toggles, focus and the list
    // selection bar) read their colours from these system resource keys.
    private static void ApplyFrameworkAccent(Color accent, Color accentText, Color hover, Color pressed)
    {
        Application app = Application.Current;
        if (app == null) return;
        try
        {
            ResourceDictionary r = app.Resources;
            Color white = Color.FromArgb(255, 255, 255, 255);
            Color black = Color.FromArgb(255, 0, 0, 0);
            r["SystemAccentColor"] = accent;
            r["SystemAccentColorLight1"] = Blend(accent, white, 0.12);
            r["SystemAccentColorLight2"] = Blend(accent, white, 0.24);
            r["SystemAccentColorLight3"] = Blend(accent, white, 0.36);
            r["SystemAccentColorDark1"] = Blend(accent, black, 0.12);
            r["SystemAccentColorDark2"] = Blend(accent, black, 0.24);
            r["SystemAccentColorDark3"] = Blend(accent, black, 0.36);
            r["SystemControlBackgroundAccentBrush"] = Solid(accent);
            r["SystemControlHighlightAccentBrush"] = Solid(accent);
            r["SystemControlForegroundAccentBrush"] = Solid(accentText);
            r["AccentFillColorDefaultBrush"] = Solid(accent);
            r["AccentFillColorSecondaryBrush"] = Solid(hover);
            r["AccentFillColorTertiaryBrush"] = Solid(pressed);
            r["AccentTextFillColorPrimaryBrush"] = Solid(accentText);
            r["AccentTextFillColorSecondaryBrush"] = Solid(accentText);
            r["AccentTextFillColorTertiaryBrush"] = Solid(accentText);
            r["TextOnAccentFillColorPrimaryBrush"] = Solid(white);
            r["ListViewItemSelectionIndicatorBrush"] = Solid(accent);
        }
        catch { }
    }

    // Match the native caption bar (details window) to the light or dark theme.
    public static void StyleCaptionBar(Microsoft.UI.Windowing.AppWindow appWindow)
    {
        if (appWindow == null) return;
        try
        {
            var tb = appWindow.TitleBar;
            Color bg = IsDark ? Hex("#20252B") : Hex("#F4F5F7");
            Color fg = IsDark ? Hex("#ECEEF1") : Hex("#232A33");
            tb.BackgroundColor = bg;
            tb.ForegroundColor = fg;
            tb.ButtonBackgroundColor = bg;
            tb.ButtonForegroundColor = fg;
            tb.ButtonHoverBackgroundColor = IsDark ? Hex("#2F363F") : Hex("#E4E8EE");
            tb.ButtonPressedBackgroundColor = IsDark ? Hex("#3B434E") : Hex("#D5DBE4");
            tb.InactiveBackgroundColor = bg;
            tb.InactiveForegroundColor = fg;
        }
        catch { }
    }

    // Local overrides for accent buttons in a page or dialog.
    public static void ApplyAccentButtonResources(FrameworkElement host)
    {
        if (host == null) return;
        try
        {
            ResourceDictionary r = host.Resources;
            r["AccentButtonBackground"] = AccentBrush;
            r["AccentButtonBackgroundPointerOver"] = AccentHoverBrush;
            r["AccentButtonBackgroundPressed"] = AccentPressedBrush;
            r["AccentButtonBackgroundDisabled"] = AccentSoftBrush;
            r["AccentButtonForeground"] = OnAccentBrush;
            r["AccentButtonForegroundPointerOver"] = OnAccentBrush;
            r["AccentButtonForegroundPressed"] = OnAccentBrush;
            r["AccentButtonForegroundDisabled"] = OnAccentBrush;
            r["SystemControlBackgroundAccentBrush"] = AccentBrush;
            r["SystemControlHighlightAccentBrush"] = AccentBrush;
            r["SystemControlForegroundAccentBrush"] = AccentTextBrush;
        }
        catch { }
    }
}
