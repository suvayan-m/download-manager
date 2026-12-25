#nullable disable
using System;
using System.Collections.Generic;

namespace LocalIDM
{
    // Read-only view of one queue for dialogs and summaries.
    public sealed class QueueSummary
    {
        public string Id;
        public string Name;
        public bool IsDefault;
        public int Total;
        public int Queued;
        public int Downloading;
        public int Paused;
        public int Completed;
        public int Error;
    }

    // Queue data and queue actions. Keeps queue rules out of the main page.
    public sealed class QueueService
    {
        public const string DefaultQueueId = "main";
        public const string DefaultQueueName = "Main queue";
        public const int MaxNameLength = 64;

        private readonly DownloadEngine engine;

        public QueueService(DownloadEngine engine)
        {
            this.engine = engine;
        }

        // ---------- state rules ----------

        // Ensure the state has the built-in Main queue and every item points to a real queue.
        public static void Normalize(AppState state)
        {
            if (state == null) return;
            List<DownloadQueue> source = state.Queues ?? new List<DownloadQueue>();
            List<DownloadQueue> cleaned = new List<DownloadQueue>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DownloadQueue main = null;

            foreach (DownloadQueue q in source)
            {
                if (q == null) continue;
                string id = (q.Id ?? "").Trim();
                string name = (q.Name ?? "").Trim();
                if (id.Length == 0 || name.Length == 0) continue;
                if (string.Equals(id, DefaultQueueId, StringComparison.OrdinalIgnoreCase))
                {
                    if (main == null)
                    {
                        q.Id = DefaultQueueId;
                        q.Name = DefaultQueueName;
                        main = q;
                    }
                    continue;
                }
                if (!ids.Add(id)) continue;
                q.Id = id;
                q.Name = name;
                cleaned.Add(q);
            }

            if (main == null) main = new DownloadQueue { Id = DefaultQueueId, Name = DefaultQueueName };
            ids.Add(DefaultQueueId);
            cleaned.Insert(0, main);
            state.Queues = cleaned;

            if (state.Items == null) return;
            foreach (DownloadItem it in state.Items)
            {
                if (it == null) continue;
                it.QueueId = ResolveQueueIdLocked(state, it.QueueId);
            }
            if (!string.IsNullOrEmpty(state.ScheduleQueueId) && !ids.Contains(state.ScheduleQueueId))
                state.ScheduleQueueId = "";
        }

        // Return a real queue id. Unknown or empty ids fall back to Main queue.
        public static string ResolveQueueIdLocked(AppState state, string queueId)
        {
            if (state != null && state.Queues != null)
            {
                if (string.IsNullOrEmpty(queueId)) return DefaultQueueId;
                foreach (DownloadQueue q in state.Queues)
                {
                    if (q != null && string.Equals(q.Id, queueId, StringComparison.OrdinalIgnoreCase))
                        return q.Id;
                }
            }
            return DefaultQueueId;
        }

        private static DownloadQueue FindQueueLocked(AppState state, string queueId)
        {
            if (state == null || state.Queues == null) return null;
            string wanted = ResolveQueueIdLocked(state, queueId);
            foreach (DownloadQueue q in state.Queues)
            {
                if (q != null && string.Equals(q.Id, wanted, StringComparison.OrdinalIgnoreCase)) return q;
            }
            return null;
        }

