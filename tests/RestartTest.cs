using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using LocalIdm;

class RestartTest
{
    static string Hash(string path)
    {
        using (SHA256 sha = SHA256.Create())
        using (FileStream fs = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
    }

    static int Main(string[] args)
    {
        string state = args[0];
        string url = args[1];
        string dl = args[2];
        string name = args[3];
        string source = args[4];
        if (File.Exists(state)) File.Delete(state);
        DownloadEngine eng = new DownloadEngine(state);
        DownloadItem it = eng.AddDownload(url, dl, name, true, 4);
        for (int i = 0; i < 60 && it.Status != "Completed" && it.Status != "Error"; i++) Thread.Sleep(300);
        Console.WriteLine("first run: status=" + it.Status + " size=" + it.FileSize + " err=" + it.Error);
        bool firstOk = it.Status == "Completed";
        eng.RestartItem(it);
        for (int i = 0; i < 80 && it.Status != "Completed" && it.Status != "Error"; i++) Thread.Sleep(300);
        Console.WriteLine("after restart: status=" + it.Status + " segs=" + it.Segments.Count + " err=" + it.Error);
        string final = Path.Combine(dl, name);
        bool same = File.Exists(final) && File.Exists(source) && Hash(final) == Hash(source);
        Console.WriteLine("file=" + File.Exists(final) + " hashMatch=" + same);
        return (firstOk && it.Status == "Completed" && same) ? 0 : 1;
    }
}
