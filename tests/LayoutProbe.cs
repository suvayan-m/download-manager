using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using LocalIdm;

class LayoutProbe
{
    [STAThread]
    static void Main(string[] args)
    {
        string state = Path.Combine(Path.GetTempPath(), "localidm-layout.xml");
        if (File.Exists(state)) File.Delete(state);
        DownloadEngine eng = new DownloadEngine(state);
        eng.State.Items.Add(new DownloadItem { Id = "a", Url = "http://example.com/a.zip", SaveDir = "C:\\Temp", FileName = "a.zip", Status = "Downloading", FileSize = 1048576, RangeSupported = true, SpeedBps = 65536, Segments = { new Segment { Start = 0, End = 1048575, Done = 300000 } } });
        eng.State.Items.Add(new DownloadItem { Id = "b", Url = "http://example.com/b.zip", SaveDir = "C:\\Temp", FileName = "b.zip", Status = "Completed", FileSize = 2048, RangeSupported = true, Segments = { new Segment { Start = 0, End = 2047, Done = 2048 } } });
        eng.State.Items.Add(new DownloadItem { Id = "c", Url = "http://example.com/c.zip", SaveDir = "C:\\Temp", FileName = "c.zip", Status = "Paused", FileSize = 4096, RangeSupported = true, Segments = { new Segment { Start = 0, End = 4095, Done = 1000 } } });
        eng.State.Items.Add(new DownloadItem { Id = "d", Url = "http://example.com/d.zip", SaveDir = "C:\\Temp", FileName = "d.zip", Status = "Error", Error = "HTTP 404", FileSize = 0 });
        eng.State.Items.Add(new DownloadItem { Id = "e", Url = "http://example.com/e.zip", SaveDir = "C:\\Temp", FileName = "e.zip", Status = "Queued", FileSize = 0 });

        MainForm form = new MainForm(eng, false, null);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-3000, -3000);
        form.Show();
        Application.DoEvents();
        System.Threading.Thread.Sleep(700);
        Application.DoEvents();

        BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Instance;
        Control cats = (Control)typeof(MainForm).GetField("cats", bf).GetValue(form);
        Control list = (Control)typeof(MainForm).GetField("list", bf).GetValue(form);
        Console.WriteLine("form client=" + form.ClientRectangle);
        foreach (Control c in form.Controls) Console.WriteLine("root " + c.GetType().Name + " dock=" + c.Dock + " bounds=" + c.Bounds);
        Console.WriteLine("cats type=" + cats.GetType().Name + " bounds=" + cats.Bounds + " parent=" + cats.Parent.Bounds);
        ListBox lb = cats as ListBox;
        if (lb != null)
        {
            Console.WriteLine("cats items=" + lb.Items.Count + " topIndex=" + lb.TopIndex + " itemHeight=" + lb.ItemHeight);
            for (int i = 0; i < lb.Items.Count; i++) Console.WriteLine("  item " + i + " " + lb.Items[i] + " rect=" + lb.GetItemRectangle(i));
        }
        Console.WriteLine("list bounds=" + list.Bounds + " parent=" + list.Parent.Bounds);

        string outPath = args.Length > 0 ? args[0] : "ui-probe.png";
        using (Bitmap bmp = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
        }
        form.Close();
        Console.WriteLine("saved " + outPath);
    }
}
