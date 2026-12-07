using System.Collections.Generic;

namespace Valley.Calendar
{
    /// <summary>A soft, in-game festival. Never a real-world holiday. Dates are PLACEHOLDERS the owner can change.</summary>
    public sealed class Festival
    {
        public string Id;
        public string NameEn;
        public Season Season;
        public int StartDay;   // 1..30
        public int Days;       // length
        public Festival(string id, string en, Season season, int startDay, int days)
        { Id = id; NameEn = en; Season = season; StartDay = startDay; Days = days; }
    }

    /// <summary>
    /// The only festivals villagers may talk about. Matrix/NPC prompts get CalendarLine so the model never invents
    /// Valentine, Halloween, Christmas and so on. Pure C#, deterministic.
    /// </summary>
    public static class FestivalCalendar
    {
        public static readonly Festival[] All =
        {
            new Festival("spring_blossom",  "Blossom Fair", Season.Spring, 14, 2),
            new Festival("summer_festival", "Summer Festival", Season.Summer, 15, 2),
            new Festival("harvest_festival","Harvest Festival", Season.Autumn, 20, 3),
            new Festival("winter_lights",   "Winter Lights", Season.Winter, 22, 3),
        };

        public const string Rule = "Only react to festivals named in the village calendar. Do not invent festivals or real-world holidays.";

        private static int Abs(Season s, int day) { return (int)s * GameClock.DaysPerSeason + day; }

        /// <summary>The festival running on this day, or null.</summary>
        public static Festival Active(Season season, int day)
        {
            for (int i = 0; i < All.Length; i++)
            {
                Festival f = All[i];
                if (f.Season == season && day >= f.StartDay && day < f.StartDay + f.Days) return f;
            }
            return null;
        }

        /// <summary>Next festival that starts after today (wraps over the year), with days until it starts.</summary>
        public static Festival Next(Season season, int day, out int daysUntil)
        {
            int year = GameClock.DaysPerSeason * GameClock.SeasonsPerYear;
            int today = Abs(season, day);
            Festival best = null; int bestD = int.MaxValue;
            for (int i = 0; i < All.Length; i++)
            {
                int d = Abs(All[i].Season, All[i].StartDay) - today;
                if (d <= 0) d += year;
                if (d < bestD) { bestD = d; best = All[i]; }
            }
            daysUntil = bestD == int.MaxValue ? 0 : bestD;
            return best;
        }

        /// <summary>One short line for the prompt, e.g. "Calendar: Autumn day 12. Festival today: none. Next: Harvest Festival (harvest_festival) in 8 days."</summary>
        public static string CalendarLine(Season season, int day)
        {
            Festival a = Active(season, day);
            int until; Festival n = Next(season, day, out until);
            string line = "Calendar: " + season + " day " + day + ". Festival today: " +
                          (a == null ? "none" : a.NameEn + " (" + a.Id + ")") + ".";
            if (n != null) line += " Next: " + n.NameEn + " (" + n.Id + ") in " + until + (until == 1 ? " day." : " days.");
            return line + " " + Rule;
        }

        public static string CalendarLine(GameClock c) { return CalendarLine(c.Season, c.Day); }

        public static Festival Find(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
