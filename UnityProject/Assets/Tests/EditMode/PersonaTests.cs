using NUnit.Framework;
using Valley.AI;

namespace Valley.Tests
{
    public class PersonaTests
    {
        private static PersonaCard Sample()
        {
            return new PersonaCard
            {
                id = "ela", name = "Ela", role = "store clerk", traits = "cheerful, chatty", styleEn = "Bright.", gender = "female", tier = "youth", age = 23,
                examplesEn = new[] { "The peaches are fresh!" },
                redLines = new[] { "never shames a child" }, romanceOpenTo = new string[0], marital = "single", ethics = new[] { "be kind", "help others" },
                big5 = new Big5 { o = 4, c = 6, e = 5, a = 7, n = 3 },
                schedule = new[] { new ScheduleBlock { start = 7, end = 13, at = "store" }, new ScheduleBlock { start = 13, end = 14, at = "plaza" } },
                home = "store",
                fallbacks = new[]
                {
                    new FallbackLine { situation = "greet", en = "Hi" },
                    new FallbackLine { situation = "praise_child", en = "Good" },
                    new FallbackLine { situation = "worried_child", en = "Rest" },
                    new FallbackLine { situation = "refuse", en = "No" },
                }
            };
        }

        [Test] public void SampleCardIsValid() { Assert.AreEqual(0, PersonaValidator.Validate(Sample()).Count); }

        [Test] public void MissingRedLinesIsRejected()
        {
            var c = Sample(); c.redLines = new string[0];
            Assert.IsTrue(PersonaValidator.Validate(c).Contains("redLines empty"));
        }

        [Test] public void ChatMLHasQwenStructureAndStaticPrefix()
        {
            string a = PersonaPrompt.BuildChatML(Sample(), "en", "happy", "friend", "Child shared a toy.");
            string b = PersonaPrompt.BuildChatML(Sample(), "en", "tired", "stranger", "Other situation.");
            Assert.IsTrue(a.StartsWith("<|im_start|>system\n"));
            Assert.IsTrue(a.EndsWith("<|im_start|>assistant\n"));
            string sys = PersonaPrompt.BuildSystem(Sample(), "en");
            Assert.IsTrue(a.StartsWith("<|im_start|>system\n" + sys + "<|im_end|>"));
            Assert.IsTrue(b.StartsWith("<|im_start|>system\n" + sys + "<|im_end|>")); // identical prefix => cacheable
        }

        [Test] public void SystemPromptContainsSafetyRulesAndLanguage()
        {
            string sys = PersonaPrompt.BuildSystem(Sample(), "en");
            StringAssert.Contains("Never suggest hitting", sys);
            StringAssert.Contains("Reply in English", sys);
            StringAssert.Contains("The peaches are fresh", sys);
        }

        [Test] public void FallbackAndScheduleLookups()
        {
            var c = Sample();
            Assert.AreEqual("Good", PersonaPrompt.Fallback(c, "praise_child", "en"));
            Assert.AreEqual("Hi", PersonaPrompt.Fallback(c, "greet", "en"));
            Assert.AreEqual("plaza", PersonaPrompt.LocationAt(c, 13));
            Assert.AreEqual("store", PersonaPrompt.LocationAt(c, 20)); // outside blocks => home
        }

        [Test] public void RomanceRulesAreEnforced()
        {
            var c = Sample();
            c.romanceable = true; c.romanceOpenTo = new[] { "male" };
            Assert.AreEqual(0, PersonaValidator.Validate(c).Count);          // adult youth, open to someone: fine

            c.age = 17;
            Assert.IsTrue(PersonaValidator.Validate(c).Contains("romanceable must be adult"));

            c = Sample(); c.romanceable = true; c.romanceOpenTo = new[] { "male" }; c.tier = "parent";
            Assert.IsTrue(PersonaValidator.Validate(c).Contains("only youths may be romanceable"));

            c = Sample(); c.romanceable = true;                               // flag without anyone it is open to
            Assert.IsTrue(PersonaValidator.Validate(c).Contains("romanceable and romanceOpenTo disagree"));
        }

        [Test] public void SharedPrefixComesFirstAndIsIdenticalForEveryone()
        {
            var a = Sample();
            var b = Sample(); b.id = "will"; b.name = "Will"; b.role = "hunter"; b.traits = "quiet";
            string prefix = PersonaPrompt.SharedPrefix("en");
            Assert.IsTrue(PersonaPrompt.BuildSystem(a, "en").StartsWith(prefix));
            Assert.IsTrue(PersonaPrompt.BuildSystem(b, "en").StartsWith(prefix));  // same bytes => cacheable across speakers
            Assert.IsTrue(PersonaPrompt.SharedPrefix("en").EndsWith("Reply in English."));
        }

        [Test] public void EthicsAreInThePromptAndRequired()
        {
            StringAssert.Contains("Ethics: be kind; help others", PersonaPrompt.BuildSystem(Sample(), "en"));
            var c = Sample(); c.ethics = new string[0];
            Assert.IsTrue(PersonaValidator.Validate(c).Contains("ethics needs at least 2 phrases"));
        }
    }
}
