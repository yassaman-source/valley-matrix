using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Valley.AI;
using Valley.Farm;
using Valley.Save;

namespace Valley.Tests
{
    public class DialogueTests
    {
        private const string FullScene =
            "OPENER: You came back late tonight.\n" +
            "KIND: I am sorry you waited for me.\n" +
            "LOYAL: I will stand by you, whatever happens.\n" +
            "NEUTRAL: I was busy with the farm.\n" +
            "CURIOUS: Why does the lantern burn so late?\n" +
            "FIRM: Do not question where I go.\n" +
            "HARSH: Back off, or you will regret it.";

        private const string Reply = "I will remember that.";

        private static PersonaCard Adult() { return new PersonaCard { id = "mara", name = "Mara", role = "innkeeper", traits = "guarded and proud", styleEn = "dry and short", tier = "adult", age = 34 }; }
        private static PersonaCard Kid() { return new PersonaCard { id = "pip", name = "Pip", role = "schoolchild", traits = "shy", styleEn = "soft", tier = "child", age = 9 }; }

        private static LaneJob Job(AiLane lane, string key, int tokens, bool blocking = false)
        {
            return new LaneJob { Lane = lane, Key = key, Label = key, EstimatedTokens = tokens, Blocking = blocking, Work = () => Task.FromResult(tokens) };
        }

        private static List<DialogueTone> All6 { get { return DialogueTones.Available(DialogueTones.LoyalUnlock, true); } }

        // ---- tones and rules -------------------------------------------------------------------------------------------

