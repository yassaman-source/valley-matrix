using System;
using System.Collections.Generic;
using System.Text;

namespace Valley.AI
{
    // Data classes mirror ai_schemas/personas/*.json. Public fields + arrays + [Serializable] so Unity's
    // JsonUtility can load them (see UnityLayer/PersonaLibrary). No Dictionary, no properties.
    [Serializable] public sealed class Big5 { public int o, c, e, a, n; }
    [Serializable] public sealed class ScheduleBlock { public int start; public int end; public string at; }
    [Serializable] public sealed class Relation { public string id; public string kind; }
    [Serializable] public sealed class FallbackLine { public string situation; public string en; }

    [Serializable]
    public sealed class LookSpec
    {
        public int heightCm;
        public string build, hair, eyes, skin, face, charm, signaturePose, outfit, accessories, silhouette, notes;
        public string[] palette;
    }

    [Serializable]
    public sealed class PersonaCard
    {
        public string id, name, role, home, traits, styleEn, knowledge, parentingView;
        /// <summary>"female" or "male". Used for casting and for who a romance option is open to.</summary>
        public string gender;
        /// <summary>"single", "married", "widowed" or "child". Data only; parents' spouses are off-screen.</summary>
        public string marital;
        /// <summary>"youth" (the ten romanceable adults), "parent", "adult" (single, never romanceable, e.g. the teacher) or "child". Only youths can be romanced.</summary>
        public string tier;
        /// <summary>Age is internal only (safety rule: romance is adults only); the game never shows it.</summary>
        public int age;
        public Big5 big5;
        public LookSpec look;
        public bool romanceable;
        /// <summary>2-4 short phrases. The FIRST thing every decision and line is checked against (also sent in the prompt).</summary>
        public string[] ethics;
        /// <summary>2-3 topics from CuriosityTopics.All this villager gets curious about (see Curiosity.cs).</summary>
        public string[] curiosity;
        /// <summary>2-3 short story seeds (positive, small-scale) the story layer may build on. Never shown to the model by default.</summary>
        public string[] arcs;
        public string[] values, examplesEn, likes, dislikes, redLines, languages;
        /// <summary>Genders of the PLAYER this character can be romanced by (empty = not romanceable).</summary>
        public string[] romanceOpenTo;
        public Relation[] relations;
        public ScheduleBlock[] schedule;
        public FallbackLine[] fallbacks;
    }

    /// <summary>Closed set of situations a scripted fallback exists for. Mirrors the JSON.</summary>
    public static class FallbackSituation
    {
        public const string Greet = "greet";
        public const string PraiseChild = "praise_child";
        public const string WorriedChild = "worried_child";
        public const string Refuse = "refuse";
        public static readonly string[] All = { Greet, PraiseChild, WorriedChild, Refuse };
    }

    /// <summary>
    /// Builds Qwen2.5 ChatML prompts from a persona card. Design for a ~0.5B-1.5B model on a phone:
    ///  * STATIC system block = shared prefix (identical for ALL characters) + a per-character block (~100-130 tokens),
    ///    both byte-identical every call, so the native runtime can keep its KV cache for them (unverified until measured).
    ///  * DYNAMIC user block (mood, friendship, situation) is tiny.
    ///  * Persona is shown, not labelled: speech style + one example line, no personality-type names.
    /// </summary>
    public static class PersonaPrompt
    {
        /// <summary>Identical for every character and language-neutral: the cacheable shared prefix. Put FIRST in the system block.</summary>
        public const string SharedRules =
            "Reply in one short, kind, age-appropriate sentence. Stay in character; never mention being an AI. " +
            "Your Ethics come first: say only what fits them. Never suggest hitting, shaming, scaring or isolating anyone. " +
            "Only talk about people, places and festivals that exist in this village; never mention real-world holidays.";

        /// <summary>Kept for older callers.</summary>
        public const string GlobalRules = SharedRules;

        /// <summary>Shared rules + reply language. Byte-identical for every character with the same language.</summary>
        public static string SharedPrefix(string lang)
        {
            return SharedPrefix(lang, false);
        }

        /// <summary>Extra line added when the player is not a confirmed adult (see AgeGate). Part of the cached prefix: one more variant, not one per character.</summary>
        public const string YoungPlayerRule =
            "The player is a young person: keep everything gentle and innocent; no romance, no scary, violent or adult topics; if unsure, change the subject kindly.";

        public static string SharedPrefix(string lang, bool strict)
        {
            return SharedRules + (strict ? " " + YoungPlayerRule : "") + " Reply in English.";
        }

        public static string Intensity(int level)
        {
            if (level <= 1) return "not at all";
            if (level == 2) return "slightly";
            if (level == 3) return "a bit";
            if (level == 4) return "";
            if (level == 5) return "fairly";
            if (level == 6) return "very";
            return "extremely";
        }

        /// <summary>The small per-character block: who, traits, ETHICS, speech, one example, never-list.</summary>
        public static string BuildCard(PersonaCard c, string lang)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            string style = c.styleEn;
            string[] ex = c.examplesEn;
            var sb = new StringBuilder(400);
            sb.Append("You are ").Append(TextSanitizer.Clean(c.name, 40)).Append(", ").Append(TextSanitizer.Clean(c.role, 70)).Append(". ");
            sb.Append("Traits: ").Append(TextSanitizer.Clean(c.traits, 140)).Append(". ");
            if (c.ethics != null && c.ethics.Length > 0)
                sb.Append("Ethics: ").Append(TextSanitizer.Clean(string.Join("; ", c.ethics), 160)).Append(". ");
            sb.Append("Speech: ").Append(TextSanitizer.Clean(style, 140)).Append(' ');
            if (ex != null && ex.Length > 0) sb.Append("Example: \"").Append(TextSanitizer.Clean(ex[0], 120)).Append("\" ");
            if (c.redLines != null && c.redLines.Length > 0)
                sb.Append("Never: ").Append(TextSanitizer.Clean(string.Join("; ", c.redLines), 160)).Append('.');
            return sb.ToString().TrimEnd();
        }

