#nullable disable
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Media;

namespace AuroraDM;

// Shared status helpers for the WinUI views. Colours come from AppTheme.
public static class Ui
{
    // Segoe Fluent Icons glyphs.
    public static string StatusGlyph(string status)
    {
        switch (status)
        {
            case "Downloading": return "\uE896";
            case "Queued": return "\uE823";
            case "Paused": return "\uE769";
            case "Completed": return "\uE73E";
            case "Error": return "\uE783";
            default: return "\uE823";
        }
    }

    // Short date and time for list cells and information rows; "-" when not set.
    public static string DateText(long ticks)
    {
        return ticks > 0 ? new DateTime(ticks).ToString("yyyy-MM-dd HH:mm") : "-";
    }

    public static string Eta(long secs)
    {
        if (secs < 0) secs = 0;
        if (secs < 60) return secs + "s";
        long m = secs / 60;
        if (m < 60) return m + "m " + (secs % 60) + "s";
        long h = m / 60;
        return h + "h " + (m % 60) + "m";
    }
}

public abstract class VmBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }

    protected void Raise(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class CategoryVm : VmBase
{
    public string Key { get; }
    public string Title { get; }
    public string Glyph { get; }
    public SolidColorBrush Brush { get; }
    public SolidColorBrush CountBg { get; }
    public SolidColorBrush CountFg { get; }

    public CategoryVm(string key, string title, string glyph)
    {
        Key = key;
        Title = title;
        Glyph = glyph;
        Brush = AppTheme.AccentTextBrush;
        CountBg = AppTheme.AccentSoftBrush;
        CountFg = AppTheme.AccentTextBrush;
    }

    private int count;
    public int Count
    {
        get => count;
        set
        {
            if (Set(ref count, value)) Raise(nameof(CountText));
        }
    }
    public string CountText => count.ToString();
    public override string ToString() => Title;
}

public sealed class DownloadRow : VmBase
{
    public string Id { get; }
    public DownloadRow(string id) { Id = id; }
    public override string ToString() => string.IsNullOrEmpty(name) ? Id : name;

    private string name, sizeText, progressText, statusText, speedText, etaText, pathText, descriptionText, urlText, glyph, lastTryText, refererText;
    private double progressValue;
    private SolidColorBrush statusBrush, barBrush;

    public string Name { get => name; set => Set(ref name, value); }
    public string SizeText { get => sizeText; set => Set(ref sizeText, value); }
    public string ProgressText { get => progressText; set => Set(ref progressText, value); }
    public string StatusText { get => statusText; set => Set(ref statusText, value); }
    public string SpeedText { get => speedText; set => Set(ref speedText, value); }
    public string EtaText { get => etaText; set => Set(ref etaText, value); }
    public string PathText { get => pathText; set => Set(ref pathText, value); }
    public string DescriptionText { get => descriptionText; set => Set(ref descriptionText, value); }
    public string UrlText { get => urlText; set => Set(ref urlText, value); }
    public string LastTryText { get => lastTryText; set => Set(ref lastTryText, value); }
    public string RefererText { get => refererText; set => Set(ref refererText, value); }
    public string Glyph { get => glyph; set => Set(ref glyph, value); }
    public double ProgressValue { get => progressValue; set => Set(ref progressValue, value); }
    public SolidColorBrush StatusBrush { get => statusBrush; set => Set(ref statusBrush, value); }
    public SolidColorBrush BarBrush { get => barBrush; set => Set(ref barBrush, value); }
}

public sealed class SegRow : VmBase
{
    public string Key { get; }
    public SegRow(string key) { Key = key; }
    public override string ToString() => string.IsNullOrEmpty(numberText) ? Key : "Connection " + numberText;

    private string numberText, rangeText, sizeText, doneText, progressText, statusText, partText;
    private double progressValue;
    private SolidColorBrush statusBrush, barBrush;

    public string NumberText { get => numberText; set => Set(ref numberText, value); }
    public string RangeText { get => rangeText; set => Set(ref rangeText, value); }
    public string SizeText { get => sizeText; set => Set(ref sizeText, value); }
    public string DoneText { get => doneText; set => Set(ref doneText, value); }
    public string ProgressText { get => progressText; set => Set(ref progressText, value); }
    public string StatusText { get => statusText; set => Set(ref statusText, value); }
    public string PartText { get => partText; set => Set(ref partText, value); }
    public double ProgressValue { get => progressValue; set => Set(ref progressValue, value); }
    public SolidColorBrush StatusBrush { get => statusBrush; set => Set(ref statusBrush, value); }
    public SolidColorBrush BarBrush { get => barBrush; set => Set(ref barBrush, value); }
}
