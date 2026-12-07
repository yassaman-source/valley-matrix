using System;
using System.Collections.Generic;
using System.Text;

namespace Valley.AI
{
    /// <summary>One thing that happened in the village. Small, plain and saved with the game (the village's memory).</summary>
    [Serializable]
    public sealed class WorldEvent
    {
        public long Index;      // running number, never reused, even after old events are dropped
        public int Day;         // GameClock.TotalDays
        public int Minute;      // minute of day
        public string Actor;    // "player" or a villager id
        public string Kind;     // gift, talk, said, cook, found, order, family, chores, sort, prompt_done, prompt_failed, occasion
        public string Target;   // villager id or item id, may be null
        public string Detail;   // short, may be null

        public string ToText()
        {
            var sb = new StringBuilder(80);
            sb.Append("Day ").Append(Day).Append(' ').Append((Minute / 60).ToString("00")).Append(':').Append((Minute % 60).ToString("00"));
            sb.Append(' ').Append(Actor).Append(' ').Append(Kind);
            if (!string.IsNullOrEmpty(Target)) sb.Append(' ').Append(Target);
            if (!string.IsNullOrEmpty(Detail)) sb.Append(" (").Append(Detail).Append(')');
            return sb.ToString();
        }
    }

    /// <summary>
    /// The village's event log, the single source the Matrix lane reads. Rules write to it (C#), the model only reads it.
    /// Capped, so the save file stays small: old events fall off the front.
    /// </summary>
    public sealed class WorldLog
    {
        public const int MaxEvents = 300;

        private readonly List<WorldEvent> events = new List<WorldEvent>();

        /// <summary>How many events were ever added (also the Index of the next one).</summary>
        public long TotalAdded { get; private set; }
        public int Count { get { return events.Count; } }
        public IReadOnlyList<WorldEvent> All { get { return events.AsReadOnly(); } }

        public WorldEvent Add(int day, int minuteOfDay, string actor, string kind, string target = null, string detail = null)
        {
            var e = new WorldEvent
            {
                Index = TotalAdded++,
                Day = day,
                Minute = minuteOfDay,
                Actor = Clip(actor, 24),
                Kind = Clip(kind, 16),
                Target = Clip(target, 32),
                Detail = Clip(detail, 80)
            };
            events.Add(e);
            if (events.Count > MaxEvents) events.RemoveAt(0);
            return e;
        }

        /// <summary>The newest <paramref name="max"/> events where this id acted or was the target, oldest first.</summary>
        public List<WorldEvent> About(string id, int max)
        {
            var found = new List<WorldEvent>();
            for (int i = events.Count - 1; i >= 0 && found.Count < max; i--)
                if (events[i].Actor == id || events[i].Target == id) found.Add(events[i]);
            found.Reverse();
            return found;
        }

        public int CountAboutSince(string id, long afterIndex)
        {
            int n = 0;
            for (int i = events.Count - 1; i >= 0 && events[i].Index > afterIndex; i--)
                if (events[i].Actor == id || events[i].Target == id) n++;
            return n;
        }

        public List<WorldEvent> Export()
        {
            var copy = new List<WorldEvent>(events.Count);
            for (int i = 0; i < events.Count; i++)
            {
                WorldEvent e = events[i];
                copy.Add(new WorldEvent { Index = e.Index, Day = e.Day, Minute = e.Minute, Actor = e.Actor, Kind = e.Kind, Target = e.Target, Detail = e.Detail });
            }
            return copy;
        }

        public void Restore(IEnumerable<WorldEvent> saved, long totalAdded)
        {
            events.Clear();
            TotalAdded = 0;
            if (saved != null)
            {
                foreach (WorldEvent e in saved)
                {
                    if (e == null) continue;
                    events.Add(e);
                    if (e.Index + 1 > TotalAdded) TotalAdded = e.Index + 1;
                }
                while (events.Count > MaxEvents) events.RemoveAt(0);
            }
            if (totalAdded > TotalAdded) TotalAdded = totalAdded;
        }

        private static string Clip(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return null;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }

