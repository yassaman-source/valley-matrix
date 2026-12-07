using System;
using System.Threading.Tasks;

namespace Valley.AI
{
    public sealed class NpcReply
    {
        public bool HasText;
        public string Text;
        public int Attempts;
        /// <summary>Why there is no text: "timeout", "no answer", or the gate's reason. The game plays a silent beat (a nod), never a canned line.</summary>
        public string Reason;
    }

    /// <summary>
    /// Live NPC conversation on the Npc lane. There are no scripted lines: the game waits for the model, every line passes
    /// OutputGate, a refused line is regenerated up to 3 times (cooler each time), and if nothing usable arrives the NPC stays silent.
    /// Call SpeakAsync from the main thread; the Unity layer pumps AiDispatcher.
    /// </summary>
    public sealed class NpcConversation
    {
        public const int MaxAttempts = 3;
        public const int LineTokens = 60;
        public const int DefaultAttemptTimeoutMs = 20000;

        private readonly AiGateway gateway;
        private readonly LaneScheduler scheduler;
        private readonly WorldLog log;
        private readonly NpcMemoryBook memory;

        public NpcConversation(AiGateway gateway, LaneScheduler scheduler, WorldLog log, NpcMemoryBook memory)
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            if (log == null) throw new ArgumentNullException(nameof(log));
            if (memory == null) throw new ArgumentNullException(nameof(memory));
            this.gateway = gateway; this.scheduler = scheduler; this.log = log; this.memory = memory;
        }

        /// <summary>True while a line is being waited for: the UI shows a "..." bubble and the game holds the scene.</summary>
        public int Waiting { get; private set; }

        /// <summary>How long one attempt may wait for its turn plus generation (the first line after loading the model is slow). Tests shorten it.</summary>
        public int AttemptTimeoutMs { get; set; } = DefaultAttemptTimeoutMs;

        /// <summary>The 18+ game: relaxes the OutputGate word list for adult villagers (never for children, never when strict).</summary>
        public bool Mature { get; set; }

        /// <summary>Hints from the player's own AI (docs/STORY_SYNC.md). Optional; adds one short line to the NPC's background.</summary>
        public StorySyncState Story { get; set; }
        /// <summary>Returns the current calendar line (season, festival id). Set by the Unity layer from the GameClock; null = none.</summary>
        public Func<string> CalendarLine { get; set; }

        public async Task<NpcReply> SpeakAsync(PersonaCard card, string lang, string mood, string friendship, string situation,
                                               bool strict, int day, int minuteOfDay)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            var reply = new NpcReply { Reason = "no answer" };
            string context = memory.ContextLine(card.id, log, CuriosityGate.MaxAnswerChars);
            if (Story != null)
            {
                string hint = Story.HintLine(card.id);
                if (hint.Length > 0) context = (context.Length > 0 ? context + " " : "") + hint;
            }
            float[] temperatures = { 0.7f, 0.5f, 0.3f };

            Waiting++;
            try
            {
                for (int attempt = 1; attempt <= MaxAttempts; attempt++)
                {
                    reply.Attempts = attempt;
                    string prompt = PersonaPrompt.BuildChatML(card, lang, mood, friendship, situation, context, strict, CalendarLine == null ? null : CalendarLine());
                    string raw = await RunAttemptAsync(card, prompt, temperatures[attempt - 1]);
                    if (raw == null) { reply.Reason = "timeout"; continue; }
                    GateResult g = OutputGate.Check(raw, strict, Mature && !strict && !DialogueRules.IsMinor(card));
                    if (!g.Ok) { reply.Reason = g.Reason; continue; }
                    if (HolidayGuard.MentionsEarthHoliday(g.Text)) { reply.Reason = "real-world holiday"; continue; }

                    reply.HasText = true;
                    reply.Text = g.Text;
                    reply.Reason = null;
                    log.Add(day, minuteOfDay, card.id, "said", "player", g.Text);
                    return reply;
                }
                return reply;
            }
            finally { Waiting--; }
        }

        private async Task<string> RunAttemptAsync(PersonaCard card, string prompt, float temperature)
        {
            var done = new TaskCompletionSource<string>();
            var job = new LaneJob
            {
                Lane = AiLane.Npc, Key = "npc:" + card.id, Label = "reply " + card.name,
                EstimatedTokens = LineTokens, Blocking = true
            };
            job.Work = async () =>
            {
                string text = null;
                try
                {
                    text = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = LineTokens, Temperature = temperature, TimeoutMs = AttemptTimeoutMs });
                }
                finally { done.TrySetResult(text); }
                return Math.Max(1, (text == null ? 0 : text.Length) / 4);
            };
            scheduler.Enqueue(job);

            Task finished = await Task.WhenAny(done.Task, Task.Delay(AttemptTimeoutMs));
            if (finished != done.Task)
            {
                scheduler.Cancel(job);       // never started (AI switched off or busy): give up cleanly
                return null;
            }
            return await done.Task;
        }
    }
}
