using System;
using System.Collections.Generic;
using Valley.Calendar;
using Valley.Farm;
using Valley.Psychology;
using Valley.Save;

namespace Valley.Autopilot
{
    /// <summary>Who the autopilot favours today. The AI may pick this; the rules do all the work.</summary>
    public enum AutopilotFocus { Balanced, Farming, Family }

    public enum ActionKind { Harvest, Water, Plant, Till, Family }

    public struct AutopilotAction
    {
        public ActionKind Kind;
        public int X;
        public int Y;
        public string CropId;
        public ParentAction Family;
        public int Minutes;
    }

    /// <summary>
    /// Deterministic "do the morning chores" planner. No AI, no randomness, does not mutate the state.
    /// Safety rule: a child who needs attention gets family time FIRST, whatever the focus is.
    /// Placeholder numbers (minutes per action) are original and meant to be tuned.
    /// </summary>
    public static class AutopilotPlanner
    {
        public const int TillMinutes = 10;
        public const int PlantMinutes = 10;
        public const int WaterMinutes = 5;
        public const int HarvestMinutes = 10;
        public const int FamilyMinutes = 60;
        public const int DefaultEndMinute = 18 * 60;

        public static bool ChildNeedsAttention(GameState s)
        {
            ChildState c = s.Parenting.Child;
            long idleDays = s.Clock.TotalDays - s.Parenting.LastPositiveDay;
            return c.Get(Trait.Security) < 0.35f || c.Get(Trait.Trust) < 0.35f
                || c.Get(Trait.Stress) > 0.7f || idleDays >= 2;
        }

        public static ParentAction ChooseFamilyAction(ChildState c)
        {
            if (c.Get(Trait.Stress) > 0.6f || c.Get(Trait.Security) < 0.4f) return ParentAction.SpendTime;
            if (c.Get(Trait.Confidence) < 0.4f) return ParentAction.Encourage;
            if (c.Get(Trait.Trust) < 0.4f || c.Get(Trait.Honesty) < 0.4f) return ParentAction.TalkItThrough;
            return ParentAction.SpendTime;
        }

        public static List<AutopilotAction> Plan(GameState s, AutopilotFocus focus, int endMinuteOfDay = DefaultEndMinute)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            var plan = new List<AutopilotAction>();
            int budget = Math.Min(endMinuteOfDay, GameClock.MinutesPerDay - 1) - s.Clock.MinuteOfDay;
            if (budget <= 0) return plan;
            int used = 0;

            Action<AutopilotAction> add = a =>
            {
                if (used + a.Minutes <= budget) { plan.Add(a); used += a.Minutes; }
            };

            ParentAction family = ChooseFamilyAction(s.Parenting.Child);
            bool attention = ChildNeedsAttention(s);
            bool familyAtStart = attention || focus == AutopilotFocus.Family;
            if (familyAtStart) add(FamilyAction(family));

            PlanFarm(s, focus, add);

            bool familyAtEnd = focus == AutopilotFocus.Balanced || focus == AutopilotFocus.Family;
            if (familyAtEnd && !(attention && focus == AutopilotFocus.Balanced)) add(FamilyAction(family));
            return plan;
        }

        private static AutopilotAction FamilyAction(ParentAction a)
        {
            return new AutopilotAction { Kind = ActionKind.Family, Family = a, Minutes = FamilyMinutes };
        }

