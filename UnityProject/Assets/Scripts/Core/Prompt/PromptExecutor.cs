using System;
using System.Collections.Generic;
using Valley.Autopilot;
using Valley.Items;
using Valley.Psychology;
using Valley.Save;

namespace Valley.Prompt
{
    /// <summary>
    /// What the game world must do for a prompt. Pure C# can only decide the outcome and the cost in game minutes;
    /// the Unity layer implements this to really walk to a place or a villager and play the animations.
    /// While <see cref="IsBusy"/> is true (a walk or an animation is playing) the Executor waits.
    /// </summary>
    public interface IWorldActions
    {
        bool IsBusy { get; }
        /// <summary>Go out and find something: goal is "gift", "forest" or "fish". Real exploration takes time and can fail (night, no luck).</summary>
        bool TryExplore(GameState state, string goal, out string itemId, out int minutes, out string failNote);
        bool TryGive(GameState state, string npcId, string itemId, out int minutes, out string failNote);
        bool TryTalk(GameState state, string npcId, out int minutes, out string failNote);
    }

    /// <summary>Stand-in world for tests and for the first iPad test: no walking, fixed costs, no animation.</summary>
    public sealed class SimpleWorldActions : IWorldActions
    {
        public const int LastExploreMinute = 20 * 60;
        public const string DefaultGift = "gift_wildflowers";
        public const string ForestFind = "forest_herbs";
        public const string FishCatch = "fish";

        public bool IsBusy { get { return false; } }

        public bool TryExplore(GameState state, string goal, out string itemId, out int minutes, out string failNote)
        {
            itemId = null; minutes = 0; failNote = null;
            if (goal != "gift" && goal != "forest" && goal != "fish") { failNote = "unknown goal"; return false; }
            if (state.Clock.MinuteOfDay >= LastExploreMinute)
            {
                failNote = goal == "gift" ? "too dark to look for gifts, try tomorrow"
                         : goal == "forest" ? "too dark to explore the forest, try tomorrow"
                         : "the fish are asleep, try tomorrow";
                return false;
            }
            if (goal == "gift") { itemId = DefaultGift; minutes = 120; }
            else if (goal == "forest") { itemId = ForestFind; minutes = 90; }
            else { itemId = FishCatch; minutes = 60; }
            return true;
        }

        public bool TryGive(GameState state, string npcId, string itemId, out int minutes, out string failNote)
        {
            minutes = 20; failNote = null;
            return true;
        }

        public bool TryTalk(GameState state, string npcId, out int minutes, out string failNote)
        {
            minutes = 15; failNote = null;
            return true;
        }
    }

    /// <summary>The grocery courier. Placeholder numbers from docs/PROMPT_SYSTEM.md: shift 07:00-15:00.</summary>
    public static class DeliveryShift
    {
        public const int StartMinute = 7 * 60;
        public const int EndMinute = 15 * 60;
        public const int TripMinutes = 45;

        /// <summary>Minutes from now until the courier knocks. Ordered during the shift: a 45 minute trip, if it ends before 15:00; otherwise next morning.</summary>
        public static int MinutesUntilDelivery(int minuteOfDay)
        {
            if (minuteOfDay < StartMinute) return StartMinute - minuteOfDay + TripMinutes;
            if (minuteOfDay + TripMinutes <= EndMinute) return TripMinutes;
            return Valley.Calendar.GameClock.MinutesPerDay - minuteOfDay + StartMinute + TripMinutes;
        }
    }

