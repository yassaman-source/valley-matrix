using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Valley.AI;
using Valley.Calendar;
using Valley.Farm;
using Valley.Items;
using Valley.Psychology;
using Valley.Save;

namespace Valley.Tests
{
    public class GameClockTests
    {
        [Test]
        public void MidnightStartsNextDayAndFiresEvent()
        {
            var clock = new GameClock(1, Season.Spring, 1, 23 * 60);
            int fired = 0;
            clock.DayStarted += c => fired++;
            clock.Advance(120);
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(60, clock.MinuteOfDay);
            Assert.AreEqual(1, fired);
        }

        [Test]
        public void SeasonAndYearRollOver()
        {
            var clock = new GameClock(1, Season.Winter, GameClock.DaysPerSeason, 0);
            clock.Advance(GameClock.MinutesPerDay);
            Assert.AreEqual(2, clock.Year);
            Assert.AreEqual(Season.Spring, clock.Season);
            Assert.AreEqual(1, clock.Day);
        }

        [Test]
        public void SleepGoesToSixAm()
        {
            var clock = new GameClock(1, Season.Spring, 3, 22 * 60);
            clock.SleepUntilMorning();
            Assert.AreEqual(4, clock.Day);
            Assert.AreEqual(GameClock.MorningMinute, clock.MinuteOfDay);
        }
    }

    public class FarmGridTests
    {
        [Test]
        public void TillPlantWaterGrowHarvest()
        {
            var farm = new FarmGrid(4, 4, CropCatalog.CreateDefault());
            Assert.AreEqual(FarmResult.NotTilled, farm.Plant(1, 1, "turnip", Season.Spring));
            Assert.AreEqual(FarmResult.Ok, farm.Till(1, 1));
            Assert.AreEqual(FarmResult.Ok, farm.Plant(1, 1, "turnip", Season.Spring));
            for (int i = 0; i < 6; i++)   // 3 stages x 2 watered days
            {
                farm.Water(1, 1);
                farm.AdvanceDay(Season.Spring);
            }
            string item; int count;
            Assert.AreEqual(FarmResult.Ok, farm.Harvest(1, 1, out item, out count));
            Assert.AreEqual("turnip", item);
            Assert.AreEqual(1, count);
            Assert.IsNull(farm.Get(1, 1).CropId);
        }

        [Test]
        public void UnwateredCropDoesNotGrow()
        {
            var farm = new FarmGrid(2, 2, CropCatalog.CreateDefault());
            farm.Till(0, 0);
            farm.Plant(0, 0, "turnip", Season.Spring);
            for (int i = 0; i < 10; i++) farm.AdvanceDay(Season.Spring);
            Assert.AreEqual(0, farm.Get(0, 0).Stage);
        }

        [Test]
        public void WrongSeasonRejectedAndOutOfSeasonCropWithers()
        {
            var farm = new FarmGrid(2, 2, CropCatalog.CreateDefault());
            farm.Till(0, 0);
            Assert.AreEqual(FarmResult.WrongSeason, farm.Plant(0, 0, "tomato", Season.Spring));
            farm.Plant(0, 0, "turnip", Season.Spring);
            Assert.AreEqual(1, farm.AdvanceDay(Season.Summer));
            Assert.IsNull(farm.Get(0, 0).CropId);
        }

        [Test]
        public void OutOfBoundsIsReportedNotThrown()
        {
            var farm = new FarmGrid(2, 2, CropCatalog.CreateDefault());
            Assert.AreEqual(FarmResult.OutOfBounds, farm.Till(5, 5));
        }
    }

    public class InventoryTests
    {
        [Test]
        public void StacksFillThenSpillAndOverflowIsReturned()
        {
            var inv = new Items.Inventory(2, 10);
            Assert.AreEqual(0, inv.Add("a", 15));
            Assert.AreEqual(15, inv.CountOf("a"));
            Assert.AreEqual(5, inv.Add("a", 10));   // 20 fits, 5 left over
            Assert.AreEqual(20, inv.CountOf("a"));
        }

