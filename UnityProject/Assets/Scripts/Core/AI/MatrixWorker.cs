using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Valley.AI
{
    /// <summary>
    /// The Matrix lane's job: watch the village log, write short diary notes about villagers, and (after a few notes) a line on
    /// how the character has grown. Rules own the truth; the model only phrases what the log says. Nothing here ever blocks the player,
    /// and a refused or failed result is simply dropped (the NPC keeps using the free rule-made recent-events line).
    /// </summary>
    public sealed class MatrixWorker
    {
        public const int MinEventsToDigest = 3;
        public const int NotesBeforeGrowth = 3;
        public const int MaxFailuresInARow = 3;
        public const int EventsBeforeRetry = 10;
        public const int DigestTokens = 48;
        public const int GrowTokens = 40;

        private readonly WorldLog log;
        private readonly NpcMemoryBook book;
        private readonly LaneScheduler scheduler;
        private readonly AiGateway gateway;
        private readonly Func<string, string> nameOf;
        private readonly List<string> knownNames = new List<string>();

        public MatrixWorker(WorldLog log, NpcMemoryBook book, LaneScheduler scheduler, AiGateway gateway,
                            IEnumerable<string> npcIds, Func<string, string> nameOf)
        {
            if (log == null) throw new ArgumentNullException(nameof(log));
            if (book == null) throw new ArgumentNullException(nameof(book));
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (nameOf == null) throw new ArgumentNullException(nameof(nameOf));
            this.log = log; this.book = book; this.scheduler = scheduler; this.gateway = gateway; this.nameOf = nameOf;
            if (npcIds != null)
                foreach (string id in npcIds) knownNames.Add(nameOf(id));
            Ids = npcIds == null ? new List<string>() : new List<string>(npcIds);
        }

        public IReadOnlyList<string> Ids { get; private set; }

        /// <summary>Current calendar line (season + festival id). Added to the diary prompts so notes never invent real-world holidays. null = none.</summary>
        public Func<string> CalendarLine { get; set; }

        private string Cal() { string c = CalendarLine == null ? null : CalendarLine(); return string.IsNullOrEmpty(c) ? "" : c + "\n"; }

        /// <summary>Looks at the log and queues Matrix jobs. Cheap; call every few seconds. Returns how many jobs were queued.</summary>
        public int Observe()
        {
            int queued = 0;
            for (int i = 0; i < Ids.Count; i++)
            {
                string id = Ids[i];
                NpcMemory m = book.Get(id);
                if (m.Failures >= MaxFailuresInARow)
                {
                    if (log.TotalAdded - m.LastFailIndex < EventsBeforeRetry) continue;
                    m.Failures = 0;
                }
                int fresh = log.CountAboutSince(id, m.DigestedUpTo);
                string name = nameOf(id);
                if (fresh >= MinEventsToDigest)
                {
                    string capturedId = id;
                    scheduler.Enqueue(new LaneJob
                    {
                        Lane = AiLane.Matrix, Key = "digest:" + id, Label = "notes on " + name,
                        EstimatedTokens = DigestTokens, Work = () => DigestAsync(capturedId)
                    });
                    queued++;
                }
                else if (m.NotesSinceGrowth >= NotesBeforeGrowth)
                {
                    string capturedId = id;
                    scheduler.Enqueue(new LaneJob
                    {
                        Lane = AiLane.Matrix, Key = "grow:" + id, Label = name + " grows",
                        EstimatedTokens = GrowTokens, Work = () => GrowAsync(capturedId)
                    });
                    queued++;
                }
            }
            return queued;
        }

        private async Task<int> DigestAsync(string id)
        {
            NpcMemory m = book.Get(id);
            var fresh = new List<WorldEvent>();
            foreach (WorldEvent e in log.About(id, 8)) if (e.Index > m.DigestedUpTo) fresh.Add(e);
            if (fresh.Count < MinEventsToDigest) return 0;    // an older job already did it

            var facts = new StringBuilder();
            var blob = new StringBuilder();
            foreach (WorldEvent e in fresh) { facts.Append("- ").Append(e.ToText()).Append('\n'); blob.Append(e.ToText()).Append(' '); }
            string name = nameOf(id);
            string prompt = Chat(
                "You keep a short diary for villagers in a gentle farming game. Write ONE plain sentence (at most 25 words) in third person " +
                "about what happened to " + name + ". Use only the facts given. No advice, no new names, no real-world holidays.",
                Cal() + "Facts:\n" + facts);
            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = DigestTokens, Temperature = 0.4f, TimeoutMs = 15000 });
            return Accept(id, reply, blob.ToString(), fresh[fresh.Count - 1].Index, false);
        }

        private async Task<int> GrowAsync(string id)
        {
            NpcMemory m = book.Get(id);
            if (m.NotesSinceGrowth < NotesBeforeGrowth || m.Notes.Count == 0) return 0;
            var notes = new StringBuilder();
            foreach (string n in m.Notes) notes.Append("- ").Append(n).Append('\n');
            string name = nameOf(id);
            string prompt = Chat(
                "You keep a short diary for villagers in a gentle farming game. Write ONE plain sentence (at most 20 words) about how " + name +
                " has changed or what " + name + " has learned. Use only the notes given. No advice, no new names, no real-world holidays.",
                Cal() + "Notes:\n" + notes);
            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = GrowTokens, Temperature = 0.4f, TimeoutMs = 15000 });
            return Accept(id, reply, string.Join(" ", m.Notes.ToArray()), -1, true);
        }

        private int Accept(string id, string reply, string sourceText, long digestedUpTo, bool growth)
        {
            GateResult g = OutputGate.Check(reply, true);
            int used = Math.Max(1, (reply == null ? 0 : reply.Length) / 4);
            NpcMemory m = book.Get(id);
            if (!g.Ok || HolidayGuard.MentionsEarthHoliday(g.Text) || InventsNames(g.Text, sourceText, id))
            {
                m.Failures++;
                m.LastFailIndex = log.TotalAdded;
                return used;
            }
            if (growth) book.AddGrowth(id, g.Text); else book.AddNote(id, g.Text, digestedUpTo);
            return used;
        }

        /// <summary>True if the text names a villager that is neither this one nor present in the source facts.</summary>
        private bool InventsNames(string text, string sourceText, string selfId)
        {
            string self = nameOf(selfId);
            string src = sourceText.ToLowerInvariant();
            for (int i = 0; i < knownNames.Count; i++)
            {
                string name = knownNames[i];
                if (string.IsNullOrEmpty(name) || name == self) continue;
                if (ContainsWord(text, name) && !src.Contains(name.ToLowerInvariant()) && !src.Contains(Ids[i])) return true;
            }
            return false;
        }

        private static bool ContainsWord(string hay, string word)
        {
            int from = 0;
            while (true)
            {
                int at = hay.IndexOf(word, from, StringComparison.OrdinalIgnoreCase);
                if (at < 0) return false;
                bool leftOk = at == 0 || !char.IsLetter(hay[at - 1]);
                int end = at + word.Length;
                bool rightOk = end >= hay.Length || !char.IsLetter(hay[end]);
                if (leftOk && rightOk) return true;
                from = at + 1;
            }
        }

        private static string Chat(string system, string user)
        {
            return "<|im_start|>system\n" + system + "<|im_end|>\n<|im_start|>user\n" + user + "<|im_end|>\n<|im_start|>assistant\n";
        }
    }
}
