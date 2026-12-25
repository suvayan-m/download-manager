#nullable disable
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;

namespace AuroraDM;

public sealed partial class DropTargetWindow : Window
{
    public event Action<List<string>> UrlsDropped;

    public DropTargetWindow()
    {
        InitializeComponent();
        Title = "Aurora Download Manager - Drop target";
        try { AppWindow.SetIcon(System.IO.Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Assets", "AppIcon.ico")); } catch { }
        int w = 260, h = 140;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(w, h));
        // allow drag over
        if (Content is FrameworkElement fe)
        {
            fe.AllowDrop = true;
            fe.DragOver += (s, e) =>
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                e.DragUIOverride.Caption = "Add download";
            };
            fe.Drop += async (s, e) =>
            {
                DataPackageView dv = e.DataView;
                List<string> urls = new List<string>();
                if (dv.Contains(StandardDataFormats.Text))
                {
                    string text = await dv.GetTextAsync();
                    foreach (Match m in System.Text.RegularExpressions.Regex.Matches(text ?? "", @"(?:https?|ftp)://[^\s""'<>]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                        urls.Add(m.Value);
                }
                if (dv.Contains(StandardDataFormats.Uri))
                {
                    try { urls.Add((await dv.GetUriAsync()).AbsoluteUri); } catch { }
                }
                if (dv.Contains(StandardDataFormats.StorageItems))
                {
                    var items = await dv.GetStorageItemsAsync();
                    foreach (var it in items)
                    {
                        if (it is Windows.Storage.StorageFile f) urls.Add(f.Path);
                    }
                }
                if (urls.Count > 0) UrlsDropped?.Invoke(urls.Distinct().ToList());
            };
        }
    }
}