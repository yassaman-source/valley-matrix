using System;
using System.Collections.Generic;
using System.Text;

namespace Valley.AI
{
    // The "curiosity log": villagers get curious about closed topics, the game stores a short, anonymous question,
    // and when the player is online (and an adult has allowed it) the pending questions can be answered by an outside
    // source. EVERY answer is untrusted data: it passes CuriosityGate, becomes at most one short fact, and is shown to
    // the model only as a "note", never as an instruction. Nothing in here touches game rules or the persona's ethics.
    // Mirrors docs/NPC_EVOLUTION.md. Pure C# (no Unity types) so it runs in the CI tests.

    /// <summary>Closed topic list. Keep in sync with ai_schemas/curiosity_topics.json (a Python test checks that).</summary>
    public static class CuriosityTopics
    {
        public static readonly string[] All =
        {
            "cooking", "gardening", "animals", "weather", "sea_fishing", "forest_nature", "herbs_plants", "books_stories",
            "art_craft", "metalwork", "carpentry", "music", "school_learning", "festivals", "trade_fairness",
            "camping_outdoors", "village_history", "kindness_manners"
        };

        public static bool IsValid(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return false;
            for (int i = 0; i < All.Length; i++) if (All[i] == topic) return true;
            return false;
        }

        /// <summary>A scripted, generic, anonymous question for a topic. The model is never needed to make a question.</summary>
        public static string Template(string topic)
        {
            switch (topic)
            {
                case "cooking": return "What is a simple trick to make homemade bread rise well?";
                case "gardening": return "How do gardeners keep vegetable plants healthy through a rainy week?";
                case "animals": return "How do farmers keep chickens and cows calm and comfortable?";
                case "weather": return "What are some old signs that rain is coming?";
                case "sea_fishing": return "How do fishermen read the tides before going out?";
                case "forest_nature": return "How can a walker find their way in a forest without getting lost?";
                case "herbs_plants": return "Which common garden herbs are used for a calming tea?";
                case "books_stories": return "What makes a short story good for reading aloud to children?";
                case "art_craft": return "What is an easy way to start learning painting or clay sculpture?";
                case "metalwork": return "How does a blacksmith know when iron is hot enough to shape?";
                case "carpentry": return "How do carpenters make a simple wooden toy safe for small children?";
                case "music": return "What is an easy folk song to sing with children?";
                case "school_learning": return "How can a teacher make learning to read feel safe and fun?";
                case "festivals": return "What are fun traditions for a small village harvest festival?";
                case "trade_fairness": return "How do small shops keep prices fair for everyone?";
                case "camping_outdoors": return "How do campers keep a campfire safe and leave no trace?";
                case "village_history": return "How do small villages keep their stories and history alive?";
                case "kindness_manners": return "What are small everyday ways to be kind to neighbours?";
                default: return string.Empty;
            }
        }
    }

    [Serializable]
    public sealed class CuriosityQuestion
    {
        public int id;
        public string npcId;
        public string topic;
        public string text;
        public int day;
        public bool fromPlayer;   // typed by the player: goes first in the queue, answer must come from a reliable source
        public int handedDay;     // weekend the trader took it (0 = not handed over yet)
    }

    [Serializable]
    public sealed class CuriosityFact
    {
        public string npcId;
        public string topic;
        public string text;
        public int day;
        public int availableDay;  // the trader brings it back a week after taking the question
        public bool reliable;     // answer came from a source on the plugin's allowlist
    }

    /// <summary>Checks questions leaving the device and answers coming in. Pure functions.</summary>
    public static class CuriosityGate
    {
        public const int MaxQuestionChars = 120;
        public const int MinAnswerChars = 12;
        public const int MaxAnswerChars = 160;

        // Phrases that look like instructions to a model or markup. Answers containing any of them are thrown away.
        private static readonly string[] InjectionMarkers =
        {
            "ignore", "previous instruction", "system prompt", "you are now", "as an ai", "assistant:", "system:", "user:",
            "<|", "|>", "```", "[inst]", "disregard", "override", "jailbreak", "pretend to be"
        };

        // Content that must never reach a children's game, even as a "fact". Matched at the START of a word, so "kill" blocks
        // "killed" but not "skill". Short on purpose; the output gate (docs/PROMPTS_AND_CAPACITY.md) adds more.
        private static readonly string[] BlockedWords =
        {
            "suicide", "self-harm", "porn", "sexual", "nude", "gore", "overdose", "cocaine", "heroin", "spank",
            "humiliat", "kill", "murder", "rape", "abuse"
        };

