using System;
using System.Collections.Generic;

namespace Valley.AI
{
    /// <summary>
    /// Token-bucket for the on-device model. The WHOLE town shares this one budget
    /// (e.g. 12 tokens/second sustained), so jobs must be queued, not run in parallel.
    /// Time is injected via Advance(seconds) so it is deterministic and testable.
    /// </summary>
    public sealed class TokenBudget
    {
        public double TokensPerSecond { get; private set; }
        public double MaxBurst { get; }
        public double Available { get; private set; }

        public TokenBudget(double tokensPerSecond, double maxBurstTokens)
        {
            if (tokensPerSecond < 0) throw new ArgumentOutOfRangeException(nameof(tokensPerSecond));
            if (maxBurstTokens < 1) throw new ArgumentOutOfRangeException(nameof(maxBurstTokens));
            TokensPerSecond = tokensPerSecond;
            MaxBurst = maxBurstTokens;
        }

        public void SetRate(double tokensPerSecond)
        {
            if (tokensPerSecond < 0) throw new ArgumentOutOfRangeException(nameof(tokensPerSecond));
            TokensPerSecond = tokensPerSecond;
        }

        public void Advance(double seconds)
        {
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Available = Math.Min(MaxBurst, Available + TokensPerSecond * seconds);
        }

        public bool TryReserve(int tokens)
        {
            if (tokens < 0) throw new ArgumentOutOfRangeException(nameof(tokens));
            if (tokens > Available) return false;
            Available -= tokens;
            return true;
        }

        /// <summary>Give back unused tokens when a job produced less than its estimate.</summary>
        public void Refund(int tokens)
        {
            if (tokens < 0) throw new ArgumentOutOfRangeException(nameof(tokens));
            Available = Math.Min(MaxBurst, Available + tokens);
        }
    }

    /// <summary>
    /// Maps the device thermal state (0 nominal, 1 fair, 2 serious, 3 critical, as iOS reports it)
    /// to a token rate. Sustained inference heats the phone; slowing down early avoids hard throttling.
    /// The multipliers are a starting guess, not measured.
    /// </summary>
    public static class ThermalPolicy
    {
        public static double RateFor(int thermalState, double baseRate)
        {
            switch (thermalState)
            {
                case 0: return baseRate;
                case 1: return baseRate * 0.75;
                case 2: return baseRate * 0.4;
                default: return 0.0;   // critical or unknown-high: stop AI, scripted fallbacks take over
            }
        }
    }

    public enum AiJobKind { VillageMatrix, ChildEvent, NpcLine, Ambient }

    public sealed class AiJob
    {
        public AiJobKind Kind;
        /// <summary>Same key = same logical job; a newer enqueue replaces the older one.</summary>
        public string Key;
        public int Priority;
        public int EstimatedTokens;
        internal double WaitedSeconds;
    }

    /// <summary>
    /// One queue for every AI request in the town. Strict priority with aging so low-priority jobs
    /// are eventually served. Head-of-line blocking is intentional: if the best job is not affordable
    /// yet, nothing cheaper jumps ahead of it; budget accrues until it fits.
    /// Jobs bigger than the budget's MaxBurst can never run, so they are dropped.
    /// </summary>
    public sealed class AiJobScheduler
    {
        private readonly List<AiJob> pending = new List<AiJob>();

        /// <summary>Priority points gained per second of waiting.</summary>
        public double AgingPerSecond { get; set; }
        public int Count { get { return pending.Count; } }
        public int Dropped { get; private set; }

        public AiJobScheduler(double agingPerSecond = 0.1)
        {
            AgingPerSecond = agingPerSecond;
        }

        public void Enqueue(AiJob job)
        {
            if (job == null) throw new ArgumentNullException(nameof(job));
            if (job.EstimatedTokens < 1) throw new ArgumentOutOfRangeException(nameof(job));
            if (job.Key != null)
            {
                for (int i = 0; i < pending.Count; i++)
                    if (pending[i].Key == job.Key) { pending.RemoveAt(i); break; }
            }
            job.WaitedSeconds = 0;
            pending.Add(job);
        }

        public void Advance(double seconds)
        {
            for (int i = 0; i < pending.Count; i++) pending[i].WaitedSeconds += seconds;
        }

        /// <summary>Returns the next job and reserves its tokens, or null if nothing can run yet.</summary>
        public AiJob TakeNext(TokenBudget budget)
        {
            if (budget == null) throw new ArgumentNullException(nameof(budget));
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].EstimatedTokens > budget.MaxBurst) { pending.RemoveAt(i); Dropped++; }
            }
            int best = -1;
            double bestScore = double.MinValue;
            for (int i = 0; i < pending.Count; i++)
            {
                double score = pending[i].Priority + pending[i].WaitedSeconds * AgingPerSecond;
                if (score > bestScore) { bestScore = score; best = i; }   // ties: earliest enqueued wins
            }
            if (best < 0) return null;
            AiJob job = pending[best];
            if (!budget.TryReserve(job.EstimatedTokens)) return null;     // head-of-line blocking
            pending.RemoveAt(best);
            return job;
        }
    }
}
