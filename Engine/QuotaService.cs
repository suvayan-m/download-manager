#nullable disable
using System;
using System.Collections.Generic;

namespace AuroraDM
{
    // Download quota: limit downloaded data per time window, then pause and resume later.
    public sealed class QuotaService
    {
        public const int MinMB = 1;
        public const int MaxMB = 1048576;
        public const int MinHours = 1;
        public const int MaxHours = 168;

        private readonly DownloadEngine engine;

        public QuotaService(DownloadEngine engine)
        {
            this.engine = engine;
        }

        public static void Normalize(AppState state)
        {
            if (state == null) return;
            if (state.QuotaMB < MinMB && !state.QuotaEnabled) state.QuotaMB = MinMB;
            if (state.QuotaMB < 0) state.QuotaMB = 0;
            if (state.QuotaMB > MaxMB) state.QuotaMB = MaxMB;
            if (state.QuotaHours < MinHours) state.QuotaHours = MinHours;
            if (state.QuotaHours > MaxHours) state.QuotaHours = MaxHours;
            if (state.QuotaUsedBytes < 0) state.QuotaUsedBytes = 0;
            if (state.QuotaWindowTicks < 0) state.QuotaWindowTicks = 0;

            List<string> clean = new List<string>();
            if (state.QuotaPausedIds != null && state.Items != null)
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string id in state.QuotaPausedIds)
                {
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    foreach (DownloadItem it in state.Items)
                    {
                        if (it != null && it.Id == id) { clean.Add(id); break; }
                    }
                }
            }
            state.QuotaPausedIds = clean;
        }

        public static long LimitBytes(AppState state)
        {
            if (state == null || state.QuotaMB <= 0) return 0;
            return (long)state.QuotaMB * 1024L * 1024L;
        }

        public static long WindowTicks(AppState state)
        {
            int hours = state != null && state.QuotaHours > 0 ? state.QuotaHours : 1;
            return (long)hours * TimeSpan.TicksPerHour;
        }

        // True when the quota is on, has a limit, and the current window is full.
        public static bool ReachedLocked(AppState state)
        {
            if (state == null || !state.QuotaEnabled) return false;
            long limit = LimitBytes(state);
            return limit > 0 && state.QuotaUsedBytes >= limit;
        }

        // Reset the window when it is missing or expired. Returns true when reset.
        public bool ResetWindowIfExpired(DateTime now)
        {
            lock (engine.Sync)
            {
                AppState s = engine.State;
                if (!s.QuotaEnabled) return false;
                long ticks = now.Ticks;
                if (s.QuotaWindowTicks <= 0 || ticks < s.QuotaWindowTicks || ticks - s.QuotaWindowTicks >= WindowTicks(s))
                {
                    s.QuotaWindowTicks = ticks;
                    s.QuotaUsedBytes = 0;
                    return true;
                }
                return false;
            }
        }

        public long SecondsToReset(DateTime now)
        {
            lock (engine.Sync)
            {
                AppState s = engine.State;
                if (!s.QuotaEnabled || s.QuotaWindowTicks <= 0) return 0;
                long left = s.QuotaWindowTicks + WindowTicks(s) - now.Ticks;
                return left > 0 ? left / TimeSpan.TicksPerSecond : 0;
            }
        }

        // Count downloaded bytes. Returns true when the limit is reached.
        public bool CountBytes(long bytes)
        {
            lock (engine.Sync)
            {
                AppState s = engine.State;
                if (!s.QuotaEnabled) return false;
                if (s.QuotaWindowTicks <= 0) s.QuotaWindowTicks = DateTime.Now.Ticks;
                if (bytes > 0) s.QuotaUsedBytes += bytes;
                return ReachedLocked(s);
            }
        }

        // Called on each timer tick: pause when the limit is reached, or resume
        // quota-paused downloads when a new window starts.
        public void Tick(DateTime now)
        {
            bool reached = engine.TakeQuotaSignal();
            if (reached)
            {
                engine.ClearQuotaHit();
                PauseAllForQuota();
                engine.Save();
            }
            if (ResetWindowIfExpired(now)) engine.Save();
            ResumePausedByQuota();
        }

        private void PauseAllForQuota()
        {
            List<DownloadItem> targets = new List<DownloadItem>();
            lock (engine.Sync)
            {
                foreach (DownloadItem it in engine.State.Items)
                {
                    if (it == null) continue;
                    if (it.Status == "Downloading" || it.Status == "Queued")
                    {
                        if (!engine.State.QuotaPausedIds.Contains(it.Id)) engine.State.QuotaPausedIds.Add(it.Id);
                        targets.Add(it);
                    }
                }
            }
            foreach (DownloadItem it in targets) engine.PauseItem(it);
        }

        private void ResumePausedByQuota()
        {
            List<DownloadItem> targets = new List<DownloadItem>();
            lock (engine.Sync)
            {
                AppState s = engine.State;
                if (!s.QuotaEnabled || s.QuotaPausedIds.Count == 0) return;
                if (ReachedLocked(s)) return;
                if (s.QuotaWindowTicks <= 0) return;
                foreach (string id in s.QuotaPausedIds)
                {
                    DownloadItem it = engine.FindItem(id);
                    if (it != null && (it.Status == "Paused" || it.Status == "Queued")) targets.Add(it);
                }
                s.QuotaPausedIds.Clear();
            }
            foreach (DownloadItem it in targets) engine.StartItem(it);
        }
    }
}