    /// <summary>What the Matrix lane has worked out about one villager: short diary notes and how the character has grown.</summary>
    [Serializable]
    public sealed class NpcMemory
    {
        public string Id;
        public List<string> Notes = new List<string>();     // what happened, newest last
        public List<string> Growth = new List<string>();    // how the character changed, newest last
        public long DigestedUpTo = -1;                      // Index of the last event already turned into a note
        public int NotesSinceGrowth;
        public int Failures;                                // consecutive refused or failed digests
        public long LastFailIndex;                          // log.TotalAdded when it last failed
        public int Loyalty;                                 // -10..10, grows with kind and loyal answers
        public int Menace;                                  // 0..10, grows with firm and harsh answers (how much they fear or distrust the player)
    }

    public sealed class NpcMemoryBook
    {
        public const int MaxNotes = 6;
        public const int MaxGrowth = 4;

        private readonly Dictionary<string, NpcMemory> byId = new Dictionary<string, NpcMemory>();

        public NpcMemory Get(string id)
        {
            NpcMemory m;
            if (!byId.TryGetValue(id, out m)) { m = new NpcMemory { Id = id }; byId[id] = m; }
            return m;
        }

        public bool Has(string id) { return byId.ContainsKey(id); }

        public void AddNote(string id, string text, long digestedUpTo)
        {
            NpcMemory m = Get(id);
            m.Notes.Add(text);
            while (m.Notes.Count > MaxNotes) m.Notes.RemoveAt(0);
            m.DigestedUpTo = Math.Max(m.DigestedUpTo, digestedUpTo);
            m.NotesSinceGrowth++;
            m.Failures = 0;
        }

        /// <summary>The fixed effect of a dialogue answer (rules, never the model).</summary>
        public void ApplyTone(string id, DialogueTone tone)
        {
            NpcMemory m = Get(id);
            m.Loyalty = Math.Max(-DialogueTones.MaxLoyalty, Math.Min(DialogueTones.MaxLoyalty, m.Loyalty + DialogueTones.LoyaltyDelta(tone)));
            m.Menace = Math.Max(0, Math.Min(DialogueTones.MaxMenace, m.Menace + DialogueTones.MenaceDelta(tone)));
        }

        public void AddGrowth(string id, string text)
        {
            NpcMemory m = Get(id);
            m.Growth.Add(text);
            while (m.Growth.Count > MaxGrowth) m.Growth.RemoveAt(0);
            m.NotesSinceGrowth = 0;
            m.Failures = 0;
        }

        /// <summary>
        /// Background for the NPC's next line: newest growth, newest notes, and when nothing was digested yet the raw recent events
        /// (rule-made, free). Always short.
        /// </summary>
        public string ContextLine(string id, WorldLog log, int maxChars)
        {
            var parts = new List<string>();
            NpcMemory m;
            if (byId.TryGetValue(id, out m))
            {
                if (m.Growth.Count > 0) parts.Add(m.Growth[m.Growth.Count - 1]);
                for (int i = Math.Max(0, m.Notes.Count - 2); i < m.Notes.Count; i++) parts.Add(m.Notes[i]);
            }
            if (parts.Count == 0 && log != null)
            {
                foreach (WorldEvent e in log.About(id, 2)) parts.Add(e.ToText());
            }
            string joined = string.Join(" ", parts.ToArray());
            return joined.Length <= maxChars ? joined : joined.Substring(0, maxChars);
        }

        public List<NpcMemory> Export()
        {
            var copy = new List<NpcMemory>();
            foreach (NpcMemory m in byId.Values)
            {
                copy.Add(new NpcMemory
                {
                    Id = m.Id, Notes = new List<string>(m.Notes), Growth = new List<string>(m.Growth),
                    DigestedUpTo = m.DigestedUpTo, NotesSinceGrowth = m.NotesSinceGrowth, Failures = m.Failures, LastFailIndex = m.LastFailIndex,
                    Loyalty = m.Loyalty, Menace = m.Menace
                });
            }
            return copy;
        }

        public void Restore(IEnumerable<NpcMemory> saved)
        {
            byId.Clear();
            if (saved == null) return;
            foreach (NpcMemory m in saved)
            {
                if (m == null || string.IsNullOrEmpty(m.Id)) continue;
                if (m.Notes == null) m.Notes = new List<string>();
                if (m.Growth == null) m.Growth = new List<string>();
                while (m.Notes.Count > MaxNotes) m.Notes.RemoveAt(0);
                while (m.Growth.Count > MaxGrowth) m.Growth.RemoveAt(0);
                byId[m.Id] = m;
            }
        }
    }
}
