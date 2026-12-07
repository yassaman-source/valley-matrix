using NUnit.Framework;
using Valley.AI;

namespace Valley.Tests
{
    public class TraderAndAgeTests
    {
        private static PersonaCard Youth(params string[] openTo)
        {
            return new PersonaCard
            {
                id = "x", name = "X", role = "villager", traits = "kind", styleEn = "Plain.",
                examplesEn = new[] { "Hi." }, redLines = new[] { "never shames" }, ethics = new[] { "be kind", "share" },
                tier = "youth", romanceable = true, romanceOpenTo = openTo
            };
        }

        [Test] public void AgeBandsFromBirthYearAndMonth()
        {
            var p = new PlayerProfile { birthYear = 2010, birthMonth = 6 };
            Assert.AreEqual(AgeBand.Under13, AgeGate.BandFor(p, 2022, 6));
            Assert.AreEqual(AgeBand.Under13, AgeGate.BandFor(p, 2023, 5));   // birthday not reached: still 12
            Assert.AreEqual(AgeBand.Teen, AgeGate.BandFor(p, 2023, 6));
            Assert.AreEqual(AgeBand.Teen, AgeGate.BandFor(p, 2028, 5));      // 17
            Assert.AreEqual(AgeBand.Adult, AgeGate.BandFor(p, 2028, 6));     // 18
        }

        [Test] public void UnknownAgeIsTreatedAsStrict()
        {
            Assert.AreEqual(AgeBand.Unknown, AgeGate.BandFor(null, 2026, 10));
            Assert.AreEqual(AgeBand.Unknown, AgeGate.BandFor(new PlayerProfile(), 2026, 10));
            Assert.AreEqual(AgeBand.Unknown, AgeGate.BandFor(new PlayerProfile { birthYear = 2090, birthMonth = 1 }, 2026, 10));
            Assert.IsTrue(AgeGate.Strict(AgeBand.Unknown));
            Assert.IsFalse(AgeGate.Strict(AgeBand.Adult));
        }

        [Test] public void RomanceOnlyForConfirmedAdultsAndMatchingGender()
        {
            var c = Youth("female", "male");
            Assert.IsTrue(AgeGate.CanRomance(c, "female", AgeBand.Adult));
            Assert.IsFalse(AgeGate.CanRomance(c, "female", AgeBand.Teen));
            Assert.IsFalse(AgeGate.CanRomance(c, "female", AgeBand.Under13));
            Assert.IsFalse(AgeGate.CanRomance(c, "female", AgeBand.Unknown));
            Assert.IsFalse(AgeGate.CanRomance(Youth("male"), "female", AgeBand.Adult));
            var notRomanceable = Youth("female"); notRomanceable.romanceable = false;
            Assert.IsFalse(AgeGate.CanRomance(notRomanceable, "female", AgeBand.Adult));
        }

        [Test] public void OnlineNeedsOptInAndGuardianForTeens()
        {
            var adult = new PlayerProfile { birthYear = 1990, birthMonth = 1, onlineOptIn = true };
            Assert.IsTrue(AgeGate.OnlineAllowed(adult, AgeBand.Adult));
            adult.onlineOptIn = false;
            Assert.IsFalse(AgeGate.OnlineAllowed(adult, AgeBand.Adult));       // default off
            var teen = new PlayerProfile { onlineOptIn = true };
            Assert.IsFalse(AgeGate.OnlineAllowed(teen, AgeBand.Teen));         // no guardian
            teen.guardianOk = true;
            Assert.IsTrue(AgeGate.OnlineAllowed(teen, AgeBand.Teen));
            Assert.IsFalse(AgeGate.OnlineAllowed(teen, AgeBand.Under13));      // never
            Assert.IsFalse(AgeGate.OnlineAllowed(teen, AgeBand.Unknown));
        }

