using System;
using System.IO;
using System.Threading;
using LocalIdm;

class PauseTest
{
    static int Main(string[] args)
    {
        string state = args[0];
        string url = args[1];
        string dl = args[2];
        string name = args[3];
        if (File.Exists(state)) File.Delete(state);
        DownloadEngine eng = new DownloadEngine(state);
        eng.State.SpeedLimitKBps = 150;   // slow enough to pause mid-way
        DownloadItem it = eng.AddDownload(url, dl, name, true, 4);
        Thread.Sleep(2500);
        eng.PauseItem(it);
        Thread.Sleep(800);
        Console.WriteLine("after pause: status=" + it.Status + " done=" + it.TotalDone() + " size=" + it.FileSize + " segs=" + it.Segments.Count);
        long partial = it.TotalDone();
        bool partialOk = partial > 0 && partial < it.FileSize;
        eng.State.SpeedLimitKBps = 0;
        eng.StartItem(it);
        for (int i = 0; i < 60 && it.Status != "Completed" && it.Status != "Error"; i++) Thread.Sleep(500);
        Console.WriteLine("after resume: status=" + it.Status + " done=" + it.TotalDone() + " size=" + it.FileSize + " err=" + it.Error);
        string final = Path.Combine(dl, name);
        Console.WriteLine("file exists=" + File.Exists(final) + " len=" + (File.Exists(final) ? new FileInfo(final).Length : -1));
        return (partialOk && it.Status == "Completed" && File.Exists(final) && new FileInfo(final).Length == it.FileSize) ? 0 : 1;
    }
}
