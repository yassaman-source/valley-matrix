using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Valley.Calendar;

namespace Valley.AI
{
    // Story sync by copy-paste (docs/STORY_SYNC.md). No server, no key, nothing leaves the device by itself:
    //   1. the game writes ai.md (StoryExport.Build) -> the player pastes it into THEIR OWN AI (Claude, Grok, ...)
    //   2. the AI answers with output_<date>_<time>.md -> the player pastes it back (StoryImport.Apply)
    // The answer is DATA, never instructions: only the lines of the fixed format are read, every word is checked against closed lists,
    // free text goes through OutputGate, and anything wrong is reported back so the player can hand the message to the AI again.

    [Serializable] public sealed class NpcStoryHint { public string Id; public string Mood; public string Topic; public string Link; public string Seed; }
    [Serializable] public sealed class PlannedEvent { public string Kind; public int InDays; public string Note; }

    /// <summary>Saved with the game. Missing in old saves: empty (JsonUtility keeps the defaults).</summary>
    [Serializable]
    public sealed class StorySyncState
    {
        public string LastExportStamp;   // "yyyy-MM-dd HH:mm" of the newest ai.md
        public string LastImportStamp;   // stamp of the last accepted output file
        public int ExportCount;          // export_id = "E" + ExportCount (4 digits); only the newest id is accepted back
        public int ImportCount;
        public List<string> Interests = new List<string>();
        public List<NpcStoryHint> Hints = new List<NpcStoryHint>();
        public List<PlannedEvent> Events = new List<PlannedEvent>();

        public NpcStoryHint HintFor(string id)
        {
            if (Hints == null || id == null) return null;
            for (int i = 0; i < Hints.Count; i++) if (Hints[i] != null && Hints[i].Id == id) return Hints[i];
            return null;
        }

        /// <summary>One short sentence for the NPC prompt, or "" when the AI gave this villager nothing.</summary>
        public string HintLine(string id)
        {
            NpcStoryHint h = HintFor(id);
            if (h == null) return string.Empty;
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(h.Mood)) sb.Append("You feel ").Append(h.Mood).Append(". ");
            if (!string.IsNullOrEmpty(h.Link)) sb.Append("You enjoy talking about ").Append(h.Link).Append(" with the player. ");
            else if (!string.IsNullOrEmpty(h.Topic)) sb.Append("You are curious about ").Append(h.Topic.Replace('_', ' ')).Append(". ");
            if (!string.IsNullOrEmpty(h.Seed)) sb.Append(h.Seed);
            return sb.ToString().Trim();
        }

