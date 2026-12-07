using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Valley.AI;
using Valley.Calendar;
using Valley.Farm;
using Valley.Prompt;
using Valley.Save;
using Valley.Ui;

namespace Valley.Tests
{
    /// <summary>UI + clarity packet 2026-11-18: festival calendar, holiday guard, LastResult, dialogue wheel model.</summary>
    public class UiClarityTests
    {
        private const string Scene =
            "OPENER: You came back late tonight.\nKIND: I am sorry you waited.\nLOYAL: I will stand by you.\nNEUTRAL: I was busy.\n" +
            "CURIOUS: Why is the lantern lit?\nFIRM: Do not question me.\nHARSH: Back off.";
        private const string Reply = "I will remember that.";

        private static PersonaCard Adult() { return new PersonaCard { id = "mara", name = "Mara", role = "innkeeper", traits = "guarded", styleEn = "dry", tier = "adult", age = 34 }; }

        // ---- calendar and holiday guard ---------------------------------------------------------------------------------

        [Test] public void FestivalsAreFoundByDayAndWrapAroundTheYear()
        {
            Assert.AreEqual("harvest_festival", FestivalCalendar.Active(Season.Autumn, 20).Id);
            Assert.AreEqual("harvest_festival", FestivalCalendar.Active(Season.Autumn, 22).Id);
            Assert.IsNull(FestivalCalendar.Active(Season.Autumn, 23));
            int d;
            Assert.AreEqual("harvest_festival", FestivalCalendar.Next(Season.Autumn, 12, out d).Id);
            Assert.AreEqual(8, d);
            Assert.AreEqual("spring_blossom", FestivalCalendar.Next(Season.Winter, 28, out d).Id);
            Assert.AreEqual(16, d);
        }

        [Test] public void CalendarLineNamesSeasonFestivalIdAndTheNoInventingRule()
        {
            string a = FestivalCalendar.CalendarLine(Season.Autumn, 12);
            StringAssert.Contains("Autumn day 12", a);
            StringAssert.Contains("Festival today: none", a);
            StringAssert.Contains("harvest_festival", a);
            StringAssert.Contains("in 8 days", a);
            StringAssert.Contains("real-world holidays", a);
            StringAssert.Contains("Festival today: Harvest Festival (harvest_festival)", FestivalCalendar.CalendarLine(Season.Autumn, 21));
        }

        [Test] public void HolidayGuardCatchesEarthHolidaysOnly()
        {
            Assert.IsTrue(HolidayGuard.MentionsEarthHoliday("Merry Christmas, friend!"));
            Assert.IsTrue(HolidayGuard.MentionsEarthHoliday("Happy valentine's day"));
            Assert.IsTrue(HolidayGuard.MentionsEarthHoliday("Tonight is Halloween"));
            Assert.IsFalse(HolidayGuard.MentionsEarthHoliday("The Harvest Festival is soon."));
            Assert.IsFalse(HolidayGuard.MentionsEarthHoliday("We went to the eastern field."));
            Assert.IsFalse(HolidayGuard.MentionsEarthHoliday(null));
        }

        [Test] public void PromptsCarryTheCalendarAndTheSharedRuleStaysInThePrefix()
        {
            StringAssert.Contains("real-world holidays", PersonaPrompt.SharedPrefix("en"));
            string line = FestivalCalendar.CalendarLine(Season.Autumn, 12);
            string p = PersonaPrompt.BuildChatML(Adult(), "en", "calm", "neutral", "Hi.", null, false, line);
            StringAssert.Contains("harvest_festival", p);
            Assert.IsFalse(PersonaPrompt.BuildChatML(Adult(), "en", "calm", "neutral", "Hi.", null, false).Contains("Calendar:"));
        }

        private static async Task Pump(AiDispatcher d, Task until)
        {
            for (int i = 0; i < 500 && !until.IsCompleted; i++)
            {
                await d.RunNextAsync();
                if (!until.IsCompleted) await Task.Delay(2);
            }
        }