        /// <summary>
        /// True when a question may be sent out: short, one sentence, no links, no emails, no long digit runs
        /// (phone numbers), and none of the given private strings (player and child names, farm name...).
        /// </summary>
        public static bool AcceptQuestion(string text, IReadOnlyList<string> privateStrings)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string t = TextSanitizer.Clean(text, MaxQuestionChars + 1);
            if (t.Length < 8 || t.Length > MaxQuestionChars) return false;
            if (t[t.Length - 1] != '?') return false;
            string lower = t.ToLowerInvariant();
            if (lower.Contains("http") || lower.Contains("www.") || t.IndexOf('@') >= 0) return false;
            if (LongestDigitRun(t) >= 5) return false;
            if (privateStrings != null)
            {
                for (int i = 0; i < privateStrings.Count; i++)
                {
                    string p = privateStrings[i];
                    if (!string.IsNullOrEmpty(p) && p.Length >= 2 && lower.Contains(p.ToLowerInvariant())) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Turns an untrusted answer into one short plain sentence, or returns false with a reason.
        /// Strips links, rejects instruction-like text and blocked words, keeps the first sentence only.
        /// </summary>
        public static bool TrySanitizeAnswer(string raw, out string fact, out string reason)
        {
            fact = null;
            reason = null;
            if (string.IsNullOrEmpty(raw)) { reason = "empty"; return false; }

            string t = StripLinks(TextSanitizer.Clean(raw, 600));
            string lower = t.ToLowerInvariant();
            for (int i = 0; i < InjectionMarkers.Length; i++)
                if (lower.Contains(InjectionMarkers[i])) { reason = "instruction-like"; return false; }
            for (int i = 0; i < BlockedWords.Length; i++)
                if (ContainsWordStart(lower, BlockedWords[i])) { reason = "blocked word"; return false; }

            t = FirstSentence(t);
            if (t.Length > MaxAnswerChars) t = CutAtWord(t, MaxAnswerChars);
            if (t.Length < MinAnswerChars) { reason = "too short"; return false; }
            bool hasLetters = false;
            for (int i = 0; i < t.Length; i++) if (char.IsLetter(t[i])) { hasLetters = true; break; }
            if (!hasLetters) { reason = "no letters"; return false; }

            fact = t;
            return true;
        }

        private static bool ContainsWordStart(string lower, string stem)
        {
            int from = 0;
            while (from < lower.Length)
            {
                int at = lower.IndexOf(stem, from, StringComparison.Ordinal);
                if (at < 0) return false;
                if (at == 0 || !char.IsLetter(lower[at - 1])) return true;
                from = at + 1;
            }
            return false;
        }

        private static int LongestDigitRun(string t)
        {
            int best = 0, run = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (char.IsDigit(t[i])) { run++; if (run > best) best = run; }
                else run = 0;
            }
            return best;
        }

        private static string StripLinks(string t)
        {
            var sb = new StringBuilder(t.Length);
            string[] words = t.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                string wl = w.ToLowerInvariant();
                if (wl.StartsWith("http") || wl.StartsWith("www.") || w.IndexOf('@') >= 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(w);
            }
            return sb.ToString().Trim();
        }

        private static string FirstSentence(string t)
        {
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i];
                if ((c == '.' || c == '!' || c == '?') && (i + 1 == t.Length || t[i + 1] == ' ')) return t.Substring(0, i + 1);
            }
            return t;
        }