        private static void PlanFarm(GameState s, AutopilotFocus focus, Action<AutopilotAction> add)
        {
            FarmGrid farm = s.Farm;
            Season season = s.Clock.Season;
            CropDefinition crop = farm.Catalog.FirstGrowingIn(season);
            bool canPlant = crop != null && CanFinishBeforeSeasonEnds(s.Clock, crop);
            int newTiles = focus == AutopilotFocus.Farming ? 8 : (focus == AutopilotFocus.Balanced ? 4 : 2);

            // Pass 1: existing crops. Ripe -> harvest, then (if possible) replant + water.
            var emptyTilled = new List<int[]>();
            var untilled = new List<int[]>();
            for (int y = 0; y < farm.Rows; y++)
            {
                for (int x = 0; x < farm.Columns; x++)
                {
                    Tile t = farm.Get(x, y);
                    CropDefinition def;
                    if (t.CropId != null && farm.Catalog.TryGet(t.CropId, out def))
                    {
                        if (t.Stage >= def.RipeStage)
                        {
                            add(new AutopilotAction { Kind = ActionKind.Harvest, X = x, Y = y, Minutes = HarvestMinutes });
                            if (canPlant) PlantAndWater(add, x, y, crop);
                        }
                        else if (!t.Watered)
                        {
                            add(new AutopilotAction { Kind = ActionKind.Water, X = x, Y = y, Minutes = WaterMinutes });
                        }
                    }
                    else if (t.Tilled) emptyTilled.Add(new[] { x, y });
                    else untilled.Add(new[] { x, y });
                }
            }
            // Pass 2: empty tilled soil gets planted.
            if (canPlant)
                foreach (int[] p in emptyTilled) PlantAndWater(add, p[0], p[1], crop);
            // Pass 3: till a few new tiles and plant them.
            if (canPlant)
            {
                int n = Math.Min(newTiles, untilled.Count);
                for (int i = 0; i < n; i++)
                {
                    add(new AutopilotAction { Kind = ActionKind.Till, X = untilled[i][0], Y = untilled[i][1], Minutes = TillMinutes });
                    PlantAndWater(add, untilled[i][0], untilled[i][1], crop);
                }
            }
        }

        private static void PlantAndWater(Action<AutopilotAction> add, int x, int y, CropDefinition crop)
        {
            add(new AutopilotAction { Kind = ActionKind.Plant, X = x, Y = y, CropId = crop.Id, Minutes = PlantMinutes });
            add(new AutopilotAction { Kind = ActionKind.Water, X = x, Y = y, Minutes = WaterMinutes });
        }

        /// <summary>Do not plant what would wither before it is ripe (assumes watering every day).</summary>
        public static bool CanFinishBeforeSeasonEnds(GameClock clock, CropDefinition crop)
        {
            Season next = (Season)(((int)clock.Season + 1) % GameClock.SeasonsPerYear);
            if (crop.GrowsIn(next)) return true;
            int needed = 0;
            for (int i = 0; i < crop.DaysPerStage.Count; i++) needed += crop.DaysPerStage[i];
            return GameClock.DaysPerSeason - clock.Day >= needed;
        }
    }

    /// <summary>Executes a plan one action at a time, advancing the game clock by each action's cost.</summary>
    public sealed class AutopilotRunner
    {
        private readonly GameState state;
        private readonly IReadOnlyList<AutopilotAction> plan;
        private int index;

        public int Executed { get; private set; }
        public int Skipped { get; private set; }
        public bool IsDone { get { return index >= plan.Count; } }

        public AutopilotRunner(GameState state, IReadOnlyList<AutopilotAction> plan)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            this.state = state;
            this.plan = plan;
        }

        /// <summary>Runs the next action. Returns true while more actions remain.</summary>
        public bool Step()
        {
            if (IsDone) return false;
            AutopilotAction a = plan[index++];
            if (Execute(a)) { Executed++; state.Clock.Advance(a.Minutes); }
            else Skipped++;   // the world changed since planning: skip, never force
            return !IsDone;
        }

        public void RunAll() { while (Step()) { } }

        private bool Execute(AutopilotAction a)
        {
            FarmGrid farm = state.Farm;
            switch (a.Kind)
            {
                case ActionKind.Till: return farm.Till(a.X, a.Y) == FarmResult.Ok;
                case ActionKind.Water: return farm.Water(a.X, a.Y) == FarmResult.Ok;
                case ActionKind.Plant: return farm.Plant(a.X, a.Y, a.CropId, state.Clock.Season) == FarmResult.Ok;
                case ActionKind.Family:
                    state.Parenting.Act(a.Family, state.Clock.TotalDays);
                    return true;
                case ActionKind.Harvest:
                {
                    if (!farm.InBounds(a.X, a.Y)) return false;
                    CropDefinition def;
                    if (!farm.Catalog.TryGet(farm.Get(a.X, a.Y).CropId, out def)) return false;
                    if (state.Inventory.SpaceFor(def.HarvestItemId) < def.HarvestCount) return false; // never lose a harvest
                    string item; int count;
                    if (farm.Harvest(a.X, a.Y, out item, out count) != FarmResult.Ok) return false;
                    state.Inventory.Add(item, count);
                    return true;
                }
                default: return false;
            }
        }
    }
}
