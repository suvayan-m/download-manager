#nullable disable
#pragma warning disable SYSLIB0014
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using System.Xml.Serialization;

namespace AuroraDM
{
    public class DownloadEngine
    {
        public const string UserAgent = RequestSettings.DefaultUserAgent;

        public readonly object Sync = new object();
        public AppState State = new AppState();
        public QueueService Queues;
        public SiteLoginService SiteLogins;
        public QuotaService Quotas;
        public readonly ProgressHistory History = new ProgressHistory();
        public readonly ConcurrentQueue<string> CompletedIds = new ConcurrentQueue<string>();
        public string StatePath;
        public System.Net.CookieContainer Cookies = new System.Net.CookieContainer();

        private volatile bool quotaHit;
        private int quotaSignal;

        private Dictionary<string, TaskContext> active = new Dictionary<string, TaskContext>();
        private Dictionary<string, long> lastBytes = new Dictionary<string, long>();
        private Dictionary<string, long> lastTicks = new Dictionary<string, long>();

        public class TaskContext
        {
            public DownloadItem Item;
            public volatile bool Stop;
            public volatile bool Error;
            public string ErrorMessage;
            public List<HttpWebRequest> Requests = new List<HttpWebRequest>();
            public Thread Thread;
            public string TempDir;
            public int MaxConnections;
            public object SegLock = new object();
            public HashSet<int> Busy = new HashSet<int>();
            public HashSet<int> DoneSegments = new HashSet<int>();
        }

        public DownloadEngine(string statePath)
        {
            StatePath = statePath;
            Queues = new QueueService(this);
            SiteLogins = new SiteLoginService(this);
            Quotas = new QuotaService(this);
            Load();
            RebuildCookies();
        }

        // ---------- persistence ----------

        public void Load()
        {
            try
            {
                if (File.Exists(StatePath))
                {
                    using (FileStream fs = File.OpenRead(StatePath))
                    {
                        XmlSerializer xs = new XmlSerializer(typeof(AppState));
                        AppState loaded = (AppState)xs.Deserialize(fs);
                        if (loaded != null)
                        {
                            State = loaded;
                            if (State.Items == null) State.Items = new List<DownloadItem>();
                            foreach (DownloadItem it in State.Items)
                            {
                                if (it.Segments == null) it.Segments = new List<Segment>();
                                if (it.Status == "Downloading") it.Status = "Paused";
                            }
                        }
                    }
                }
            }
            catch
            {
                // A corrupt state file must not block startup.
            }
            QueueService.Normalize(State);
            SiteLoginService.Normalize(State);
            RequestSettings.Normalize(State);
            DownloadProperties.NormalizeState(State);
            ServerConnectionRules.NormalizeState(State);
            QuotaService.Normalize(State);
            PostDownload.NormalizeState(State);
            State.TempDir = (State.TempDir ?? "").Trim();
            State.ListFont = (State.ListFont ?? "").Trim();
            if (State.ListFontSize < 9 || State.ListFontSize > 24) State.ListFontSize = 13;
            State.CompleteSoundFile = (State.CompleteSoundFile ?? "").Trim();
            if (string.IsNullOrEmpty(State.TrayIconStyle)) State.TrayIconStyle = "3d";
            // defaults for new fields are fine
            if (State.Cookies == null) State.Cookies = new List<CookieEntry>();
            if (State.ListFontSize < 9 || State.ListFontSize > 24) State.ListFontSize = 13;
            foreach (DownloadItem it in State.Items) it.Referer = RequestSettings.NormalizeReferer(it.Referer);
            if (State.ScheduleLastStartTicks < 0) State.ScheduleLastStartTicks = 0;
            if (State.ScheduleLastStopTicks < 0) State.ScheduleLastStopTicks = 0;
        }

