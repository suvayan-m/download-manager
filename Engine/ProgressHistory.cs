#nullable disable
using System;
using System.Collections.Generic;

namespace AuroraDM
{
    // One point of the progress chart: time and total downloaded bytes.
    public sealed class ProgressSample
    {
        public long Ticks;
        public long Bytes;
    }

    // In-memory progress samples per download, kept for the current app session.
    public sealed class ProgressHistory
    {
        public const int MaxSamples = 300;
        public const long MinIntervalTicks = 8000000;   // 0.8 seconds

        private readonly Dictionary<string, List<ProgressSample>> map = new Dictionary<string, List<ProgressSample>>();
        private readonly object sync = new object();

        // Add a sample. Without force, samples are at least 0.8 s apart.
        public void Record(string id, long ticks, long bytes, bool force)
        {
            if (string.IsNullOrEmpty(id)) return;
            lock (sync)
            {
                List<ProgressSample> list;
                if (!map.TryGetValue(id, out list))
                {
                    list = new List<ProgressSample>();
                    map[id] = list;
                }
                if (list.Count > 0 && ticks <= list[list.Count - 1].Ticks)
                {
                    if (force || bytes > list[list.Count - 1].Bytes) list[list.Count - 1].Bytes = Math.Max(0, bytes);
                    return;
                }
                if (!force && list.Count > 0 && ticks - list[list.Count - 1].Ticks < MinIntervalTicks) return;
                list.Add(new ProgressSample { Ticks = ticks, Bytes = Math.Max(0, bytes) });
                if (list.Count > MaxSamples) list.RemoveAt(0);
            }
        }

        // A copy of the samples for one download.
        public List<ProgressSample> Get(string id)
        {
            List<ProgressSample> copy = new List<ProgressSample>();
            if (string.IsNullOrEmpty(id)) return copy;
            lock (sync)
            {
                List<ProgressSample> list;
                if (map.TryGetValue(id, out list))
                {
                    foreach (ProgressSample s in list) copy.Add(new ProgressSample { Ticks = s.Ticks, Bytes = s.Bytes });
                }
            }
            return copy;
        }

        public void Clear(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            lock (sync) { map.Remove(id); }
        }
    }
}