        [Test]
        public void RemoveIsAllOrNothing()
        {
            var inv = new Items.Inventory(2, 10);
            inv.Add("a", 5);
            Assert.IsFalse(inv.Remove("a", 6));
            Assert.AreEqual(5, inv.CountOf("a"));
            Assert.IsTrue(inv.Remove("a", 5));
            Assert.AreEqual(0, inv.CountOf("a"));
        }
    }

    public class ParentingTests
    {
        [Test]
        public void IgnoringHurtsTrustAndSecurity()
        {
            var p = new ParentingSystem(0);
            float trust = p.Child.Get(Trait.Trust);
            p.Act(ParentAction.Ignore, 1);
            Assert.Less(p.Child.Get(Trait.Trust), trust);
        }

        [Test]
        public void TraitsStayWithinZeroAndOne()
        {
            var p = new ParentingSystem(0);
            for (int i = 0; i < 500; i++) p.Act(ParentAction.Ignore, i);
            for (int i = 0; i < ChildState.TraitCount; i++)
            {
                float v = p.Child.Get((Trait)i);
                Assert.GreaterOrEqual(v, 0f);
                Assert.LessOrEqual(v, 1f);
            }
        }

        [Test]
        public void PositiveBehaviorNeverGetsAPunishment_NegativeNeverGetsAReward()
        {
            foreach (ChildBehavior b in new[] { ChildBehavior.Helped, ChildBehavior.SharedGenerously, ChildBehavior.ToldTruth, ChildBehavior.WorkedHard })
                CollectionAssert.DoesNotContain(ParentingSystem.AllowedConsequences(b), Consequence.LosePrivilegeToday);
            foreach (ChildBehavior b in new[] { ChildBehavior.Lied, ChildBehavior.TookWithoutAsking, ChildBehavior.Tantrum })
            {
                CollectionAssert.DoesNotContain(ParentingSystem.AllowedConsequences(b), Consequence.Praise);
                CollectionAssert.DoesNotContain(ParentingSystem.AllowedConsequences(b), Consequence.SmallReward);
            }
        }

        [Test]
        public void DisallowedConsequenceChangesNothing()
        {
            var p = new ParentingSystem(0);
            float[] before = p.Child.ToArray();
            Assert.IsFalse(p.TryResolve(ChildBehavior.Helped, Consequence.LosePrivilegeToday, 1));
            CollectionAssert.AreEqual(before, p.Child.ToArray());
        }

        [Test]
        public void NeglectLowersSecurityOverTime()
        {
            var p = new ParentingSystem(0);
            float before = p.Child.Get(Trait.Security);
            for (int day = 1; day <= 6; day++) p.EndOfDay(day);
            Assert.Less(p.Child.Get(Trait.Security), before);
        }
    }

    public class AiTests
    {
        private static ConsequenceChoice Choose(Func<string, string> reply, ChildBehavior b)
        {
            var chooser = new SafeConsequenceChooser(new AiGateway(new MockLLMRuntime(reply)));
            return chooser.ChooseAsync(b, ParentingSystem.AllowedConsequences(b), "calm").GetAwaiter().GetResult();
        }

        [Test]
        public void ValidChoiceIsUsed()
        {
            var r = Choose(p => "I would pick MakeAmends here.", ChildBehavior.Lied);
            Assert.AreEqual(Consequence.MakeAmends, r.Consequence);
            Assert.IsTrue(r.FromAi);
        }

        [Test]
        public void GarbageFallsBackToFirstAllowed()
        {
            var r = Choose(p => "banana", ChildBehavior.Lied);
            Assert.AreEqual(ParentingSystem.AllowedConsequences(ChildBehavior.Lied)[0], r.Consequence);
            Assert.IsFalse(r.FromAi);
        }

