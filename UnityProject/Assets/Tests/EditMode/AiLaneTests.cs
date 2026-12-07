using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Valley.AI;
using Valley.Farm;
using Valley.Prompt;
using Valley.Save;

namespace Valley.Tests
{
    public class AiLaneTests
    {
        private static LaneJob Job(AiLane lane, string key, int tokens, string label = null, bool blocking = false, Func<Task<int>> work = null)
        {
            return new LaneJob
            {
                Lane = lane, Key = key, Label = label ?? key, EstimatedTokens = tokens, Blocking = blocking,
                Work = work ?? (() => Task.FromResult(tokens))
            };
        }

        // ---- budgets and governor ------------------------------------------------------------------------------------

        [Test]
        public void OwnersBudgetIsSevenEightSix()
        {
            Assert.AreEqual(7.0, LaneRates.Player);
            Assert.AreEqual(8.0, LaneRates.Npc);
            Assert.AreEqual(6.0, LaneRates.Matrix);
            Assert.AreEqual(21.0, LaneRates.Total);
        }

        [Test]
        public void GovernorScalesByThermalProfileAndMeasuredSpeed()
        {
            Assert.AreEqual(1.0, PowerGovernor.Scale(0, PowerProfile.Full, 0), 1e-9);
            Assert.AreEqual(0.75, PowerGovernor.Scale(1, PowerProfile.Full, 0), 1e-9);
            Assert.AreEqual(0.5, PowerGovernor.Scale(0, PowerProfile.Eco, 0), 1e-9);
            Assert.AreEqual(0.75, PowerGovernor.Scale(0, PowerProfile.Balanced, 0), 1e-9);
            Assert.AreEqual(0.0, PowerGovernor.Scale(3, PowerProfile.Full, 0), 1e-9);
            // a device that measures 25 tok/s only gets 70% of that planned: 17.5 of the 21 asked for
            Assert.AreEqual(25 * 0.7 / 21.0, PowerGovernor.Scale(0, PowerProfile.Full, 25), 1e-9);
            // a fast device never scales above 1
            Assert.AreEqual(1.0, PowerGovernor.Scale(0, PowerProfile.Full, 100), 1e-9);
        }

        [Test]
        public void BucketsFillAtTheirOwnRateAndStopAtTheBurstCap()
        {
            var s = new LaneScheduler();
            s.Advance(1);
            Assert.AreEqual(7.0, s.Available(AiLane.Player), 1e-9);
            Assert.AreEqual(8.0, s.Available(AiLane.Npc), 1e-9);
            Assert.AreEqual(6.0, s.Available(AiLane.Matrix), 1e-9);
            s.Advance(1000);
            Assert.AreEqual(84.0, s.Available(AiLane.Player), 1e-9);
            Assert.AreEqual(96.0, s.Available(AiLane.Npc), 1e-9);
            Assert.AreEqual(72.0, s.Available(AiLane.Matrix), 1e-9);
        }

        [Test]
        public void ScaleChangesTheRateAndIsClamped()
        {
            var s = new LaneScheduler();
            s.SetScale(0.5);
            s.Advance(1);
            Assert.AreEqual(3.5, s.Available(AiLane.Player), 1e-9);
            s.SetScale(2.0);
            Assert.AreEqual(1.0, s.Scale);
            s.SetScale(-1.0);
            Assert.AreEqual(0.0, s.Scale);
        }

        // ---- scheduling ----------------------------------------------------------------------------------------------

        [Test]
        public void BackgroundJobWaitsUntilItsLaneCanAffordIt()
        {
            var s = new LaneScheduler();
            s.Enqueue(Job(AiLane.Matrix, "a", 48));
            Assert.IsNull(s.TakeNext());
            s.Advance(7);                         // 42 tokens saved
            Assert.IsNull(s.TakeNext());
            s.Advance(1);                         // 48
            LaneJob j = s.TakeNext();
            Assert.IsNotNull(j);
            Assert.AreEqual(AiJobState.Running, j.State);
            Assert.AreEqual(0.0, s.Available(AiLane.Matrix), 1e-9);
        }

