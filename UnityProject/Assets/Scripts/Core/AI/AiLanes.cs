using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Valley.AI
{
    /// <summary>
    /// The three jobs the one on-device model does, as time slices of ONE stream (never parallel: parallel decoding
    /// would only split the same memory bandwidth and double the heat).
    ///   Player: understand the player's prompt when the rules cannot (closed list in, step ids out).
    ///   Npc:    live conversation lines. The game waits for them. No scripted lines.
    ///   Matrix: quietly observe the village log, write notes, grow the characters. Never blocks anything.
    /// </summary>
    public enum AiLane { Player = 0, Npc = 1, Matrix = 2 }

    /// <summary>The player's power setting (how much of the device the AI may use). Eco is gentlest on battery and heat.</summary>
    public enum PowerProfile { Eco = 0, Balanced = 1, Full = 2 }

    /// <summary>Owner's budget: 7 + 8 + 6 tokens per second. Shares of one stream, not three streams.</summary>
    public static class LaneRates
    {
        public const double Player = 7.0;
        public const double Npc = 8.0;
        public const double Matrix = 6.0;
        public const double Total = Player + Npc + Matrix;
        /// <summary>A lane can save up this many seconds of its budget (so a 60-token line fits at once).</summary>
        public const double BurstSeconds = 12.0;

        public static double For(AiLane lane)
        {
            switch (lane)
            {
                case AiLane.Player: return Player;
                case AiLane.Npc: return Npc;
                default: return Matrix;
            }
        }
    }

    /// <summary>
    /// One number, 0..1, that scales all three lanes: thermal state x power profile x what the device can really do.
    /// We never plan to use more than 70% of the measured speed, so the stream is not saturated and rendering keeps headroom.
    /// The multipliers are starting guesses; replace them with device measurements (docs/DEVICE_BUDGET.md).
    /// </summary>
    public static class PowerGovernor
    {
        public const double Headroom = 0.7;

        public static double Scale(int thermalState, PowerProfile profile, double measuredTokensPerSecond)
        {
            double thermal = ThermalPolicy.RateFor(thermalState, 1.0);
            double byProfile = profile == PowerProfile.Eco ? 0.5 : profile == PowerProfile.Balanced ? 0.75 : 1.0;
            double capacity = measuredTokensPerSecond > 0
                ? Math.Min(1.0, measuredTokensPerSecond * Headroom / LaneRates.Total)
                : 1.0;
            return thermal * byProfile * capacity;
        }

        /// <summary>
        /// The "GPU lock": the most of the last minute the model may be busy with background work. Blocking conversation lines ignore it
        /// (the player is waiting) but still count. Eco 25%, Balanced 40%, Full 55%, all times the thermal factor. Starting guesses.
        /// </summary>
        public static double DutyCap(PowerProfile profile, int thermalState)
        {
            double baseCap = profile == PowerProfile.Eco ? 0.25 : profile == PowerProfile.Balanced ? 0.40 : 0.55;
            return baseCap * ThermalPolicy.RateFor(thermalState, 1.0);
        }

        /// <summary>Background work (Matrix scenes and notes, Player lane) stops when the device is warm: at "fair" for Eco and Balanced, at "serious" for Full.</summary>
        public static bool BackgroundAllowed(PowerProfile profile, int thermalState)
        {
            return thermalState < (profile == PowerProfile.Full ? 2 : 1);
        }
    }

    public enum AiJobState { Pending, Running, Done, Failed }

    public sealed class LaneJob
    {
        public AiLane Lane;
        /// <summary>Same key = same logical job; a newer enqueue replaces an older one that has not started.</summary>
        public string Key;
        /// <summary>Short text for the tiny status line, e.g. "reply Jasmine".</summary>
        public string Label;
        public int EstimatedTokens = 1;
        /// <summary>The player is waiting for it: runs ahead of everything and may overdraw its lane (it pays back later).</summary>
        public bool Blocking;
        /// <summary>The actual work. Returns the tokens really used.</summary>
        public Func<Task<int>> Work;
        public AiJobState State;
        internal double Waited;
        internal long Seq;
    }

    /// <summary>
    /// One queue, one running job at a time, three token buckets (one per lane). Call every method from the main thread.
    /// Non-blocking jobs: the lane with the most unspent share (relative to its rate) goes first; inside a lane it is first come,
    /// first served and the head of a lane waits until it is affordable. Blocking jobs bypass the buckets.
    /// </summary>
    public sealed class LaneScheduler
    {
        public const int RecentKept = 6;

        private sealed class Bucket
        {
            public double Rate;
            public double Max;
            public double Available;
        }

        private readonly object gate = new object();   // continuations may resume off the main thread (tests, other contexts)
        private readonly Bucket[] buckets = new Bucket[3];
        private readonly List<LaneJob> pending = new List<LaneJob>();
        private readonly List<LaneJob> recent = new List<LaneJob>();
        private LaneJob running;
        private long seq;
        public const double DutyWindowSeconds = 60.0;
        private double duty;                 // about the fraction of the last minute the model was busy
        private double dutyCapValue = 1.0;   // 1 = no cap
        private bool backgroundPaused;

        public double Scale { get; private set; }
        public int Dropped { get; private set; }
        public bool IsBusy { get { lock (gate) { return running != null; } } }
        public int PendingCount { get { lock (gate) { return pending.Count; } } }

        public LaneScheduler()
        {
            for (int i = 0; i < buckets.Length; i++)
            {
                double baseRate = LaneRates.For((AiLane)i);
                buckets[i] = new Bucket { Rate = baseRate, Max = baseRate * LaneRates.BurstSeconds, Available = 0 };
            }
            Scale = 1.0;
        }

        /// <summary>0..1 from PowerGovernor.Scale. 0 stops the Matrix and Player lanes and any waiting conversation.</summary>
        private void SetScaleCore(double scale)
        {
            Scale = Math.Max(0.0, Math.Min(1.0, scale));
            for (int i = 0; i < buckets.Length; i++) buckets[i].Rate = LaneRates.For((AiLane)i) * Scale;
        }

        private double AvailableCore(AiLane lane) { return buckets[(int)lane].Available; }
        private double MaxBurstCore(AiLane lane) { return buckets[(int)lane].Max; }

        private int PendingInCore(AiLane lane)
        {
            int n = 0;
            for (int i = 0; i < pending.Count; i++) if (pending[i].Lane == lane) n++;
            return n;
        }

        private void AdvanceCore(double seconds)
        {
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            for (int i = 0; i < buckets.Length; i++)
                buckets[i].Available = Math.Min(buckets[i].Max, buckets[i].Available + buckets[i].Rate * seconds);
            for (int i = 0; i < pending.Count; i++) pending[i].Waited += seconds;
            duty *= Math.Exp(-seconds / DutyWindowSeconds);
        }

        private void EnqueueCore(LaneJob job)
        {
            if (job == null) throw new ArgumentNullException(nameof(job));
            if (job.EstimatedTokens < 1) throw new ArgumentOutOfRangeException(nameof(job));
            if (job.Key != null)
            {
                for (int i = 0; i < pending.Count; i++)
                    if (pending[i].Key == job.Key) { pending.RemoveAt(i); break; }
            }
            job.State = AiJobState.Pending;
            job.Waited = 0;
            job.Seq = ++seq;
            pending.Add(job);
        }

        /// <summary>Removes a job that has not started. Returns false if it already runs or is gone.</summary>
        private bool CancelCore(LaneJob job)
        {
            if (job == null || !pending.Remove(job)) return false;
            job.State = AiJobState.Failed;
            return true;
        }

        /// <summary>Returns the next job to run, or null (busy, nothing waiting, nothing affordable, or the AI is switched off).</summary>
        private LaneJob TakeNextCore()
        {
            if (running != null) return null;

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                LaneJob j = pending[i];
                if (!j.Blocking && j.EstimatedTokens > buckets[(int)j.Lane].Max) { pending.RemoveAt(i); j.State = AiJobState.Failed; Dropped++; }
            }

            if (Scale <= 0.0) return null;

            LaneJob blocking = null;
            for (int i = 0; i < pending.Count; i++)
                if (pending[i].Blocking && (blocking == null || pending[i].Seq < blocking.Seq)) blocking = pending[i];
            if (blocking != null)
            {
                buckets[(int)blocking.Lane].Available -= blocking.EstimatedTokens;   // may go negative: repaid by later refill
                return Start(blocking);
            }

            if (backgroundPaused || (dutyCapValue < 1.0 && duty > dutyCapValue)) return null;   // too warm or too busy: background waits

            LaneJob best = null;
            double bestRatio = double.MinValue;
            for (int lane = 0; lane < 3; lane++)
            {
                LaneJob head = null;
                for (int i = 0; i < pending.Count; i++)
                    if ((int)pending[i].Lane == lane && (head == null || pending[i].Seq < head.Seq)) head = pending[i];
                if (head == null) continue;
                if (buckets[lane].Available < head.EstimatedTokens) continue;
                double ratio = buckets[lane].Available / LaneRates.For((AiLane)lane);
                if (ratio > bestRatio) { bestRatio = ratio; best = head; }
            }
            if (best == null) return null;
            buckets[(int)best.Lane].Available -= best.EstimatedTokens;
            return Start(best);
        }

        private LaneJob Start(LaneJob job)
        {
            pending.Remove(job);
            job.State = AiJobState.Running;
            running = job;
            return job;
        }

        private void CompleteCore(LaneJob job, int actualTokens)
        {
            if (job == null || job != running) return;
            int diff = job.EstimatedTokens - Math.Max(0, actualTokens);
            Bucket b = buckets[(int)job.Lane];
            b.Available = Math.Min(b.Max, b.Available + diff);   // refunds the unused part, charges an overrun
            job.State = AiJobState.Done;
            Finish(job);
        }

        private void FailCore(LaneJob job)
        {
            if (job == null || job != running) return;
            Bucket b = buckets[(int)job.Lane];
            b.Available = Math.Min(b.Max, b.Available + job.EstimatedTokens);
            job.State = AiJobState.Failed;
            Finish(job);
        }

        private void Finish(LaneJob job)
        {
            running = null;
            recent.Add(job);
            while (recent.Count > RecentKept) recent.RemoveAt(0);
        }

        /// <summary>
        /// Lines for the tiny "what is the AI doing" text. It is a feed of jobs, not of the model's thoughts:
        /// ">>" running, ".." waiting, "ok" done, "x" failed.
        /// </summary>
        private List<string> StatusLinesCore(int max)
        {
            var lines = new List<string>();
            if (running != null) lines.Add(Format(">>", running));
            for (int i = 0; i < pending.Count && lines.Count < max; i++) lines.Add(Format("..", pending[i]));
            for (int i = recent.Count - 1; i >= 0 && lines.Count < max; i--)
                lines.Add(Format(recent[i].State == AiJobState.Done ? "ok" : "x", recent[i]));
            if (lines.Count > max) lines.RemoveRange(max, lines.Count - max);
            return lines;
        }

        private static string Format(string mark, LaneJob j)
        {
            string lane = j.Lane == AiLane.Npc ? "NPC" : j.Lane.ToString();
            return mark + " [" + lane + "] " + (j.Label ?? "job");
        }
    
        // ---- thread-safe public surface (the Core methods above do the work) ----
        public void SetScale(double scale) { lock (gate) { SetScaleCore(scale); } }
        public double Available(AiLane lane) { lock (gate) { return AvailableCore(lane); } }
        public double MaxBurst(AiLane lane) { lock (gate) { return MaxBurstCore(lane); } }
        public int PendingIn(AiLane lane) { lock (gate) { return PendingInCore(lane); } }
        public void Advance(double seconds) { lock (gate) { AdvanceCore(seconds); } }
        public void Enqueue(LaneJob job) { lock (gate) { EnqueueCore(job); } }
        public bool Cancel(LaneJob job) { lock (gate) { return CancelCore(job); } }
        public LaneJob TakeNext() { lock (gate) { return TakeNextCore(); } }
        public void Complete(LaneJob job, int actualTokens) { lock (gate) { CompleteCore(job, actualTokens); } }
        public void Fail(LaneJob job) { lock (gate) { FailCore(job); } }
        public List<string> StatusLines(int max) { lock (gate) { return StatusLinesCore(max); } }
        public void SetDutyCap(double cap) { lock (gate) { dutyCapValue = Math.Max(0.0, Math.Min(1.0, cap)); } }
        public void SetBackgroundPaused(bool paused) { lock (gate) { backgroundPaused = paused; } }
        /// <summary>Tell the scheduler how long the model really worked (seconds). The dispatcher does this itself.</summary>
        public void RecordBusy(double seconds) { lock (gate) { if (seconds > 0) duty += seconds / DutyWindowSeconds; } }
        public double Duty { get { lock (gate) { return duty; } } }
    }

    /// <summary>Runs scheduler jobs. The Unity layer calls RunNextAsync from Update whenever IsRunning is false.</summary>
    public sealed class AiDispatcher
    {
        private readonly LaneScheduler scheduler;

        public AiDispatcher(LaneScheduler scheduler)
        {
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            this.scheduler = scheduler;
        }

        public bool IsRunning { get { return scheduler.IsBusy; } }

        /// <summary>Runs one job if one is ready. Returns true if a job ran (even if it failed). Never throws.</summary>
        public async Task<bool> RunNextAsync()
        {
            LaneJob job = scheduler.TakeNext();
            if (job == null) return false;
            var watch = Stopwatch.StartNew();
            try
            {
                int used = job.Work != null ? await job.Work() : 0;
                scheduler.RecordBusy(watch.Elapsed.TotalSeconds);
                scheduler.Complete(job, used);
            }
            catch (Exception)
            {
                scheduler.RecordBusy(watch.Elapsed.TotalSeconds);
                scheduler.Fail(job);
            }
            return true;
        }
    }
}
