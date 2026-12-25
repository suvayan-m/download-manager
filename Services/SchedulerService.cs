#nullable disable
using System;

namespace LocalIDM
{
    // Runs the scheduler rules while the app is open. The page only ticks and handles exit.
    public sealed class SchedulerService
    {
        private readonly DownloadEngine engine;
        private string lastStartDay = "";
        private string lastStopDay = "";

        public SchedulerService(DownloadEngine engine)
        {
            this.engine = engine;
        }

        // Call after scheduler settings change so the next run can trigger again.
        public void Reset()
        {
            lastStartDay = "";
            lastStopDay = "";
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

        // Run one check. Returns true when the app should exit (scheduled stop action Exit).
        public bool Check(DateTime now)
        {
            AppState state = engine.State;
            if (state == null || !state.SchedulerEnabled) return false;
            string today = now.ToString("yyyy-MM-dd");
            string hm = now.ToString("HH:mm");
            if (!IsDayOn(state.ScheduleDays, now.DayOfWeek)) return false;

            string queueId = state.ScheduleQueueId ?? "";
            if (state.ScheduleStart && hm == (state.ScheduleStartTime ?? "") && lastStartDay != today)
            {
                lastStartDay = today;
                if (string.IsNullOrEmpty(queueId)) engine.StartQueued();
                else engine.Queues.Start(queueId);
            }

            if (state.ScheduleStop && hm == (state.ScheduleStopTime ?? "") && lastStopDay != today)
            {
                lastStopDay = today;
                if (string.IsNullOrEmpty(queueId)) engine.PauseAll();
                else engine.Queues.Stop(queueId);
                if (string.Equals(state.ScheduleStopAction, "Exit", StringComparison.OrdinalIgnoreCase))
                {
                    engine.Save();
                    return true;
                }
            }
            return false;
        }
    }
}
