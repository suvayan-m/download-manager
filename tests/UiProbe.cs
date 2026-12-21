using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using LocalIdm;

class UiProbe
{
    [STAThread]
    static void Main(string[] args)
    {
        string outDir = args[0];
        Directory.CreateDirectory(outDir);
        string state = Path.Combine(Path.GetTempPath(), "localidm-uiprobe.xml");
        if (File.Exists(state)) File.Delete(state);
        DownloadEngine eng = new DownloadEngine(state);
        DownloadItem a = new DownloadItem { Id = "a", Url = "http://example.com/a.zip", SaveDir = "C:\\Temp", FileName = "a.zip", Status = "Downloading", FileSize = 1048576, RangeSupported = true, SpeedBps = 65536, MaxConnections = 4 };
        long seg = 1048576 / 4;
        for (int i = 0; i < 4; i++) a.Segments.Add(new Segment { Start = i * seg, End = (i + 1) * seg - 1, Done = i == 0 ? seg : (i == 1 ? seg / 2 : 0), PartFile = "part_" + i + ".bin" });
        eng.State.Items.Add(a);
        eng.State.Items.Add(new DownloadItem { Id = "b", Url = "http://example.com/b.zip", SaveDir = "C:\\Temp", FileName = "b.zip", Status = "Completed", FileSize = 2048, RangeSupported = true, MaxConnections = 1, Segments = { new Segment { Start = 0, End = 2047, Done = 2048, PartFile = "part_0.bin" } } });
        eng.State.Items.Add(new DownloadItem { Id = "c", Url = "http://example.com/c.zip", SaveDir = "C:\\Temp", FileName = "c.zip", Status = "Paused", FileSize = 4096, RangeSupported = true, MaxConnections = 2, Segments = { new Segment { Start = 0, End = 2047, Done = 1500, PartFile = "part_0.bin" }, new Segment { Start = 2048, End = 4095, Done = 300, PartFile = "part_1.bin" } } });
        eng.State.Items.Add(new DownloadItem { Id = "d", Url = "http://example.com/d.zip", SaveDir = "C:\\Temp", FileName = "d.zip", Status = "Error", Error = "HTTP 404", FileSize = 0 });
        eng.State.Items.Add(new DownloadItem { Id = "e", Url = "http://example.com/e.zip", SaveDir = "C:\\Temp", FileName = "e.zip", Status = "Queued", FileSize = 0 });

        MainForm form = new MainForm(eng, false, null);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-3000, -3000);
        form.Show();
        Application.DoEvents();
        Thread.Sleep(700);
        Application.DoEvents();

        BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (Control c in form.Controls) Console.WriteLine("root " + c.GetType().Name + " dock=" + c.Dock + " bounds=" + c.Bounds);
        ListBox lb = (ListBox)typeof(MainForm).GetField("cats", bf).GetValue(form);
        Console.WriteLine("cats items=" + lb.Items.Count + " width=" + lb.Width);

        // Select the first row and check that refresh keeps the selection and updates the data.
        GridTable table = (GridTable)typeof(MainForm).GetField("list", bf).GetValue(form);
        table.SelectedIndex = 0;
        MethodInfo refresh = typeof(MainForm).GetMethod("RefreshList", bf);
        List<TableRow> rowsBefore = table.Rows;
        string progressBefore = table.Rows[0].Cells[2];
        for (int i = 0; i < 5; i++) { refresh.Invoke(form, null); Application.DoEvents(); }
        bool sameRowsObject = ReferenceEquals(rowsBefore, table.Rows);
        bool selectionKept = table.SelectedRow != null && table.SelectedRow.Key == "a";
        // Now change the item data and check that the row list updates.
        a.Segments[2].Done = 40000;
        refresh.Invoke(form, null);
        Application.DoEvents();
        bool updated = table.Rows[0].Cells[2] != progressBefore;
        Console.WriteLine("rows=" + table.Rows.Count + " sameRowsAfterNoChange=" + sameRowsObject + " selectionKept=" + selectionKept + " updated=" + updated + " progress=" + progressBefore + "->" + table.Rows[0].Cells[2]);

        Save(form, Path.Combine(outDir, "main.png"));

        DetailsDialog det = new DetailsDialog(eng, a);
        det.StartPosition = FormStartPosition.Manual;
        det.Location = new Point(-3000, -3000);
        det.Show();
        Application.DoEvents();
        Thread.Sleep(600);
        Application.DoEvents();
        BufferedPanel pb = FindControl<BufferedPanel>(det);
        Console.WriteLine("pbar=" + pb.Bounds + " parentWidth=" + pb.Parent.Width);
        Save(det, Path.Combine(outDir, "details.png"));
        det.Close();

        OptionsDialog opt = new OptionsDialog(eng.State, "C:\\Users\\AdminUser\\Downloads");
        opt.StartPosition = FormStartPosition.Manual;
        opt.Location = new Point(-3000, -3000);
        opt.Show();
        Application.DoEvents();
        Thread.Sleep(300);
        Application.DoEvents();
        Save(opt, Path.Combine(outDir, "options.png"));
        opt.Close();

        form.Close();
        if (File.Exists(state)) File.Delete(state);
        Console.WriteLine("saved");
    }

    static T FindControl<T>(Control parent) where T : Control
    {
        foreach (Control c in parent.Controls)
        {
            T t = c as T;
            if (t != null) return t;
            T r = FindControl<T>(c);
            if (r != null) return r;
        }
        return null;
    }

    static void Save(Form f, string path)
    {
        using (Bitmap bmp = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
