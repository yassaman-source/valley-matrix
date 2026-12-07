using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Valley.Psychology;

namespace Valley.AI
{
    public sealed class GenParams
    {
        public int MaxTokens = 128;
        public float Temperature = 0.7f;
        public int TimeoutMs = 4000;
    }

    /// <summary>
    /// The only thing game code knows about a model. Implementations: MockLLMRuntime (tests/editor),
    /// IosLlmRuntime (native plugin, see NativeContract/ValleyLLM.h).
    /// </summary>
    public interface ILLMRuntime
    {
        Task<string> GenerateAsync(string prompt, GenParams parameters, CancellationToken cancellationToken);
    }

    public sealed class MockLLMRuntime : ILLMRuntime
    {
        private readonly Func<string, string> responder;
        public MockLLMRuntime(Func<string, string> responder = null) { this.responder = responder ?? (p => "..."); }

        public Task<string> GenerateAsync(string prompt, GenParams parameters, CancellationToken cancellationToken)
        {
            return Task.FromResult(responder(prompt));
        }
    }

    /// <summary>Wraps a runtime with a hard timeout and never throws: returns null on any failure.</summary>
    public sealed class AiGateway
    {
        private readonly ILLMRuntime runtime;
        public AiGateway(ILLMRuntime runtime)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            this.runtime = runtime;
        }

        public async Task<string> TryGenerateAsync(string prompt, GenParams parameters)
        {
            GenParams p = parameters ?? new GenParams();
            using (var cts = new CancellationTokenSource())
            {
                Task<string> work = null;
                try
                {
                    work = runtime.GenerateAsync(prompt, p, cts.Token);
                    Task finished = await Task.WhenAny(work, Task.Delay(p.TimeoutMs)).ConfigureAwait(false);
                    if (finished != work)
                    {
                        cts.Cancel();
                        work.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                        return null;
                    }
                    string text = await work.ConfigureAwait(false);
                    return string.IsNullOrWhiteSpace(text) ? null : text;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }
    }

    public static class TextSanitizer
    {
        /// <summary>Strips control characters, collapses whitespace, limits length.</summary>
        public static string Clean(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder(Math.Min(text.Length, maxLength));
            bool lastSpace = false;
            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch))
                {
                    // tabs/newlines/spaces collapse into a single space
                    if (!lastSpace && sb.Length > 0) { sb.Append(' '); lastSpace = true; }
                }
                else if (char.IsControl(ch))
                {
                    // other control characters (e.g. NUL) are dropped entirely
                }
                else { sb.Append(ch); lastSpace = false; }
                if (sb.Length >= maxLength) break;
            }
            return sb.ToString().Trim();
        }
    }

    public struct ConsequenceChoice
    {
        public Consequence Consequence;
        public bool FromAi;
    }

    /// <summary>
    /// Lets the model pick ONE consequence from the allowed set. Anything else
    /// (garbage, timeout, a consequence outside the set) falls back to the first allowed one.
    /// </summary>
    public sealed class SafeConsequenceChooser
    {
        private readonly AiGateway gateway;
        public SafeConsequenceChooser(AiGateway gateway)
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            this.gateway = gateway;
        }

        public async Task<ConsequenceChoice> ChooseAsync(ChildBehavior behavior, IReadOnlyList<Consequence> allowed, string childSummary)
        {
            if (allowed == null || allowed.Count == 0) throw new ArgumentException("allowed must not be empty", nameof(allowed));
            var names = new StringBuilder();
            for (int i = 0; i < allowed.Count; i++)
            {
                if (i > 0) names.Append(", ");
                names.Append(allowed[i].ToString());
            }
            string prompt =
                "You help a caring parent in a farming game respond to a child.\n" +
                "Child state: " + TextSanitizer.Clean(childSummary, 300) + "\n" +
                "The child just did: " + behavior + ".\n" +
                "Choose exactly one response from this list and answer with only its name: " + names + ".";

            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = 12, Temperature = 0.2f }).ConfigureAwait(false);
            if (reply != null)
            {
                int bestIndex = int.MaxValue;
                int bestAllowed = -1;
                for (int i = 0; i < allowed.Count; i++)
                {
                    int at = reply.IndexOf(allowed[i].ToString(), StringComparison.OrdinalIgnoreCase);
                    if (at >= 0 && at < bestIndex) { bestIndex = at; bestAllowed = i; }
                }
                if (bestAllowed >= 0) return new ConsequenceChoice { Consequence = allowed[bestAllowed], FromAi = true };
            }
            return new ConsequenceChoice { Consequence = allowed[0], FromAi = false };
        }
    }

    /// <summary>A character card. Data, not code: load from JSON in ai_schemas/.</summary>
    public sealed class Persona
    {
        public string Id;
        public string Name;
        public string Traits;
        public string SpeechStyle;
        public string KnowledgeLimits;
    }

    public static class NpcDialogue
    {
        public const int MaxLineLength = 240;

        /// <summary>
        /// Generates one line in the persona's voice. Falls back to the scripted line on any failure.
        /// Pass an optional acceptance filter (profanity/safety); a rejected line also falls back.
        /// </summary>
        public static async Task<string> GenerateLineAsync(
            AiGateway gateway, Persona persona, string situation, string fallbackLine, Func<string, bool> accept = null)
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (persona == null) throw new ArgumentNullException(nameof(persona));
            string prompt =
                "You are " + TextSanitizer.Clean(persona.Name, 60) + ", a villager in a gentle farming game.\n" +
                "Personality: " + TextSanitizer.Clean(persona.Traits, 200) + "\n" +
                "Speech style: " + TextSanitizer.Clean(persona.SpeechStyle, 200) + "\n" +
                "You must not talk about: " + TextSanitizer.Clean(persona.KnowledgeLimits, 200) + "\n" +
                "Situation: " + TextSanitizer.Clean(situation, 300) + "\n" +
                "Reply with one or two short sentences, in character, in the player's language.";

            string reply = await gateway.TryGenerateAsync(prompt, new GenParams { MaxTokens = 80 }).ConfigureAwait(false);
            string line = TextSanitizer.Clean(reply, MaxLineLength);
            if (line.Length == 0) return fallbackLine;
            if (accept != null && !accept(line)) return fallbackLine;
            return line;
        }
    }
}