    /// <summary>Tidies the inventory: merges stacks of the same item and orders them by item id.</summary>
    public static class InventorySorter
    {
        public static void Sort(Inventory inv)
        {
            var totals = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < inv.Capacity; i++)
            {
                ItemStack st = inv.Slot(i);
                if (st.IsEmpty) continue;
                int have;
                totals.TryGetValue(st.ItemId, out have);
                totals[st.ItemId] = have + st.Count;
            }
            for (int i = 0; i < inv.Capacity; i++) inv.SetSlot(i, null, 0);
            int slot = 0;
            foreach (KeyValuePair<string, int> kv in totals)
            {
                int left = kv.Value;
                while (left > 0 && slot < inv.Capacity)
                {
                    int put = Math.Min(left, inv.MaxStack);
                    inv.SetSlot(slot++, kv.Key, put);
                    left -= put;
                }
            }
        }
    }

    /// <summary>
    /// Runs the Active prompt one step per <see cref="Tick"/>. The Unity layer decides how often to tick (that sets the pace of the animations).
    /// Deterministic and saved through the prompt itself (Steps + StepIndex), so an app kill mid-prompt just resumes at the same step.
    /// Safety rule, same as the autopilot: a child who needs attention gets family time FIRST, whatever the prompt says.
    /// </summary>
    public sealed class PromptExecutor
    {
        private readonly GameState state;
        private readonly IWorldActions world;
        private AutopilotRunner chores;
        private string choresForPromptId;

        /// <summary>Fires when a prompt ends by itself, Done or Failed. A prompt the player cancels does not fire it.</summary>
        public event Action<PlayerPrompt> PromptFinished;

        public PromptExecutor(GameState state, IWorldActions world)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            this.state = state;
            this.world = world ?? new SimpleWorldActions();
        }

        /// <summary>Does at most one unit of work. Returns true if something happened.</summary>
        public bool Tick()
        {
            PromptQueue queue = state.Prompts;
            if (queue.IsPaused || world.IsBusy) return false;

            PlayerPrompt p = queue.Active;
            if (p == null)
            {
                if (!queue.TryActivateNext()) return false;
                p = queue.Active;
                InsertChildFirst(p);
                chores = null;
                return true;
            }

            if (p.Steps.Count == 0 || p.StepIndex >= p.Steps.Count) { Finish(p, true, null); return true; }

            string step = p.Steps[p.StepIndex];
            string note;
            StepResult result = RunStep(p, step, out note);
            p.LastNote = note;
            if (result == StepResult.Failed) { Finish(p, false, note); return true; }
            if (result == StepResult.Done) p.StepIndex++;
            queue.UpdateProgress(p.Id, (float)p.StepIndex / p.Steps.Count);
            if (p.StepIndex >= p.Steps.Count) Finish(p, true, note);
            return true;
        }

        private enum StepResult { Done, Again, Failed }

        private void Finish(PlayerPrompt p, bool ok, string note)
        {
            chores = null;
            LogEvent(ok ? "prompt_done" : "prompt_failed", null, string.IsNullOrEmpty(p.OptimizedText) ? p.RawText : p.OptimizedText);
            if (ok) state.Prompts.MarkDone(p.Id, note); else state.Prompts.MarkFailed(p.Id, note);
            if (PromptFinished != null) PromptFinished(p);
        }

        private void InsertChildFirst(PlayerPrompt p)
        {
            bool hasFamilyTime = false;
            for (int i = 0; i < p.Steps.Count; i++)
                if (p.Steps[i] == "family" || p.Steps[i] == "chores") hasFamilyTime = true;   // the chores planner adds it itself
            if (!hasFamilyTime && AutopilotPlanner.ChildNeedsAttention(state)) p.Steps.Insert(0, "family");
        }

        private StepResult RunStep(PlayerPrompt p, string step, out string note)
        {
            string kind, a, b;
            PromptStepGrammar.TryParse(step, out kind, out a, out b);
            note = PromptText.Describe(step, p.Lang);
            switch (kind)
            {
                case "chores":
                {
                    if (chores == null || choresForPromptId != p.Id)
                    {
                        // Farming focus: harvest, water, plant, till. The planner itself puts family time first if the child needs it.
                        chores = new AutopilotRunner(state, AutopilotPlanner.Plan(state, AutopilotFocus.Farming));
                        choresForPromptId = p.Id;
                    }
                    if (!chores.IsDone && chores.Step()) return StepResult.Again;
                    chores = null;
                    LogEvent("chores", null, null);
                    return StepResult.Done;
                }
                case "sort":
                    InventorySorter.Sort(state.Inventory);
                    state.Clock.Advance(10);
                    LogEvent("sort", null, null);
                    return StepResult.Done;
                case "cook":
                {
                    // Everyday cooking needs no ingredients (docs/PROMPT_SYSTEM.md); the dish just appears in the bag.
                    if (state.Inventory.Add("dish_" + a, 1) > 0) return Fail("bag is full", p, out note);
                    state.Clock.Advance(45);
                    LogEvent("cook", a, null);
                    return StepResult.Done;
                }
                case "order":
                {
                    state.Clock.Advance(DeliveryShift.MinutesUntilDelivery(state.Clock.MinuteOfDay));
                    if (state.Inventory.Add("groceries", 5) > 0) return Fail("bag is full", p, out note);
                    LogEvent("order", "groceries", null);
                    return StepResult.Done;
                }
                case "explore":
                {
                    string item, fail; int minutes;
                    if (!world.TryExplore(state, a, out item, out minutes, out fail)) return Fail(fail, p, out note);
                    if (state.Inventory.Add(item, 1) > 0) return Fail("bag is full", p, out note);
                    state.Clock.Advance(minutes);
                    LogEvent("found", item, a);
                    return StepResult.Done;
                }
                case "fish":
                {
                    string item, fail; int minutes;
                    if (!world.TryExplore(state, "fish", out item, out minutes, out fail)) return Fail(fail, p, out note);
                    if (state.Inventory.Add(item, 1) > 0) return Fail("bag is full", p, out note);
                    state.Clock.Advance(minutes);
                    LogEvent("found", item, "fish");
                    return StepResult.Done;
                }
                case "give":
                {
                    string item = b ?? FirstGiftInBag();
                    if (item == null || !state.Inventory.Remove(item, 1)) return Fail("nothing to give", p, out note);
                    string fail; int minutes;
                    if (!world.TryGive(state, a, item, out minutes, out fail))
                    {
                        state.Inventory.Add(item, 1);   // never lose the item when the hand-over fails
                        return Fail(fail, p, out note);
                    }
                    state.Clock.Advance(minutes);
                    LogEvent("gift", a, item);
                    return StepResult.Done;
                }
                case "talk":
                {
                    string fail; int minutes;
                    if (!world.TryTalk(state, a, out minutes, out fail)) return Fail(fail, p, out note);
                    state.Clock.Advance(minutes);
                    LogEvent("talk", a, null);
                    return StepResult.Done;
                }
                case "family":
                {
                    state.Parenting.Act(AutopilotPlanner.ChooseFamilyAction(state.Parenting.Child), state.Clock.TotalDays);
                    state.Clock.Advance(AutopilotPlanner.FamilyMinutes);
                    LogEvent("family", null, null);
                    return StepResult.Done;
                }
                default:
                    return Fail("unknown step", p, out note);
            }
        }

        /// <summary>Everything the player's character does goes into the village log; the Matrix lane reads it.</summary>
        private void LogEvent(string kind, string target, string detail)
        {
            state.Log.Add((int)state.Clock.TotalDays, state.Clock.MinuteOfDay, "player", kind, target, detail);
        }

        private static StepResult Fail(string why, PlayerPrompt p, out string note)
        {
            note = why ?? "failed";
            return StepResult.Failed;
        }

        private string FirstGiftInBag()
        {
            for (int i = 0; i < state.Inventory.Capacity; i++)
            {
                ItemStack st = state.Inventory.Slot(i);
                if (!st.IsEmpty && st.ItemId.StartsWith("gift_", StringComparison.Ordinal)) return st.ItemId;
            }
            return null;
        }
    }
}