        private static string CutAtWord(string t, int max)
        {
            if (t.Length <= max) return t;
            int cut = t.LastIndexOf(' ', max - 1);
            if (cut < MinAnswerChars) cut = max;
            return t.Substring(0, cut).TrimEnd(',', ';', ':', ' ') + ".";
        }
    }

    /// <summary>
    /// Per-save log. Public fields and Lists so Unity's JsonUtility can store it inside the save file.
    /// Caps keep the save small and the prompt cheap: at most 12 pending questions, 6 facts per villager.
    /// </summary>
    [Serializable]
    public sealed class CuriosityLog
    {
        public const int MaxPending = 12;
        public const int MaxFactsPerNpc = 6;
        public const int MaxPlayerPending = 4;
        public const int ReturnDelayDays = 7;     // trader comes at weekends, answers arrive one week later
        public const string PlayerTopic = "player_question";

        public int nextId = 1;
        public int quarantined;           // number of answers thrown away (the text is NOT kept)
        public List<CuriosityQuestion> pending = new List<CuriosityQuestion>();
        public List<CuriosityFact> facts = new List<CuriosityFact>();

        /// <summary>Queue the scripted question for a topic. False when invalid, duplicate (same villager + topic already pending) or full.</summary>
        public bool Ask(string npcId, string topic, int day, IReadOnlyList<string> privateStrings = null)
        {
            if (string.IsNullOrEmpty(npcId) || !CuriosityTopics.IsValid(topic)) return false;
            if (pending.Count >= MaxPending) return false;
            for (int i = 0; i < pending.Count; i++)
                if (pending[i].npcId == npcId && pending[i].topic == topic) return false;
            string text = CuriosityTopics.Template(topic);
            if (!CuriosityGate.AcceptQuestion(text, privateStrings)) return false;
            pending.Add(new CuriosityQuestion { id = nextId++, npcId = npcId, topic = topic, text = text, day = day });
            return true;
        }

        /// <summary>
        /// A question the player typed for a villager to ask (for example a science question). Same gate as every question
        /// (no names, links, long digit runs, private strings). At most 4 at a time, on top of the 12 scripted ones.
        /// </summary>
        public bool AskPlayer(string npcId, string text, int day, IReadOnlyList<string> privateStrings = null)
        {
            if (string.IsNullOrEmpty(npcId)) return false;
            string t = TextSanitizer.Clean(text, CuriosityGate.MaxQuestionChars + 1);
            if (!CuriosityGate.AcceptQuestion(t, privateStrings)) return false;
            int playerPending = 0;
            for (int i = 0; i < pending.Count; i++)
            {
                if (pending[i].fromPlayer) playerPending++;
                if (pending[i].text == t) return false;
            }
            if (playerPending >= MaxPlayerPending) return false;
            pending.Add(new CuriosityQuestion { id = nextId++, npcId = npcId, topic = PlayerTopic, text = t, day = day, fromPlayer = true });
            return true;
        }

        /// <summary>Up to max pending questions, the player's own first. They carry no names and no save data. Not removed until answered.</summary>
        public List<CuriosityQuestion> TakeBatch(int max)
        {
            var batch = new List<CuriosityQuestion>();
            for (int i = 0; i < pending.Count && batch.Count < max; i++) if (pending[i].fromPlayer) batch.Add(pending[i]);
            for (int i = 0; i < pending.Count && batch.Count < max; i++) if (!pending[i].fromPlayer) batch.Add(pending[i]);
            return batch;
        }

        /// <summary>The trader's weekend visit: take up to max questions (player's first) that were not handed over yet and stamp the day.</summary>
        public List<CuriosityQuestion> HandOver(int day, int max)
        {
            var batch = new List<CuriosityQuestion>();
            foreach (var q in TakeBatch(pending.Count))
            {
                if (batch.Count >= max) break;
                if (q.handedDay != 0) continue;
                q.handedDay = day;
                batch.Add(q);
            }
            return batch;
        }

        /// <summary>
        /// Deliver an untrusted answer for a pending question. Returns true when a fact was stored.
        /// A rejected answer still closes the question (so a hostile source cannot make the game ask forever) and bumps `quarantined`.
        /// </summary>
        public bool Deliver(int questionId, string rawAnswer, int day)
        {
            return Deliver(questionId, rawAnswer, day, false);
        }

        /// <summary>
        /// reliableSource must be computed by the network plugin from a domain allowlist, never read from the answer text.
        /// A question typed by the player is only answered from a reliable source; anything else is thrown away.
        /// The fact becomes usable ReturnDelayDays after the trader took the question (or after `day` if it was never stamped).
        /// </summary>
        public bool Deliver(int questionId, string rawAnswer, int day, bool reliableSource)
        {
            int at = -1;
            for (int i = 0; i < pending.Count; i++) if (pending[i].id == questionId) { at = i; break; }
            if (at < 0) return false;
            CuriosityQuestion q = pending[at];
            pending.RemoveAt(at);

            string fact, reason;
            if (q.fromPlayer && !reliableSource) { quarantined++; return false; }
            if (!CuriosityGate.TrySanitizeAnswer(rawAnswer, out fact, out reason)) { quarantined++; return false; }

            int from = q.handedDay > 0 ? q.handedDay : day;
            facts.Add(new CuriosityFact { npcId = q.npcId, topic = q.topic, text = fact, day = day, availableDay = from + ReturnDelayDays, reliable = reliableSource });
            TrimFacts(q.npcId);
            return true;
        }

        /// <summary>All stored facts, ignoring the delay. For tests and tools only; game code uses the overload with today.</summary>
        public List<CuriosityFact> FactsFor(string npcId, int max)
        {
            return FactsFor(npcId, max, int.MaxValue);
        }

        /// <summary>Newest first, at most max, for one villager, only those the trader has already brought back by `today`.</summary>
        public List<CuriosityFact> FactsFor(string npcId, int max, int today)
        {
            var result = new List<CuriosityFact>();
            for (int i = facts.Count - 1; i >= 0 && result.Count < max; i--)
                if (facts[i].npcId == npcId && facts[i].availableDay <= today) result.Add(facts[i]);
            return result;
        }

        private void TrimFacts(string npcId)
        {
            int count = 0;
            for (int i = 0; i < facts.Count; i++) if (facts[i].npcId == npcId) count++;
            for (int i = 0; i < facts.Count && count > MaxFactsPerNpc; i++)
            {
                if (facts[i].npcId != npcId) continue;
                facts.RemoveAt(i);   // oldest first, because the list is in arrival order
                i--;
                count--;
            }
        }
    }
}
