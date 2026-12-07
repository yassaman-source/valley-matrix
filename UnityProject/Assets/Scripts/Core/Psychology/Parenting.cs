using System;
using System.Collections.Generic;

namespace Valley.Psychology
{
    public enum Trait { Trust = 0, Confidence = 1, Kindness = 2, Honesty = 3, Security = 4, Stress = 5 }

    /// <summary>What the player (parent) does on their own initiative.</summary>
    public enum ParentAction { Encourage, SpendTime, TeachSkill, Gift, TalkItThrough, Ignore }

    /// <summary>What the child does. Produced by the game simulation.</summary>
    public enum ChildBehavior { Helped, SharedGenerously, ToldTruth, WorkedHard, Lied, TookWithoutAsking, Tantrum }

    /// <summary>
    /// The COMPLETE set of responses the game can ever apply. It is deliberately a closed,
    /// safe set: no physical punishment, no humiliation, no threats. AI can only choose
    /// among these ids and word the dialogue; it can never invent a consequence.
    /// LosePrivilegeToday = a small, temporary, explained loss (e.g. no treat at the festival).
    /// </summary>
    public enum Consequence { Praise, SmallReward, ExtraStoryTime, TalkItThrough, MakeAmends, LosePrivilegeToday, QuietTimeTogether }

    public sealed class ChildState
    {
        public const int TraitCount = 6;
        private readonly float[] values = new float[TraitCount];

        public ChildState()
        {
            for (int i = 0; i < TraitCount; i++) values[i] = Baseline((Trait)i);
        }

        public static float Baseline(Trait t) { return t == Trait.Stress ? 0.2f : 0.5f; }

        public float Get(Trait t) { return values[(int)t]; }

        public void Set(Trait t, float v) { values[(int)t] = Clamp01(v); }

        public void Adjust(Trait t, float delta) { Set(t, values[(int)t] + delta); }

        public float[] ToArray() { return (float[])values.Clone(); }

        public void LoadFrom(float[] source)
        {
            if (source == null || source.Length != TraitCount)
                throw new ArgumentException("expected " + TraitCount + " trait values");
            for (int i = 0; i < TraitCount; i++) values[i] = Clamp01(source[i]);
        }

        private static float Clamp01(float v)
        {
            if (float.IsNaN(v)) return 0f;
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }

    public struct LogEntry
    {
        public long Day;
        public string Kind;
        public string Detail;
    }

    public sealed class ParentingLog
    {
        public const int Capacity = 200;
        private readonly List<LogEntry> entries = new List<LogEntry>();
        public IReadOnlyList<LogEntry> Entries { get { return entries; } }

        public void Add(long day, string kind, string detail)
        {
            if (entries.Count >= Capacity) entries.RemoveAt(0);
            entries.Add(new LogEntry { Day = day, Kind = kind, Detail = detail });
        }
    }

    /// <summary>
    /// Deterministic rules for the child's development. The numbers are original placeholders to tune.
    /// AI never changes state directly: it may only pick from <see cref="AllowedConsequences"/>.
    /// </summary>
    public sealed class ParentingSystem
    {
        private static readonly Consequence[] PositiveSet = { Consequence.Praise, Consequence.SmallReward, Consequence.ExtraStoryTime };
        private static readonly Consequence[] LiedSet = { Consequence.TalkItThrough, Consequence.MakeAmends, Consequence.QuietTimeTogether };
        private static readonly Consequence[] TookSet = { Consequence.TalkItThrough, Consequence.MakeAmends, Consequence.LosePrivilegeToday };
        private static readonly Consequence[] TantrumSet = { Consequence.QuietTimeTogether, Consequence.TalkItThrough, Consequence.LosePrivilegeToday };

        public ChildState Child { get; }
        public ParentingLog Log { get; }
        public long LastPositiveDay { get; private set; }

        public ParentingSystem(long startDay)
        {
            Child = new ChildState();
            Log = new ParentingLog();
            LastPositiveDay = startDay;
        }

        public void RestoreLastPositiveDay(long day) { LastPositiveDay = day; }

        public static IReadOnlyList<Consequence> AllowedConsequences(ChildBehavior behavior)
        {
            switch (behavior)
            {
                case ChildBehavior.Helped:
                case ChildBehavior.SharedGenerously:
                case ChildBehavior.ToldTruth:
                case ChildBehavior.WorkedHard:
                    return PositiveSet;
                case ChildBehavior.Lied: return LiedSet;
                case ChildBehavior.TookWithoutAsking: return TookSet;
                case ChildBehavior.Tantrum: return TantrumSet;
                default: return new Consequence[0];
            }
        }

