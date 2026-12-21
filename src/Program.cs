using System;
using System.IO;
using System.Windows.Forms;

namespace LocalIdm
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string statePath = Path.Combine(Path.Combine(Application.StartupPath, "data"), "state.xml");
            DownloadEngine engine = new DownloadEngine(statePath);

            string url = null;
            string folder = null;
            string fileName = null;
            bool startQueue = false;
            bool addOnly = false;
            bool quitAfter = false;
            bool silent = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if ((a == "/d" || a == "-d") && i + 1 < args.Length) { url = args[++i]; }
                else if ((a == "/p" || a == "-p") && i + 1 < args.Length) { folder = args[++i]; }
                else if ((a == "/f" || a == "-f") && i + 1 < args.Length) { fileName = args[++i]; }
                else if (a == "/s" || a == "-s") { startQueue = true; }
                else if (a == "/a" || a == "-a") { addOnly = true; }
                else if (a == "/q" || a == "-q") { quitAfter = true; }
                else if (a == "/n" || a == "-n") { silent = true; }
                else if (a == "/h" || a == "-h") { /* modem hang-up is not supported */ }
            }

            if (startQueue) engine.StartQueued();

            DownloadItem waitItem = null;
            if (!string.IsNullOrEmpty(url))
            {
                waitItem = engine.AddDownload(url, folder, fileName, !addOnly, engine.State.DefaultConnections);
            }

            if (quitAfter && waitItem == null) return 2;

            MainForm form = new MainForm(engine, quitAfter, waitItem != null ? waitItem.Id : null);
            Application.Run(form);
            return 0;
        }
    }
}