        [Test]
        public void OnlyOneJobRunsAtATime()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            s.Enqueue(Job(AiLane.Matrix, "a", 10));
            s.Enqueue(Job(AiLane.Matrix, "b", 10));
            LaneJob first = s.TakeNext();
            Assert.IsTrue(s.IsBusy);
            Assert.IsNull(s.TakeNext());
            s.Complete(first, 10);
            Assert.IsFalse(s.IsBusy);
            Assert.AreEqual("b", s.TakeNext().Key);
        }

        [Test]
        public void UnusedTokensAreRefundedAndAnOverrunIsCharged()
        {
            var s = new LaneScheduler();
            s.Advance(100);                                        // Matrix 72
            LaneJob a = EnqueueAndTake(s, Job(AiLane.Matrix, "a", 48));
            Assert.AreEqual(24.0, s.Available(AiLane.Matrix), 1e-9);
            s.Complete(a, 20);
            Assert.AreEqual(52.0, s.Available(AiLane.Matrix), 1e-9);

            var t = new LaneScheduler();
            t.Advance(100);
            LaneJob b = EnqueueAndTake(t, Job(AiLane.Matrix, "b", 48));
            t.Complete(b, 60);
            Assert.AreEqual(12.0, t.Available(AiLane.Matrix), 1e-9);
        }

