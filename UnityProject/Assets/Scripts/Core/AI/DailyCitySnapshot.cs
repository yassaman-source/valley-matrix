using System;
using System.Text;
using System.Threading.Tasks;

namespace Valley.AI
{
    /// <summary>
    /// Extremely lightweight daily snapshot of the whole village.
    /// Designed for the real player pattern: only 2–3 minutes of active play per day
    /// (farming + child care + Autopilot). In that short window the AI must still
    /// produce something useful about the entire town without heating the phone
    /// or locking the token budget.
    ///
    /// Strategy:
    /// 1. 90% deterministic rules (mood, weather influence, simple relationship drift)
    /// 2. One tiny LLM call (max ~40–60 tokens) only if budget allows
    /// 3. Everything is proposal text; game rules decide real state changes
    /// </summary>
    public sealed class DailyCitySnapshot
    {
        private readonly AiGateway gateway;
        private readonly TokenBudget budget;

        public DailyCitySnapshot(AiGateway gateway, TokenBudget budget)
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (budget == null) throw new ArgumentNullException(nameof(budget));
            this.gateway = gateway;
            this.budget = budget;
        }

        /// <summary>
        /// Build a cheap snapshot. Prefer rules. Only call the model if we can afford ~50 tokens.
        /// </summary>
        public async Task<CitySnapshotResult> BuildAsync(string childClimate, string season, int dayOfSeason)
        {
            // --- Rule layer (always free) ---
            string villageMood = RuleVillageMood(childClimate, season);
            string childLine = RuleChildLine(childClimate);
            string microEvent = RuleMicroEvent(season, dayOfSeason);

            // --- Optional tiny LLM colour (only if budget has room) ---
            string colour = null;
            if (budget.TryReserve(50))
            {
                string prompt =
                    "One short poetic sentence about a quiet farming village in " + season +
                    ". Child mood: " + childClimate + ". Max 18 words. No lists.";

                colour = await gateway.TryGenerateAsync(prompt, new GenParams
                {
                    MaxTokens = 40,
                    Temperature = 0.7f,
                    TimeoutMs = 2500
                }).ConfigureAwait(false);

                colour = TextSanitizer.Clean(colour, 120);
                if (string.IsNullOrEmpty(colour))
                {
                    budget.Refund(50); // did not use the tokens
                }
            }

            return new CitySnapshotResult
            {
                VillageMood = villageMood,
                ChildLine = childLine,
                MicroEvent = microEvent,
                AiColour = colour,
                UsedModel = colour != null
            };
        }

        static string RuleVillageMood(string climate, string season)
        {
            if (string.IsNullOrEmpty(climate)) return "The village feels ordinary today.";
            if (climate.IndexOf("positive", StringComparison.OrdinalIgnoreCase) >= 0)
                return "A gentle warmth hangs over the fields.";
            if (climate.IndexOf("needs", StringComparison.OrdinalIgnoreCase) >= 0)
                return "The air is a little quieter than usual.";
            return "The village moves at its calm daily pace.";
        }

        static string RuleChildLine(string climate)
        {
            if (string.IsNullOrEmpty(climate)) return "The child is going about the day.";
            if (climate.IndexOf("positive", StringComparison.OrdinalIgnoreCase) >= 0)
                return "The child seems light-hearted.";
            if (climate.IndexOf("needs", StringComparison.OrdinalIgnoreCase) >= 0)
                return "The child may need a little more attention.";
            return "The child is quietly present.";
        }

        static string RuleMicroEvent(string season, int day)
        {
            // Simple deterministic variety without any model
            int pick = (day + (season != null ? season.Length : 0)) % 5;
            switch (pick)
            {
                case 0: return "A neighbour left a small basket by the gate.";
                case 1: return "The wind carried the smell of cooking from the next house.";
                case 2: return "Someone repaired a fence post this morning.";
                case 3: return "The chickens were noisier than usual at dawn.";
                default: return "A quiet hour passed without trouble.";
            }
        }
    }

    public sealed class CitySnapshotResult
    {
        public string VillageMood;
        public string ChildLine;
        public string MicroEvent;
        public string AiColour;   // optional one-sentence flavour from the model
        public bool UsedModel;
    }
}