        public void Save()
        {
            try { SyncCookiesToState(); } catch { }
            try
            {
                string dir = Path.GetDirectoryName(StatePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                lock (Sync)
                {
                    QueueService.Normalize(State);
                    SiteLoginService.Normalize(State);
                    RequestSettings.Normalize(State);
                    DownloadProperties.NormalizeState(State);
                    ServerConnectionRules.NormalizeState(State);
                    QuotaService.Normalize(State);
                    PostDownload.NormalizeState(State);
                    foreach (DownloadItem it in State.Items) it.BytesDone = it.TotalDone();
                    AppState copy = new AppState();
                    copy.SpeedLimitKBps = State.SpeedLimitKBps;
                    copy.ClipboardMonitor = State.ClipboardMonitor;
                    copy.DefaultConnections = State.DefaultConnections;
                    copy.DefaultSaveDir = State.DefaultSaveDir;
                    copy.RememberLastSavePath = State.RememberLastSavePath;
                    copy.TempDir = (State.TempDir ?? "").Trim();
                    copy.StartDownloadsAutomatically = State.StartDownloadsAutomatically;
                    copy.ShowCompleteDialog = State.ShowCompleteDialog;
                    copy.IgnoreFileModification = State.IgnoreFileModification;
                    copy.ShowTipOfDay = State.ShowTipOfDay;
                    copy.TipIndex = State.TipIndex;
                    copy.LastTipDay = State.LastTipDay ?? "";
                    copy.Theme = State.Theme ?? "system";
                    copy.Accent = State.Accent ?? "system";
                    copy.SortColumn = string.IsNullOrEmpty(State.SortColumn) ? "Added" : State.SortColumn;
                    copy.SortAscending = State.SortAscending;
                    copy.ShowCategories = State.ShowCategories;
                    copy.ListFont = (State.ListFont ?? "").Trim();
                    copy.ListFontSize = State.ListFontSize >= 9 && State.ListFontSize <= 24 ? State.ListFontSize : 13;
                    copy.StartWithWindows = State.StartWithWindows;
                    copy.CompleteSoundFile = (State.CompleteSoundFile ?? "").Trim();
                    copy.TrayIconStyle = string.IsNullOrEmpty(State.TrayIconStyle) ? "3d" : State.TrayIconStyle;
                    copy.DropTargetEnabled = State.DropTargetEnabled;
                    copy.UseSpecialKeys = State.UseSpecialKeys;
                    copy.ShutdownAfterComplete = State.ShutdownAfterComplete;
                    copy.ShowStartDialog = State.ShowStartDialog;
                    copy.ShowProgressDialog = State.ShowProgressDialog;
                    copy.ConnectionType = State.ConnectionType ?? "LAN";
                    copy.SoundOnStart = State.SoundOnStart ?? "";
                    copy.SoundOnError = State.SoundOnError ?? "";
                    copy.FolderMusic = State.FolderMusic ?? "";
                    copy.FolderVideo = State.FolderVideo ?? "";
                    copy.FolderDocuments = State.FolderDocuments ?? "";
                    copy.FolderPrograms = State.FolderPrograms ?? "";
                    copy.FolderCompressed = State.FolderCompressed ?? "";
                    copy.FolderOther = State.FolderOther ?? "";
                    copy.FileTypes = State.FileTypes ?? "";
                    copy.FileTypeSites = State.FileTypeSites ?? "";
                    copy.FileTypeAddresses = State.FileTypeAddresses ?? "";
                    copy.SchedulerEnabled = State.SchedulerEnabled;
                    copy.ScheduleStart = State.ScheduleStart;
                    copy.ScheduleStartTime = State.ScheduleStartTime ?? "01:00";
                    copy.ScheduleStop = State.ScheduleStop;
                    copy.ScheduleStopTime = State.ScheduleStopTime ?? "06:00";
                    copy.ScheduleDays = string.IsNullOrEmpty(State.ScheduleDays) ? "1,2,3,4,5,6,7" : State.ScheduleDays;
                    copy.ScheduleStopAction = State.ScheduleStopAction ?? "Stop";
                    copy.ScheduleQueueId = State.ScheduleQueueId ?? "";
                    copy.ScheduleLastStartTicks = State.ScheduleLastStartTicks;
                    copy.ScheduleLastStopTicks = State.ScheduleLastStopTicks;
                    copy.Queues = new List<DownloadQueue>();
                    foreach (DownloadQueue q in State.Queues)
                    {
                        copy.Queues.Add(new DownloadQueue { Id = q.Id, Name = q.Name });
                    }
                    copy.SiteLogins = new List<SiteLogin>();
                    foreach (SiteLogin login in State.SiteLogins)
                    {
                        copy.SiteLogins.Add(new SiteLogin
                        {
                            Id = login.Id,
                            UrlPrefix = login.UrlPrefix,
                            User = login.User,
                            Password = login.Password,
                        });
                    }
                    copy.UseProxy = State.UseProxy;
                    copy.ProxyHost = State.ProxyHost ?? "";
                    copy.ProxyPort = State.ProxyPort > 0 && State.ProxyPort <= 65535 ? State.ProxyPort : 8080;
                    copy.ProxyUser = State.ProxyUser ?? "";
                    copy.ProxyPassword = State.ProxyPassword ?? "";
                    copy.ProxyBypassLocal = State.ProxyBypassLocal;
                    copy.UserAgent = State.UserAgent ?? RequestSettings.DefaultUserAgent;
                    copy.ConnectTimeoutSeconds = State.ConnectTimeoutSeconds;
                    copy.ReadTimeoutSeconds = State.ReadTimeoutSeconds;
                    copy.ProxyExceptions = State.ProxyExceptions ?? "";
                    copy.ServerConnectionExceptions = State.ServerConnectionExceptions ?? "";
                    copy.QuotaEnabled = State.QuotaEnabled;
                    copy.QuotaMB = State.QuotaMB;
                    copy.QuotaHours = State.QuotaHours;
                    copy.QuotaWindowTicks = State.QuotaWindowTicks;
                    copy.QuotaUsedBytes = State.QuotaUsedBytes;
                    copy.QuotaPausedIds = new List<string>(State.QuotaPausedIds);
                    copy.AntivirusProgram = State.AntivirusProgram ?? "";
                    copy.Cookies = new List<CookieEntry>(State.Cookies ?? new List<CookieEntry>());
                    copy.Items = new List<DownloadItem>(State.Items);
                    string tmp = StatePath + ".tmp";
                    using (FileStream fs = File.Create(tmp))
                    {
                        XmlSerializer xs = new XmlSerializer(typeof(AppState));
                        xs.Serialize(fs, copy);
                    }
                    if (File.Exists(StatePath)) File.Delete(StatePath);
                    File.Move(tmp, StatePath);
                }
            }
            catch
            {
                // Persistence errors are ignored (for example if the file is locked).
            }
        }

        // ---------- cookies ----------

        public void RebuildCookies()
        {
            Cookies = new System.Net.CookieContainer();
            lock (Sync)
            {
                if (State.Cookies == null) State.Cookies = new List<CookieEntry>();
                foreach (CookieEntry ce in State.Cookies)
                {
                    try
                    {
                        System.Net.Cookie c = new System.Net.Cookie(ce.Name, ce.Value, string.IsNullOrEmpty(ce.Path) ? "/" : ce.Path, ce.Host);
                        if (ce.ExpiresTicks > 0) c.Expires = new DateTime(ce.ExpiresTicks);
                        c.Secure = ce.Secure;
                        Cookies.Add(c);
                    }
                    catch { }
                }
            }
        }

        // Copy cookies from the in-memory container back to State for persistence.
        public void SyncCookiesToState()
        {
            // Best effort: collect from the container for hosts we know about.
            HashSet<string> hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            lock (Sync)
            {
                foreach (DownloadItem it in State.Items)
                {
                    try { hosts.Add(new Uri(it.Url).Host); } catch { }
                }
                foreach (SiteLogin sl in State.SiteLogins)
                {
                    try
                    {
                        Uri u = new Uri(sl.UrlPrefix);
                        hosts.Add(u.Host);
                    }
                    catch { }
                }
            }
            List<CookieEntry> list = new List<CookieEntry>();
            foreach (string host in hosts)
            {
                try
                {
                    Uri u = new Uri("http://" + host + "/");
                    System.Net.CookieCollection cc = Cookies.GetCookies(u);
                    foreach (System.Net.Cookie c in cc)
                    {
                        list.Add(new CookieEntry
                        {
                            Host = c.Domain.TrimStart('.'),
                            Name = c.Name,
                            Value = c.Value,
                            Path = string.IsNullOrEmpty(c.Path) ? "/" : c.Path,
                            ExpiresTicks = c.Expires == DateTime.MinValue ? 0 : c.Expires.Ticks,
                            Secure = c.Secure,
                        });
                    }
                }
                catch { }
            }
            lock (Sync)
            {
                State.Cookies = list;
            }
        }

        // ---------- helpers ----------

        // Part folder: <TempDir>\AuroraDM\<id> when a temporary folder is set,
        // otherwise <save folder>\.aurora-temp\<id>.
        public string TempDirFor(DownloadItem item)
        {
            string root = (State.TempDir ?? "").Trim();
            if (root.Length > 0) return Path.Combine(Path.Combine(root, "AuroraDM"), item.Id);
            return Path.Combine(Path.Combine(item.SaveDir, ".aurora-temp"), item.Id);
        }

        private static string CategoryFolderFor(AppState state, string fileName, string saveDir, string defaultDir)
        {
            if (state == null) return "";
            string ext = Path.GetExtension(fileName ?? "").TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) return "";
            string folder = "";
            HashSet<string> music = new HashSet<string> { "mp3", "wav", "flac", "aac", "ogg", "m4a", "wma" };
            HashSet<string> video = new HashSet<string> { "mp4", "avi", "mkv", "mov", "wmv", "flv", "webm" };
            HashSet<string> docs = new HashSet<string> { "pdf", "doc", "docx", "txt", "rtf", "xls", "xlsx", "ppt", "pptx" };
            HashSet<string> progs = new HashSet<string> { "exe", "msi", "dll", "bat", "cmd" };
            HashSet<string> comp = new HashSet<string> { "zip", "rar", "7z", "tar", "gz", "bz2" };
            if (music.Contains(ext)) folder = state.FolderMusic;
            else if (video.Contains(ext)) folder = state.FolderVideo;
            else if (docs.Contains(ext)) folder = state.FolderDocuments;
            else if (progs.Contains(ext)) folder = state.FolderPrograms;
            else if (comp.Contains(ext)) folder = state.FolderCompressed;
            else folder = state.FolderOther;
            folder = (folder ?? "").Trim();
            if (folder.Length == 0) return "";
            // Only override when the caller used the default folder.
            bool isDefault = string.IsNullOrEmpty(saveDir) ||
                string.Equals(saveDir, defaultDir, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(saveDir, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), StringComparison.OrdinalIgnoreCase);
            if (!isDefault) return "";
            return folder;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 0) return "?";
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024.0; i++; }
            if (i == 0) return ((long)v) + " B";
            return v.ToString("0.0") + " " + u[i];
        }

        public static string FormatSpeed(long bps)
        {
            return FormatSize(bps) + "/s";
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "download.bin";
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            if (name.Length == 0) return "download.bin";
            return name;
        }

        private static string UniqueName(string dir, string name, List<DownloadItem> items, string selfId)
        {
            string baseName = Path.GetFileNameWithoutExtension(name);
            string ext = Path.GetExtension(name);
            string candidate = name;
            int n = 1;
            while (true)
            {
                bool clash = File.Exists(Path.Combine(dir, candidate));
                if (!clash && items != null)
                {
                    foreach (DownloadItem it in items)
                    {
                        if (it.Id != selfId && it.Status != "Completed" &&
                            string.Equals(it.SaveDir, dir, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(it.FileName, candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            clash = true;
                            break;
                        }
                    }
                }
                if (!clash) return candidate;
                candidate = baseName + " (" + n + ")" + ext;
                n++;
            }
        }

        private static string NameFromUrl(string url)
        {
            try
            {
                Uri u = new Uri(url);
                string path = u.AbsolutePath;
                int slash = path.LastIndexOf('/');
                string name = slash >= 0 ? path.Substring(slash + 1) : path;
                name = Uri.UnescapeDataString(name);
                return SanitizeFileName(name);
            }
            catch
            {
                return "download.bin";
            }
        }

        private static string NameFromDisposition(string cd, string url)
        {
            if (string.IsNullOrEmpty(cd)) return NameFromUrl(url);
            try
            {
                string[] parts = cd.Split(';');
                for (int i = 0; i < parts.Length; i++)
                {
                    string p = parts[i].Trim();
                    if (p.StartsWith("filename*=", StringComparison.OrdinalIgnoreCase))
                    {
                        string v = p.Substring(10).Trim().Trim('"');
                        int idx = v.IndexOf("''");
                        if (idx >= 0) v = v.Substring(idx + 2);
                        return SanitizeFileName(Uri.UnescapeDataString(v));
                    }
                }
                for (int i = 0; i < parts.Length; i++)
                {
                    string p = parts[i].Trim();
                    if (p.StartsWith("filename=", StringComparison.OrdinalIgnoreCase))
                    {
                        string v = p.Substring(9).Trim().Trim('"');
                        return SanitizeFileName(v);
                    }
                }
            }
            catch { }
            return NameFromUrl(url);
        }

        // ---------- public operations ----------

        public DownloadItem AddDownload(string url, string saveDir, string fileName, bool startNow, int maxConnections, string queueId = null, string referer = null, string mirrors = null)
        {
            url = (url ?? "").Trim();
            if (url.Length == 0) return null;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase)) return null;

            if (string.IsNullOrEmpty(saveDir))
                saveDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            // Save to category folders: pick a folder by file extension when the caller
            // used the default folder.
            string categoryFolder = CategoryFolderFor(State, fileName, saveDir, State.DefaultSaveDir);
            if (!string.IsNullOrEmpty(categoryFolder)) saveDir = categoryFolder;

            DownloadItem item = new DownloadItem();
            item.Id = Guid.NewGuid().ToString("N");
            item.Url = url;
            item.SaveDir = saveDir;
            item.FileName = fileName == null ? "" : SanitizeFileName(fileName);
            if (item.FileName == "download.bin" && string.IsNullOrEmpty(fileName)) item.FileName = "";
            item.Status = "Queued";
            item.AddedTicks = DateTime.Now.Ticks;
            item.Referer = RequestSettings.NormalizeReferer(referer);
            item.Mirrors = (mirrors ?? "").Trim();
            item.MaxConnections = Math.Max(1, Math.Min(16, maxConnections <= 0 ? State.DefaultConnections : maxConnections));

            lock (Sync)
            {
                if (item.FileName.Length == 0) item.FileName = NameFromUrl(url);
                item.QueueId = QueueService.ResolveQueueIdLocked(State, queueId);
                State.Items.Add(item);
            }
            if (startNow) StartItem(item);
            else Save();
            return item;
        }

        public void StartItem(DownloadItem item)
        {
            if (item == null) return;
            Quotas.ResetWindowIfExpired(DateTime.Now);
            bool blockedByQuota = false;
            lock (Sync)
            {
                if (item.Status != "Completed" && item.Status != "Downloading" && QuotaService.ReachedLocked(State))
                {
                    item.Status = "Queued";
                    if (!State.QuotaPausedIds.Contains(item.Id)) State.QuotaPausedIds.Add(item.Id);
                    blockedByQuota = true;
                }
            }
            if (blockedByQuota)
            {
                Save();
                return;
            }
            TaskContext ex = null;
            lock (Sync)
            {
                active.TryGetValue(item.Id, out ex);
            }
            if (ex != null)
            {
                if (!ex.Stop) return;
                try { ex.Thread.Join(6000); } catch { }
            }
            lock (Sync)
            {
                if (item.Status == "Completed" || item.Status == "Downloading") return;
                TaskContext stale;
                if (active.TryGetValue(item.Id, out stale)) return;
                item.Status = "Downloading";
                item.Error = null;
                item.LastTryTicks = DateTime.Now.Ticks;
                TaskContext ctx = new TaskContext();
                ctx.Item = item;
                ctx.TempDir = TempDirFor(item);
                ctx.MaxConnections = ServerConnectionRules.Apply(State.ServerConnectionExceptions, item.Url, item.MaxConnections);
                active[item.Id] = ctx;
                Thread t = new Thread(delegate() { RunItem(ctx); });
                t.IsBackground = true;
                ctx.Thread = t;
                t.Start();
            }
            Save();
            try { PlaySound(State.SoundOnStart); } catch { }
        }

        public void PauseItem(DownloadItem item)
        {
            if (item == null) return;
            TaskContext ctx;
            lock (Sync)
            {
                if (!active.TryGetValue(item.Id, out ctx))
                {
                    if (item.Status == "Queued" || item.Status == "Downloading")
                    {
                        item.Status = "Paused";
                    }
                    Save();
                    return;
                }
                ctx.Stop = true;
            }
            AbortRequests(ctx);
        }

        public void PauseAll()
        {
            List<DownloadItem> snapshot = SnapshotItems();
            foreach (DownloadItem it in snapshot)
            {
                if (it.Status == "Downloading" || it.Status == "Queued") PauseItem(it);
            }
        }

        public void StartQueued()
        {
            List<DownloadItem> snapshot = SnapshotItems();
            foreach (DownloadItem it in snapshot)
            {
                if (it.Status == "Queued") StartItem(it);
            }
        }

        public List<DownloadItem> SnapshotItems()
        {
            lock (Sync)
            {
                return new List<DownloadItem>(State.Items);
            }
        }

        public DownloadItem FindItem(string id)
        {
            lock (Sync)
            {
                foreach (DownloadItem it in State.Items)
                {
                    if (it.Id == id) return it;
                }
            }
            return null;
        }

        // Set the description of a download. Returns true when the text changed.
        public bool SetDescription(DownloadItem item, string description)
        {
            if (item == null) return false;
            string d = DownloadProperties.NormalizeDescription(description);
            lock (Sync)
            {
                if (string.Equals(item.Description ?? "", d, StringComparison.Ordinal)) return false;
                item.Description = d;
            }
            Save();
            return true;
        }

        // Clear the parts of a failed or completed download and start it again.
        public void RestartItem(DownloadItem item)
        {
            if (item == null) return;
            TaskContext ctx;
            lock (Sync) { active.TryGetValue(item.Id, out ctx); }
            if (ctx != null) return;
            lock (Sync)
            {
                item.Status = "Queued";
                item.Error = null;
                item.SpeedBps = 0;
                item.BytesDone = 0;
                item.CompletedTicks = 0;
                item.Segments.Clear();
            }
            History.Clear(item.Id);
            try
            {
                string dir = TempDirFor(item);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch { }
            StartItem(item);
        }

        private void AbortRequests(TaskContext ctx)
        {
            lock (ctx.Requests)
            {
                foreach (HttpWebRequest r in ctx.Requests)
                {
                    try { r.Abort(); } catch { }
                }
            }
        }

        public void RemoveItem(DownloadItem item)
        {
            if (item == null) return;
            TaskContext ctx;
            lock (Sync) { active.TryGetValue(item.Id, out ctx); }
            if (ctx != null)
            {
                ctx.Stop = true;
                AbortRequests(ctx);
                try { ctx.Thread.Join(6000); } catch { }
            }
            lock (Sync) { State.Items.Remove(item); }
            History.Clear(item.Id);
            try
            {
                string dir = TempDirFor(item);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            catch { }
            Save();
        }

        public void DeleteCompleted()
        {
            List<DownloadItem> snapshot = SnapshotItems();
            bool changed = false;
            lock (Sync)
            {
                for (int i = State.Items.Count - 1; i >= 0; i--)
                {
                    if (State.Items[i].Status == "Completed")
                    {
                        History.Clear(State.Items[i].Id);
                        State.Items.RemoveAt(i);
                        changed = true;
                    }
                }
            }
            if (changed) Save();
        }

        public void SampleSpeeds()
        {
            long now = DateTime.Now.Ticks;
            List<DownloadItem> snapshot = SnapshotItems();
            foreach (DownloadItem it in snapshot)
            {
                long done = it.TotalDone();
                if (it.Status == "Downloading") History.Record(it.Id, now, done, false);
                long pb, pt;
                if (lastBytes.TryGetValue(it.Id, out pb) && lastTicks.TryGetValue(it.Id, out pt))
                {
                    double dt = (now - pt) / 10000000.0;
                    if (dt > 0.05 && it.Status == "Downloading")
                        it.SpeedBps = (long)Math.Max(0, (done - pb) / dt);
                    else if (it.Status != "Downloading") it.SpeedBps = 0;
                }
                lastBytes[it.Id] = done;
                lastTicks[it.Id] = now;
            }
        }

        // ---------- worker ----------

        private void RunFtpItem(TaskContext ctx)
        {
            DownloadItem item = ctx.Item;
            try
            {
                lock (Sync) { active[item.Id] = ctx; }
                item.Status = "Downloading";
                item.LastTryTicks = DateTime.Now.Ticks;
                Save();

                string path = Path.Combine(item.SaveDir, item.FileName);
                if (string.IsNullOrEmpty(item.FileName)) item.FileName = NameFromUrl(item.Url);
                path = Path.Combine(item.SaveDir, item.FileName);
                Directory.CreateDirectory(item.SaveDir);

                FtpWebRequest req = (FtpWebRequest)WebRequest.Create(item.Url);
                req.Method = WebRequestMethods.Ftp.DownloadFile;
                req.UseBinary = true;
                req.UsePassive = true;
                req.KeepAlive = false;
                IWebProxy proxy = BuildProxy();
                if (proxy != null) req.Proxy = proxy;
                // Site login credentials if available.
                NetworkCredential cred = null;
                lock (Sync) { cred = SiteLoginService.FindCredentialLocked(State, item.Url); }
                if (cred != null) req.Credentials = cred;

                using (FtpWebResponse resp = (FtpWebResponse)req.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    byte[] buf = new byte[65536];
                    int n;
                    long done = 0;
                    while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (ctx.Stop) break;
                        fs.Write(buf, 0, n);
                        done += n;
                        item.BytesDone = done;
                        item.FileSize = Math.Max(item.FileSize, done);
                        item.SpeedBps = 0;
                    }
                }

                lock (Sync) { active.Remove(item.Id); }
                if (ctx.Stop) { FinishPaused(ctx); return; }
                item.Status = "Completed";
                item.CompletedTicks = DateTime.Now.Ticks;
                item.BytesDone = new FileInfo(path).Length;
                item.FileSize = item.BytesDone;
                item.SpeedBps = 0;
                CompletedIds.Enqueue(item.Id);
                Save();
                RunPostDownloadProgram(item);
                if (State.ShutdownAfterComplete)
                {
                    try { Process.Start(new ProcessStartInfo("shutdown", "/s /t 30") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
                }
            }
            catch (Exception ex)
            {
                lock (Sync) { active.Remove(item.Id); }
                item.Status = "Error";
                item.Error = ex.Message;
                Save();
                try { PlaySound(State.SoundOnError); } catch { }
            }
        }

        private bool TryAdvanceMirror(DownloadItem item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Mirrors)) return false;
            string[] lines = item.Mirrors.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            while (item.MirrorIndex < lines.Length)
            {
                string next = lines[item.MirrorIndex].Trim();
                item.MirrorIndex++;
                if (next.Length == 0) continue;
                if (!next.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !next.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    !next.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(next, item.Url, StringComparison.OrdinalIgnoreCase)) continue;
                try { if (Directory.Exists(TempDirFor(item))) Directory.Delete(TempDirFor(item), true); } catch { }
                item.Url = next;
                item.MetaResolved = false;
                item.RangeSupported = false;
                item.FileSize = 0;
                item.ETag = "";
                item.LastModified = "";
                item.Segments = new List<Segment>();
                item.BytesDone = 0;
                item.Error = "";
                return true;
            }
            return false;
        }

        private void RunItem(TaskContext ctx)
        {
            DownloadItem item = ctx.Item;
            if ((item.Url ?? "").StartsWith("ftp://", StringComparison.OrdinalIgnoreCase))
            {
                RunFtpItem(ctx);
                return;
            }
            try
            {
                if (!item.MetaResolved)
                {
                    ResolveMeta(item);
                    lock (Sync)
                    {
                        item.MetaResolved = true;
                        item.FileName = UniqueName(item.SaveDir, item.FileName, State.Items, item.Id);
                    }
                    Save();
                }
                else if (item.FileSize > 0 || item.Segments.Count > 0)
                {
                    // Freshness check before resuming: test the URL and detect a changed server file.
                    CheckFileInfoBeforeResume(item, ctx);
                    if (ctx.Error)
                    {
                        if (TryAdvanceMirror(item))
                        {
                            ctx.Error = false;
                            ctx.ErrorMessage = null;
                            item.Status = "Downloading";
                            Save();
                            RunItem(ctx);
                            return;
                        }
                        lock (Sync) { active.Remove(item.Id); }
                        item.Status = "Error";
                        item.Error = ctx.ErrorMessage ?? "URL check failed";
                        Save();
                        return;
                    }
                }
                if (ctx.Stop) { FinishPaused(ctx); return; }

                EnsureSegments(ctx);
                Save();

                int total = item.Segments.Count;
                int workerCount = item.RangeSupported
                    ? Math.Min(Math.Max(1, ctx.MaxConnections), Math.Max(1, total))
                    : 1;
                if (workerCount > total) workerCount = Math.Max(1, total);

                List<Thread> workers = new List<Thread>();
                for (int w = 0; w < workerCount; w++)
                {
                    int workerId = w;
                    Thread t = new Thread(delegate() { WorkerLoop(ctx, workerId, workerCount); });
                    t.IsBackground = true;
                    workers.Add(t);
                }
                for (int i = 0; i < workers.Count; i++) workers[i].Start();
                for (int i = 0; i < workers.Count; i++)
                {
                    try { workers[i].Join(); } catch { }
                }

                lock (Sync) { active.Remove(item.Id); }

                if (ctx.Error)
                {
                    if (TryAdvanceMirror(item))
                    {
                        ctx.Error = false;
                        ctx.ErrorMessage = null;
                        item.Status = "Downloading";
                        Save();
                        RunItem(ctx);
                        return;
                    }
                    item.Status = "Error";
                    item.Error = ctx.ErrorMessage ?? "Download failed";
                    Save();
                    try { PlaySound(State.SoundOnError); } catch { }
                    return;
                }
                if (ctx.Stop || quotaHit) { FinishPaused(ctx, quotaHit); return; }

                // Non-range download: the true length is now known.
                if (!item.RangeSupported && item.Segments.Count == 1)
                {
                    item.FileSize = item.Segments[0].Done;
                }

                bool allDone = true;
                for (int i = 0; i < item.Segments.Count; i++)
                {
                    Segment s = item.Segments[i];
                    if (s.End >= s.Start)
                    {
                        if (s.Done < (s.End - s.Start + 1)) allDone = false;
                    }
                }
                if (!allDone)
                {
                    if (TryAdvanceMirror(item))
                    {
                        ctx.Error = false;
                        ctx.ErrorMessage = null;
                        item.Status = "Downloading";
                        Save();
                        RunItem(ctx);
                        return;
                    }
                    item.Status = "Error";
                    item.Error = "Not all segments completed";
                    Save();
                    return;
                }

                MergeParts(ctx);
                item.Status = "Completed";
                item.CompletedTicks = DateTime.Now.Ticks;
                item.BytesDone = item.TotalDone();
                item.SpeedBps = 0;
                History.Record(item.Id, item.CompletedTicks, item.BytesDone, true);
                CompletedIds.Enqueue(item.Id);
                try { if (Directory.Exists(ctx.TempDir)) Directory.Delete(ctx.TempDir, true); } catch { }
                Save();
                RunPostDownloadProgram(item);
                if (State.ShutdownAfterComplete)
                {
                    try { Process.Start(new ProcessStartInfo("shutdown", "/s /t 30") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
                }
            }
            catch (Exception ex)
            {
                DownloadItem mi = ctx.Item;
                if (TryAdvanceMirror(mi))
                {
                    ctx.Error = false;
                    ctx.ErrorMessage = null;
                    mi.Status = "Downloading";
                    Save();
                    RunItem(ctx);
                    return;
                }
                lock (Sync) { active.Remove(ctx.Item.Id); }
                ctx.Item.Status = "Error";
                ctx.Item.Error = ex.Message;
                Save();
                try { PlaySound(State.SoundOnError); } catch { }
            }
        }

        private void FinishPaused(TaskContext ctx, bool byQuota = false)
        {
            lock (Sync)
            {
                active.Remove(ctx.Item.Id);
                if (byQuota && !State.QuotaPausedIds.Contains(ctx.Item.Id)) State.QuotaPausedIds.Add(ctx.Item.Id);
            }
            ctx.Item.Status = "Paused";
            ctx.Item.SpeedBps = 0;
            Save();
        }

        public bool TakeQuotaSignal() => Interlocked.Exchange(ref quotaSignal, 0) == 1;

        public void ClearQuotaHit() { quotaHit = false; }

        // Run the user's post-download program with the finished file path as the argument.
        private void PlaySound(string file)
        {
            file = (file ?? "").Trim();
            if (file.Length == 0 || !File.Exists(file)) return;
            try
            {
                Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"(New-Object Media.SoundPlayer '" + file.Replace("'", "''") + "').PlaySync()\"") { UseShellExecute = false, CreateNoWindow = true });
            }
            catch { }
        }

        private void RunPostDownloadProgram(DownloadItem item)
        {
            string program;
            lock (Sync) { program = PostDownload.NormalizeProgram(State.AntivirusProgram); }
            if (program.Length == 0 || item == null) return;
            try
            {
                string path = Path.Combine(item.SaveDir ?? "", item.FileName ?? "");
                if (!File.Exists(program) || !File.Exists(path)) return;
                ProcessStartInfo psi = new ProcessStartInfo(program, "\"" + path + "\"") { UseShellExecute = true };
                Process.Start(psi);
            }
            catch { }
        }

        private IWebProxy BuildProxy()
        {
            AppState s = State;
            if (s == null || !s.UseProxy) return null;
            string host = (s.ProxyHost ?? "").Trim();
            if (host.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) host = host.Substring(7);
            else if (host.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) host = host.Substring(8);
            host = host.Trim().TrimEnd('/');
            if (host.Length == 0) return null;
            int port = s.ProxyPort > 0 && s.ProxyPort <= 65535 ? s.ProxyPort : 8080;
            Uri uri = new Uri("http://" + host + ":" + port);
            WebProxy proxy = new WebProxy(uri);
            proxy.BypassProxyOnLocal = s.ProxyBypassLocal;
            string user = s.ProxyUser ?? "";
            string pass = s.ProxyPassword ?? "";
            if (user.Length > 0 || pass.Length > 0)
                proxy.Credentials = new NetworkCredential(user, pass);
            string[] exceptions = RequestSettings.ParseProxyExceptions(s.ProxyExceptions);
            if (exceptions.Length > 0) return new ExceptionBypassProxy(proxy, exceptions);
            return proxy;
        }

        private HttpWebRequest CreateRequest(string url, string referer)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = RequestSettings.ResolveUserAgent(State.UserAgent);
            string refUrl = RequestSettings.NormalizeReferer(referer);
            if (refUrl.Length > 0)
            {
                try { req.Referer = refUrl; } catch { }
            }
            req.CookieContainer = Cookies;
            req.AllowAutoRedirect = true;
            req.Timeout = RequestSettings.ConnectTimeoutMs(State);
            req.ReadWriteTimeout = RequestSettings.ReadTimeoutMs(State);
            IWebProxy proxy = BuildProxy();
            if (proxy != null) req.Proxy = proxy;
            NetworkCredential siteLogin;
            lock (Sync) { siteLogin = SiteLoginService.FindCredentialLocked(State, url); }
            if (siteLogin != null) req.Credentials = siteLogin;
            return req;
        }

        private static long TotalFromContentRange(string cr)
        {
            if (string.IsNullOrEmpty(cr)) return -1;
            int slash = cr.LastIndexOf('/');
            if (slash < 0) return -1;
            string tail = cr.Substring(slash + 1).Trim();
            long parsed;
            return long.TryParse(tail, out parsed) ? parsed : -1;
        }

        private static void RememberValidators(DownloadItem item, HttpWebResponse resp, string currentUrl)
        {
            item.ETag = resp.Headers["ETag"] ?? "";
            item.LastModified = resp.Headers["Last-Modified"] ?? "";
            if (resp.ResponseUri != null && !string.IsNullOrEmpty(resp.ResponseUri.AbsoluteUri))
            {
                string finalUrl = resp.ResponseUri.AbsoluteUri;
                if (!string.Equals(finalUrl, currentUrl, StringComparison.OrdinalIgnoreCase)) item.Url = finalUrl;
            }
        }

        private void ResolveMeta(DownloadItem item)
        {
            HttpWebRequest req = CreateRequest(item.Url, item.Referer);
            req.AddRange(0, 0);

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            {
                if (resp.StatusCode == HttpStatusCode.PartialContent)
                {
                    long total = TotalFromContentRange(resp.Headers["Content-Range"]);
                    item.FileSize = total;
                    item.RangeSupported = total > 0;
                }
                else
                {
                    item.FileSize = resp.ContentLength;
                    item.RangeSupported = false;
                }
                RememberValidators(item, resp, item.Url);

                if (string.IsNullOrEmpty(item.FileName))
                {
                    string cd = resp.Headers["Content-Disposition"];
                    item.FileName = NameFromDisposition(cd, item.Url);
                }
            }
        }

        // Test the URL and compare ETag / Last-Modified / size before resuming. When the
        // server file changed and the user did not ignore file times, the old parts are
        // dropped and the download starts again from 0.
        private void CheckFileInfoBeforeResume(DownloadItem item, TaskContext ctx)
        {
            bool ignore;
            lock (Sync) { ignore = State.IgnoreFileModification; }
            HttpWebRequest req = CreateRequest(item.Url, item.Referer);
            req.AddRange(0, 0);
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    long total;
                    bool range;
                    if (resp.StatusCode == HttpStatusCode.PartialContent)
                    {
                        total = TotalFromContentRange(resp.Headers["Content-Range"]);
                        range = total > 0;
                    }
                    else
                    {
                        total = resp.ContentLength;
                        range = false;
                    }
                    string etag = resp.Headers["ETag"] ?? "";
                    string lastMod = resp.Headers["Last-Modified"] ?? "";
                    string finalUrl = resp.ResponseUri != null ? resp.ResponseUri.AbsoluteUri : "";
                    lock (Sync)
                    {
                        if (!string.IsNullOrEmpty(finalUrl) && !string.Equals(finalUrl, item.Url, StringComparison.OrdinalIgnoreCase))
                            item.Url = finalUrl;
                        bool metaChanged = false;
                        if (!string.IsNullOrEmpty(item.ETag) && !string.Equals(item.ETag, etag, StringComparison.Ordinal)) metaChanged = true;
                        if (!string.IsNullOrEmpty(item.LastModified) && !string.Equals(item.LastModified, lastMod, StringComparison.Ordinal)) metaChanged = true;
                        if (item.FileSize > 0 && total > 0 && item.FileSize != total) metaChanged = true;
                        if (metaChanged && !ignore)
                        {
                            item.Segments.Clear();
                            item.BytesDone = 0;
                            item.SpeedBps = 0;
                            item.CompletedTicks = 0;
                            try { if (Directory.Exists(ctx.TempDir)) Directory.Delete(ctx.TempDir, true); } catch { }
                        }
                        if (total > 0) item.FileSize = total;
                        if (range) item.RangeSupported = true;
                        item.ETag = etag;
                        item.LastModified = lastMod;
                    }
                }
            }
            catch (Exception ex)
            {
                ctx.ErrorMessage = "URL check failed: " + ex.Message;
                ctx.Error = true;
            }
        }

        // Manual URL check (Downloads > Check URL). Updates metadata and returns a message.
        public string CheckUrl(DownloadItem item)
        {
            if (item == null) return "Select a download first.";
            try
            {
                HttpWebRequest req = CreateRequest(item.Url, item.Referer);
                req.AddRange(0, 0);
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    long total;
                    bool range;
                    if (resp.StatusCode == HttpStatusCode.PartialContent)
                    {
                        total = TotalFromContentRange(resp.Headers["Content-Range"]);
                        range = total > 0;
                    }
                    else
                    {
                        total = resp.ContentLength;
                        range = false;
                    }
                    string etag = resp.Headers["ETag"] ?? "";
                    string lastMod = resp.Headers["Last-Modified"] ?? "";
                    string finalUrl = resp.ResponseUri != null ? resp.ResponseUri.AbsoluteUri : "";
                    string result;
                    lock (Sync)
                    {
                        bool hadInfo = !string.IsNullOrEmpty(item.ETag) || !string.IsNullOrEmpty(item.LastModified) || item.FileSize > 0;
                        bool fileChanged = false;
                        if (!string.IsNullOrEmpty(finalUrl) && !string.Equals(finalUrl, item.Url, StringComparison.OrdinalIgnoreCase))
                            item.Url = finalUrl;
                        if (!string.IsNullOrEmpty(item.ETag) && !string.Equals(item.ETag, etag, StringComparison.Ordinal)) fileChanged = true;
                        if (!string.IsNullOrEmpty(item.LastModified) && !string.Equals(item.LastModified, lastMod, StringComparison.Ordinal)) fileChanged = true;
                        if (item.FileSize > 0 && total > 0 && item.FileSize != total) fileChanged = true;
                        if (total > 0) item.FileSize = total;
                        if (range) item.RangeSupported = true;
                        item.ETag = etag;
                        item.LastModified = lastMod;
                        if (string.IsNullOrEmpty(item.FileName))
                            item.FileName = NameFromDisposition(resp.Headers["Content-Disposition"], item.Url);
                        if (!hadInfo)
                            result = "URL check OK. File size: " + (total > 0 ? total + " bytes" : "unknown") + ". Range support: " + (range && total > 0 ? "yes" : "no") + ".";
                        else if (fileChanged)
                            result = "URL check OK. The file changed on the server; the download starts again from 0 when resumed.";
                        else
                            result = "URL check OK. The file on the server did not change.";
                    }
                    Save();
                    return result;
                }
            }
            catch (Exception ex)
            {
                return "URL check failed: " + ex.Message;
            }
        }

        private void EnsureSegments(TaskContext ctx)
        {
            DownloadItem item = ctx.Item;
            if (!Directory.Exists(ctx.TempDir)) Directory.CreateDirectory(ctx.TempDir);

            if (item.Segments.Count == 0)
            {
                if (item.RangeSupported && item.FileSize > 131072)
                {
                    int n = Math.Min(Math.Max(1, ctx.MaxConnections), (int)Math.Min(16, item.FileSize / 262144));
                    if (n < 1) n = 1;
                    long segSize = (item.FileSize + n - 1) / n;
                    for (int i = 0; i < n; i++)
                    {
                        long start = (long)i * segSize;
                        if (start >= item.FileSize) break;
                        long end = Math.Min(item.FileSize - 1, start + segSize - 1);
                        Segment s = new Segment();
                        s.Start = start;
                        s.End = end;
                        s.Done = 0;
                        s.PartFile = "part_" + i + ".bin";
                        item.Segments.Add(s);
                    }
                }
                if (item.Segments.Count == 0)
                {
                    Segment s = new Segment();
                    s.Start = 0;
                    s.End = (item.FileSize > 0 ? item.FileSize - 1 : -1);
                    s.Done = 0;
                    s.PartFile = "part_0.bin";
                    item.Segments.Add(s);
                    item.MaxConnections = 1;
                    ctx.MaxConnections = 1;
                }
            }

            foreach (Segment s in item.Segments)
            {
                string path = Path.Combine(ctx.TempDir, s.PartFile);
                if (!File.Exists(path))
                {
                    using (File.Create(path)) { }
                    s.Done = 0;
                }
                else
                {
                    long len = new FileInfo(path).Length;
                    if (len < s.Done) s.Done = len;
                    if (len > s.Done)
                    {
                        try
                        {
                            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Write))
                            {
                                fs.SetLength(s.Done);
                            }
                        }
                        catch { }
                    }
                }
            }
        }

        private int ClaimSegment(TaskContext ctx)
        {
            lock (ctx.SegLock)
            {
                DownloadItem item = ctx.Item;
                for (int i = 0; i < item.Segments.Count; i++)
                {
                    if (ctx.Busy.Contains(i)) continue;
                    if (ctx.DoneSegments.Contains(i)) continue;
                    Segment s = item.Segments[i];
                    long total = s.End >= s.Start ? (s.End - s.Start + 1) : long.MaxValue;
                    if (s.Done >= total) { ctx.DoneSegments.Add(i); continue; }
                    ctx.Busy.Add(i);
                    return i;
                }
                return -1;
            }
        }

        private void ReleaseSegment(TaskContext ctx, int idx)
        {
            lock (ctx.SegLock) { ctx.Busy.Remove(idx); }
        }

        // Split the largest remaining segment in two so a free connection can help.
        private bool TrySplitLargest(TaskContext ctx)
        {
            lock (ctx.SegLock)
            {
                DownloadItem item = ctx.Item;
                if (!item.RangeSupported) return false;
                int best = -1; long bestRem = 0;
                for (int i = 0; i < item.Segments.Count; i++)
                {
                    Segment s = item.Segments[i];
                    if (s.End < s.Start) continue;
                    long total = s.End - s.Start + 1;
                    long remaining = total - s.Done;
                    if (remaining > bestRem && remaining > 131072)
                    {
                        bestRem = remaining; best = i;
                    }
                }
                if (best < 0) return false;
                Segment seg = item.Segments[best];
                long startRem = seg.Start + seg.Done;
                long endRem = seg.End;
                if (endRem - startRem < 131072) return false;
                long mid = startRem + (endRem - startRem) / 2;
                Segment ns = new Segment();
                ns.Start = mid + 1;
                ns.End = endRem;
                ns.Done = 0;
                ns.PartFile = "part_" + item.Segments.Count + ".bin";
                string path = Path.Combine(ctx.TempDir, ns.PartFile);
                try { using (File.Create(path)) { } } catch { }
                seg.End = mid;
                item.Segments.Add(ns);
                return true;
            }
        }

        private void WorkerLoop(TaskContext ctx, int workerId, int workerCount)
        {
            while (true)
            {
                if (ctx.Stop || ctx.Error || quotaHit) return;
                int idx = ClaimSegment(ctx);
                if (idx >= 0)
                {
                    DownloadSegment(ctx, idx);
                    ReleaseSegment(ctx, idx);
                    if (ctx.Stop || ctx.Error || quotaHit) return;
                    continue;
                }
                if (TrySplitLargest(ctx)) continue;
                return;
            }
        }

        private void DownloadSegment(TaskContext ctx, int idx)
        {
            DownloadItem item = ctx.Item;
            Segment seg = item.Segments[idx];
            string path = Path.Combine(ctx.TempDir, seg.PartFile);

            long segLen;
            lock (ctx.SegLock) { segLen = seg.End >= seg.Start ? (seg.End - seg.Start + 1) : -1; }
            if (segLen >= 0 && seg.Done >= segLen) { lock (ctx.SegLock) { ctx.DoneSegments.Add(idx); } return; }

            HttpWebRequest req = CreateRequest(item.Url, item.Referer);
            if (item.RangeSupported)
            {
                long start, end;
                lock (ctx.SegLock) { start = seg.Start + seg.Done; end = seg.End; }
                if (start > end) { lock (ctx.SegLock) { ctx.DoneSegments.Add(idx); } return; }
                req.AddRange(start, end);
            }
            lock (ctx.Requests) { ctx.Requests.Add(req); }

            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if (item.RangeSupported && resp.StatusCode != HttpStatusCode.PartialContent)
                        throw new Exception("Server did not return the requested byte range");

                    using (Stream s = resp.GetResponseStream())
                    using (FileStream fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
                    {
                        byte[] buf = new byte[65536];
                        while (true)
                        {
                            if (ctx.Stop || ctx.Error || quotaHit) return;
                            long remaining;
                            lock (ctx.SegLock)
                            {
                                long total = seg.End >= seg.Start ? (seg.End - seg.Start + 1) : -1;
                                segLen = total;
                                remaining = (total >= 0) ? (total - seg.Done) : 65536;
                            }
                            if (segLen >= 0 && remaining <= 0) break;
                            int toRead = (segLen >= 0) ? (int)Math.Min(buf.Length, Math.Max(1, remaining)) : buf.Length;
                            if (toRead <= 0) toRead = 1;
                            int n = s.Read(buf, 0, toRead);
                            if (n <= 0) break;
                            fs.Write(buf, 0, n);
                            lock (ctx.SegLock) { seg.Done += n; }
                            if (Quotas.CountBytes(n))
                            {
                                quotaHit = true;
                                Interlocked.Exchange(ref quotaSignal, 1);
                            }
                            int limit = State.SpeedLimitKBps;
                            if (limit > 0)
                            {
                                long perConn = Math.Max(1024, (long)limit * 1024 / Math.Max(1, ctx.MaxConnections));
                                int ms = (int)(n * 1000L / perConn);
                                if (ms > 1500) ms = 1500;
                                if (ms > 0) Thread.Sleep(ms);
                            }
                        }
                    }
                    long finalLen;
                    lock (ctx.SegLock) { finalLen = seg.End >= seg.Start ? (seg.End - seg.Start + 1) : -1; }
                    if (!ctx.Stop && !ctx.Error && !quotaHit && finalLen >= 0 && seg.Done < finalLen)
                        throw new Exception("Connection closed before the segment was complete");
                }
            }
            catch (Exception ex)
            {
                bool aborted = ctx.Stop || ctx.Error;
                if (!aborted)
                {
                    ctx.ErrorMessage = ex.Message;
                    ctx.Error = true;
                    AbortRequests(ctx);
                }
            }
            finally
            {
                lock (ctx.Requests) { ctx.Requests.Remove(req); }
            }
            bool complete;
            lock (ctx.SegLock)
            {
                long total = seg.End >= seg.Start ? (seg.End - seg.Start + 1) : -1;
                complete = (total < 0) || (seg.Done >= total);
                if (complete) ctx.DoneSegments.Add(idx);
            }
        }

        private void MergeParts(TaskContext ctx)
        {
            DownloadItem item = ctx.Item;
            if (!Directory.Exists(item.SaveDir)) Directory.CreateDirectory(item.SaveDir);
            string finalPath = Path.Combine(item.SaveDir, item.FileName);

            if (item.Segments.Count == 1)
            {
                string only = Path.Combine(ctx.TempDir, item.Segments[0].PartFile);
                if (File.Exists(finalPath)) File.Delete(finalPath);
                File.Move(only, finalPath);
                return;
            }

            string tmpFinal = finalPath + ".admmerge";
            // Segments may have been split and appended out of order; sort by start byte.
            List<Segment> ordered = new List<Segment>(item.Segments);
            ordered.Sort((a, b) => a.Start.CompareTo(b.Start));
            using (FileStream outFs = new FileStream(tmpFinal, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                foreach (Segment s in ordered)
                {
                    string part = Path.Combine(ctx.TempDir, s.PartFile);
                    if (!File.Exists(part)) throw new Exception("Missing part file: " + s.PartFile);
                    using (FileStream inFs = File.OpenRead(part))
                    {
                        byte[] buf = new byte[262144];
                        int n;
                        while ((n = inFs.Read(buf, 0, buf.Length)) > 0) outFs.Write(buf, 0, n);
                    }
                }
            }
            if (File.Exists(finalPath)) File.Delete(finalPath);
            File.Move(tmpFinal, finalPath);
        }
    }
}
