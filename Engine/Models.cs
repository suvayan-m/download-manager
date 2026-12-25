#nullable disable
using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace AuroraDM
{
    [Serializable]
    public class CookieEntry
    {
        public string Host = "";       // host name, e.g. example.com
        public string Name = "";
        public string Value = "";
        public string Path = "/";
        public long ExpiresTicks = 0;   // 0 = session cookie
        public bool Secure = false;
    }

    [Serializable]
    public class DownloadQueue
    {
        public string Id;
        public string Name;
    }

    [Serializable]
    public class SiteLogin
    {
        public string Id;
        public string UrlPrefix;   // normalized http(s)://host[:port]/folder/
        public string User;
        public string Password;
    }

    [Serializable]
    public class Segment
    {
        public long Start;
        public long End;       // inclusive; -1 means unknown end (non-range download)
        public long Done;
        public string PartFile;
    }

    [Serializable]
    public class DownloadItem
    {
        public string Id;
        public string Url;
        public string SaveDir;
        public string FileName;
        public long FileSize;
        public bool RangeSupported;
        public bool MetaResolved;
        public string Status;   // Queued, Downloading, Paused, Completed, Error
        public string Error;
        public long AddedTicks;
        public long CompletedTicks;
        public long LastTryTicks;         // time of the last start attempt
        public int MaxConnections = 8;
        public string QueueId = "main";   // Download queue id; "main" is the built-in Main queue
        public string Description = "";    // Optional note, max 1000 characters
        public string ETag = "";           // server validator from the metadata response
        public string LastModified = "";   // server Last-Modified header
        public string Referer = "";        // parent web page sent in the Referer header
        public string Mirrors = "";         // alternate download URLs, one per line
        public int MirrorIndex = 0;         // index of the next mirror to try (0 = primary already tried)
        public long BytesDone;
        public List<Segment> Segments = new List<Segment>();

        [XmlIgnore]
        public long SpeedBps;

        public long TotalDone()
        {
            long n = 0;
            if (Segments != null)
            {
                for (int i = 0; i < Segments.Count; i++) n += Segments[i].Done;
            }
            return n;
        }
    }

    [Serializable]
    public class AppState
    {
        public List<DownloadItem> Items = new List<DownloadItem>();
        public List<DownloadQueue> Queues = new List<DownloadQueue>();
        public List<SiteLogin> SiteLogins = new List<SiteLogin>();
        public int SpeedLimitKBps = 0;      // 0 = unlimited
        public bool ClipboardMonitor = false;
        public int DefaultConnections = 8;
        public string DefaultSaveDir = "";
        public bool RememberLastSavePath = false;   // update DefaultSaveDir from Add URL
        public string TempDir = "";                 // empty = .aurora-temp in the save folder
        public bool StartDownloadsAutomatically = true;
        public bool ShowCompleteDialog = true;   // show the Download Complete dialog when a download finishes
        public string ConnectionType = "LAN";    // connection type (Dial-up/DSL/Cable/LAN)

        // Sound files for download events (empty = off).
        public string SoundOnStart = "";
        public string SoundOnError = "";

        // Save folders per file category (empty = use the default folder).
        public string FolderMusic = "";
        public string FolderVideo = "";
        public string FolderDocuments = "";
        public string FolderPrograms = "";
        public string FolderCompressed = "";
        public string FolderOther = "";
        public bool ShowStartDialog = true;      // show the file info dialog when adding a download
        public bool ShowProgressDialog = true;   // open the details window for new downloads
        public string CompleteSoundFile = "";    // sound played when a download completes
        public bool StartWithWindows = false;   // start Aurora Download Manager with Windows
        public bool UseSpecialKeys = false;     // use special keys to force/prevent automatic downloads
        public bool ShutdownAfterComplete = false; // shut down the computer after a download completes

        // File types to take over (one extension per line, e.g. zip, mp3).
        public string FileTypes = "";
        public string FileTypeSites = "";      // site exceptions, one per line
        public string FileTypeAddresses = "";  // address exceptions, one per line
        public string TrayIconStyle = "3d";     // 3d, classic, hidden
        public bool DropTargetEnabled = false;  // show the floating drop target window
        public List<CookieEntry> Cookies = new List<CookieEntry>();
        public bool IgnoreFileModification = false;   // keep parts when the server file changed
        public bool ShowTipOfDay = false;             // show the Tip of the Day at app start
        public int TipIndex = 0;                      // next tip to show
        public string LastTipDay = "";                // yyyy-MM-dd of the last startup tip
        public string Theme = "system";       // system, light, dark
        public string Accent = "system";      // system, blue, teal, green, purple, magenta, orange, red, slate
        public string SortColumn = "Added";   // Added, Name, Size, Progress, Status, Speed, Eta, Path, Url
        public bool SortAscending = true;
        public bool ShowCategories = true;
        public string ListFont = "";          // empty = default list font
        public int ListFontSize = 13;          // download list font size, 9-24

        // Scheduler: runs while the app is open, local time, 24-hour HH:mm.
        public bool SchedulerEnabled = false;
        public bool ScheduleStart = true;
        public string ScheduleStartTime = "01:00";
        public bool ScheduleStop = false;
        public string ScheduleStopTime = "06:00";
        public string ScheduleDays = "1,2,3,4,5,6,7";   // ISO day numbers: 1=Mon ... 7=Sun
        public string ScheduleStopAction = "Stop";      // Stop or Exit
        public string ScheduleQueueId = "";             // empty = all queues; otherwise one queue id
        public bool SchedulerUseTaskScheduler = false;   // register a Windows task so the scheduler can start the app when it is closed
        public long ScheduleLastStartTicks = 0;         // time of the last scheduled start occurrence
        public long ScheduleLastStopTicks = 0;          // time of the last scheduled stop occurrence

        // Proxy: manual HTTP proxy for downloads.
        public bool UseProxy = false;
        public string ProxyHost = "";
        public int ProxyPort = 8080;
        public string ProxyUser = "";
        public string ProxyPassword = "";
        public bool ProxyBypassLocal = true;

        // Request settings: custom User-Agent, timeouts (seconds), proxy exceptions.
        public string UserAgent = "";          // empty = built-in default
        public int ConnectTimeoutSeconds = 30;
        public int ReadTimeoutSeconds = 60;
        public string ProxyExceptions = "";    // one host or URL pattern per line

        // Per-server connection limits: one host=connections rule per line.
        public string ServerConnectionExceptions = "";

        // Download quota: pause downloads after a byte limit in each time window.
        public bool QuotaEnabled = false;
        public int QuotaMB = 1;
        public int QuotaHours = 1;
        public long QuotaWindowTicks = 0;                  // start of the current window
        public long QuotaUsedBytes = 0;                    // bytes counted in this window
        public List<string> QuotaPausedIds = new List<string>();

        // Program to run after a download completes (for example antivirus).
        public string AntivirusProgram = "";

        // Browser integration (General): basic or advanced, and which browsers to capture.
        public string BrowserIntegrationMode = "basic";   // basic, advanced
        public bool CaptureEdge = true;
        public bool CaptureChrome = true;
        public bool CaptureFirefox = true;
        public bool CaptureIE = true;
        public string CustomBrowserPath = "";      // optional browser exe added with "Add Browser..."
    }
}
