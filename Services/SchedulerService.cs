#nullable disable
using System;
using System.Diagnostics;
using System.Globalization;

namespace LocalIDM
{
    // Runs the scheduler rules while the app is open. The page only ticks and handles exit.
    // A scheduled time missed while the app was closed runs once at the next check:
    // the latest occurrence after the last run is used.
    public sealed class SchedulerService
    {
        private readonly DownloadEngine engine;

        public SchedulerService(DownloadEngine engine)
        {
            this.engine = engine;
        }

        // Kept for the page after settings change; the state tracks the last run times.
        public void Reset()
        {
        }

        public static bool IsDayOn(string days, DayOfWeek day)
        {
            if (string.IsNullOrEmpty(days)) return true;
            int iso = day == DayOfWeek.Sunday ? 7 : (int)day;
            string key = iso.ToString();
            foreach (string part in days.Split(','))
            {
                if (part.Trim() == key) return true;
            }
            return false;
        }

        // Latest scheduled time that is not after now, within the last 7 days.
        public static bool TryLatestOccurrence(DateTime now, string timeText, string days, out DateTime when)
        {
            when = default(DateTime);
            string[] formats = { "HH:mm", "H:mm" };
            if (!DateTime.TryParseExact((timeText ?? "").Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return false;
            for (int back = 0; back <= 7; back++)
            {
                DateTime day = now.Date.AddDays(-back);
                if (!IsDayOn(days, day.DayOfWeek)) continue;
                DateTime candidate = day + parsed.TimeOfDay;
                if (candidate <= now)
                {
                    when = candidate;
                    return true;
                }
            }
            return false;
        }

        // Run one check. Returns true when the app should exit (scheduled stop action Exit).
        public bool Check(DateTime now)
        {
            AppState state = engine.State;
            if (state == null || !state.SchedulerEnabled) return false;
            bool exit = false;
            bool changed = false;
            string queueId = state.ScheduleQueueId ?? "";

            if (state.ScheduleStart &&
                TryLatestOccurrence(now, state.ScheduleStartTime, state.ScheduleDays, out DateTime startWhen) &&
                startWhen.Ticks > state.ScheduleLastStartTicks)
            {
                state.ScheduleLastStartTicks = startWhen.Ticks;
                changed = true;
                if (string.IsNullOrEmpty(queueId)) engine.StartQueued();
                else engine.Queues.Start(queueId);
            }

            if (state.ScheduleStop &&
                TryLatestOccurrence(now, state.ScheduleStopTime, state.ScheduleDays, out DateTime stopWhen) &&
                stopWhen.Ticks > state.ScheduleLastStopTicks)
            {
                state.ScheduleLastStopTicks = stopWhen.Ticks;
                changed = true;
                if (string.IsNullOrEmpty(queueId)) engine.PauseAll();
                else engine.Queues.Stop(queueId);
                string action = state.ScheduleStopAction ?? "Stop";
                if (string.Equals(action, "Exit", StringComparison.OrdinalIgnoreCase))
                    exit = true;
                else if (string.Equals(action, "Shutdown", StringComparison.OrdinalIgnoreCase))
                {
                    try { Process.Start(new ProcessStartInfo("shutdown", "/s /t 30") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
                    exit = true;
                }
                else if (string.Equals(action, "Reboot", StringComparison.OrdinalIgnoreCase))
                {
                    try { Process.Start(new ProcessStartInfo("shutdown", "/r /t 30") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
                    exit = true;
                }
            }

            if (changed) engine.Save();
            return exit;
        }
    }
}
