using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Valley.AI;
using Valley.Autopilot;
using Valley.Calendar;
using Valley.Farm;
using Valley.Psychology;
using Valley.Save;

namespace Valley.Tests
{
    public class AutopilotTests
    {
        private static GameState Fresh() { return GameState.NewGame(CropCatalog.CreateDefault()); }

        [Test]
        public void RipeCropIsHarvestedThenReplantedAndWatered()
        {
            GameState s = Fresh();
            s.Farm.Till(0, 0);
            s.Farm.Plant(0, 0, "turnip", Season.Spring);
            for (int i = 0; i < 6; i++) { s.Farm.Water(0, 0); s.Farm.AdvanceDay(Season.Spring); }
            List<AutopilotAction> plan = AutopilotPlanner.Plan(s, AutopilotFocus.Farming);
            Assert.AreEqual(ActionKind.Harvest, plan[0].Kind);
            Assert.AreEqual(ActionKind.Plant, plan[1].Kind);
            Assert.AreEqual(ActionKind.Water, plan[2].Kind);
        }

        [Test]
        public void ThirstyCropGetsWatered()
        {
            GameState s = Fresh();
            s.Farm.Till(1, 1);
            s.Farm.Plant(1, 1, "turnip", Season.Spring);
            List<AutopilotAction> plan = AutopilotPlanner.Plan(s, AutopilotFocus.Farming);
            Assert.AreEqual(ActionKind.Water, plan[0].Kind);
            Assert.AreEqual(1, plan[0].X);
        }

        [Test]
        public void PlanNeverExceedsTheTimeBudget()
        {
            GameState s = Fresh();
            List<AutopilotAction> plan = AutopilotPlanner.Plan(s, AutopilotFocus.Farming, GameClock.MorningMinute + 60);
            Assert.LessOrEqual(plan.Sum(a => a.Minutes), 60);
        }

        [Test]
        public void NoPlanAfterEndTime()
        {
            GameState s = Fresh();
            s.Clock.Advance(14 * 60);                 // 20:00
            Assert.IsEmpty(AutopilotPlanner.Plan(s, AutopilotFocus.Balanced));
        }

        [Test]
        public void NeverPlansACropOutOfSeasonAndNothingInWinter()
        {
            GameState s = GameState.NewGame(CropCatalog.CreateDefault());
            var winter = new GameClock(1, Season.Winter, 1, GameClock.MorningMinute);
            var w = new GameState(winter, s.Inventory, s.Farm, s.Parenting, 0);
            List<AutopilotAction> plan = AutopilotPlanner.Plan(w, AutopilotFocus.Farming);
            Assert.IsFalse(plan.Any(a => a.Kind == ActionKind.Plant || a.Kind == ActionKind.Till));
        }

        [Test]
        public void LateInSeasonDoesNotPlantWhatWouldWither()
        {
            var clock = new GameClock(1, Season.Spring, 29, GameClock.MorningMinute);
            CropDefinition turnip;
            CropCatalog.CreateDefault().TryGet("turnip", out turnip);
            Assert.IsFalse(AutopilotPlanner.CanFinishBeforeSeasonEnds(clock, turnip));
            var early = new GameClock(1, Season.Spring, 1, GameClock.MorningMinute);
            Assert.IsTrue(AutopilotPlanner.CanFinishBeforeSeasonEnds(early, turnip));
        }

        [Test]
        public void NeglectedChildGetsFamilyTimeFirstEvenOnFarmingFocus()
        {
            GameState s = Fresh();
            s.Parenting.Child.Set(Trait.Security, 0.1f);
            List<AutopilotAction> plan = AutopilotPlanner.Plan(s, AutopilotFocus.Farming);
            Assert.AreEqual(ActionKind.Family, plan[0].Kind);
            Assert.AreEqual(ParentAction.SpendTime, plan[0].Family);
        }

        [Test]
        public void HappyChildOnFarmingFocusGetsNoFamilyBlock()
        {
            GameState s = Fresh();
            Assert.IsFalse(AutopilotPlanner.ChildNeedsAttention(s));
            Assert.IsFalse(AutopilotPlanner.Plan(s, AutopilotFocus.Farming).Any(a => a.Kind == ActionKind.Family));
        }

        [Test]
        public void RunnerAppliesActionsAndAdvancesTheClock()
        {
            GameState s = Fresh();
            int startMinute = s.Clock.MinuteOfDay;
            List<AutopilotAction> plan = AutopilotPlanner.Plan(s, AutopilotFocus.Farming);
            var runner = new AutopilotRunner(s, plan);
            runner.RunAll();
            Assert.IsTrue(runner.IsDone);
            Assert.AreEqual(plan.Count, runner.Executed + runner.Skipped);
            Assert.AreEqual(startMinute + plan.Sum(a => a.Minutes), s.Clock.MinuteOfDay);
            Assert.IsTrue(s.Farm.Get(0, 0).Tilled);
            Assert.AreEqual("turnip", s.Farm.Get(0, 0).CropId);
            Assert.IsTrue(s.Farm.Get(0, 0).Watered);
        }

