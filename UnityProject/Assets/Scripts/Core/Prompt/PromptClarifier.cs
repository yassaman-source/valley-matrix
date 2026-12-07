using System;
using System.Collections.Generic;
using System.Text;

namespace Valley.Prompt
{
    public sealed class ClarifyResult
    {
        public bool Clear;
        public string Lang = "en";
        public string Optimized = string.Empty;
        public List<string> Steps = new List<string>();
        /// <summary>Up to 3 complete, clear commands the player can tap when the text was ambiguous.</summary>
        public List<string> Suggestions = new List<string>();
    }

    /// <summary>
    /// Turns what the player typed into a plan of steps. The rule-based version below needs no model, so the game plays fully
    /// without AI. A model-backed clarifier can implement this interface later; it must only return steps that pass PromptStepGrammar.
    /// </summary>
    public interface IPromptClarifier
    {
        ClarifyResult Clarify(string rawText);
    }

    /// <summary>
    /// Keyword clarifier (English). Deterministic: same text, same plan. Steps follow the order the player wrote them.
    /// Anything it cannot place becomes "ambiguous" with 3 suggestions in the player's own language.
    /// </summary>
    public sealed class RulePromptClarifier : IPromptClarifier
    {
        private sealed class Intent
        {
            public readonly string Name;
            public readonly string[] Stems;   // word starts with it.
            public readonly string[] Exact;   // whole word only
            public Intent(string name, string[] stems, string[] exact) { Name = name; Stems = stems; Exact = exact; }
        }

        private static readonly Intent[] Intents =
        {
            new Intent("chores",
                new[] { "farm", "harvest", "garden", "chore", "crop" },
                new[] { "plant", "water" }),
            new Intent("sort",
                new[] { "sort", "organi", "arrange", "tidy" },
                new string[0]),
            new Intent("cook",
                new[] { "cake", "bake", "cook", "meal", "dinner", "lunch", "breakfast", "bread", "soup" },
                new[] { "pie" }),
            new Intent("order",
                new[] { "order", "supermarket", "grocer", "deliver" },
                new[] { "buy" }),
            new Intent("gift",
                new[] { "gift" },
                new[] { "present", "presents" }),
            new Intent("family",
                new[] { "child", "daughter", "family", "baby" },
                new[] { "kid", "kids", "son" }),
            new Intent("forest",
                new[] { "forest", "woods", "forag", "hike" },
                new string[0]),
            new Intent("fish",
                new string[0],
                new[] { "fish", "fishing" }),
            new Intent("talk",
                new[] { "talk", "chat", "speak", "greet", "visit" },
                new[] { "say", "tell", "ask", "hi", "hello" }),
        };

        private static readonly string[] Cues = { "to", "for", "with", "tell", "ask", "visit", "give", "at", "dr" };

        public ClarifyResult Clarify(string rawText)
        {
            var r = new ClarifyResult();
            string text = Normalize(rawText);
            r.Lang = "en";
            if (text.Length == 0) { FillSuggestions(r, null); return r; }

            List<string> tokens = Tokenize(text);
            var found = new List<KeyValuePair<int, string>>();   // (position, intent)
            for (int i = 0; i < Intents.Length; i++)
            {
                int at = FirstMatch(tokens, Intents[i]);
                if (at >= 0) found.Add(new KeyValuePair<int, string>(at, Intents[i].Name));
            }
            found.Sort((a, b) => a.Key.CompareTo(b.Key));
            var names = new List<string>();
            for (int i = 0; i < found.Count; i++) names.Add(found[i].Value);

            string npc = FindNpc(tokens);
            string dish = names.Contains("cook") ? FindDish(tokens) : null;
            bool gift = names.Contains("gift");
            bool talk = names.Contains("talk");

            // Not enough to act on: no intent at all, a gift with nobody to give it to, or only a name.
            bool ambiguous = names.Count == 0
                || (gift && npc == null)
                || (names.Count == 1 && talk && npc == null);
            if (ambiguous) { FillSuggestions(r, npc); return r; }

            var steps = new List<string>();
            for (int i = 0; i < names.Count; i++)
            {
                switch (names[i])
                {
                    case "chores": steps.Add("chores"); break;
                    case "sort": steps.Add("sort"); break;
                    case "cook": steps.Add("cook:" + (dish ?? "meal")); break;
                    case "order": steps.Add("order"); break;
                    case "family": steps.Add("family"); break;
                    case "forest":
                        if (!gift) steps.Add("explore:forest");   // a gift hunt already is the forest trip
                        break;
                    case "fish": steps.Add("fish"); break;
                    case "gift":
                        steps.Add("explore:gift");
                        steps.Add("give:" + npc);
                        break;
                    case "talk":
                        if (npc != null) steps.Add("talk:" + npc);
                        break;
                }
            }
            // "bake a cake for Jasmine": a named person and a dish but no gift or talk word means bring the dish to her.
            // With "talk" the player asked only for a conversation, so nothing is handed over unasked.
            if (npc != null && names.Contains("cook") && !gift && !talk)
                steps.Add("give:" + npc + ":dish_" + (dish ?? "meal"));

            r.Steps = PromptStepGrammar.Sanitize(steps);
            if (r.Steps.Count == 0) { FillSuggestions(r, npc); return r; }
            r.Clear = true;
            r.Optimized = PromptText.Summary(r.Steps, r.Lang);
            return r;
        }