        [Test]
        public void ConsequenceOutsideTheAllowedSetIsIgnored()
        {
            // Model tries to punish a child who just helped.
            var r = Choose(p => "LosePrivilegeToday", ChildBehavior.Helped);
            Assert.AreNotEqual(Consequence.LosePrivilegeToday, r.Consequence);
            Assert.IsFalse(r.FromAi);
        }

        private sealed class SlowRuntime : ILLMRuntime
        {
            public async Task<string> GenerateAsync(string prompt, GenParams p, CancellationToken ct)
            {
                await Task.Delay(5000, ct).ConfigureAwait(false);
                return "late";
            }
        }

        [Test]
        public void TimeoutReturnsNull()
        {
            var gw = new AiGateway(new SlowRuntime());
            string r = gw.TryGenerateAsync("hi", new GenParams { TimeoutMs = 100 }).GetAwaiter().GetResult();
            Assert.IsNull(r);
        }

        [Test]
        public void DialogueFallsBackWhenFilterRejects()
        {
            var gw = new AiGateway(new MockLLMRuntime(p => "bad words"));
            var persona = new Persona { Id = "p1", Name = "Mira", Traits = "kind", SpeechStyle = "warm", KnowledgeLimits = "nothing modern" };
            string line = NpcDialogue.GenerateLineAsync(gw, persona, "greeting", "Hello!", l => !l.Contains("bad")).GetAwaiter().GetResult();
            Assert.AreEqual("Hello!", line);
        }

        [Test]
        public void SanitizerRemovesControlCharsAndLimitsLength()
        {
            string s = TextSanitizer.Clean("a\u0000b\n\n c", 10);
            Assert.AreEqual("ab c", s);
            Assert.AreEqual(3, TextSanitizer.Clean("abcdef", 3).Length);
        }
    }

    public class SaveTests
    {
        [Test]
        public void CaptureRestoreRoundTrip()
        {
            var catalog = CropCatalog.CreateDefault();
            var s = GameState.NewGame(catalog);
            s.Gold = 250;
            s.Inventory.Add("turnip", 7);
            s.Farm.Till(2, 3);
            s.Farm.Plant(2, 3, "turnip", Season.Spring);
            s.Parenting.Act(ParentAction.SpendTime, s.Clock.TotalDays);
            s.Clock.Advance(GameClock.MinutesPerDay * 2);

            SaveData d = SaveService.Capture(s);
            GameState r = SaveService.Restore(d, catalog);

            Assert.AreEqual(s.Gold, r.Gold);
            Assert.AreEqual(s.Clock.TotalDays, r.Clock.TotalDays);
            Assert.AreEqual(7, r.Inventory.CountOf("turnip"));
            Assert.AreEqual("turnip", r.Farm.Get(2, 3).CropId);
            CollectionAssert.AreEqual(s.Parenting.Child.ToArray(), r.Parenting.Child.ToArray());
            Assert.AreEqual(s.Parenting.LastPositiveDay, r.Parenting.LastPositiveDay);
        }

        [Test]
        public void NewerSaveVersionIsRefused()
        {
            var d = SaveService.Capture(GameState.NewGame(CropCatalog.CreateDefault()));
            d.Version = SaveService.CurrentVersion + 1;
            Assert.Throws<NotSupportedException>(() => SaveService.Restore(d, CropCatalog.CreateDefault()));
        }

        [Test]
        public void UnknownCropInSaveIsDroppedNotTrusted()
        {
            var catalog = CropCatalog.CreateDefault();
            var d = SaveService.Capture(GameState.NewGame(catalog));
            d.Tiles.Add(new TileDto { X = 0, Y = 0, Tilled = true, CropId = "mystery", Stage = 99 });
            GameState r = SaveService.Restore(d, catalog);
            Assert.IsTrue(r.Farm.Get(0, 0).Tilled);
            Assert.IsNull(r.Farm.Get(0, 0).CropId);
        }
    }
}
