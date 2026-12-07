using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace Valley.AI
{
    /// <summary>
    /// Asks the model to pick ONE value from a closed list of enum values. Anything else
    /// (garbage, a value outside the list, timeout, error) returns the fallback. Never throws.
    /// </summary>
    public static class SafeEnumChooser
    {
        public static async Task<T> ChooseAsync<T>(AiGateway gateway, string situation, IReadOnlyList<T> allowed, T fallback)
            where T : struct
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (!typeof(T).IsEnum) throw new ArgumentException("T must be an enum");
            if (allowed == null || allowed.Count == 0) return fallback;

            var names = new StringBuilder();
            for (int i = 0; i < allowed.Count; i++)
            {
                if (i > 0) names.Append(", ");
                names.Append(allowed[i].ToString());
            }
            string prompt = TextSanitizer.Clean(situation, 400) +
                "\nChoose exactly one option from this list and answer with only its name: " + names + ".";

            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = 8, Temperature = 0.2f }).ConfigureAwait(false);
            if (reply == null) return fallback;

            int bestAt = int.MaxValue;
            int best = -1;
            for (int i = 0; i < allowed.Count; i++)
            {
                int at = reply.IndexOf(allowed[i].ToString(), StringComparison.OrdinalIgnoreCase);
                if (at >= 0 && at < bestAt) { bestAt = at; best = i; }
            }
            return best >= 0 ? allowed[best] : fallback;
        }
    }
}