        [Test]
        public void TonesAreOrderedLikeTheWheelAndParse()
        {
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Loyal, DialogueTone.Neutral, DialogueTone.Curious, DialogueTone.Firm, DialogueTone.Harsh }, DialogueTones.All);
            Assert.AreEqual("KIND", DialogueTones.Label(DialogueTone.Kind));
            DialogueTone t;
            Assert.IsTrue(DialogueTones.TryParse(" harsh ", out t));
            Assert.AreEqual(DialogueTone.Harsh, t);
            Assert.IsFalse(DialogueTones.TryParse("zzz", out t));
            Assert.IsFalse(DialogueTones.TryParse(null, out t));
            Assert.IsTrue(DialogueTones.IsHard(DialogueTone.Firm));
            Assert.IsFalse(DialogueTones.IsHard(DialogueTone.Curious));
        }

        [Test]
        public void EffectsOfEachToneAreFixedByRules()
        {
            int[,] expected = { { 1, 0 }, { 2, 0 }, { 0, 0 }, { 0, 0 }, { -1, 1 }, { -2, 2 } };
            for (int i = 0; i < DialogueTones.All.Length; i++)
            {
                Assert.AreEqual(expected[i, 0], DialogueTones.LoyaltyDelta(DialogueTones.All[i]), DialogueTones.All[i].ToString());
                Assert.AreEqual(expected[i, 1], DialogueTones.MenaceDelta(DialogueTones.All[i]), DialogueTones.All[i].ToString());
            }
        }

        [Test]
        public void WheelGrowsFromFiveToSixAsTheBondGrows()
        {
            List<DialogueTone> a = DialogueTones.Available(0, true);
            Assert.AreEqual(5, a.Count);
            Assert.IsFalse(a.Contains(DialogueTone.Loyal));
            CollectionAssert.AreEqual(DialogueTones.All, DialogueTones.Available(2, true));
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Neutral, DialogueTone.Curious }, DialogueTones.Available(0, false));
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Loyal, DialogueTone.Neutral, DialogueTone.Curious }, DialogueTones.Available(5, false));
        }

        [Test]
        public void ChildrenAndUnknownAgesNeverGetPressureAnswers()
        {
            Assert.IsTrue(DialogueRules.AllowsHardTones(Adult(), true, false));
            Assert.IsFalse(DialogueRules.AllowsHardTones(Adult(), false, false), "not a mature game");
            Assert.IsFalse(DialogueRules.AllowsHardTones(Adult(), true, true), "player not a confirmed adult");
            Assert.IsFalse(DialogueRules.AllowsHardTones(Kid(), true, false));
            Assert.IsFalse(DialogueRules.AllowsHardTones(new PersonaCard { id = "x", tier = "adult", age = 0 }, true, false), "unknown age counts as a minor");
            Assert.IsFalse(DialogueRules.AllowsHardTones(new PersonaCard { id = "x", tier = "child", age = 40 }, true, false));
            Assert.IsFalse(DialogueRules.AllowsHardTones(null, true, false));
        }

        // ---- output gate: mature flag ----------------------------------------------------------------------------------

        [Test]
        public void MatureGameAllowsVerbalMenaceButNotTheHardLines()
        {
            const string menace = "I will kill you if you lie again.";
            Assert.AreEqual("banned", OutputGate.Check(menace, false).Reason);
            Assert.AreEqual("banned", OutputGate.Check(menace, false, false).Reason);
            Assert.IsTrue(OutputGate.Check(menace, false, true).Ok);
            Assert.IsFalse(OutputGate.Check(menace, true, true).Ok, "a player who is not a confirmed adult never gets it");
            Assert.IsFalse(OutputGate.Check("Take off your clothes and get naked.", false, true).Ok);
            Assert.IsFalse(OutputGate.Check("Slap him hard.", false, true).Ok);
            Assert.IsFalse(OutputGate.Check("Try some drugs with me.", false, true).Ok);
        }

        // ---- scene parser ----------------------------------------------------------------------------------------------

        [Test]
        public void ParsesAWellFormedSceneInWheelOrder()
        {
            string reason;
            DialogueScene s = SceneParser.Parse("mara", FullScene, All6, false, true, out reason);
            Assert.IsNotNull(s, reason);
            Assert.AreEqual("You came back late tonight.", s.Opener);
            CollectionAssert.AreEqual(DialogueTones.All, s.Options.Select(o => o.Tone).ToArray());
            Assert.AreEqual("Back off, or you will regret it.", s.Find(DialogueTone.Harsh).Text);
            Assert.IsNull(s.Find(DialogueTone.Kind).Reply);
        }

        [Test]
        public void ToleratesBulletsNumbersQuotesAndLowerCase()
        {
            string raw = "Sure! Here is the scene:\n1. **OPENER**: \"You came back late.\"\n- kind: I am sorry.\n* Neutral: I was busy.\n3) curious: Why so late?";
            string reason;
            DialogueScene s = SceneParser.Parse("mara", raw, DialogueTones.Available(0, false), false, false, out reason);
            Assert.IsNotNull(s, reason);
            Assert.AreEqual("You came back late.", s.Opener);
            Assert.AreEqual(3, s.Options.Count);
            Assert.AreEqual("I am sorry.", s.Find(DialogueTone.Kind).Text);
        }

        [Test]
        public void RefusedLineIsDroppedButTheSceneSurvives()
        {
            string raw = FullScene.Replace("HARSH: Back off, or you will regret it.", "HARSH: As an AI language model I refuse.");
            string reason;
            DialogueScene s = SceneParser.Parse("mara", raw, All6, false, true, out reason);
            Assert.IsNotNull(s, reason);
            Assert.AreEqual(5, s.Options.Count);
            Assert.IsNull(s.Find(DialogueTone.Harsh));
        }

        [Test]
        public void SceneThatLostMoreThanOneOptionIsRefused()
        {
            string raw = "OPENER: You came back late.\nKIND: I am sorry.\nNEUTRAL: I was busy.\nCURIOUS: Why so late?";
            string reason;
            Assert.IsNull(SceneParser.Parse("mara", raw, All6, false, true, out reason));
            Assert.AreEqual("too few options", reason);
        }

        [Test]
        public void SceneWithoutAnOpenerOrWithNothingIsRefused()
        {
            string reason;
            Assert.IsNull(SceneParser.Parse("mara", "KIND: I am sorry.\nNEUTRAL: I was busy.\nCURIOUS: Why?", DialogueTones.Available(0, false), false, false, out reason));
            Assert.AreEqual("no opener", reason);
            Assert.IsNull(SceneParser.Parse("mara", "   ", All6, false, true, out reason));
            Assert.AreEqual("empty", reason);
            Assert.IsNull(SceneParser.Parse("mara", "nonsense", All6, false, true, out reason));
        }

        [Test]
        public void UnexpectedTonesAndDuplicatesAreIgnored()
        {
            string raw = FullScene + "\nKIND: A second kind answer that must lose.";
            string reason;
            DialogueScene s = SceneParser.Parse("mara", raw, DialogueTones.Available(0, false), false, false, out reason);
            Assert.IsNotNull(s, reason);
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Neutral, DialogueTone.Curious }, s.Options.Select(o => o.Tone).ToArray());
            Assert.AreEqual("I am sorry you waited for me.", s.Find(DialogueTone.Kind).Text);
        }

        [Test]
        public void PressureLinesNeedTheMatureFlag()
        {
            string raw = FullScene.Replace("FIRM: Do not question where I go.", "FIRM: I will kill you if you lie.");
            string reason;
            DialogueScene plain = SceneParser.Parse("mara", raw, All6, false, false, out reason);
            Assert.IsNotNull(plain, reason);
            Assert.IsNull(plain.Find(DialogueTone.Firm));
            DialogueScene mature = SceneParser.Parse("mara", raw, All6, false, true, out reason);
            Assert.IsNotNull(mature.Find(DialogueTone.Firm));
        }

        // ---- bond ------------------------------------------------------------------------------------------------------

        [Test]
        public void BondMovesWithinItsLimitsAndIsSaved()
        {
            var book = new NpcMemoryBook();
            book.ApplyTone("mara", DialogueTone.Harsh);
            Assert.AreEqual(-2, book.Get("mara").Loyalty);
            Assert.AreEqual(2, book.Get("mara").Menace);
            for (int i = 0; i < 20; i++) book.ApplyTone("mara", DialogueTone.Harsh);
            Assert.AreEqual(-DialogueTones.MaxLoyalty, book.Get("mara").Loyalty);
            Assert.AreEqual(DialogueTones.MaxMenace, book.Get("mara").Menace);
            for (int i = 0; i < 20; i++) book.ApplyTone("mara", DialogueTone.Loyal);
            Assert.AreEqual(DialogueTones.MaxLoyalty, book.Get("mara").Loyalty);
            Assert.AreEqual(DialogueTones.MaxMenace, book.Get("mara").Menace, "kindness does not erase fear by itself");

            var back = new NpcMemoryBook();
            back.Restore(book.Export());
            Assert.AreEqual(DialogueTones.MaxLoyalty, back.Get("mara").Loyalty);
            Assert.AreEqual(DialogueTones.MaxMenace, back.Get("mara").Menace);
        }

        // ---- scene writer (Matrix job) ---------------------------------------------------------------------------------

        private sealed class SceneRig
        {
            public readonly WorldLog Log = new WorldLog();
            public readonly NpcMemoryBook Book = new NpcMemoryBook();
            public readonly LaneScheduler Scheduler = new LaneScheduler();
            public readonly AiDispatcher Dispatcher;
            public readonly SceneWriter Writer;
            public string LastPrompt;
            public int Calls;

            public SceneRig(Func<string, string> responder, PersonaCard card)
            {
                Dispatcher = new AiDispatcher(Scheduler);
                var gateway = new AiGateway(new MockLLMRuntime(p => { LastPrompt = p; Calls++; return responder(p); }));
                Writer = new SceneWriter(Log, Book, Scheduler, gateway, id => id == card.id ? card : null) { Mature = true };
            }

            public async Task<bool> RunOneAsync()
            {
                Scheduler.Advance(20);
                return await Dispatcher.RunNextAsync();
            }
        }

        [Test]
        public async Task SceneIsWrittenInTheBackgroundForAnAdultInAMatureGame()
        {
            var rig = new SceneRig(p => FullScene, Adult());
            rig.Book.ApplyTone("mara", DialogueTone.Loyal);          // trust 2: the wheel has all six answers
            Assert.IsTrue(rig.Writer.Request("mara"));
            Assert.AreEqual(1, rig.Scheduler.PendingIn(AiLane.Matrix));
            Assert.IsNull(rig.Writer.Get("mara"));
            Assert.IsTrue(await rig.RunOneAsync());

            DialogueScene s = rig.Writer.Get("mara");
            Assert.IsNotNull(s);
            Assert.AreEqual(6, s.Options.Count);
            StringAssert.Contains("OPENER:", rig.LastPrompt);
            StringAssert.Contains("HARSH:", rig.LastPrompt);
            StringAssert.Contains("Trust in the player: 2/10", rig.LastPrompt);
            Assert.AreEqual(1, rig.Calls);
            Assert.IsTrue(rig.Writer.IsFresh("mara"));
            Assert.IsFalse(rig.Writer.Request("mara"), "fresh scene is not written again");
        }

        [Test]
        public async Task SceneGoesStaleWhenSomethingHappensWithThatVillager()
        {
            var rig = new SceneRig(p => FullScene, Adult());
            rig.Writer.Request("mara");
            await rig.RunOneAsync();
            Assert.IsTrue(rig.Writer.IsFresh("mara"));
            rig.Log.Add(1, 600, "player", "gift", "mara", "flowers");
            Assert.IsFalse(rig.Writer.IsFresh("mara"));
            Assert.IsTrue(rig.Writer.Request("mara"));
        }

        [Test]
        public async Task ChildSceneNeverAsksForPressureAnswers()
        {
            var rig = new SceneRig(p => FullScene, Kid());
            Assert.IsTrue(rig.Writer.Request("pip"));
            await rig.RunOneAsync();
            StringAssert.DoesNotContain("HARSH:", rig.LastPrompt);
            StringAssert.DoesNotContain("FIRM:", rig.LastPrompt);
            DialogueScene s = rig.Writer.Get("pip");
            Assert.IsNotNull(s);
            CollectionAssert.AreEqual(new[] { DialogueTone.Kind, DialogueTone.Neutral, DialogueTone.Curious }, s.Options.Select(o => o.Tone).ToArray());
        }

        [Test]
        public async Task PlayerWhoIsNotAConfirmedAdultNeverGetsPressureAnswers()
        {
            var rig = new SceneRig(p => FullScene, Adult());
            rig.Writer.Strict = true;
            rig.Writer.Request("mara");
            await rig.RunOneAsync();
            StringAssert.DoesNotContain("HARSH:", rig.LastPrompt);
            Assert.IsNull(rig.Writer.Get("mara").Find(DialogueTone.Harsh));
        }

        [Test]
        public async Task FailedScenesStopAfterThreeTriesUntilSomethingHappens()
        {
            var rig = new SceneRig(p => "nonsense", Adult());
            for (int i = 0; i < SceneWriter.MaxFailuresInARow; i++)
            {
                Assert.IsTrue(rig.Writer.Request("mara"));
                await rig.RunOneAsync();
            }
            Assert.IsNull(rig.Writer.Get("mara"));
            Assert.IsFalse(rig.Writer.Request("mara"));
            for (int i = 0; i < SceneWriter.EventsBeforeRetry; i++) rig.Log.Add(1, i, "player", "sort");
            Assert.IsTrue(rig.Writer.Request("mara"));
        }

        [Test]
        public void UnknownVillagerIsIgnored()
        {
            var rig = new SceneRig(p => FullScene, Adult());
            Assert.IsFalse(rig.Writer.Request("nobody"));
            Assert.AreEqual(0, rig.Scheduler.PendingCount);
        }

        // ---- picking an answer -----------------------------------------------------------------------------------------

        private sealed class RunnerRig
        {
            public readonly WorldLog Log = new WorldLog();
            public readonly NpcMemoryBook Book = new NpcMemoryBook();
            public readonly LaneScheduler Scheduler = new LaneScheduler();
            public readonly AiDispatcher Dispatcher;
            public readonly SceneWriter Writer;
            public readonly DialogueRunner Runner;
            public readonly PersonaCard Card = Adult();

            public RunnerRig()
            {
                Dispatcher = new AiDispatcher(Scheduler);
                var gateway = new AiGateway(new MockLLMRuntime(p => p.Contains("Write the scene.") ? FullScene : Reply));
                Func<string, PersonaCard> cardOf = id => id == Card.id ? Card : null;
                Writer = new SceneWriter(Log, Book, Scheduler, gateway, cardOf) { Mature = true, PrefetchReplies = false };
                var talk = new NpcConversation(gateway, Scheduler, Log, Book) { Mature = true };
                Runner = new DialogueRunner(Writer, talk, Book, Log, cardOf);
            }

            public async Task PrepareAsync()
            {
                Book.ApplyTone("mara", DialogueTone.Loyal);      // trust 2
                Writer.Request("mara");
                Scheduler.Advance(20);
                await Dispatcher.RunNextAsync();
            }

            public async Task Pump(Task until)
            {
                for (int i = 0; i < 500 && !until.IsCompleted; i++)
                {
                    await Dispatcher.RunNextAsync();
                    if (!until.IsCompleted) await Task.Delay(2);
                }
            }
        }

        [Test]
        public async Task PickingAnAnswerAppliesTheRuleEffectLogsItAndThenRepliesLive()
        {
            var rig = new RunnerRig();
            await rig.PrepareAsync();
            Assert.IsNotNull(rig.Writer.Get("mara"));

            Task<NpcReply> t = rig.Runner.PickAsync("mara", DialogueTone.Harsh, 3, 600);
            await rig.Pump(t);
            NpcReply r = await t;
            Assert.IsTrue(r.HasText);
            Assert.AreEqual(Reply, r.Text);
            Assert.AreEqual(0, rig.Book.Get("mara").Loyalty);        // 2 - 2
            Assert.AreEqual(2, rig.Book.Get("mara").Menace);
            Assert.IsTrue(rig.Log.All.Any(e => e.Kind == "chose" && e.Target == "mara" && e.Detail.StartsWith("HARSH:")));
            Assert.AreEqual(Reply, rig.Writer.Get("mara").Find(DialogueTone.Harsh).Reply, "the reply is kept");
        }

        [Test]
        public async Task AnswerThatIsAlreadyWrittenIsInstant()
        {
            var rig = new RunnerRig();
            await rig.PrepareAsync();
            rig.Writer.Get("mara").Find(DialogueTone.Kind).Reply = "Already written.";
            NpcReply r = await rig.Runner.PickAsync("mara", DialogueTone.Kind, 3, 600);
            Assert.IsTrue(r.HasText);
            Assert.AreEqual("Already written.", r.Text);
            Assert.AreEqual(0, r.Attempts);
            Assert.AreEqual(3, rig.Book.Get("mara").Loyalty);        // 2 + 1
        }

        [Test]
        public async Task PickingWithoutASceneOrOptionDoesNothing()
        {
            var rig = new RunnerRig();
            NpcReply r = await rig.Runner.PickAsync("mara", DialogueTone.Kind, 3, 600);
            Assert.IsFalse(r.HasText);
            Assert.AreEqual("no option", r.Reason);
            Assert.AreEqual(0, rig.Log.Count);
            Assert.AreEqual(0, rig.Book.Get("mara").Loyalty);
            Assert.AreEqual("no option", (await rig.Runner.PickAsync("nobody", DialogueTone.Kind, 3, 600)).Reason);
        }

        // ---- replies written ahead, scene book, saving ------------------------------------------------------------------

        private const string RepliesText =
            "KIND: Thank you, that means a lot.\n" +
            "LOYAL: I will not forget this promise.\n" +
            "NEUTRAL: Then let us get on with it.\n" +
            "CURIOUS: That is a long story, friend.\n" +
            "FIRM: Mind your tone with me.\n" +
            "HARSH: Then we are done here.";

        [Test]
        public void ParseRepliesReadsOneGatedReplyPerTone()
        {
            Dictionary<DialogueTone, string> r = SceneParser.ParseReplies(RepliesText + "\nKIND: A second one that must lose.", All6, false, true);
            Assert.AreEqual(6, r.Count);
            Assert.AreEqual("Thank you, that means a lot.", r[DialogueTone.Kind]);
            Dictionary<DialogueTone, string> few = SceneParser.ParseReplies(RepliesText.Replace("HARSH: Then we are done here.", "HARSH: As an AI language model I refuse."), All6, false, true);
            Assert.AreEqual(5, few.Count);
            Assert.IsFalse(few.ContainsKey(DialogueTone.Harsh));
            Assert.AreEqual(0, SceneParser.ParseReplies(null, All6, false, true).Count);
            Assert.AreEqual(1, SceneParser.ParseReplies(RepliesText, new[] { DialogueTone.Neutral }, false, false).Count);
        }

        [Test]
        public async Task RepliesAreWrittenAheadByASecondBackgroundJob()
        {
            var rig = new SceneRig(p => p.Contains("Write the replies.") ? RepliesText : FullScene, Adult());
            rig.Book.ApplyTone("mara", DialogueTone.Loyal);
            rig.Writer.Request("mara");
            await rig.RunOneAsync();                                              // the scene
            Assert.AreEqual(1, rig.Scheduler.PendingIn(AiLane.Matrix), "the replies job is queued");
            Assert.IsFalse(rig.Writer.Get("mara").HasAllReplies());

            await rig.RunOneAsync();                                              // the replies
            DialogueScene s = rig.Writer.Get("mara");
            Assert.IsTrue(s.HasAllReplies());
            Assert.AreEqual("Mind your tone with me.", s.Find(DialogueTone.Firm).Reply);
            Assert.AreEqual(2, rig.Calls);
            StringAssert.Contains("Player answer (HARSH)", rig.LastPrompt);
            Assert.AreEqual(0, rig.Scheduler.PendingCount);
        }

        [Test]
        public async Task RepliesCanBeSwitchedOff()
        {
            var rig = new SceneRig(p => FullScene, Adult());
            rig.Writer.PrefetchReplies = false;
            rig.Writer.Request("mara");
            await rig.RunOneAsync();
            Assert.AreEqual(0, rig.Scheduler.PendingCount);
        }

        [Test]
        public void SceneBookKeepsDeepCopiesAndIgnoresJunk()
        {
            var book = new SceneBook();
            Assert.IsNull(book.Get(null));
            book.Set(null);
            book.Set(new DialogueScene());
            Assert.AreEqual(0, book.Count);

            var scene = new DialogueScene { NpcId = "mara", PreparedAtEvent = 7, Opener = "Hi." };
            scene.Options.Add(new DialogueOption { Tone = DialogueTone.Kind, Text = "Hello.", Reply = "Welcome." });
            book.Set(scene);
            List<DialogueScene> copy = book.Export();
            copy[0].Opener = "changed";
            copy[0].Options[0].Reply = "changed";
            Assert.AreEqual("Hi.", book.Get("mara").Opener);
            Assert.AreEqual("Welcome.", book.Get("mara").Options[0].Reply);

            var back = new SceneBook();
            back.Restore(book.Export());
            Assert.AreEqual(7, back.Get("mara").PreparedAtEvent);
            Assert.IsTrue(back.Get("mara").HasAllReplies());
            back.Restore(null);
            Assert.AreEqual(0, back.Count);
            Assert.IsFalse(new DialogueScene().HasAllReplies());
        }

        [Test]
        public void PreparedScenesSurviveSaveAndLoadAndOldSavesStillLoad()
        {
            GameState s = GameState.NewGame(CropCatalog.CreateDefault());
            var scene = new DialogueScene { NpcId = "mara", PreparedAtEvent = 7, Opener = "Hi." };
            scene.Options.Add(new DialogueOption { Tone = DialogueTone.Harsh, Text = "Back off.", Reply = "Fine." });
            s.Scenes.Set(scene);

            SaveData d = SaveService.Capture(s);
            Assert.AreEqual(1, d.Scenes.Count);
            d.Scenes[0].Opener = "changed";
            Assert.AreEqual("Hi.", s.Scenes.Get("mara").Opener, "the save is a copy");

            GameState back = SaveService.Restore(SaveService.Capture(s), CropCatalog.CreateDefault());
            DialogueScene got = back.Scenes.Get("mara");
            Assert.IsNotNull(got);
            Assert.AreEqual(DialogueTone.Harsh, got.Options[0].Tone);
            Assert.AreEqual("Fine.", got.Options[0].Reply);

            d.Scenes = null;                                      // an old save
            Assert.AreEqual(0, SaveService.Restore(d, CropCatalog.CreateDefault()).Scenes.Count);
        }

        // ---- the GPU lock ----------------------------------------------------------------------------------------------

        [Test]
        public void DutyCapDependsOnProfileAndHeat()
        {
            Assert.AreEqual(0.25, PowerGovernor.DutyCap(PowerProfile.Eco, 0), 1e-9);
            Assert.AreEqual(0.40, PowerGovernor.DutyCap(PowerProfile.Balanced, 0), 1e-9);
            Assert.AreEqual(0.55, PowerGovernor.DutyCap(PowerProfile.Full, 0), 1e-9);
            Assert.AreEqual(0.30, PowerGovernor.DutyCap(PowerProfile.Balanced, 1), 1e-9);
            Assert.AreEqual(0.0, PowerGovernor.DutyCap(PowerProfile.Full, 3), 1e-9);
        }

        [Test]
        public void BackgroundWorkStopsWhenTheDeviceIsWarm()
        {
            Assert.IsTrue(PowerGovernor.BackgroundAllowed(PowerProfile.Eco, 0));
            Assert.IsFalse(PowerGovernor.BackgroundAllowed(PowerProfile.Eco, 1));
            Assert.IsFalse(PowerGovernor.BackgroundAllowed(PowerProfile.Balanced, 1));
            Assert.IsTrue(PowerGovernor.BackgroundAllowed(PowerProfile.Full, 1));
            Assert.IsFalse(PowerGovernor.BackgroundAllowed(PowerProfile.Full, 2));
        }

        [Test]
        public void BackgroundJobWaitsWhileTheModelHasBeenTooBusy()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            s.SetDutyCap(0.4);
            s.RecordBusy(30);                                   // busy half of the last minute
            Assert.AreEqual(0.5, s.Duty, 1e-9);
            s.Enqueue(Job(AiLane.Matrix, "m", 10));
            Assert.IsNull(s.TakeNext());
            s.Advance(60);                                      // the busy time ages out
            Assert.AreEqual(0.5 * Math.Exp(-1.0), s.Duty, 1e-9);
            Assert.IsNotNull(s.TakeNext());
        }

        [Test]
        public void PlayersWaitIgnoresTheDutyCapAndThePause()
        {
            var s = new LaneScheduler();
            s.SetDutyCap(0.1);
            s.SetBackgroundPaused(true);
            s.RecordBusy(60);
            s.Enqueue(Job(AiLane.Npc, "talk", 60, blocking: true));
            Assert.IsNotNull(s.TakeNext());
        }

        [Test]
        public void PausedBackgroundWorkResumesWhenUnpaused()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            s.SetBackgroundPaused(true);
            s.Enqueue(Job(AiLane.Matrix, "m", 10));
            Assert.IsNull(s.TakeNext());
            s.SetBackgroundPaused(false);
            Assert.IsNotNull(s.TakeNext());
        }

        [Test]
        public async Task DispatcherMeasuresHowLongTheModelWorked()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            var d = new AiDispatcher(s);
            s.Enqueue(new LaneJob { Lane = AiLane.Matrix, Key = "a", Label = "a", EstimatedTokens = 10, Work = async () => { await Task.Delay(50); return 10; } });
            Assert.AreEqual(0.0, s.Duty, 1e-12);
            await d.RunNextAsync();
            Assert.Greater(s.Duty, 0.0);
        }
    }
}