        [Test] public async Task VillagerNeverSpeaksARealHolidayAndGetsTheCalendarLine()
        {
            var sched = new LaneScheduler(); var disp = new AiDispatcher(sched);
            string seen = null;
            var gw = new AiGateway(new MockLLMRuntime(p => { seen = p; return "Happy Halloween, friend!"; }));
            var talk = new NpcConversation(gw, sched, new WorldLog(), new NpcMemoryBook()) { AttemptTimeoutMs = 3000, CalendarLine = () => FestivalCalendar.CalendarLine(Season.Autumn, 12) };
            Task<NpcReply> t = talk.SpeakAsync(Adult(), "en", "calm", "neutral", "Hi.", false, 1, 600);
            await Pump(disp, t);
            NpcReply r = await t;
            Assert.IsFalse(r.HasText);
            Assert.AreEqual("real-world holiday", r.Reason);
            StringAssert.Contains("harvest_festival", seen);
        }

        [Test] public void ParsedScenesDropRealHolidayLines()
        {
            string reason;
            var tones = DialogueTones.Available(2, true);
            var found = SceneParser.Parse("mara", Scene.Replace("I was busy.", "I was busy with Christmas."), tones, false, true, out reason);
            Assert.IsNotNull(found);
            Assert.IsNull(found.Find(DialogueTone.Neutral));
            Assert.IsNotNull(found.Find(DialogueTone.Kind));
        }

        // ---- LastResult -----------------------------------------------------------------------------------------------------

        [Test] public void ResultIsComposedFromTheStepsThatRan()
        {
            var p = new PlayerPrompt("bake a cake and give it to Jasmine") { Lang = "en" };
            p.Steps.Add("cook:cake"); p.Steps.Add("give:jasmine");
            string ok = PromptResult.Compose(p, true, null);
            StringAssert.StartsWith("Done:", ok);
            StringAssert.Contains("Jasmine", ok);
            StringAssert.EndsWith(".", ok);

            p.StepIndex = 1;
            string bad = PromptResult.Compose(p, false, "bag is full");
            StringAssert.StartsWith("Could not finish: bag is full", bad);
            StringAssert.Contains("Before that", bad);

        }

        [Test] public void FinishedPromptsKeepTheirResultAndSurviveCloning()
        {
            GameState s = GameState.NewGame(CropCatalog.CreateDefault());
            InputVerdict v;
            PlayerPrompt p = s.Prompts.Submit("bake a cake", new RulePromptClarifier(), false, out v);
            Assert.IsNotNull(p);
            s.Prompts.MarkDone(p.Id);
            Assert.IsFalse(string.IsNullOrEmpty(p.LastResult));
            Assert.AreEqual(p.LastResult, p.Clone().LastResult);

            PlayerPrompt q = s.Prompts.Submit("go fishing", new RulePromptClarifier(), false, out v);
            s.Prompts.MarkFailed(q.Id, "too dark");
            StringAssert.Contains("too dark", q.LastResult);
        }

        // ---- dialogue wheel model ---------------------------------------------------------------------------------------

        private sealed class Rig
        {
            public readonly WorldLog Log = new WorldLog();
            public readonly NpcMemoryBook Book = new NpcMemoryBook();
            public readonly LaneScheduler Scheduler = new LaneScheduler();
            public readonly AiDispatcher Dispatcher;
            public readonly SceneWriter Writer;
            public readonly DialogueWheelModel Wheel;
            public readonly PersonaCard Card = Adult();

            public Rig()
            {
                Dispatcher = new AiDispatcher(Scheduler);
                var gateway = new AiGateway(new MockLLMRuntime(p => p.Contains("Write the scene.") ? Scene : Reply));
                Func<string, PersonaCard> cardOf = id => id == Card.id ? Card : null;
                Writer = new SceneWriter(Log, Book, Scheduler, gateway, cardOf) { Mature = true, PrefetchReplies = false };
                var talk = new NpcConversation(gateway, Scheduler, Log, Book) { Mature = true };
                Wheel = new DialogueWheelModel(Writer, new DialogueRunner(Writer, talk, Book, Log, cardOf), Book, cardOf);
            }

