using System;

namespace Valley.AI
{
    // Age-based content rules. The owner's decision: Qwen's own guardrails plus the closed-list rules are enough for adults;
    // for players under 18 we only STRENGTHEN them. Only birth year + month are stored, on the device, and never sent anywhere.
    // Unknown age is treated like a minor (safe default). Not legal advice: check app-store / children's-privacy rules before release.

    public enum AgeBand { Unknown, Under13, Teen, Adult }

    [Serializable]
    public sealed class PlayerProfile
    {
        public int birthYear;        // 0 = not asked yet
        public int birthMonth;       // 1..12
        public bool onlineOptIn;     // the player (adult) or guardian (minor) switched the "ask outside" feature on
        public bool guardianOk;      // a guardian agreed (needed for teens; the game never allows it under 13 in this build)
        public int birthdaySeason;   // in-game birthday (0..3 = Spring..Winter), see BirthdayRules; independent of the real calendar
        public int birthdayDay;      // 1..30, 0 = not set
    }

    public static class AgeGate
    {
        public static AgeBand BandFor(PlayerProfile p, int year, int month)
        {
            if (p == null || p.birthYear < 1900 || p.birthMonth < 1 || p.birthMonth > 12) return AgeBand.Unknown;
            int age = year - p.birthYear - (month < p.birthMonth ? 1 : 0);
            if (age < 0) return AgeBand.Unknown;
            if (age < 13) return AgeBand.Under13;
            if (age < 18) return AgeBand.Teen;
            return AgeBand.Adult;
        }

        /// <summary>Stronger guardrails for anyone not confirmed adult.</summary>
        public static bool Strict(AgeBand b) { return b != AgeBand.Adult; }

        /// <summary>Romance never exists for a player who is not a confirmed adult.</summary>
        public static bool RomanceAllowed(AgeBand b) { return b == AgeBand.Adult; }

        /// <summary>
        /// May villagers hand questions to the trader? Adults: if they opted in. Teens: only with guardian agreement.
        /// Under 13 and unknown age: never.
        /// </summary>
        public static bool OnlineAllowed(PlayerProfile p, AgeBand b)
        {
            if (p == null || !p.onlineOptIn) return false;
            if (b == AgeBand.Adult) return true;
            if (b == AgeBand.Teen) return p.guardianOk;
            return false;
        }

        /// <summary>Card must allow it, the player's gender must be in romanceOpenTo, and the player must be a confirmed adult.</summary>
        public static bool CanRomance(PersonaCard c, string playerGender, AgeBand b)
        {
            if (c == null || !c.romanceable || !RomanceAllowed(b)) return false;
            if (c.romanceOpenTo == null) return false;
            for (int i = 0; i < c.romanceOpenTo.Length; i++) if (c.romanceOpenTo[i] == playerGender) return true;
            return false;
        }
    }
}
