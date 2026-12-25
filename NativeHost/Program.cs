using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

class Program
{
    static void Main()
    {
        try
        {
            using Stream stdin = Console.OpenStandardInput();
            using Stream stdout = Console.OpenStandardOutput();
            while (true)
            {
                byte[] lenBytes = new byte[4];
                int r = stdin.Read(lenBytes, 0, 4);
                if (r == 0) break;
                if (r < 4) continue;
                int len = BitConverter.ToInt32(lenBytes, 0);
                if (len <= 0 || len > 1024 * 1024) continue;
                byte[] msgBytes = new byte[len];
                int read = 0;
                while (read < len)
                {
                    int n = stdin.Read(msgBytes, read, len - read);
                    if (n <= 0) break;
                    read += n;
                }
                string json = Encoding.UTF8.GetString(msgBytes);
                var urls = new System.Collections.Generic.List<string>();
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("url", out var u))
                    {
                        string s = u.GetString();
                        if (!string.IsNullOrEmpty(s)) urls.Add(s);
                    }
                    if (doc.RootElement.TryGetProperty("urls", out var arr) && arr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var e in arr.EnumerateArray())
                        {
                            string s = e.GetString();
                            if (!string.IsNullOrEmpty(s)) urls.Add(s);
                        }
                    }
                }
                catch { }
                foreach (string url in urls)
                {
                    try
                    {
                        var psi = new ProcessStartInfo("cmd.exe", "/c start \"\" \"shell:AppsFolder\\43743C70-16E5-43D5-B539-BA6B419CC672_1z32rh13vfry6!App\" -d \"" + url + "\" -a")
                        {
                            UseShellExecute = false,
                            CreateNoWindow = true,
                        };
                        Process.Start(psi);
                    }
                    catch { }
                }
                string resp = "{\"status\":\"ok\"}";
                byte[] respBytes = Encoding.UTF8.GetBytes(resp);
                stdout.Write(BitConverter.GetBytes(respBytes.Length), 0, 4);
                stdout.Write(respBytes, 0, respBytes.Length);
                stdout.Flush();
            }
        }
        catch { }
    }
}