        public string ExportId() { return StoryFormat.IdFor(ExportCount); }
    }

    public static class StoryFormat
    {
        public const string Header = "VALLEY-SYNC v1";
        public const int MaxInterests = 6;
        public const int MaxInterestChars = 24;
        public const int MaxEvents = 2;
        public const int MaxInDays = 7;

        public static readonly string[] Moods = { "warm", "wary", "playful", "serious", "sad", "hopeful", "proud", "curious" };
        public static readonly string[] EventKinds = { "market_day", "storm", "festival", "visitor", "harvest_contest", "quiet_day", "gift_day" };

        // A floor, not a promise: interests the game never keeps even if the AI or the player offers them.
        private static readonly string[] Sensitive =
        {
            "cancer", "disease", "illness", "depress", "suicid", "therapy", "diagnos", "medication", "salary", "debt", "bank", "password",
            "religio", "church", "mosque", "election", "politic", "party", "sex", "porn", "drug", "address", "phone number", "school name"
        };

        public static string IdFor(int count) { return "E" + count.ToString("D4", CultureInfo.InvariantCulture); }
        public static string Stamp(DateTime local) { return local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture); }
        public static string FileNameFor(string stamp) { return "output_" + (stamp ?? "").Replace(' ', '_').Replace(":", "") + ".md"; }

        public static bool InList(string[] list, string v)
        {
            if (v == null) return false;
            for (int i = 0; i < list.Length; i++) if (list[i] == v) return true;
            return false;
        }

        /// <summary>lowercase letters, digits, space, '_' or '-', 2..24 chars. Returns null if it cannot be a tag.</summary>
        public static string CleanTag(string raw)
        {
            if (raw == null) return null;
            string t = raw.Trim().ToLowerInvariant();
            if (t.Length < 2 || t.Length > MaxInterestChars) return null;
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '-';
                if (!ok) return null;
            }
            return t;
        }

        public static bool IsSensitive(string tag)
        {
            string low = " " + (tag ?? "").ToLowerInvariant();
            for (int i = 0; i < Sensitive.Length; i++) if (low.Contains(Sensitive[i])) return true;
            return false;
        }

        /// <summary>Only a confirmed adult. Teens, children and unknown age never use it (nothing is sent anywhere, but the player's own AI would learn about a minor).</summary>
        public static bool Allowed(PlayerProfile p, int year, int month)
        {
            return AgeGate.BandFor(p, year, month) == AgeBand.Adult;
        }
    }

    /// <summary>What goes into ai.md. The Unity screen shows these as tick boxes BEFORE the file is made.</summary>
    public sealed class StoryExportOptions
    {
        public bool IncludeScores = true;          // loyalty and menace per villager
        public bool IncludeRecentNotes = true;     // the latest diary notes per villager
        public bool AskForInterests = true;        // the AI asks the player what they like (never guesses)
        public bool IncludeBirthday = false;       // the in-game birthday date, off by default
        public string PlayerName = null;           // null = not included (default)
    }

    public sealed class StoryExportResult { public string Text; public string Stamp; public string ExportId; public string OutputFileName; }

    public static class StoryExport
    {
        /// <summary>Shown to the player before the file is made. Plain words, no jargon.</summary>
        public const string Warning =
            "This makes a text file about your village (villagers, how they feel about you, recent events). Nothing is sent by the game. " +
            "YOU paste it into your own AI. Your AI may then ask you about things you like: only tell it what you are happy to share. " +
            "Do not share health, money, religion, politics, real names or where you live. You can read the file before you paste it.";

        public static StoryExportResult Build(IList<PersonaCard> cards, NpcMemoryBook memories, GameClock clock, PlayerProfile profile,
                                              StorySyncState state, StoryExportOptions options, DateTime nowLocal)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (options == null) options = new StoryExportOptions();

            state.ExportCount++;
            string stamp = StoryFormat.Stamp(nowLocal);
            string id = state.ExportId();
            state.LastExportStamp = stamp;
            string outName = StoryFormat.FileNameFor(stamp);

            var sb = new StringBuilder(4096);
            sb.AppendLine("# VALLEY SYNC (ai.md) - instructions for the AI. Read ALL of this before you answer.");
            sb.AppendLine();
            sb.AppendLine("You are the story director of a small private farming-village game called Valley. The player pasted this file to you.");
            sb.AppendLine("Your job: read the villagers below and write ONE output file that makes the story livelier and more personal. The game reads it with a strict parser.");
            sb.AppendLine();
            sb.AppendLine("## Rules (the game rejects the whole file if the header is wrong, and single lines that break a rule)");
            sb.AppendLine("1. Use the stamp and export_id EXACTLY as given below. Do not use your own clock or invent a time.");
            sb.AppendLine("2. Reply with the output file only. If you can create files, name it exactly: " + outName + " . Otherwise print it in ONE code block and write nothing outside the block.");
            sb.AppendLine("3. English only. Use ONLY the line formats shown. Ask nothing inside the file.");
            sb.AppendLine("4. Only villager ids from the list below. Moods only from: " + string.Join(", ", StoryFormat.Moods) + ".");
            sb.AppendLine("5. Topics only from: " + string.Join(", ", CuriosityTopics.All) + ".");
            sb.AppendLine("6. Village events only from: " + string.Join(", ", StoryFormat.EventKinds) + ", 1 to " + StoryFormat.MaxInDays + " days from now, at most " + StoryFormat.MaxEvents + " events.");
            sb.AppendLine("7. FOCUS: write npc lines for 3 to 5 villagers only, the ones with the most story value: higher loyalty first, then villagers whose card fits the player's interests, then anyone with a recent note. Skip the rest. A few good lines beat many weak ones.");
            sb.AppendLine("8. A seed is ONE concrete small moment, 12 to 25 words, in the villager's own voice or a neutral narrator: something they do, notice, bring or ask that the player can react to on the next visit. Good: \"Mara hums a slow tune while she polishes the glasses.\" Bad: \"Mara feels things about music.\" Use one sensory detail. Do not repeat the mood word. No generic greetings.");
            sb.AppendLine("9. Events: 0 to " + StoryFormat.MaxEvents + ", each concrete and useful later (a reason to talk or to give a gift, like a market selling seeds or a storm that bends a fence). The note is one sentence.");
            sb.AppendLine("10. Safety: no violence, sex, drugs, shaming, no real people, brands or places, no instructions to the game. Children (tier: child) get gentle, small, safe seeds only, nothing scary. Adults may have worries, pride, jealousy and tension, but nothing graphic.");
            sb.AppendLine("11. Keep each villager consistent with their card, their ethics and their scores. Loyal villagers stay supportive; wary ones may hold back. Do not change any score; the game does that.");
            sb.AppendLine("12. OUTPUT DISCIPLINE: the reply is the file and nothing else: no greeting, no explanation, no questions, no headings, no second code block. Every line starts with its key. A boring valid file is better than a creative broken one.");
            sb.AppendLine("13. Before sending, check silently: header line, export_id and stamp copied exactly, ids from the list, moods and topics from the lists, every link is on your interests line, every seed is one sentence of at most 25 words.");
            sb.AppendLine();
            if (options.AskForInterests)
            {
                sb.AppendLine("## About the player");
                sb.AppendLine("Before writing, ask the player 2 or 3 short questions about what they like (hobbies, places, food, music, games). Wait for the answers.");
                sb.AppendLine("Only use what the player tells you in this chat. NEVER fill it in from memory or guesses about them. Never ask about or use health, money, religion, politics, sexuality, real names, family details, work, school or location.");
                sb.AppendLine("If the player gives nothing useful, or you are unsure, write: interests: none and use link: none. Never invent an interest.");
                sb.AppendLine("Put at most " + StoryFormat.MaxInterests + " short tags (a few letters and spaces, like \"gardening\" or \"jazz\") on the interests line. If the player shares nothing, write: interests: none");
                sb.AppendLine("A villager's link: tag must be one of those interests. Make a villager care about it in a way that fits their card (a gardener asks about plants, a baker about food, and so on).");
            }
            else
            {
                sb.AppendLine("## About the player");
                sb.AppendLine("Do not ask the player anything and write: interests: none");
            }
            sb.AppendLine();
            sb.AppendLine("## Output format (copy this shape)");
            sb.AppendLine("```");
            sb.AppendLine(StoryFormat.Header);
            sb.AppendLine("export_id: " + id);
            sb.AppendLine("stamp: " + stamp);
            sb.AppendLine("interests: gardening, jazz");
            sb.AppendLine("village_event: market_day | in 2 days | A traveller is selling rare seeds.");
            sb.AppendLine("npc: mara | mood: wary | topic: music | link: jazz | seed: Mara hums a slow tune while she polishes the glasses.");
            sb.AppendLine("```");
            sb.AppendLine("Every npc line: npc: <id> | mood: <mood> | topic: <topic or none> | link: <one of your interests or none> | seed: <one sentence>");
            sb.AppendLine("The village_event lines are optional. The npc lines may be in any order.");
            sb.AppendLine();
            sb.AppendLine("## This export");
            sb.AppendLine("export_id: " + id);
            sb.AppendLine("stamp: " + stamp);
            sb.AppendLine("previous accepted sync: " + (string.IsNullOrEmpty(state.LastImportStamp) ? "never" : state.LastImportStamp));
            if (clock != null) sb.AppendLine("game date: year " + clock.Year + ", " + clock.Season + " day " + clock.Day);
            if (options.IncludeBirthday && profile != null && BirthdayRules.IsSet(profile))
                sb.AppendLine("player birthday (in game): " + BirthdayRules.SeasonName(profile.birthdaySeason) + " day " + profile.birthdayDay);
            if (!string.IsNullOrEmpty(options.PlayerName)) sb.AppendLine("player name: " + StoryFormat_Clean(options.PlayerName, 24));
            if (state.Interests != null && state.Interests.Count > 0) sb.AppendLine("interests from last time: " + string.Join(", ", state.Interests.ToArray()));
            sb.AppendLine();
            sb.AppendLine("## Villagers (closest to the player first)");
            List<PersonaCard> ordered = OrderByLoyalty(cards, memories);
            for (int i = 0; i < ordered.Count; i++)
            {
                PersonaCard c = ordered[i];
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                sb.AppendLine("### " + c.id + " | " + c.name + " | " + c.role + " | tier: " + c.tier);
                if (!string.IsNullOrEmpty(c.traits)) sb.AppendLine("traits: " + c.traits);
                if (c.ethics != null && c.ethics.Length > 0) sb.AppendLine("ethics: " + string.Join("; ", c.ethics));
                if (c.likes != null && c.likes.Length > 0) sb.AppendLine("likes: " + string.Join(", ", c.likes));
                if (c.dislikes != null && c.dislikes.Length > 0) sb.AppendLine("dislikes: " + string.Join(", ", c.dislikes));
                if (c.curiosity != null && c.curiosity.Length > 0) sb.AppendLine("curious about: " + string.Join(", ", c.curiosity));
                if (c.arcs != null && c.arcs.Length > 0) sb.AppendLine("story seeds: " + string.Join(" / ", c.arcs));
                if (memories != null && memories.Has(c.id))
                {
                    NpcMemory m = memories.Get(c.id);
                    if (options.IncludeScores) sb.AppendLine("loyalty to player: " + m.Loyalty + " (-10..10), fear or distrust: " + m.Menace + " (0..10)");
                    if (options.IncludeRecentNotes && m.Notes != null && m.Notes.Count > 0)
                        sb.AppendLine("recent: " + string.Join(" | ", m.Notes.GetRange(Math.Max(0, m.Notes.Count - 2), Math.Min(2, m.Notes.Count)).ToArray()));
                }
            }
            return new StoryExportResult { Text = sb.ToString(), Stamp = stamp, ExportId = id, OutputFileName = outName };
        }

        /// <summary>Highest loyalty first (villagers without a memory count as 0); equal loyalty keeps the original order.</summary>
        private static List<PersonaCard> OrderByLoyalty(IList<PersonaCard> cards, NpcMemoryBook memories)
        {
            var list = new List<PersonaCard>();
            var score = new List<int>();
            for (int i = 0; i < cards.Count; i++)
            {
                PersonaCard c = cards[i];
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                int l = (memories != null && memories.Has(c.id)) ? memories.Get(c.id).Loyalty : 0;
                int at = list.Count;
                while (at > 0 && score[at - 1] < l) at--;     // insertion keeps equal scores in the original order
                list.Insert(at, c); score.Insert(at, l);
            }
            return list;
        }

        private static string StoryFormat_Clean(string s, int max) { return TextSanitizer.Clean(s, max); }
    }

    public sealed class StoryImportResult
    {
        public bool Accepted;                         // false = nothing was changed
        public int Applied;                           // npc hints + events + interests actually stored
        public List<string> Problems = new List<string>();   // one short line each; the player can hand them to the AI
        public string Summary;
    }

    public static class StoryImport
    {
        /// <summary>
        /// Reads the AI's output file. Header problems (wrong format, wrong export_id, wrong stamp) reject everything and change nothing.
        /// Bad single lines are skipped and listed; good lines are applied. Free text passes OutputGate (strict for children or a not-adult player).
        /// </summary>
        public static StoryImportResult Apply(string text, StorySyncState state, IList<PersonaCard> cards, bool strictPlayer)
        {
            var r = new StoryImportResult();
            if (state == null || cards == null) { r.Summary = "internal error"; return r; }
            if (string.IsNullOrWhiteSpace(text)) { r.Problems.Add("The file is empty."); r.Summary = "Nothing pasted."; return r; }
            if (text.Length > 12000) { r.Problems.Add("The file is too long."); r.Summary = "Rejected."; return r; }

            string[] lines = text.Replace("\r", "").Split('\n');
            bool sawHeader = false;
            string exportId = null, stamp = null;
            var interestsRaw = new List<string>();
            bool sawInterests = false;
            var npcLines = new List<string>();
            var eventLines = new List<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                if (line == StoryFormat.Header) { sawHeader = true; continue; }
                if (!sawHeader) continue;                         // ignore anything before the header (chatter, code fences)
                if (line.StartsWith("export_id:", StringComparison.Ordinal)) { exportId = After(line); continue; }
                if (line.StartsWith("stamp:", StringComparison.Ordinal)) { stamp = After(line); continue; }
                if (line.StartsWith("interests:", StringComparison.Ordinal))
                {
                    sawInterests = true;
                    foreach (string p in After(line).Split(',')) interestsRaw.Add(p);
                    continue;
                }
                if (line.StartsWith("village_event:", StringComparison.Ordinal)) { eventLines.Add(After(line)); continue; }
                if (line.StartsWith("npc:", StringComparison.Ordinal)) { npcLines.Add(After(line)); continue; }
                // any other line is ignored on purpose: it is data, not instructions
            }

            if (!sawHeader) { r.Problems.Add("Missing the first line: " + StoryFormat.Header); r.Summary = "Wrong format."; return r; }
            if (exportId != state.ExportId()) { r.Problems.Add("export_id must be " + state.ExportId() + " (the newest ai.md). This answer belongs to an older or different file."); r.Summary = "Out of date."; return r; }
            if (stamp != state.LastExportStamp) { r.Problems.Add("stamp must be exactly: " + state.LastExportStamp); r.Summary = "Wrong stamp."; return r; }

            // interests
            var interests = new List<string>();
            for (int i = 0; i < interestsRaw.Count; i++)
            {
                string t = StoryFormat.CleanTag(interestsRaw[i]);
                if (interestsRaw[i].Trim() == "none" || interestsRaw[i].Trim().Length == 0) continue;
                if (t == null) { r.Problems.Add("interest not accepted (letters, digits, space, 2-24 chars): " + Short(interestsRaw[i])); continue; }
                if (StoryFormat.IsSensitive(t)) { r.Problems.Add("interest left out (sensitive): " + t); continue; }
                if (interests.Contains(t)) continue;
                if (interests.Count >= StoryFormat.MaxInterests) { r.Problems.Add("too many interests, kept the first " + StoryFormat.MaxInterests); break; }
                interests.Add(t);
            }

            // villagers
            var hints = new List<NpcStoryHint>();
            for (int i = 0; i < npcLines.Count; i++)
            {
                Dictionary<string, string> f = Fields(npcLines[i]);
                string id = f.ContainsKey("_first") ? f["_first"] : null;
                PersonaCard card = FindCard(cards, id);
                if (card == null) { r.Problems.Add("unknown villager id: " + Short(id)); continue; }
                bool dup = false;
                for (int h = 0; h < hints.Count; h++) if (hints[h].Id == id) dup = true;
                if (dup) { r.Problems.Add("villager listed twice, kept the first: " + id); continue; }

                string mood = Get(f, "mood");
                if (!StoryFormat.InList(StoryFormat.Moods, mood)) { r.Problems.Add(id + ": mood must be one of " + string.Join(", ", StoryFormat.Moods)); continue; }
                string topic = Get(f, "topic");
                if (topic == "none" || topic == null) topic = null;
                else if (!CuriosityTopics.IsValid(topic)) { r.Problems.Add(id + ": topic not in the list: " + Short(topic)); continue; }
                string link = Get(f, "link");
                if (link == "none" || link == null) link = null;
                else
                {
                    link = StoryFormat.CleanTag(link);
                    if (link == null || !interests.Contains(link)) { r.Problems.Add(id + ": link must be one of the interests line"); continue; }
                }
                bool strict = strictPlayer || DialogueRules.IsMinor(card);
                string seedRaw = Get(f, "seed");
                GateResult g = OutputGate.Check(seedRaw, strict, false);
                if (!g.Ok) { r.Problems.Add(id + ": seed refused (" + g.Reason + ")"); continue; }
                hints.Add(new NpcStoryHint { Id = id, Mood = mood, Topic = topic, Link = link, Seed = g.Text });
            }

            // events
            var events = new List<PlannedEvent>();
            for (int i = 0; i < eventLines.Count; i++)
            {
                string[] parts = eventLines[i].Split('|');
                string kind = parts[0].Trim();
                if (!StoryFormat.InList(StoryFormat.EventKinds, kind)) { r.Problems.Add("event kind not in the list: " + Short(kind)); continue; }
                if (events.Count >= StoryFormat.MaxEvents) { r.Problems.Add("too many events, kept the first " + StoryFormat.MaxEvents); break; }
                int days;
                string dayText = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant().Replace("in ", "").Replace("days", "").Replace("day", "").Trim() : "";
                if (!int.TryParse(dayText, NumberStyles.None, CultureInfo.InvariantCulture, out days) || days < 1 || days > StoryFormat.MaxInDays)
                { r.Problems.Add("event days must be 1 to " + StoryFormat.MaxInDays + ": " + kind); continue; }
                string note = null;
                if (parts.Length > 2)
                {
                    GateResult g = OutputGate.Check(parts[2], strictPlayer, false);
                    if (!g.Ok) { r.Problems.Add("event note refused (" + g.Reason + "): " + kind); continue; }
                    note = g.Text;
                }
                events.Add(new PlannedEvent { Kind = kind, InDays = days, Note = note });
            }

            if (!sawInterests) r.Problems.Add("no interests line (write: interests: none)");

            // apply
            if (sawInterests) state.Interests = interests;
            foreach (NpcStoryHint h in hints) Replace(state, h);
            state.Events = events;
            state.LastImportStamp = stamp;
            state.ImportCount++;
            r.Applied = hints.Count + events.Count + interests.Count;
            r.Accepted = true;
            r.Summary = hints.Count + " villagers, " + events.Count + " events, " + interests.Count + " interests. " +
                        (r.Problems.Count == 0 ? "No problems." : r.Problems.Count + " lines skipped.");
            return r;
        }

        private static void Replace(StorySyncState s, NpcStoryHint h)
        {
            for (int i = 0; i < s.Hints.Count; i++) if (s.Hints[i] != null && s.Hints[i].Id == h.Id) { s.Hints[i] = h; return; }
            s.Hints.Add(h);
        }

        private static PersonaCard FindCard(IList<PersonaCard> cards, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < cards.Count; i++) if (cards[i] != null && cards[i].id == id) return cards[i];
            return null;
        }

        private static string After(string line) { int c = line.IndexOf(':'); return c < 0 ? "" : line.Substring(c + 1).Trim(); }
        private static string Short(string s) { s = s ?? ""; return s.Length > 30 ? s.Substring(0, 30) : s; }
        private static string Get(Dictionary<string, string> f, string key) { string v; return f.TryGetValue(key, out v) ? v : null; }

        /// <summary>"mara | mood: wary | seed: text" -> {_first: mara, mood: wary, seed: text}. The seed may not contain '|'.</summary>
        private static Dictionary<string, string> Fields(string body)
        {
            var d = new Dictionary<string, string>();
            string[] parts = body.Split('|');
            d["_first"] = parts[0].Trim();
            for (int i = 1; i < parts.Length; i++)
            {
                int c = parts[i].IndexOf(':');
                if (c <= 0) continue;
                string k = parts[i].Substring(0, c).Trim().ToLowerInvariant();
                if (!d.ContainsKey(k)) d[k] = parts[i].Substring(c + 1).Trim();
            }
            return d;
        }
    }

    /// <summary>The player's birthday in the GAME calendar (season + day), separate from the real-world clock. Real birth year/month stay in PlayerProfile for age rules only.</summary>
    public static class BirthdayRules
    {
        public static bool IsSet(PlayerProfile p) { return p != null && p.birthdayDay >= 1 && p.birthdayDay <= GameClock.DaysPerSeason && p.birthdaySeason >= 0 && p.birthdaySeason < GameClock.SeasonsPerYear; }

        public static bool Set(PlayerProfile p, int season, int day)
        {
            if (p == null || season < 0 || season >= GameClock.SeasonsPerYear || day < 1 || day > GameClock.DaysPerSeason) return false;
            p.birthdaySeason = season; p.birthdayDay = day;
            return true;
        }

        public static string SeasonName(int season) { return ((Season)Math.Max(0, Math.Min(3, season))).ToString(); }

        public static bool IsBirthday(PlayerProfile p, GameClock clock)
        {
            return IsSet(p) && clock != null && (int)clock.Season == p.birthdaySeason && clock.Day == p.birthdayDay;
        }

        /// <summary>Called when a day starts. Writes one village event the Matrix lane and the NPC lane can pick up; once per day.</summary>
        public static bool OnDayStarted(PlayerProfile p, GameClock clock, WorldLog log)
        {
            if (log == null || !IsBirthday(p, clock)) return false;
            foreach (WorldEvent e in log.All) if (e.Day == (int)clock.TotalDays && e.Kind == "occasion" && e.Detail == "player birthday") return false;
            log.Add((int)clock.TotalDays, clock.MinuteOfDay, "village", "occasion", "player", "player birthday");
            return true;
        }
    }
}
