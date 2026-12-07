using System;

// NOTE: the namespace is Valley.Calendar, NOT Valley.Time, on purpose.
// Inside a namespace called Valley.Time the identifier `Time` would shadow
// UnityEngine.Time and break `Time.deltaTime` everywhere under Valley.*.
namespace Valley.Calendar
{
    public enum Season { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    /// <summary>
    /// Pure game calendar (no UnityEngine). 4 seasons x 30 days. Original design.
    /// The day rolls over at midnight; <see cref="DayStarted"/> fires on each rollover.
    /// </summary>
    public sealed class GameClock
    {
        public const int DaysPerSeason = 30;
        public const int SeasonsPerYear = 4;
        public const int MinutesPerDay = 24 * 60;
        public const int MorningMinute = 6 * 60;

        public int Year { get; private set; }
        public Season Season { get; private set; }
        public int Day { get; private set; }          // 1..DaysPerSeason
        public int MinuteOfDay { get; private set; }  // 0..MinutesPerDay-1
        public long TotalDays { get; private set; }   // days since Year 1, Spring 1

        public event Action<GameClock> DayStarted;

        public GameClock() : this(1, Season.Spring, 1, MorningMinute) { }

        public GameClock(int year, Season season, int day, int minuteOfDay)
        {
            if (year < 1) throw new ArgumentOutOfRangeException(nameof(year));
            if (!Enum.IsDefined(typeof(Season), season)) throw new ArgumentOutOfRangeException(nameof(season));
            if (day < 1 || day > DaysPerSeason) throw new ArgumentOutOfRangeException(nameof(day));
            if (minuteOfDay < 0 || minuteOfDay >= MinutesPerDay) throw new ArgumentOutOfRangeException(nameof(minuteOfDay));
            Year = year;
            Season = season;
            Day = day;
            MinuteOfDay = minuteOfDay;
            TotalDays = ((long)(year - 1) * SeasonsPerYear + (int)season) * DaysPerSeason + (day - 1);
        }

        public void Advance(int minutes)
        {
            if (minutes < 0) throw new ArgumentOutOfRangeException(nameof(minutes));
            long total = (long)MinuteOfDay + minutes;
            long daysPassed = total / MinutesPerDay;
            MinuteOfDay = (int)(total % MinutesPerDay);
            for (long i = 0; i < daysPassed; i++) StartNextDay();
        }

        /// <summary>Skips to 06:00. Before 06:00 it stays on the same day.</summary>
        public void SleepUntilMorning()
        {
            int minutes = MinuteOfDay < MorningMinute
                ? MorningMinute - MinuteOfDay
                : MinutesPerDay - MinuteOfDay + MorningMinute;
            Advance(minutes);
        }

        private void StartNextDay()
        {
            TotalDays++;
            Day++;
            if (Day > DaysPerSeason)
            {
                Day = 1;
                int next = (int)Season + 1;
                if (next >= SeasonsPerYear) { next = 0; Year++; }
                Season = (Season)next;
            }
            DayStarted?.Invoke(this);
        }
    }
}