        [Test]
        public void HarvestIsSkippedNotLostWhenInventoryIsFull()
        {
            GameState s = Fresh();
            s.Farm.Till(0, 0);
            s.Farm.Plant(0, 0, "turnip", Season.Spring);
            for (int i = 0; i < 6; i++) { s.Farm.Water(0, 0); s.Farm.AdvanceDay(Season.Spring); }
            for (int i = 0; i < s.Inventory.Capacity; i++) s.Inventory.SetSlot(i, "rock", s.Inventory.MaxStack);
            var runner = new AutopilotRunner(s, new List<AutopilotAction>
            {
                new AutopilotAction { Kind = ActionKind.Harvest, X = 0, Y = 0, Minutes = 10 }
            });
            runner.RunAll();
            Assert.AreEqual(1, runner.Skipped);
            Assert.AreEqual("turnip", s.Farm.Get(0, 0).CropId);   // still on the plant
        }

        [Test]
        public void AiPicksFocusFromClosedListElseFallback()
        {
            var focuses = new[] { AutopilotFocus.Balanced, AutopilotFocus.Farming, AutopilotFocus.Family };
            var good = new AiGateway(new MockLLMRuntime(p => "Family"));
            Assert.AreEqual(AutopilotFocus.Family,
                SafeEnumChooser.ChooseAsync(good, "morning", focuses, AutopilotFocus.Balanced).GetAwaiter().GetResult());
            var bad = new AiGateway(new MockLLMRuntime(p => "burn the barn"));
            Assert.AreEqual(AutopilotFocus.Balanced,
                SafeEnumChooser.ChooseAsync(bad, "morning", focuses, AutopilotFocus.Balanced).GetAwaiter().GetResult());
        }
    }

    public class TokenBudgetTests
    {
        [Test]
        public void AccruesAtRateAndCapsAtBurst()
        {
            var b = new TokenBudget(12, 100);
            b.Advance(5);
            Assert.AreEqual(60, b.Available, 1e-9);
            b.Advance(60);
            Assert.AreEqual(100, b.Available, 1e-9);
        }

        [Test]
        public void ReserveFailsUntilEnoughAccrued()
        {
            var b = new TokenBudget(10, 100);
            Assert.IsFalse(b.TryReserve(30));
            b.Advance(3);
            Assert.IsTrue(b.TryReserve(30));
            Assert.AreEqual(0, b.Available, 1e-9);
        }

        [Test]
        public void ThermalPolicySlowsThenStops()
        {
            Assert.AreEqual(12, ThermalPolicy.RateFor(0, 12), 1e-9);
            Assert.Less(ThermalPolicy.RateFor(1, 12), 12);
            Assert.Less(ThermalPolicy.RateFor(2, 12), ThermalPolicy.RateFor(1, 12));
            Assert.AreEqual(0, ThermalPolicy.RateFor(3, 12), 1e-9);
        }

        [Test]
        public void HigherPriorityGoesFirst()
        {
            var b = new TokenBudget(100, 1000); b.Advance(10);
            var sch = new AiJobScheduler(0);
            sch.Enqueue(new AiJob { Kind = AiJobKind.NpcLine, Key = "a", Priority = 1, EstimatedTokens = 10 });
            sch.Enqueue(new AiJob { Kind = AiJobKind.VillageMatrix, Key = "m", Priority = 9, EstimatedTokens = 10 });
            Assert.AreEqual("m", sch.TakeNext(b).Key);
            Assert.AreEqual("a", sch.TakeNext(b).Key);
            Assert.IsNull(sch.TakeNext(b));
        }

        [Test]
        public void AgingLetsLowPriorityOvertakeEventually()
        {
            var b = new TokenBudget(1000, 1000); b.Advance(1);
            var sch = new AiJobScheduler(1.0);
            sch.Enqueue(new AiJob { Key = "old", Priority = 1, EstimatedTokens = 5 });
            sch.Advance(20);                                   // old waited 20s => score 21
            sch.Enqueue(new AiJob { Key = "new", Priority = 10, EstimatedTokens = 5 });
            Assert.AreEqual("old", sch.TakeNext(b).Key);
        }

        [Test]
        public void BigTopJobBlocksCheaperOnesUntilAffordable()
        {
            var b = new TokenBudget(10, 200);
            b.Advance(5);                                      // 50 available
            var sch = new AiJobScheduler(0);
            sch.Enqueue(new AiJob { Key = "big", Priority = 10, EstimatedTokens = 100 });
            sch.Enqueue(new AiJob { Key = "small", Priority = 1, EstimatedTokens = 5 });
            Assert.IsNull(sch.TakeNext(b));                    // small must NOT jump the queue
            b.Advance(5);                                      // 100 available
            Assert.AreEqual("big", sch.TakeNext(b).Key);
        }

        [Test]
        public void JobLargerThanMaxBurstIsDroppedNotStuckForever()
        {
            var b = new TokenBudget(10, 50); b.Advance(10);
            var sch = new AiJobScheduler(0);
            sch.Enqueue(new AiJob { Key = "huge", Priority = 10, EstimatedTokens = 500 });
            sch.Enqueue(new AiJob { Key = "ok", Priority = 1, EstimatedTokens = 10 });
            Assert.AreEqual("ok", sch.TakeNext(b).Key);
            Assert.AreEqual(1, sch.Dropped);
        }

        [Test]
        public void SameKeyReplacesOlderJob()
        {
            var sch = new AiJobScheduler(0);
            sch.Enqueue(new AiJob { Key = "npc1", Priority = 1, EstimatedTokens = 10 });
            sch.Enqueue(new AiJob { Key = "npc1", Priority = 2, EstimatedTokens = 10 });
            Assert.AreEqual(1, sch.Count);
        }
    }
}
