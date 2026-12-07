using System.Collections.Generic;
using System.Text;

namespace Valley.Prompt
{
    /// <summary>
    /// Builds the short human-readable LastResult shown when a prompt ends. Deterministic, no AI: it is composed from the
    /// steps that really ran (past tense).
    /// </summary>
    public static class PromptResult
    {
        public static string Compose(PlayerPrompt p, bool ok, string failNote)
        {
            int done = ok ? p.Steps.Count : p.StepIndex;
            var parts = new List<string>();
            for (int i = 0; i < done && i < p.Steps.Count; i++)
            {
                string s = Past(p.Steps[i]);
                if (!string.IsNullOrEmpty(s)) parts.Add(s);
            }
            var sb = new StringBuilder();
            if (ok)
            {
                sb.Append("Done: ");
                sb.Append(parts.Count == 0 ? "all set." : Join(parts));
            }
            else
            {
                sb.Append("Could not finish: ");
                sb.Append(string.IsNullOrEmpty(failNote) ? "something went wrong" : failNote);
                if (parts.Count > 0) sb.Append(". Before that: ").Append(Join(parts));
            }
            string r = sb.ToString().TrimEnd('.', ' ');
            return r + ".";
        }

        private static string Join(List<string> parts)
        {
            return string.Join(", ", parts.ToArray());
        }

        public static string Past(string step)
        {
            string kind, a, b;
            if (!PromptStepGrammar.TryParse(step, out kind, out a, out b)) return null;
            switch (kind)
            {
                case "chores": return "farm chores done";
                case "sort": return "bag sorted";
                case "cook": return PromptText.DishEn(a) + " cooked";
                case "order": return "groceries delivered";
                case "explore": return a == "forest" ? "explored the forest" : "found a gift";
                case "fish": return "went fishing";
                case "give": return "gave a gift to " + PromptCatalog.DisplayName(a, "en");
                case "talk": return "talked with " + PromptCatalog.DisplayName(a, "en");
                case "family": return "family time";
            }
            return null;
        }
    }
}