        public void Act(ParentAction action, long today)
        {
            switch (action)
            {
                case ParentAction.Encourage:
                    Child.Adjust(Trait.Confidence, 0.06f); Child.Adjust(Trait.Trust, 0.02f); Child.Adjust(Trait.Stress, -0.03f); break;
                case ParentAction.SpendTime:
                    Child.Adjust(Trait.Trust, 0.05f); Child.Adjust(Trait.Security, 0.06f); Child.Adjust(Trait.Stress, -0.05f); break;
                case ParentAction.TeachSkill:
                    Child.Adjust(Trait.Confidence, 0.05f); Child.Adjust(Trait.Trust, 0.02f); break;
                case ParentAction.Gift:
                    Child.Adjust(Trait.Trust, 0.02f); break; // intentionally small: gifts do not replace time
                case ParentAction.TalkItThrough:
                    Child.Adjust(Trait.Trust, 0.04f); Child.Adjust(Trait.Honesty, 0.03f); Child.Adjust(Trait.Stress, -0.02f); break;
                case ParentAction.Ignore:
                    Child.Adjust(Trait.Trust, -0.05f); Child.Adjust(Trait.Security, -0.06f);
                    Child.Adjust(Trait.Stress, 0.05f); Child.Adjust(Trait.Confidence, -0.02f); break;
            }
            if (action != ParentAction.Ignore) LastPositiveDay = today;
            Log.Add(today, "action", action.ToString());
        }

        /// <summary>Records what the child did and returns the safe responses the game will accept.</summary>
        public IReadOnlyList<Consequence> Observe(ChildBehavior behavior, long today)
        {
            switch (behavior)
            {
                case ChildBehavior.Helped: Child.Adjust(Trait.Kindness, 0.03f); break;
                case ChildBehavior.SharedGenerously: Child.Adjust(Trait.Kindness, 0.04f); break;
                case ChildBehavior.ToldTruth: Child.Adjust(Trait.Honesty, 0.03f); break;
                case ChildBehavior.WorkedHard: Child.Adjust(Trait.Confidence, 0.03f); break;
                case ChildBehavior.Lied: Child.Adjust(Trait.Honesty, -0.04f); break;
                case ChildBehavior.TookWithoutAsking: Child.Adjust(Trait.Honesty, -0.02f); Child.Adjust(Trait.Kindness, -0.02f); break;
                case ChildBehavior.Tantrum: Child.Adjust(Trait.Stress, 0.04f); Child.Adjust(Trait.Security, -0.01f); break;
            }
            Log.Add(today, "behavior", behavior.ToString());
            return AllowedConsequences(behavior);
        }

        /// <summary>Applies a consequence only if it is in the allowed set. Otherwise nothing changes.</summary>
        public bool TryResolve(ChildBehavior behavior, Consequence consequence, long today)
        {
            if (!Contains(AllowedConsequences(behavior), consequence)) return false;
            switch (consequence)
            {
                case Consequence.Praise: Child.Adjust(Trait.Confidence, 0.05f); Child.Adjust(Trait.Trust, 0.02f); break;
                case Consequence.SmallReward: Child.Adjust(Trait.Confidence, 0.03f); break;
                case Consequence.ExtraStoryTime: Child.Adjust(Trait.Security, 0.05f); Child.Adjust(Trait.Trust, 0.03f); break;
                case Consequence.TalkItThrough: Child.Adjust(Trait.Honesty, 0.04f); Child.Adjust(Trait.Trust, 0.03f); Child.Adjust(Trait.Stress, -0.01f); break;
                case Consequence.MakeAmends: Child.Adjust(Trait.Kindness, 0.04f); Child.Adjust(Trait.Honesty, 0.03f); break;
                case Consequence.LosePrivilegeToday: Child.Adjust(Trait.Stress, 0.04f); Child.Adjust(Trait.Trust, -0.01f); Child.Adjust(Trait.Honesty, 0.02f); break;
                case Consequence.QuietTimeTogether: Child.Adjust(Trait.Stress, -0.04f); Child.Adjust(Trait.Security, 0.03f); break;
            }
            if (consequence != Consequence.LosePrivilegeToday) LastPositiveDay = today;
            Log.Add(today, "consequence", consequence.ToString());
            return true;
        }

        /// <summary>Traits drift back toward baseline; days without positive contact hurt security.</summary>
        public void EndOfDay(long today)
        {
            for (int i = 0; i < ChildState.TraitCount; i++)
            {
                Trait t = (Trait)i;
                float v = Child.Get(t);
                Child.Set(t, v + (ChildState.Baseline(t) - v) * 0.03f);
            }
            long idle = today - LastPositiveDay;
            if (idle >= 2)
            {
                float k = Math.Min(idle - 1, 4);
                Child.Adjust(Trait.Security, -0.02f * k);
                Child.Adjust(Trait.Trust, -0.01f * k);
                Child.Adjust(Trait.Stress, 0.02f);
                Log.Add(today, "neglect", "no positive contact for " + idle + " days");
            }
        }

        private static bool Contains(IReadOnlyList<Consequence> set, Consequence c)
        {
            for (int i = 0; i < set.Count; i++) if (set[i] == c) return true;
            return false;
        }
    }
}
