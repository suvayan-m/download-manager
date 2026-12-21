using System;
using System.IO;
using System.Threading;
using LocalIdm;

class EngineTest
{
    static int Main(string[] args)
    {
        string state = args[0];
        string url = args[1];
        string dl = args[2];
        string name = args[3];
        if (File.Exists(state)) File.Delete(state);
        DownloadEngine eng = new DownloadEngine(state);
        DownloadItem it = eng.AddDownload(url, dl, name, true, 4);
        Console.WriteLine("item=" + (it == null ? "NULL" : it.Id));
        Console.WriteLine("state exists=" + File.Exists(state));
        for (int i = 0; i < 60; i++)
        {
            Thread.Sleep(500);
            if (it == null) break;
            Console.WriteLine("t=" + i + " status=" + it.Status + " done=" + it.TotalDone() + " size=" + it.FileSize + " range=" + it.RangeSupported + " segs=" + it.Segments.Count + " err=" + it.Error);
            if (it.Status == "Completed" || it.Status == "Error") break;
        }
        Console.WriteLine("final=" + (it == null ? "NULL" : it.Status));
        try { eng.Save(); Console.WriteLine("save ok"); } catch (Exception ex) { Console.WriteLine("save err: " + ex); }
        return 0;
    }
}
