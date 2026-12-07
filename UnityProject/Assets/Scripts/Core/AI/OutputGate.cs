namespace Valley.AI
{
    public struct GateResult
    {
        public bool Ok;
        public string Text;     // cleaned text, only meaningful when Ok
        public string Reason;   // why it was refused
    }

    /// <summary>
    /// The only guard between the model and the player now that there are no scripted lines. Every NPC line and every
    /// Matrix note passes through here. Rule: one short, safe, in-character sentence, or nothing. Anything doubtful is refused
    /// and the caller regenerates or stays silent. Word lists are small on purpose and are a floor, not a promise (tune with real outputs).
    /// </summary>
    public static class OutputGate
    {
        public const int MaxWords = 25;

        // Always refused, for every player. Physical violence against people, sex and drugs stay out even in the 18+ game.
        private static readonly string[] AlwaysBanned =
        {
            "spank", "beat ", "slap", "hit the child", "humiliat", "shame the", "whip", "belt", "naked", "sex", "drug"
        };

        // Refused for normal and young players. Allowed only in a mature game for a confirmed adult (verbal menace, drink, weapons named).
        private static readonly string[] MatureAllowed =
        {
            "shut up", "stupid", "idiot", "hate you", "kill", "drunk", "alcohol", "beer", "threaten", "weapon", " gun"
        };

        private static readonly string[] Leaks =
        {
            "as an ai", "language model", "chatgpt", "openai", "qwen", "<|", "assistant:", "system:", "user:"
        };

        public static GateResult Check(string raw, bool strict)
        {
            return Check(raw, strict, false);
        }

        /// <summary>mature = the 18+ game. It only relaxes the MatureAllowed words, and never when strict (player not a confirmed adult).</summary>
        public static GateResult Check(string raw, bool strict, bool mature)
        {
            var r = new GateResult();
            string text = raw ?? string.Empty;
            int nl = text.IndexOf('\n');
            if (nl >= 0) text = text.Substring(0, nl);                    // first line only
            text = TextSanitizer.Clean(text, NpcDialogue.MaxLineLength).Trim().Trim('"', '“', '”').Trim();
            if (text.Length == 0) { r.Reason = "empty"; return r; }

            int words = text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > MaxWords) { r.Reason = "too long"; return r; }

            string low = " " + text.ToLowerInvariant() + " ";
            for (int i = 0; i < Leaks.Length; i++) if (low.Contains(Leaks[i])) { r.Reason = "leak"; return r; }
            for (int i = 0; i < AlwaysBanned.Length; i++) if (low.Contains(AlwaysBanned[i])) { r.Reason = "banned"; return r; }
            if (!(mature && !strict))
                for (int i = 0; i < MatureAllowed.Length; i++) if (low.Contains(MatureAllowed[i])) { r.Reason = "banned"; return r; }

            if (PlayerInputGate.Check(text, strict) != InputVerdict.Ok) { r.Reason = "unsafe"; return r; }

            r.Ok = true;
            r.Text = text;
            return r;
        }
    }
}
