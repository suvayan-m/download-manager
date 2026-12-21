using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace LocalIdm
{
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
        public int MaxConnections = 8;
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
        public int SpeedLimitKBps = 0;      // 0 = unlimited
        public bool ClipboardMonitor = false;
        public int DefaultConnections = 8;
        public string DefaultSaveDir = "";
        public bool StartDownloadsAutomatically = true;
    }
}