            public async Task WriteSceneAsync() { Scheduler.Advance(20); await Dispatcher.RunNextAsync(); }
        }

        [Test] public async Task WheelWaitsForTheSceneThenShowsSixCards()
        {
            var rig = new Rig();
            rig.Book.ApplyTone("mara", DialogueTone.Loyal);                 // trust 2 unlocks LOYAL
            rig.Wheel.Open("mara", 3, 600);
            Assert.AreEqual(WheelState.Preparing, rig.Wheel.State);
            Assert.AreEqual(0, rig.Wheel.Cards.Count);
            await rig.WriteSceneAsync();
            rig.Wheel.Refresh();
            Assert.AreEqual(WheelState.Ready, rig.Wheel.State);
            CollectionAssert.AreEqual(DialogueTones.All, rig.Wheel.Cards.Select(c => c.Tone).ToArray());
            Assert.AreEqual("You came back late tonight.", rig.Wheel.Opener);
            Assert.IsTrue(rig.Wheel.Cards.All(c => !string.IsNullOrEmpty(c.Style.ColorHex) && !string.IsNullOrEmpty(c.Style.Icon)));
            Assert.IsTrue(rig.Wheel.Cards.Single(c => c.Tone == DialogueTone.Harsh).Hard);
        }

        [Test] public async Task WheelNeverOffersHardOrLockedTonesEvenIfTheSceneHasThem()
        {
            var rig = new Rig();
            rig.Book.ApplyTone("mara", DialogueTone.Loyal);
            rig.Wheel.Open("mara", 3, 600);
            await rig.WriteSceneAsync();
            rig.Writer.Mature = false;                                       // rules say no pressure answers now
            rig.Wheel.Refresh();
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Loyal, DialogueTone.Neutral, DialogueTone.Curious },
                                      rig.Wheel.Cards.Select(c => c.Tone).ToArray());

            var low = new Rig();                                             // trust 0: no LOYAL card
            low.Wheel.Open("mara", 3, 600);
            await low.WriteSceneAsync();
            low.Wheel.Refresh();
            Assert.IsFalse(low.Wheel.Cards.Any(c => c.Tone == DialogueTone.Loyal));
        }

        [Test] public async Task PickingACardRunsTheRulesAndShowsTheReply()
        {
            var rig = new Rig();
            rig.Book.ApplyTone("mara", DialogueTone.Loyal);
            rig.Wheel.Open("mara", 3, 600);
            await rig.WriteSceneAsync();
            rig.Wheel.Refresh();

            Task<NpcReply> t = rig.Wheel.PickAsync(DialogueTone.Harsh);
            Assert.AreEqual(WheelState.Waiting, rig.Wheel.State);
            await Pump(rig.Dispatcher, t);
            await t;
            Assert.AreEqual(WheelState.Replied, rig.Wheel.State);
            Assert.AreEqual(Reply, rig.Wheel.ReplyText);
            Assert.AreEqual(2, rig.Book.Get("mara").Menace);
            NpcReply again = await rig.Wheel.PickAsync(DialogueTone.Kind);   // a second tap does nothing
            Assert.AreEqual("not ready", again.Reason);
        }

        [Test] public void WheelSaysUnavailableWhenNoSceneCanBeWritten()
        {
            var rig = new Rig();
            rig.Wheel.BackgroundAllowed = () => false;                       // light model: Matrix is paused
            rig.Wheel.Open("mara", 3, 600);
            Assert.AreEqual(WheelState.Unavailable, rig.Wheel.State);
            rig.Wheel.Open("nobody", 3, 600);
            Assert.AreEqual(WheelState.Idle, rig.Wheel.State);
            Assert.GreaterOrEqual(DialogueWheelModel.MinCardHeight, 56);
        }
    }
}