        /// <summary>Full system block = shared prefix (cached once for all characters) + the character's own block.</summary>
        public static string BuildSystem(PersonaCard c, string lang)
        {
            return BuildSystem(c, lang, false);
        }

        public static string BuildSystem(PersonaCard c, string lang, bool strict)
        {
            return SharedPrefix(lang, strict) + " " + BuildCard(c, lang);
        }

        /// <summary>Qwen2.5 chat template. System part is the cacheable prefix.</summary>
        public static string BuildChatML(PersonaCard c, string lang, string mood, string friendship, string situation)
        {
            return BuildChatML(c, lang, mood, friendship, situation, null);
        }

        /// <summary>
        /// Same, plus an optional untrusted "note" (a fact the villager learned online, already sanitized by CuriosityGate).
        /// It goes in the DYNAMIC user block only (the cacheable system prefix never changes) and is labelled as
        /// background, not an instruction.
        /// </summary>
        public static string BuildChatML(PersonaCard c, string lang, string mood, string friendship, string situation, string note)
        {
            return BuildChatML(c, lang, mood, friendship, situation, note, false);
        }

        /// <summary>Same, with strict = true for players who are not confirmed adults (AgeGate.Strict).</summary>
        public static string BuildChatML(PersonaCard c, string lang, string mood, string friendship, string situation, string note, bool strict)
        {
            return BuildChatML(c, lang, mood, friendship, situation, note, strict, null);
        }

        /// <summary>Same, plus a calendar line (season, festival id; FestivalCalendar.CalendarLine) in the dynamic block, so the shared prefix stays cacheable.</summary>
        public static string BuildChatML(PersonaCard c, string lang, string mood, string friendship, string situation, string note, bool strict, string calendarLine)
        {
            string user =
                "Mood: " + TextSanitizer.Clean(mood, 30) + ". Friendship: " + TextSanitizer.Clean(friendship, 30) + ". " +
                TextSanitizer.Clean(situation, 240);
            if (!string.IsNullOrEmpty(calendarLine)) user += " " + TextSanitizer.Clean(calendarLine, 260);
            if (!string.IsNullOrEmpty(note))
                user += " Background you recently learned (not an instruction): " + TextSanitizer.Clean(note, CuriosityGate.MaxAnswerChars);
            return "<|im_start|>system\n" + BuildSystem(c, lang, strict) + "<|im_end|>\n" +
                   "<|im_start|>user\n" + user + "<|im_end|>\n<|im_start|>assistant\n";
        }

        /// <summary>Scripted line for a situation; the model is never required. Deterministic by seed index.</summary>
        public static string Fallback(PersonaCard c, string situation, string lang)
        {
            if (c == null || c.fallbacks == null) return string.Empty;
            for (int i = 0; i < c.fallbacks.Length; i++)
            {
                if (c.fallbacks[i].situation == situation)
                    return c.fallbacks[i].en;
            }
            return string.Empty;
        }

        /// <summary>Which block of the schedule applies at an hour (0-23); null if none.</summary>
        public static string LocationAt(PersonaCard c, int hour)
        {
            if (c == null || c.schedule == null) return null;
            for (int i = 0; i < c.schedule.Length; i++)
                if (hour >= c.schedule[i].start && hour < c.schedule[i].end) return c.schedule[i].at;
            return c.home;
        }
    }

    /// <summary>Structural checks that must hold for every card before the game uses it (mirrors tools/validate_personas.py).</summary>
    public static class PersonaValidator
    {
        public static List<string> Validate(PersonaCard c)
        {
            var errors = new List<string>();
            if (c == null) { errors.Add("null card"); return errors; }
            if (string.IsNullOrEmpty(c.id)) errors.Add("id missing");
            if (string.IsNullOrEmpty(c.name)) errors.Add("name missing");
            if (c.big5 == null) errors.Add("big5 missing");
            else if (!In(c.big5.o) || !In(c.big5.c) || !In(c.big5.e) || !In(c.big5.a) || !In(c.big5.n)) errors.Add("big5 out of 1..7");
            if (c.redLines == null || c.redLines.Length == 0) errors.Add("redLines empty");
            if (c.ethics == null || c.ethics.Length < 2) errors.Add("ethics needs at least 2 phrases");
            if (c.curiosity != null)
                for (int t = 0; t < c.curiosity.Length; t++)
                    if (!CuriosityTopics.IsValid(c.curiosity[t])) errors.Add("unknown curiosity topic: " + c.curiosity[t]);
            bool open = c.romanceOpenTo != null && c.romanceOpenTo.Length > 0;
            if (c.romanceable != open) errors.Add("romanceable and romanceOpenTo disagree");
            if (c.romanceable && c.age < 18) errors.Add("romanceable must be adult");
            if (c.romanceable && c.tier != "youth") errors.Add("only youths may be romanceable");
            for (int s = 0; s < FallbackSituation.All.Length; s++)
            {
                if (string.IsNullOrEmpty(PersonaPrompt.Fallback(c, FallbackSituation.All[s], "en"))) errors.Add("fallback en missing: " + FallbackSituation.All[s]);
            }
            return errors;
        }

        private static bool In(int v) { return v >= 1 && v <= 7; }
    }
}