        // ---- suggestions ---------------------------------------------------------------------------------------------

        private static void FillSuggestions(ClarifyResult r, string npc)
        {
            r.Suggestions.Clear();
            if (npc != null)
            {
                string n = PromptCatalog.DisplayName(npc, r.Lang);
                r.Suggestions.Add("Talk to " + n);
                r.Suggestions.Add("Find a gift and give it to " + n);
                r.Suggestions.Add("Bake a cake for " + n);
                return;
            }
            // The text may have been a gift with no name: offer the first three villagers.
            r.Suggestions.Add("Do the farm chores");
            r.Suggestions.Add("Spend time with the child");
            r.Suggestions.Add("Bake a cake");
        }

        // ---- text helpers --------------------------------------------------------------------------------------------

        /// <summary>Lower-case and trim.</summary>
        public static string Normalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            return s.ToLowerInvariant().Trim();
        }

        public static string DetectLang(string text)
        {
            return "en";
        }

        private static List<string> Tokenize(string text)
        {
            var tokens = new List<string>();
            var sb = new StringBuilder();
            for (int i = 0; i <= text.Length; i++)
            {
                if (i < text.Length && char.IsLetter(text[i])) { sb.Append(text[i]); continue; }
                if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Length = 0; }
            }
            return tokens;
        }

        private static int FirstMatch(List<string> tokens, Intent intent)
        {
            for (int t = 0; t < tokens.Count; t++)
            {
                string tok = tokens[t];
                for (int i = 0; i < intent.Exact.Length; i++) if (tok == intent.Exact[i]) return t;
                for (int i = 0; i < intent.Stems.Length; i++)
                {
                    string stem = intent.Stems[i];
                    if (tok.StartsWith(stem, StringComparison.Ordinal)) return t;
                }
            }
            return -1;
        }

        private static string FindDish(List<string> tokens)
        {
            for (int t = 0; t < tokens.Count; t++)
            {
                string k = tokens[t];
                if (k.StartsWith("cake", StringComparison.Ordinal)) return "cake";
                if (k.StartsWith("bread", StringComparison.Ordinal)) return "bread";
                if (k == "pie") return "pie";
                if (k.StartsWith("soup", StringComparison.Ordinal)) return "soup";
            }
            return null;
        }

        private static string FindNpc(List<string> tokens)
        {
            for (int t = 0; t < tokens.Count; t++)
            {
                for (int n = 0; n < PromptCatalog.Npcs.Length; n++)
                {
                    PromptCatalog.Npc npc = PromptCatalog.Npcs[n];
                    if (tokens[t] == npc.Id)
                    {
                        bool cued = t > 0 && Array.IndexOf(Cues, tokens[t - 1]) >= 0;
                        if (!npc.NeedsCue || cued) return npc.Id;
                    }
                }
            }
            return null;
        }
    }
}