        private static bool NameExistsLocked(AppState state, string name, string exceptId)
        {
            if (state == null || state.Queues == null) return false;
            foreach (DownloadQueue q in state.Queues)
            {
                if (q == null) continue;
                if (!string.IsNullOrEmpty(exceptId) && string.Equals(q.Id, exceptId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals((q.Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // ---------- reads ----------

        // A copy of all queues, Main queue first.
        public List<DownloadQueue> All()
        {
            List<DownloadQueue> result = new List<DownloadQueue>();
            lock (engine.Sync)
            {
                foreach (DownloadQueue q in engine.State.Queues)
                {
                    result.Add(new DownloadQueue { Id = q.Id, Name = q.Name });
                }
            }
            return result;
        }

        public List<QueueSummary> Summaries()
        {
            List<QueueSummary> result = new List<QueueSummary>();
            lock (engine.Sync)
            {
                foreach (DownloadQueue q in engine.State.Queues)
                {
                    result.Add(new QueueSummary
                    {
                        Id = q.Id,
                        Name = q.Name,
                        IsDefault = q.Id == DefaultQueueId,
                    });
                }
                foreach (DownloadItem it in engine.State.Items)
                {
                    if (it == null) continue;
                    string id = ResolveQueueIdLocked(engine.State, it.QueueId);
                    QueueSummary summary = null;
                    foreach (QueueSummary s in result)
                    {
                        if (s.Id == id) { summary = s; break; }
                    }
                    if (summary == null) continue;
                    summary.Total++;
                    switch (it.Status)
                    {
                        case "Queued": summary.Queued++; break;
                        case "Downloading": summary.Downloading++; break;
                        case "Paused": summary.Paused++; break;
                        case "Completed": summary.Completed++; break;
                        case "Error": summary.Error++; break;
                    }
                }
            }
            return result;
        }

        public QueueSummary Find(string queueId)
        {
            foreach (QueueSummary s in Summaries())
            {
                if (string.Equals(s.Id, queueId, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        public string NameOf(string queueId)
        {
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                return q?.Name ?? DefaultQueueName;
            }
        }

        public string QueueIdOf(DownloadItem item)
        {
            if (item == null) return DefaultQueueId;
            lock (engine.Sync)
            {
                return ResolveQueueIdLocked(engine.State, item.QueueId);
            }
        }

        // Return an error message, or null when the name is valid.
        public string ValidateName(string name, string exceptId)
        {
            string trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0) return "Enter a queue name.";
            if (trimmed.Length > MaxNameLength) return "Use " + MaxNameLength + " characters or less.";
            lock (engine.Sync)
            {
                if (NameExistsLocked(engine.State, trimmed, exceptId))
                    return "A queue with this name already exists.";
            }
            return null;
        }

        // ---------- edits ----------

        // Create a queue. Returns the new queue id, or null when the name is not valid.
        public string Add(string name)
        {
            string trimmed = (name ?? "").Trim();
            if (ValidateName(trimmed, null) != null) return null;
            string id = "q-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            lock (engine.Sync)
            {
                engine.State.Queues.Add(new DownloadQueue { Id = id, Name = trimmed });
            }
            engine.Save();
            return id;
        }

        // The built-in Main queue cannot be renamed.
        public bool Rename(string queueId, string name)
        {
            if (string.IsNullOrEmpty(queueId) || string.Equals(queueId, DefaultQueueId, StringComparison.OrdinalIgnoreCase))
                return false;
            string trimmed = (name ?? "").Trim();
            if (ValidateName(trimmed, queueId) != null) return false;
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                if (q == null || q.Id == DefaultQueueId) return false;
                q.Name = trimmed;
            }
            engine.Save();
            return true;
        }

        // Delete a custom queue and move its downloads to Main queue. Files and parts stay.
        public bool Delete(string queueId)
        {
            if (string.IsNullOrEmpty(queueId) || string.Equals(queueId, DefaultQueueId, StringComparison.OrdinalIgnoreCase))
                return false;
            bool removed = false;
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                if (q == null || q.Id == DefaultQueueId) return false;
                engine.State.Queues.Remove(q);
                foreach (DownloadItem it in engine.State.Items)
                {
                    if (it != null && string.Equals(it.QueueId, q.Id, StringComparison.OrdinalIgnoreCase))
                        it.QueueId = DefaultQueueId;
                }
                if (string.Equals(engine.State.ScheduleQueueId, q.Id, StringComparison.OrdinalIgnoreCase))
                    engine.State.ScheduleQueueId = "";
                removed = true;
            }
            if (removed) engine.Save();
            return removed;
        }

        public bool MoveItem(DownloadItem item, string queueId)
        {
            if (item == null) return false;
            bool moved = false;
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                if (q == null) return false;
                item.QueueId = q.Id;
                moved = true;
            }
            if (moved) engine.Save();
            return moved;
        }

        // ---------- actions ----------

        // Start queued downloads in one queue. Returns the number of started items.
        public int Start(string queueId)
        {
            List<DownloadItem> targets = new List<DownloadItem>();
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                if (q == null) return 0;
                foreach (DownloadItem it in engine.State.Items)
                {
                    if (it == null) continue;
                    if (ResolveQueueIdLocked(engine.State, it.QueueId) == q.Id && it.Status == "Queued")
                        targets.Add(it);
                }
            }
            foreach (DownloadItem it in targets) engine.StartItem(it);
            return targets.Count;
        }

        // Pause active and queued downloads in one queue. Returns the number of affected items.
        public int Stop(string queueId)
        {
            List<DownloadItem> targets = new List<DownloadItem>();
            lock (engine.Sync)
            {
                DownloadQueue q = FindQueueLocked(engine.State, queueId);
                if (q == null) return 0;
                foreach (DownloadItem it in engine.State.Items)
                {
                    if (it == null) continue;
                    if (ResolveQueueIdLocked(engine.State, it.QueueId) == q.Id &&
                        (it.Status == "Downloading" || it.Status == "Queued"))
                        targets.Add(it);
                }
            }
            foreach (DownloadItem it in targets) engine.PauseItem(it);
            return targets.Count;
        }
    }
}