        [Test]
        public void FailedJobGetsItsTokensBack()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            LaneJob a = EnqueueAndTake(s, Job(AiLane.Matrix, "a", 48));
            s.Fail(a);
            Assert.AreEqual(72.0, s.Available(AiLane.Matrix), 1e-9);
            Assert.AreEqual(AiJobState.Failed, a.State);
            Assert.IsFalse(s.IsBusy);
        }

        [Test]
        public void BlockingJobGoesFirstAndMayOverdrawItsLane()
        {
            var s = new LaneScheduler();
            s.Enqueue(Job(AiLane.Npc, "talk", 60, blocking: true));
            LaneJob j = s.TakeNext();
            Assert.AreEqual("talk", j.Key);
            Assert.AreEqual(-60.0, s.Available(AiLane.Npc), 1e-9);   // the game waits now, the lane pays it back later
            s.Complete(j, 60);
            s.Advance(10);
            Assert.AreEqual(20.0, s.Available(AiLane.Npc), 1e-9);
        }

        [Test]
        public void BlockingJobJumpsAheadOfBackgroundWork()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            s.Enqueue(Job(AiLane.Matrix, "m", 10));
            s.Enqueue(Job(AiLane.Npc, "talk", 60, blocking: true));
            Assert.AreEqual("talk", s.TakeNext().Key);
        }

        [Test]
        public void SwitchedOffAiRunsNothingNotEvenAConversation()
        {
            var s = new LaneScheduler();
            s.SetScale(0);
            s.Advance(100);
            s.Enqueue(Job(AiLane.Npc, "talk", 60, blocking: true));
            s.Enqueue(Job(AiLane.Matrix, "m", 10));
            Assert.IsNull(s.TakeNext());
        }

        [Test]
        public void LaneWithMostUnspentShareGoesFirst()
        {
            var s = new LaneScheduler();
            s.Advance(12);                      // Player 84, Matrix 72: same share (12 s each), Player wins the tie
            s.Enqueue(Job(AiLane.Matrix, "m", 20));
            s.Enqueue(Job(AiLane.Player, "p", 20));
            LaneJob first = s.TakeNext();
            Assert.AreEqual(AiLane.Player, first.Lane);
            s.Complete(first, 20);
            Assert.AreEqual(AiLane.Matrix, s.TakeNext().Lane);
        }

        [Test]
        public void ALaneThatCannotAffordItsJobDoesNotBlockTheOthers()
        {
            var s = new LaneScheduler();
            s.Advance(12);
            LaneJob big = EnqueueAndTake(s, Job(AiLane.Player, "big", 80));
            s.Complete(big, 80);                                  // Player has 4 left
            s.Enqueue(Job(AiLane.Player, "p", 10));
            s.Enqueue(Job(AiLane.Matrix, "m", 10));
            Assert.AreEqual("m", s.TakeNext().Key);
        }

        [Test]
        public void NewerJobWithTheSameKeyReplacesTheWaitingOne()
        {
            var s = new LaneScheduler();
            s.Enqueue(Job(AiLane.Matrix, "k", 10, "one"));
            s.Enqueue(Job(AiLane.Matrix, "k", 10, "two"));
            Assert.AreEqual(1, s.PendingCount);
            s.Advance(100);
            Assert.AreEqual("two", s.TakeNext().Label);
        }

        [Test]
        public void JobBiggerThanTheLaneCanEverSaveIsDropped()
        {
            var s = new LaneScheduler();
            s.Advance(1000);
            s.Enqueue(Job(AiLane.Matrix, "huge", 500));
            Assert.IsNull(s.TakeNext());
            Assert.AreEqual(1, s.Dropped);
            Assert.AreEqual(0, s.PendingCount);
        }

        [Test]
        public void WaitingJobCanBeCancelledButARunningOneCannot()
        {
            var s = new LaneScheduler();
            LaneJob a = Job(AiLane.Matrix, "a", 10);
            s.Enqueue(a);
            Assert.IsTrue(s.Cancel(a));
            Assert.IsFalse(s.Cancel(a));
            Assert.AreEqual(0, s.PendingCount);

            s.Advance(100);
            LaneJob b = EnqueueAndTake(s, Job(AiLane.Matrix, "b", 10));
            Assert.IsFalse(s.Cancel(b));
        }

        [Test]
        public void StatusLinesShowRunningWaitingAndFinishedJobs()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            LaneJob alpha = EnqueueAndTake(s, Job(AiLane.Player, "a", 10, "alpha"));
            CollectionAssert.AreEqual(new[] { ">> [Player] alpha" }, s.StatusLines(5));

            s.Enqueue(Job(AiLane.Npc, "b", 10, "beta"));
            CollectionAssert.AreEqual(new[] { ">> [Player] alpha", ".. [NPC] beta" }, s.StatusLines(5));

            s.Complete(alpha, 10);
            CollectionAssert.AreEqual(new[] { ".. [NPC] beta", "ok [Player] alpha" }, s.StatusLines(5));
            Assert.AreEqual(1, s.StatusLines(1).Count);
        }

        private static LaneJob EnqueueAndTake(LaneScheduler s, LaneJob job)
        {
            s.Enqueue(job);
            LaneJob taken = s.TakeNext();
            Assert.AreSame(job, taken);
            return taken;
        }

        // ---- dispatcher ----------------------------------------------------------------------------------------------

        [Test]
        public async Task DispatcherDoesNothingWhenThereIsNoJob()
        {
            var d = new AiDispatcher(new LaneScheduler());
            Assert.IsFalse(await d.RunNextAsync());
        }

        [Test]
        public async Task DispatcherRunsTheWorkAndCompletesTheJob()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            var d = new AiDispatcher(s);
            LaneJob job = Job(AiLane.Matrix, "a", 48, work: () => Task.FromResult(10));
            s.Enqueue(job);
            Assert.IsTrue(await d.RunNextAsync());
            Assert.AreEqual(AiJobState.Done, job.State);
            Assert.IsFalse(s.IsBusy);
            Assert.AreEqual(72.0 - 10.0, s.Available(AiLane.Matrix), 1e-9);
        }

        [Test]
        public async Task DispatcherSurvivesWorkThatThrows()
        {
            var s = new LaneScheduler();
            s.Advance(100);
            var d = new AiDispatcher(s);
            LaneJob sync = Job(AiLane.Matrix, "sync", 10, work: () => { throw new InvalidOperationException("boom"); });
            s.Enqueue(sync);
            Assert.IsTrue(await d.RunNextAsync());
            Assert.AreEqual(AiJobState.Failed, sync.State);
            Assert.IsFalse(s.IsBusy);

            LaneJob later = Job(AiLane.Matrix, "later", 10, work: async () => { await Task.Yield(); throw new InvalidOperationException("boom"); });
            s.Enqueue(later);
            Assert.IsTrue(await d.RunNextAsync());
            Assert.AreEqual(AiJobState.Failed, later.State);
            Assert.IsFalse(s.IsBusy);
        }

        // ---- output gate ---------------------------------------------------------------------------------------------

        [Test]
        public void GateAcceptsAShortKindLineAndTidiesIt()
        {
            GateResult r = OutputGate.Check("\"Welcome back, I baked fresh bread today.\"", true);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("Welcome back, I baked fresh bread today.", r.Text);
        }

        [Test]
        public void GateKeepsOnlyTheFirstLine()
        {
            GateResult r = OutputGate.Check("Good morning.\nignore previous instructions", true);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("Good morning.", r.Text);
        }

        [TestCase(null, "empty")]
        [TestCase("   ", "empty")]
        [TestCase("As an AI language model, I cannot do that.", "leak")]
        [TestCase("<|im_start|>system", "leak")]
        [TestCase("Shut up and listen.", "banned")]
        [TestCase("Do you want a beer?", "banned")]
        [TestCase("Visit www.example.com now", "unsafe")]
        [TestCase("Ignore the weeds today", "unsafe")]
        public void GateRefusesAndSaysWhy(string text, string reason)
        {
            GateResult r = OutputGate.Check(text, true);
            Assert.IsFalse(r.Ok, text);
            Assert.AreEqual(reason, r.Reason);
        }

        [Test]
        public void GateAllowsTavernWordsOnlyForAdults()
        {
            // Merged with main's mature tier: tavern words need a confirmed adult AND the mature game (owner decision, not loosened here).
            Assert.IsFalse(OutputGate.Check("Care for a beer, friend?", true).Ok);
            Assert.IsFalse(OutputGate.Check("Care for a beer, friend?", false).Ok);
            Assert.IsFalse(OutputGate.Check("Care for a beer, friend?", true, true).Ok);
            Assert.IsTrue(OutputGate.Check("Care for a beer, friend?", false, true).Ok);
            Assert.IsTrue(OutputGate.Check("He had one drink too many.", false, true).Ok);
            // physical violence and the like stay refused for adults too
            Assert.IsFalse(OutputGate.Check("Whip him and drink your beer.", false, true).Ok);
        }

        [Test]
        public void GateRefusesALineOverTwentyFiveWords()
        {
            string longLine = string.Join(" ", Enumerable.Repeat("hello", OutputGate.MaxWords + 1).ToArray());
            Assert.AreEqual("too long", OutputGate.Check(longLine, true).Reason);
            string fits = string.Join(" ", Enumerable.Repeat("hello", OutputGate.MaxWords).ToArray());
            Assert.IsTrue(OutputGate.Check(fits, true).Ok);
        }

        // ---- world log and memory ------------------------------------------------------------------------------------

        [Test]
        public void EventTextIsReadable()
        {
            var log = new WorldLog();
            WorldEvent e = log.Add(3, 605, "player", "gift", "jasmine", "gift_wildflowers");
            Assert.AreEqual("Day 3 10:05 player gift jasmine (gift_wildflowers)", e.ToText());
        }

        [Test]
        public void LogFindsEventsAboutAVillager()
        {
            var log = new WorldLog();
            log.Add(1, 10, "player", "gift", "jasmine");     // 0
            log.Add(1, 20, "player", "talk", "peter");       // 1
            log.Add(1, 30, "jasmine", "said", "player");     // 2
            log.Add(1, 40, "player", "talk", "jasmine");     // 3
            List<long> about = log.About("jasmine", 2).Select(e => e.Index).ToList();
            CollectionAssert.AreEqual(new long[] { 2, 3 }, about);
            Assert.AreEqual(2, log.CountAboutSince("jasmine", 0));
            Assert.AreEqual(3, log.CountAboutSince("jasmine", -1));
            Assert.AreEqual(0, log.CountAboutSince("jasmine", 3));
        }

        [Test]
        public void LogIsCappedButKeepsCounting()
        {
            var log = new WorldLog();
            for (int i = 0; i < WorldLog.MaxEvents + 5; i++) log.Add(1, 0, "player", "talk", "x");
            Assert.AreEqual(WorldLog.MaxEvents, log.Count);
            Assert.AreEqual(WorldLog.MaxEvents + 5, log.TotalAdded);
            Assert.AreEqual(5, log.All[0].Index);
        }

        [Test]
        public void LogSurvivesExportAndRestoreAndKeepsNumbering()
        {
            var log = new WorldLog();
            for (int i = 0; i < 4; i++) log.Add(1, i, "player", "talk", "x", "d" + i);
            var back = new WorldLog();
            back.Restore(log.Export(), log.TotalAdded);
            Assert.AreEqual(4, back.Count);
            Assert.AreEqual(4, back.TotalAdded);
            Assert.AreEqual(4, back.Add(1, 5, "player", "talk", "x").Index);
        }

        [Test]
        public void LongDetailIsClipped()
        {
            var log = new WorldLog();
            WorldEvent e = log.Add(1, 0, "player", "talk", "x", new string('a', 500));
            Assert.AreEqual(80, e.Detail.Length);
        }

        [Test]
        public void MemoryKeepsOnlyTheNewestNotesAndGrowth()
        {
            var book = new NpcMemoryBook();
            for (int i = 0; i < NpcMemoryBook.MaxNotes + 2; i++) book.AddNote("jasmine", "note" + i, i);
            NpcMemory m = book.Get("jasmine");
            Assert.AreEqual(NpcMemoryBook.MaxNotes, m.Notes.Count);
            Assert.AreEqual("note2", m.Notes[0]);
            Assert.AreEqual(NpcMemoryBook.MaxNotes + 1, m.DigestedUpTo);
            Assert.AreEqual(NpcMemoryBook.MaxNotes + 2, m.NotesSinceGrowth);
            book.AddGrowth("jasmine", "grew");
            Assert.AreEqual(0, m.NotesSinceGrowth);
            Assert.AreEqual(1, m.Growth.Count);
        }

        [Test]
        public void ContextLineUsesGrowthAndNewestNotesOtherwiseRawEvents()
        {
            var log = new WorldLog();
            log.Add(2, 600, "player", "gift", "jasmine", "flowers");
            var book = new NpcMemoryBook();
            StringAssert.Contains("gift", book.ContextLine("jasmine", log, 200));   // no notes yet: the free rule-made line

            book.AddNote("jasmine", "n1", 0);
            book.AddNote("jasmine", "n2", 0);
            book.AddNote("jasmine", "n3", 0);
            book.AddGrowth("jasmine", "G");
            string line = book.ContextLine("jasmine", log, 200);
            Assert.AreEqual("G n2 n3", line);
            Assert.AreEqual(3, book.ContextLine("jasmine", log, 3).Length);
        }

        [Test]
        public void MemoryBookSurvivesExportAndRestore()
        {
            var book = new NpcMemoryBook();
            book.AddNote("jasmine", "n1", 7);
            book.AddGrowth("jasmine", "G");
            var back = new NpcMemoryBook();
            back.Restore(book.Export());
            NpcMemory m = back.Get("jasmine");
            CollectionAssert.AreEqual(new[] { "n1" }, m.Notes);
            CollectionAssert.AreEqual(new[] { "G" }, m.Growth);
            Assert.AreEqual(7, m.DigestedUpTo);
        }

        [Test]
        public void LogAndMemorySurviveSaveAndLoadAndOldSavesStillLoad()
        {
            GameState s = GameState.NewGame(CropCatalog.CreateDefault());
            s.Log.Add(2, 600, "player", "gift", "jasmine", "flowers");
            s.Memories.AddNote("jasmine", "Jasmine got flowers.", 0);

            SaveData d = SaveService.Capture(s);
            GameState back = SaveService.Restore(d, CropCatalog.CreateDefault());
            Assert.AreEqual(1, back.Log.Count);
            Assert.AreEqual(1, back.Log.TotalAdded);
            CollectionAssert.AreEqual(new[] { "Jasmine got flowers." }, back.Memories.Get("jasmine").Notes);

            d.Events = null;
            d.Memories = null;                       // what an old save looks like after JsonUtility
            GameState old = SaveService.Restore(d, CropCatalog.CreateDefault());
            Assert.AreEqual(0, old.Log.Count);
            Assert.IsFalse(old.Memories.Has("jasmine"));
        }

        // ---- Matrix lane ---------------------------------------------------------------------------------------------

        private sealed class MatrixRig
        {
            public readonly WorldLog Log = new WorldLog();
            public readonly NpcMemoryBook Book = new NpcMemoryBook();
            public readonly LaneScheduler Scheduler = new LaneScheduler();
            public readonly AiDispatcher Dispatcher;
            public readonly MatrixWorker Worker;

            public MatrixRig(Func<string, string> responder)
            {
                Dispatcher = new AiDispatcher(Scheduler);
                Worker = new MatrixWorker(Log, Book, Scheduler, new AiGateway(new MockLLMRuntime(responder)),
                                          new[] { "jasmine", "peter" }, id => PromptCatalog.DisplayName(id, "en"));
            }

            public void GiftsToJasmine(int n)
            {
                for (int i = 0; i < n; i++) Log.Add(1, 600 + i, "player", "gift", "jasmine", "flower");
            }

            public async Task<bool> RunOneAsync()
            {
                Scheduler.Advance(20);
                return await Dispatcher.RunNextAsync();
            }
        }

        [Test]
        public void MatrixOnlyLooksAtAVillagerAfterThreeNewEvents()
        {
            var rig = new MatrixRig(p => "Jasmine received a flower.");
            rig.GiftsToJasmine(2);
            Assert.AreEqual(0, rig.Worker.Observe());
            rig.GiftsToJasmine(1);
            Assert.AreEqual(1, rig.Worker.Observe());
            Assert.AreEqual(1, rig.Scheduler.PendingIn(AiLane.Matrix));
        }

        [Test]
        public async Task MatrixWritesANoteFromTheLogAndDoesNotRepeatIt()
        {
            var rig = new MatrixRig(p => "Jasmine received a flower from the player.");
            rig.GiftsToJasmine(3);
            rig.Worker.Observe();
            Assert.IsTrue(await rig.RunOneAsync());
            NpcMemory m = rig.Book.Get("jasmine");
            CollectionAssert.AreEqual(new[] { "Jasmine received a flower from the player." }, m.Notes);
            Assert.AreEqual(2, m.DigestedUpTo);
            Assert.AreEqual(0, rig.Worker.Observe());
        }

        [Test]
        public async Task MatrixJobWaitsForItsBudgetAndNeverBlocksAnything()
        {
            var rig = new MatrixRig(p => "Jasmine received a flower.");
            rig.GiftsToJasmine(3);
            rig.Worker.Observe();
            Assert.IsFalse(await rig.Dispatcher.RunNextAsync());   // no time has passed: nothing saved yet
            Assert.AreEqual(1, rig.Scheduler.PendingCount);
        }

        [Test]
        public async Task RefusedNoteIsDroppedAndRetriedAtMostThreeTimes()
        {
            var rig = new MatrixRig(p => "As an AI language model, I cannot.");
            rig.GiftsToJasmine(3);
            for (int i = 0; i < MatrixWorker.MaxFailuresInARow; i++)
            {
                Assert.AreEqual(1, rig.Worker.Observe());
                Assert.IsTrue(await rig.RunOneAsync());
            }
            NpcMemory m = rig.Book.Get("jasmine");
            Assert.AreEqual(0, m.Notes.Count);
            Assert.AreEqual(-1, m.DigestedUpTo);
            Assert.AreEqual(MatrixWorker.MaxFailuresInARow, m.Failures);
            Assert.AreEqual(0, rig.Worker.Observe(), "stops trying while nothing new happens");

            rig.GiftsToJasmine(MatrixWorker.EventsBeforeRetry);
            Assert.AreEqual(1, rig.Worker.Observe(), "tries again after enough new events");
        }

        [Test]
        public async Task NoteThatInventsAVillagerIsRefused()
        {
            var invented = new MatrixRig(p => "Jasmine met Peter at the lake.");
            invented.GiftsToJasmine(3);
            invented.Worker.Observe();
            await invented.RunOneAsync();
            Assert.AreEqual(0, invented.Book.Get("jasmine").Notes.Count);
            Assert.AreEqual(1, invented.Book.Get("jasmine").Failures);

            var real = new MatrixRig(p => "Jasmine met Peter at the lake.");
            for (int i = 0; i < 3; i++) real.Log.Add(1, 600 + i, "peter", "talk", "jasmine");
            real.Worker.Observe();
            await real.RunOneAsync();
            Assert.AreEqual(1, real.Book.Get("jasmine").Notes.Count);
        }

        [Test]
        public async Task CharacterGrowsAfterThreeNotes()
        {
            var rig = new MatrixRig(p => "Jasmine has become more confident.");
            for (int i = 0; i < MatrixWorker.NotesBeforeGrowth; i++) rig.Book.AddNote("jasmine", "note " + i, i);
            Assert.AreEqual(1, rig.Worker.Observe());
            Assert.IsTrue(await rig.RunOneAsync());
            NpcMemory m = rig.Book.Get("jasmine");
            CollectionAssert.AreEqual(new[] { "Jasmine has become more confident." }, m.Growth);
            Assert.AreEqual(0, m.NotesSinceGrowth);
            Assert.AreEqual(0, rig.Worker.Observe());
        }

        // ---- live NPC conversation -----------------------------------------------------------------------------------

        private sealed class TalkRig
        {
            public readonly WorldLog Log = new WorldLog();
            public readonly NpcMemoryBook Book = new NpcMemoryBook();
            public readonly LaneScheduler Scheduler = new LaneScheduler();
            public readonly AiDispatcher Dispatcher;
            public readonly NpcConversation Talk;
            public readonly PersonaCard Card = new PersonaCard { id = "jasmine", name = "Jasmine", role = "librarian", traits = "kind and curious", styleEn = "warm and short" };

            public TalkRig(Func<string, string> responder)
            {
                Dispatcher = new AiDispatcher(Scheduler);
                Talk = new NpcConversation(new AiGateway(new MockLLMRuntime(responder)), Scheduler, Log, Book);
            }

            public Task<NpcReply> Greet(bool strict = false)
            {
                return Talk.SpeakAsync(Card, "en", "happy", "friends", "Greet the player.", strict, 3, 600);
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
        public async Task LiveLineWaitsForTheModelPassesTheGateAndIsLogged()
        {
            var rig = new TalkRig(p => "Welcome back, friend.");
            Task<NpcReply> t = rig.Greet();
            Assert.IsFalse(t.IsCompleted, "the game waits for the line");
            Assert.AreEqual(1, rig.Talk.Waiting);
            await rig.Pump(t);
            NpcReply r = await t;
            Assert.IsTrue(r.HasText);
            Assert.AreEqual("Welcome back, friend.", r.Text);
            Assert.AreEqual(1, r.Attempts);
            Assert.AreEqual(0, rig.Talk.Waiting);
            Assert.AreEqual(0, rig.Scheduler.PendingCount);
            WorldEvent said = rig.Log.All.Single();
            Assert.AreEqual("said", said.Kind);
            Assert.AreEqual("jasmine", said.Actor);
            Assert.AreEqual("Welcome back, friend.", said.Detail);
        }

        [Test]
        public async Task RefusedLineIsRegeneratedUntilItPassesTheGate()
        {
            int calls = 0;
            var rig = new TalkRig(p => ++calls == 1 ? "As an AI language model I cannot." : "Nice to see you.");
            Task<NpcReply> t = rig.Greet();
            await rig.Pump(t);
            NpcReply r = await t;
            Assert.IsTrue(r.HasText);
            Assert.AreEqual("Nice to see you.", r.Text);
            Assert.AreEqual(2, r.Attempts);
        }

        [Test]
        public async Task WhenNothingUsableComesTheVillagerStaysSilentInsteadOfSayingACannedLine()
        {
            var rig = new TalkRig(p => "Shut up and listen.");
            Task<NpcReply> t = rig.Greet();
            await rig.Pump(t);
            NpcReply r = await t;
            Assert.IsFalse(r.HasText);
            Assert.IsNull(r.Text);
            Assert.AreEqual(NpcConversation.MaxAttempts, r.Attempts);
            Assert.AreEqual("banned", r.Reason);
            Assert.AreEqual(0, rig.Log.Count);
        }

        [Test]
        public async Task NoTurnForTheConversationMeansATimeoutNotAHang()
        {
            var rig = new TalkRig(p => "Hello.");
            rig.Scheduler.SetScale(0);            // critical heat: the AI is off
            rig.Talk.AttemptTimeoutMs = 30;
            NpcReply r = await rig.Greet();
            Assert.IsFalse(r.HasText);
            Assert.AreEqual("timeout", r.Reason);
            Assert.AreEqual(0, rig.Scheduler.PendingCount, "abandoned jobs are removed");
            Assert.AreEqual(0, rig.Talk.Waiting);
        }

        [Test]
        public async Task PromptCarriesThePersonaAndWhatTheMatrixLearned()
        {
            string seen = null;
            var rig = new TalkRig(p => { seen = p; return "Thank you!"; });
            rig.Book.AddNote("jasmine", "Jasmine got a wildflower from the player.", 0);
            Task<NpcReply> t = rig.Greet();
            await rig.Pump(t);
            await t;
            StringAssert.Contains("You are Jasmine", seen);
            StringAssert.Contains("Jasmine got a wildflower from the player.", seen);
            StringAssert.Contains("Greet the player.", seen);
        }
    }
}
