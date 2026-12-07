using System;
using System.Collections.Generic;

namespace Valley.AI
{
    /// <summary>
    /// Consistency check (NOT a safety gate; OutputGate is untouched): a villager must not mention real-world holidays.
    /// A line that does is treated like a refused line: regenerate, or stay silent.
    /// Whole-word match, case-insensitive. Edit the lists freely.
    /// </summary>
    public static class HolidayGuard
    {
        public static readonly string[] English =
        {
            "christmas", "xmas", "halloween", "valentine", "valentines", "easter", "thanksgiving", "new year", "new years",
            "black friday", "hanukkah", "diwali", "ramadan", "eid", "nowruz", "independence day", "mother's day", "father's day"
        };
        public static bool MentionsEarthHoliday(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string t = text.ToLowerInvariant().Replace('’', '\'');
            for (int i = 0; i < English.Length; i++) if (ContainsWord(t, English[i])) return true;
            return false;
        }

        private static bool ContainsWord(string t, string w)
        {
            int from = 0;
            while (true)
            {
                int i = t.IndexOf(w, from, StringComparison.Ordinal);
                if (i < 0) return false;
                bool l = i == 0 || !char.IsLetter(t[i - 1]);
                int e = i + w.Length;
                bool r = e >= t.Length || !char.IsLetter(t[e]);
                if (l && r) return true;
                from = i + 1;
            }
        }
    }
}
