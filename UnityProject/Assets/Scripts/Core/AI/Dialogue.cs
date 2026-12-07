using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Valley.AI
{
    /// <summary>
    /// The six answers of the dialogue wheel, in Mass Effect order: warm at the top, harsh at the bottom.
    /// Kind / Loyal = bond (loyalty). Neutral / Curious = calm. Firm / Harsh = pressure (menace). The tone is the only thing that
    /// decides the effect (a fixed table below); the model only writes the words.
    /// </summary>
    public enum DialogueTone { Kind = 0, Loyal = 1, Neutral = 2, Curious = 3, Firm = 4, Harsh = 5 }

    public static class DialogueTones
    {
        public const int LoyalUnlock = 2;      // the "I stand by you" answer needs a bond first
        public const int MaxLoyalty = 10;
        public const int MaxMenace = 10;

        public static readonly DialogueTone[] All =
        {
            DialogueTone.Kind, DialogueTone.Loyal, DialogueTone.Neutral, DialogueTone.Curious, DialogueTone.Firm, DialogueTone.Harsh
        };

        public static string Label(DialogueTone t) { return t.ToString().ToUpperInvariant(); }

        public static bool TryParse(string label, out DialogueTone tone)
        {
            tone = DialogueTone.Neutral;
            if (label == null) return false;
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(Label(All[i]), label.Trim(), StringComparison.OrdinalIgnoreCase)) { tone = All[i]; return true; }
            return false;
        }

        public static bool IsHard(DialogueTone t) { return t == DialogueTone.Firm || t == DialogueTone.Harsh; }

        public static int LoyaltyDelta(DialogueTone t)
        {
            switch (t)
            {
                case DialogueTone.Kind: return 1;
                case DialogueTone.Loyal: return 2;
                case DialogueTone.Firm: return -1;
                case DialogueTone.Harsh: return -2;
                default: return 0;
            }
        }

        public static int MenaceDelta(DialogueTone t)
        {
            switch (t)
            {
                case DialogueTone.Firm: return 1;
                case DialogueTone.Harsh: return 2;
                default: return 0;
            }
        }

        /// <summary>The tones offered to the player, top to bottom. 5 or 6 for an adult villager in a mature game, fewer otherwise.</summary>
        public static List<DialogueTone> Available(int loyalty, bool allowHard)
        {
            var l = new List<DialogueTone> { DialogueTone.Kind };
            if (loyalty >= LoyalUnlock) l.Add(DialogueTone.Loyal);
            l.Add(DialogueTone.Neutral);
            l.Add(DialogueTone.Curious);
            if (allowHard) { l.Add(DialogueTone.Firm); l.Add(DialogueTone.Harsh); }
            return l;
        }
    }

    /// <summary>Safety rules that live in C#, not in the model.</summary>
    public static class DialogueRules
    {
        /// <summary>Children, and any card without a known adult age, are never part of pressure or dark answers.</summary>
        public static bool IsMinor(PersonaCard c)
        {
            return c == null || c.tier == "child" || c.age < 18;
        }

        /// <summary>Firm and Harsh answers (and the relaxed word list) are for confirmed adults, mature games and adult villagers only.</summary>
        public static bool AllowsHardTones(PersonaCard c, bool mature, bool strict)
        {
            return mature && !strict && !IsMinor(c);
        }
    }

    [Serializable]
    public sealed class DialogueOption
    {
        public DialogueTone Tone;
        public string Text;     // what the player says
        public string Reply;    // what the villager answers; null until it has been written (written when picked, about 1 s)
    }

    [Serializable]
    public sealed class DialogueScene
    {
        public string NpcId;
        public long PreparedAtEvent;                 // log index of the newest event when it was written
        public string Opener;
        public List<DialogueOption> Options = new List<DialogueOption>();

        public DialogueOption Find(DialogueTone tone)
        {
            for (int i = 0; i < Options.Count; i++) if (Options[i].Tone == tone) return Options[i];
            return null;
        }

        public DialogueScene Clone()
        {
            var c = new DialogueScene { NpcId = NpcId, PreparedAtEvent = PreparedAtEvent, Opener = Opener };
            for (int i = 0; i < Options.Count; i++)
                c.Options.Add(new DialogueOption { Tone = Options[i].Tone, Text = Options[i].Text, Reply = Options[i].Reply });
            return c;
        }

        public bool HasAllReplies()
        {
            for (int i = 0; i < Options.Count; i++) if (string.IsNullOrEmpty(Options[i].Reply)) return false;
            return Options.Count > 0;
        }
    }

    /// <summary>The prepared scenes, one per villager. Saved with the game so what the 1.5B model wrote survives a restart and a switch to the light model. Thread-safe.</summary>
    public sealed class SceneBook
    {
        private readonly object gate = new object();
        private readonly Dictionary<string, DialogueScene> byId = new Dictionary<string, DialogueScene>();

        public int Count { get { lock (gate) { return byId.Count; } } }

        public DialogueScene Get(string npcId)
        {
            if (npcId == null) return null;
            lock (gate) { DialogueScene s; return byId.TryGetValue(npcId, out s) ? s : null; }
        }

        public void Set(DialogueScene scene)
        {
            if (scene == null || string.IsNullOrEmpty(scene.NpcId)) return;
            lock (gate) { byId[scene.NpcId] = scene; }
        }

        public List<DialogueScene> Export()
        {
            var copy = new List<DialogueScene>();
            lock (gate) { foreach (DialogueScene s in byId.Values) copy.Add(s.Clone()); }
            return copy;
        }

        public void Restore(IEnumerable<DialogueScene> saved)
        {
            lock (gate)
            {
                byId.Clear();
                if (saved == null) return;
                foreach (DialogueScene s in saved)
                    if (s != null && !string.IsNullOrEmpty(s.NpcId) && s.Options != null) byId[s.NpcId] = s.Clone();
            }
        }
    }

    /// <summary>
    /// Reads the model's text into a scene. Tolerant about formatting (bullets, numbers, quotes, lower case), strict about content:
    /// every line passes OutputGate, only expected tones count, the first of each tone wins, and a scene that lost more than one option is refused.
    /// </summary>
    public static class SceneParser
    {
        public static DialogueScene Parse(string npcId, string raw, IList<DialogueTone> expected, bool strict, bool relax, out string reason)
        {
            reason = null;
            if (string.IsNullOrWhiteSpace(raw)) { reason = "empty"; return null; }
            string opener = null;
            var found = new Dictionary<DialogueTone, string>();

            foreach (KeyValuePair<string, string> kv in ReadLabeled(raw))
            {
                string label = kv.Key;
                string text = kv.Value;
                if (label == "OPENER" || label == "NPC")
                {
                    if (opener != null) continue;
                    GateResult og = OutputGate.Check(text, strict, relax);
                    if (og.Ok && !HolidayGuard.MentionsEarthHoliday(og.Text)) opener = og.Text;
                    continue;
                }
                DialogueTone tone;
                if (!DialogueTones.TryParse(label, out tone)) continue;
                if (expected.IndexOf(tone) < 0 || found.ContainsKey(tone)) continue;
                GateResult g = OutputGate.Check(text, strict, relax);
                if (g.Ok && !HolidayGuard.MentionsEarthHoliday(g.Text)) found[tone] = g.Text;
            }

            if (opener == null) { reason = "no opener"; return null; }
            if (found.Count < Math.Max(2, expected.Count - 1)) { reason = "too few options"; return null; }

            var scene = new DialogueScene { NpcId = npcId, Opener = opener };
            for (int i = 0; i < DialogueTones.All.Length; i++)
            {
                string t;
                if (found.TryGetValue(DialogueTones.All[i], out t))
                    scene.Options.Add(new DialogueOption { Tone = DialogueTones.All[i], Text = t });
            }
            return scene;
        }

        /// <summary>Reads "LABEL: text" lines. Tolerant: bullets, numbers, ** and quotes are stripped; labels are upper-cased.</summary>
        private static List<KeyValuePair<string, string>> ReadLabeled(string raw)
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (string rawLine in raw.Split('\n'))
            {
                string line = StripLead(rawLine);
                int colon = line.IndexOf(':');
                if (colon <= 0 || colon > 12) continue;
                string label = line.Substring(0, colon).Trim().Trim('*', '_', '"').ToUpperInvariant();
                string text = line.Substring(colon + 1).Trim().Trim('*').Trim();
                if (text.Length == 0) continue;
                list.Add(new KeyValuePair<string, string>(label, text));
            }
            return list;
        }

        /// <summary>The villager's replies, one per tone ("KIND: ..."). Every reply passes OutputGate; the first of each tone wins; refused ones are simply missing.</summary>
        public static Dictionary<DialogueTone, string> ParseReplies(string raw, IList<DialogueTone> expected, bool strict, bool relax)
        {
            var found = new Dictionary<DialogueTone, string>();
            if (string.IsNullOrWhiteSpace(raw)) return found;
            foreach (KeyValuePair<string, string> kv in ReadLabeled(raw))
            {
                DialogueTone tone;
                if (!DialogueTones.TryParse(kv.Key, out tone)) continue;
                if (expected.IndexOf(tone) < 0 || found.ContainsKey(tone)) continue;
                GateResult g = OutputGate.Check(kv.Value, strict, relax);
                if (g.Ok && !HolidayGuard.MentionsEarthHoliday(g.Text)) found[tone] = g.Text;
            }
            return found;
        }

        private static string StripLead(string s)
        {
            int i = 0;
            while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == '-' || s[i] == '*' || s[i] == '#' || s[i] == '.' || s[i] == ')' || char.IsDigit(s[i]) || s[i] == '•')) i++;
            return s.Substring(i);
        }
    }

    /// <summary>
    /// Matrix-lane job: writes the opener and the dialogue wheel for a villager the player is likely to meet next.
    /// About 100 tokens of model output (about 2.7 s on the measured 1.5B model). The villager's REPLY is not written here; it is written when the
    /// player picks (about 1 s), which keeps the heat low and always matches what the player really chose.
    /// Scenes are kept in memory only: after an app kill they are simply written again.
    /// </summary>
    public sealed class SceneWriter
    {
        /// <summary>Estimate charged to the Matrix lane. Real use is about 100; the lane's bucket holds 72, and the overrun is repaid by later refill.</summary>
        public const int SceneTokens = 70;
        public const int SceneMaxTokens = 160;
        public const int MaxFailuresInARow = 3;
        public const int EventsBeforeRetry = 10;

        private readonly object gate = new object();
        private readonly WorldLog log;
        private readonly NpcMemoryBook book;
        private readonly LaneScheduler scheduler;
        private readonly AiGateway gateway;
        private readonly Func<string, PersonaCard> cardOf;
        private readonly SceneBook store;
        private readonly Dictionary<string, int> failures = new Dictionary<string, int>();
        private readonly Dictionary<string, long> lastFail = new Dictionary<string, long>();

        /// <summary>True for a confirmed-adult player in the 18+ game. Enables Firm and Harsh answers for adult villagers.</summary>
        public bool Mature { get; set; }
        /// <summary>True for a player who is not a confirmed adult (AgeGate). Overrides Mature.</summary>
        public bool Strict { get; set; }
        /// <summary>After a scene is written, also write the villager's reply to every answer in a second background job (so picking is instant and in the quality model's voice).</summary>
        public bool PrefetchReplies { get; set; } = true;
        public SceneBook Store { get { return store; } }
        /// <summary>Current calendar line (season + festival id) put into every prompt so villagers never invent real-world holidays. null = none.</summary>
        public Func<string> CalendarLine { get; set; }

        public SceneWriter(WorldLog log, NpcMemoryBook book, LaneScheduler scheduler, AiGateway gateway, Func<string, PersonaCard> cardOf, SceneBook store = null)
        {
            if (log == null) throw new ArgumentNullException(nameof(log));
            if (book == null) throw new ArgumentNullException(nameof(book));
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (cardOf == null) throw new ArgumentNullException(nameof(cardOf));
            this.log = log; this.book = book; this.scheduler = scheduler; this.gateway = gateway; this.cardOf = cardOf;
            this.store = store ?? new SceneBook();
        }

        public DialogueScene Get(string npcId)
        {
            return store.Get(npcId);
        }

        /// <summary>A scene is fresh until something new happens to or with that villager.</summary>
        public bool IsFresh(string npcId)
        {
            DialogueScene s = store.Get(npcId);
            return s != null && log.CountAboutSince(npcId, s.PreparedAtEvent) == 0;
        }

        /// <summary>Queues a Matrix job to write (or rewrite) the scene. Returns false when it is fresh already or the villager is paused after repeated failures.</summary>
        public bool Request(string npcId)
        {
            PersonaCard card = cardOf(npcId);
            if (card == null) return false;
            lock (gate)
            {
                DialogueScene s = store.Get(npcId);
                if (s != null && log.CountAboutSince(npcId, s.PreparedAtEvent) == 0) return false;
                int f;
                failures.TryGetValue(npcId, out f);
                if (f >= MaxFailuresInARow)
                {
                    long at;
                    lastFail.TryGetValue(npcId, out at);
                    if (log.TotalAdded - at < EventsBeforeRetry) return false;
                    failures[npcId] = 0;
                }
            }
            string id = npcId;
            scheduler.Enqueue(new LaneJob
            {
                Lane = AiLane.Matrix, Key = "scene:" + id, Label = "scene " + card.name,
                EstimatedTokens = SceneTokens, Work = () => WriteAsync(id)
            });
            return true;
        }

        private async Task<int> WriteAsync(string id)
        {
            PersonaCard card = cardOf(id);
            if (card == null) return 0;
            NpcMemory bond = book.Get(id);
            bool hard = DialogueRules.AllowsHardTones(card, Mature, Strict);
            List<DialogueTone> tones = DialogueTones.Available(bond.Loyalty, hard);
            long at = log.TotalAdded - 1;
            string prompt = BuildPrompt(card, bond, tones);

            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = SceneMaxTokens, Temperature = 0.7f, TimeoutMs = 20000 });
            int used = Math.Max(1, (reply == null ? 0 : reply.Length) / 4);
            string reason;
            DialogueScene scene = SceneParser.Parse(id, reply, tones, Strict, hard && Mature, out reason);
            lock (gate)
            {
                if (scene == null)
                {
                    int f;
                    failures.TryGetValue(id, out f);
                    failures[id] = f + 1;
                    lastFail[id] = log.TotalAdded;
                    return used;
                }
                scene.PreparedAtEvent = at;
                store.Set(scene);
                failures.Remove(id);
            }
            if (PrefetchReplies) EnqueueReplies(id);
            return used;
        }

        private void EnqueueReplies(string id)
        {
            PersonaCard card = cardOf(id);
            if (card == null) return;
            scheduler.Enqueue(new LaneJob
            {
                Lane = AiLane.Matrix, Key = "replies:" + id, Label = "replies " + card.name,
                EstimatedTokens = SceneTokens, Work = () => WriteRepliesAsync(id)
            });
        }

        // Best effort: whatever reply is missing afterwards is written live when the player picks that answer.
        private async Task<int> WriteRepliesAsync(string id)
        {
            PersonaCard card = cardOf(id);
            DialogueScene scene = store.Get(id);
            if (card == null || scene == null || scene.HasAllReplies()) return 0;
            bool hard = DialogueRules.AllowsHardTones(card, Mature, Strict);
            var tones = new List<DialogueTone>();
            for (int i = 0; i < scene.Options.Count; i++) if (string.IsNullOrEmpty(scene.Options[i].Reply)) tones.Add(scene.Options[i].Tone);

            string prompt = BuildRepliesPrompt(card, book.Get(id), scene, tones);
            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = 240, Temperature = 0.7f, TimeoutMs = 30000 });
            int used = Math.Max(1, (reply == null ? 0 : reply.Length) / 4);
            Dictionary<DialogueTone, string> found = SceneParser.ParseReplies(reply, tones, Strict, hard && Mature);
            if (!ReferenceEquals(store.Get(id), scene)) return used;      // the scene was rewritten meanwhile: these replies belong to the old one
            foreach (KeyValuePair<DialogueTone, string> kv in found)
            {
                DialogueOption o = scene.Find(kv.Key);
                if (o != null && string.IsNullOrEmpty(o.Reply)) o.Reply = kv.Value;
            }
            return used;
        }

        private string BuildRepliesPrompt(PersonaCard card, NpcMemory bond, DialogueScene scene, List<DialogueTone> tones)
        {
            var rules = new StringBuilder();
            rules.Append("You write a villager's replies in a dramatic village story game for adults. ");
            rules.Append("Answer with exactly these lines, one per line, and nothing else:\n");
            for (int i = 0; i < tones.Count; i++)
                rules.Append(DialogueTones.Label(tones[i])).Append(": ").Append(card.name).Append("'s reply to that answer (max 20 words)\n");
            rules.Append("Stay in character. No violence against people, no sexual content, no real names, nothing about children. Never mention real-world holidays.");

            var user = new StringBuilder();
            user.Append("Character: ").Append(PersonaPrompt.BuildCard(card, "en")).Append('\n');
            user.Append("Trust in the player: ").Append(bond.Loyalty).Append("/10. Fear of the player: ").Append(bond.Menace).Append("/10.\n");
            user.Append(card.name).Append(" said: ").Append(scene.Opener).Append('\n');
            for (int i = 0; i < tones.Count; i++)
            {
                DialogueOption o = scene.Find(tones[i]);
                user.Append("Player answer (").Append(DialogueTones.Label(tones[i])).Append("): ").Append(o.Text).Append('\n');
            }
            if (CalendarLine != null) { string cl = CalendarLine(); if (!string.IsNullOrEmpty(cl)) user.Append(cl).Append('\n'); }
            user.Append("Write the replies.");
            return "<|im_start|>system\n" + rules + "<|im_end|>\n<|im_start|>user\n" + user + "<|im_end|>\n<|im_start|>assistant\n";
        }

        private string BuildPrompt(PersonaCard card, NpcMemory bond, List<DialogueTone> tones)
        {
            var rules = new StringBuilder();
            rules.Append("You write a short conversation for a dramatic village story game for adults, in the style of a dialogue wheel. ");
            rules.Append("Answer with exactly these lines, one per line, and nothing else:\n");
            rules.Append("OPENER: what ").Append(card.name).Append(" says first (max 20 words)\n");
            for (int i = 0; i < tones.Count; i++)
                rules.Append(DialogueTones.Label(tones[i])).Append(": ").Append(Describe(tones[i])).Append(" (max 12 words, spoken by the player, first person)\n");
            rules.Append("No violence against people, no insults about the body, no sexual content, no real names, nothing about children. Never mention real-world holidays.");

            string context = book.ContextLine(card.id, log, CuriosityGate.MaxAnswerChars);
            var user = new StringBuilder();
            user.Append("Character: ").Append(PersonaPrompt.BuildCard(card, "en")).Append('\n');
            user.Append("Trust in the player: ").Append(bond.Loyalty).Append("/10. Fear of the player: ").Append(bond.Menace).Append("/10.\n");
            if (!string.IsNullOrEmpty(context)) user.Append("Recent: ").Append(context).Append('\n');
            if (CalendarLine != null) { string cl = CalendarLine(); if (!string.IsNullOrEmpty(cl)) user.Append(cl).Append('\n'); }
            user.Append("Write the scene.");
            return "<|im_start|>system\n" + rules + "<|im_end|>\n<|im_start|>user\n" + user + "<|im_end|>\n<|im_start|>assistant\n";
        }

        private static string Describe(DialogueTone t)
        {
            switch (t)
            {
                case DialogueTone.Kind: return "a warm, caring answer";
                case DialogueTone.Loyal: return "a promise to stand by them";
                case DialogueTone.Neutral: return "a calm, practical answer";
                case DialogueTone.Curious: return "a question that learns more";
                case DialogueTone.Firm: return "a stern answer that sets a limit";
                default: return "a cold, intimidating answer";
            }
        }
    }

    /// <summary>
    /// What happens when the player picks one answer: the tone's fixed effect on the villager (rules), a log event for the Matrix lane,
    /// then the villager's reply: instant if already written, otherwise written now on the NPC lane (the game waits about 1 s, then silence if nothing passes the gate).
    /// </summary>
    public sealed class DialogueRunner
    {
        private readonly SceneWriter scenes;
        private readonly NpcConversation talk;
        private readonly NpcMemoryBook book;
        private readonly WorldLog log;
        private readonly Func<string, PersonaCard> cardOf;

        public DialogueRunner(SceneWriter scenes, NpcConversation talk, NpcMemoryBook book, WorldLog log, Func<string, PersonaCard> cardOf)
        {
            if (scenes == null) throw new ArgumentNullException(nameof(scenes));
            if (talk == null) throw new ArgumentNullException(nameof(talk));
            if (book == null) throw new ArgumentNullException(nameof(book));
            if (log == null) throw new ArgumentNullException(nameof(log));
            if (cardOf == null) throw new ArgumentNullException(nameof(cardOf));
            this.scenes = scenes; this.talk = talk; this.book = book; this.log = log; this.cardOf = cardOf;
        }

        public async Task<NpcReply> PickAsync(string npcId, DialogueTone tone, int day, int minuteOfDay)
        {
            PersonaCard card = cardOf(npcId);
            DialogueScene scene = scenes.Get(npcId);
            DialogueOption option = scene == null ? null : scene.Find(tone);
            if (card == null || option == null) return new NpcReply { Reason = "no option" };

            book.ApplyTone(npcId, tone);
            log.Add(day, minuteOfDay, "player", "chose", npcId, DialogueTones.Label(tone) + ": " + option.Text);

            if (!string.IsNullOrEmpty(option.Reply))
                return new NpcReply { HasText = true, Text = option.Reply, Attempts = 0 };

            NpcMemory m = book.Get(npcId);
            string mood = m.Menace >= 5 ? "wary" : m.Loyalty >= 3 ? "warm" : "calm";
            string friendship = m.Loyalty >= 6 ? "devoted" : m.Loyalty >= 2 ? "friendly" : m.Loyalty <= -3 ? "hostile" : "neutral";
            string situation = "The player answers you (" + tone.ToString().ToLowerInvariant() + " tone): \"" + option.Text + "\" Reply in character in one short sentence.";
            NpcReply reply = await talk.SpeakAsync(card, "en", mood, friendship, situation, scenes.Strict, day, minuteOfDay);
            if (reply.HasText) option.Reply = reply.Text;
            return reply;
        }
    }
}