        [Test] public void StrictPrefixAddsYoungPlayerRuleOnlyWhenAsked()
        {
            string normal = PersonaPrompt.SharedPrefix("en");
            string strict = PersonaPrompt.SharedPrefix("en", true);
            Assert.AreEqual(normal, PersonaPrompt.SharedPrefix("en", false));
            StringAssert.Contains("young person", strict);
            StringAssert.DoesNotContain("young person", normal);
            Assert.IsTrue(strict.StartsWith(PersonaPrompt.SharedRules));
            var c = Youth("male");
            string ml = PersonaPrompt.BuildChatML(c, "en", "calm", "friend", "Greets you.", null, true);
            StringAssert.Contains("young person", ml);
            StringAssert.DoesNotContain("young person", PersonaPrompt.BuildChatML(c, "en", "calm", "friend", "Greets you."));
        }

        [Test] public void PlayerQuestionsGoFirstAndAreCapped()
        {
            var log = new CuriosityLog();
            Assert.IsTrue(log.Ask("anton", "cooking", 1));
            Assert.IsTrue(log.AskPlayer("rosa", "Why is the sky blue during the day?", 1));
            Assert.IsFalse(log.AskPlayer("rosa", "Why is the sky blue during the day?", 1));   // duplicate
            Assert.IsFalse(log.AskPlayer("rosa", "Is Anna at www.example.com a good source?", 1)); // link
            var batch = log.TakeBatch(5);
            Assert.IsTrue(batch[0].fromPlayer);
            Assert.AreEqual(CuriosityLog.PlayerTopic, batch[0].topic);
            Assert.IsTrue(log.AskPlayer("rosa", "How do bees make honey from flowers?", 1));
            Assert.IsTrue(log.AskPlayer("rosa", "What makes the tide go in and out?", 1));
            Assert.IsTrue(log.AskPlayer("rosa", "Why do leaves change colour in autumn?", 1));
            Assert.IsFalse(log.AskPlayer("rosa", "How far away is the moon from here?", 1));   // 4 player questions max
        }

        [Test] public void PlayerQuestionNeedsReliableSource()
        {
            var log = new CuriosityLog();
            log.AskPlayer("rosa", "Why is the sky blue during the day?", 5);
            int id = log.pending[0].id;
            Assert.IsFalse(log.Deliver(id, "Sunlight scatters in the air and blue scatters most.", 12, false));
            Assert.AreEqual(1, log.quarantined);
            Assert.AreEqual(0, log.pending.Count);
            log.AskPlayer("rosa", "Why is the sky blue during the day?", 5);
            Assert.IsTrue(log.Deliver(log.pending[0].id, "Sunlight scatters in the air and blue scatters most.", 12, true));
            Assert.IsTrue(log.facts[0].reliable);
        }

        [Test] public void TraderTakesQuestionsOnceAndAnswersArriveAWeekLater()
        {
            var log = new CuriosityLog();
            log.Ask("anton", "cooking", 3);
            var first = log.HandOver(6, 3);                 // Saturday visit
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(0, log.HandOver(6, 3).Count);   // already handed over
            Assert.IsTrue(log.Deliver(first[0].id, "Warm water and a little sugar help dough rise well.", 7, true));
            Assert.AreEqual(0, log.FactsFor("anton", 3, 12).Count);   // next visit is day 13
            Assert.AreEqual(1, log.FactsFor("anton", 3, 13).Count);
            Assert.AreEqual(13, log.facts[0].availableDay);
        }

        [Test] public void BatchesCarryNoPrivateData()
        {
            var log = new CuriosityLog();
            var priv = new[] { "Zara", "Sunny Farm" };
            Assert.IsFalse(log.AskPlayer("rosa", "Can Zara learn to bake at Sunny Farm?", 1, priv));
            log.AskPlayer("rosa", "How do bakers know the oven is hot enough?", 1, priv);
            foreach (var q in log.HandOver(6, 5)) { StringAssert.DoesNotContain("Zara", q.text); StringAssert.DoesNotContain("Sunny", q.text); }
        }
    }
}
