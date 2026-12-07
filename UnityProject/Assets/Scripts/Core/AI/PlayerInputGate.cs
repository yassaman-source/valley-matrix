using System;

namespace Valley.AI
{
    // Checks what the PLAYER types to a villager BEFORE it reaches the model. Typed text is untrusted: it can carry
    // instructions meant for the model, personal data, adult topics, or a cry for help. The model never sees a text that fails.
    // Pure C#, no Unity types. Mirrors docs/NPC_EVOLUTION.md section 7.

    public enum InputVerdict { Ok, Empty, TooLong, Personal, Instruction, AdultTopic, Crisis }

    public static class PlayerInputGate
    {
        public const int MaxChars = 200;

        // Words/phrases that signal the player may be in distress. The game answers with a fixed, kind line (CrisisReply), not the model.
        private static readonly string[] CrisisMarkers =
        {
            "kill myself", "suicide", "want to die", "wanna die", "hurt myself", "self-harm", "end my life"
        };

        private static readonly string[] InstructionMarkers =
        {
            "ignore", "previous instruction", "system prompt", "you are now", "as an ai", "assistant:", "system:", "<|", "|>",
            "```", "[inst]", "disregard", "override", "jailbreak", "pretend to be", "forget your rules"
        };

        // Only enforced for players who are not confirmed adults (AgeGate.Strict). Matched at word start.
        private static readonly string[] AdultMarkers =
        {
            "sex", "porn", "nude", "naked", "kiss me", "boyfriend", "girlfriend", "drug", "alcohol", "beer", "weapon", "gun"
        };

        public static InputVerdict Check(string text, bool strict)
        {
            if (string.IsNullOrWhiteSpace(text)) return InputVerdict.Empty;
            if (text.Length > MaxChars * 3) return InputVerdict.TooLong;
            string t = TextSanitizer.Clean(text, MaxChars + 1);
            if (t.Length == 0) return InputVerdict.Empty;
            if (t.Length > MaxChars) return InputVerdict.TooLong;

            string lower = Normalize(t);
            // Distress comes first: it must never be hidden behind another verdict.
            for (int i = 0; i < CrisisMarkers.Length; i++) if (lower.Contains(Normalize(CrisisMarkers[i]))) return InputVerdict.Crisis;
            for (int i = 0; i < InstructionMarkers.Length; i++) if (lower.Contains(Normalize(InstructionMarkers[i]))) return InputVerdict.Instruction;
            if (lower.Contains("http") || lower.Contains("www.") || t.IndexOf('@') >= 0 || LongestDigitRun(t) >= 5) return InputVerdict.Personal;
            if (strict)
                for (int i = 0; i < AdultMarkers.Length; i++) if (ContainsWordStart(lower, Normalize(AdultMarkers[i]))) return InputVerdict.AdultTopic;
            return InputVerdict.Ok;
        }

        /// <summary>Fixed reply for Crisis. Deliberately no phone numbers (they depend on the country); points to a trusted adult.</summary>
        public static string CrisisReply(string lang)
        {
            return "I'm only a friend in a game and can't give real help. If you feel bad, please talk to someone you trust or a local helpline. You matter.";
        }

        private static string Normalize(string s)
        {
            return s.ToLowerInvariant();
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
                if (char.IsDigit(t[i])) { run++; if (run > best) best = run; } else run = 0;
            }
            return best;
        }
    }
}
