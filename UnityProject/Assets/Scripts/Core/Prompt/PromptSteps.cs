using System;
using System.Collections.Generic;

namespace Valley.Prompt
{
    /// <summary>
    /// The CLOSED vocabulary of things a prompt can make the game do. A step is a string "kind[:arg[:arg2]]".
    /// Whoever produces steps (the rule-based clarifier now, a tiny on-device model later) can only pick from this list,
    /// and everything is validated here before it reaches the Executor. The model never invents an action.
    ///   chores                  farm work (reuses AutopilotPlanner, incl. its child-first safety rule)
    ///   sort                    tidy the inventory
    ///   cook:cake               cook a dish (cake, bread, pie, soup, meal); no ingredients needed
    ///   order                   order groceries by phone; the courier works 07:00-15:00
    ///   explore:gift            go out and find a pretty gift (needs real exploration, see IWorldActions)
    ///   explore:forest          walk the forest and bring back what you find
    ///   fish                    go fishing
    ///   give:jasmine            give the found gift to a villager
    ///   give:jasmine:dish_cake  give a specific item to a villager
    ///   talk:jasmine            talk to a villager
    ///   family                  time with the child
    /// </summary>
    public static class PromptStepGrammar
    {
        public static readonly string[] Dishes = { "cake", "bread", "pie", "soup", "meal" };

        public static bool IsValid(string step)
        {
            string kind, a, b;
            return TryParse(step, out kind, out a, out b);
        }

        public static bool TryParse(string step, out string kind, out string arg, out string arg2)
        {
            kind = null; arg = null; arg2 = null;
            if (string.IsNullOrEmpty(step) || step.Length > 64) return false;
            string[] parts = step.Split(':');
            if (parts.Length > 3) return false;
            kind = parts[0];
            arg = parts.Length > 1 ? parts[1] : null;
            arg2 = parts.Length > 2 ? parts[2] : null;
            switch (kind)
            {
                case "chores":
                case "sort":
                case "order":
                case "family":
                    return arg == null;
                case "cook":
                    return arg2 == null && arg != null && Array.IndexOf(Dishes, arg) >= 0;
                case "explore":
                    return arg2 == null && (arg == "gift" || arg == "forest");
                case "fish":
                    return arg == null;
                case "talk":
                    return arg2 == null && PromptCatalog.IsKnownNpc(arg);
                case "give":
                    return PromptCatalog.IsKnownNpc(arg) && (arg2 == null || arg2.Length > 0);
                default:
                    return false;
            }
        }

        /// <summary>Keeps only valid steps, at most 8 (a prompt is a short errand, not a script).</summary>
        public static List<string> Sanitize(IEnumerable<string> steps)
        {
            var result = new List<string>();
            if (steps == null) return result;
            foreach (string s in steps)
            {
                if (result.Count >= 8) break;
                if (IsValid(s)) result.Add(s);
            }
            return result;
        }
    }

    /// <summary>Villagers a prompt can name. Ids match ai_schemas/personas/*.json.</summary>
    public static class PromptCatalog
    {
        public sealed class Npc
        {
            public readonly string Id;
            public readonly string En;
            /// <summary>English words that are also names ("will", "bill") only count after a word like "to" or "for".</summary>
            public readonly bool NeedsCue;

            public Npc(string id, string en, bool needsCue = false)
            {
                Id = id; En = en; NeedsCue = needsCue;
            }
        }

        // Order matters: the first three are offered as suggestions.
        public static readonly Npc[] Npcs =
        {
            new Npc("jasmine", "Jasmine"),
            new Npc("ella", "Ella"),
            new Npc("mary", "Mary"),
            new Npc("sherry", "Sherry"),
            new Npc("sara", "Sara"),
            new Npc("peter", "Peter"),
            new Npc("tony", "Tony"),
            new Npc("bill", "Bill", needsCue: true),
            new Npc("will", "Will", needsCue: true),
            new Npc("gabriel", "Gabriel"),
            new Npc("theo", "Theo"),
            new Npc("iris", "Iris"),
            // the rest of the cast (ai_schemas/personas/*.json); ids must match
            new Npc("anton", "Anton"),
            new Npc("edmund", "Edmund"),
            new Npc("hale", "Dr. Hale", needsCue: true),
            new Npc("hanna", "Hanna"),
            new Npc("idris", "Idris"),
            new Npc("jonas", "Jonas"),
            new Npc("leo", "Leo"),
            new Npc("livia", "Livia"),
            new Npc("magnus", "Magnus"),
            new Npc("marta", "Marta"),
            new Npc("milo", "Milo"),
            new Npc("rosa", "Rosa"),
        };

        public static Npc Find(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < Npcs.Length; i++) if (Npcs[i].Id == id) return Npcs[i];
            return null;
        }

        public static bool IsKnownNpc(string id) { return Find(id) != null; }

        public static string DisplayName(string id, string lang)
        {
            Npc n = Find(id);
            if (n == null) return id ?? string.Empty;
            return n.En;
        }
    }

    /// <summary>Short player-facing texts (English) for steps. The UI shows these in the list and the ticker.</summary>
    public static class PromptText
    {
        public static string Describe(string step, string lang)
        {
            string kind, a, b;
            if (!PromptStepGrammar.TryParse(step, out kind, out a, out b)) return step ?? string.Empty;
            switch (kind)
            {
                case "chores": return "Farm chores";
                case "sort": return "Sorting items";
                case "cook": return "Cooking " + DishEn(a);
                case "order": return "Ordering groceries";
                case "explore":
                    if (a == "forest") return "Exploring the forest";
                    return "Looking for a pretty gift";
                case "fish": return "Fishing";
                case "give":
                    if (b != null && b.StartsWith("dish_", StringComparison.Ordinal))
                        return "Bringing " + DishEn(b.Substring(5)) + " to " + PromptCatalog.DisplayName(a, lang);
                    return "Giving a gift to " + PromptCatalog.DisplayName(a, lang);
                case "talk": return "Talking to " + PromptCatalog.DisplayName(a, lang);
                case "family": return "Time with the child";
                default: return step;
            }
        }

        public static string Summary(IList<string> steps, string lang)
        {
            if (steps == null || steps.Count == 0) return string.Empty;
            var parts = new List<string>();
            for (int i = 0; i < steps.Count; i++) parts.Add(Describe(steps[i], lang));
            return string.Join(" > ", parts.ToArray());
        }

        public static string DishEn(string dish)
        {
            return dish == "meal" ? "a meal" : "a " + dish;
        }
    }
}
