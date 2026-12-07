using System;
using System.Text;
using System.Threading.Tasks;
using Valley.Psychology;

namespace Valley.AI
{
    /// <summary>
    /// Lightweight village simulation that runs every few minutes.
    /// Designed to stay under ~120 tokens so it fits the shared TokenBudget
    /// without locking the queue or heating the phone.
    /// Only proposes text; game rules decide what actually changes.
    /// </summary>
    public sealed class VillageMatrix
    {
        private readonly AiGateway gateway;
        private readonly TokenBudget budget;
        private readonly AiJobScheduler scheduler;

        public VillageMatrix(AiGateway gateway, TokenBudget budget, AiJobScheduler scheduler)
        {
            if (gateway == null) throw new ArgumentNullException(nameof(gateway));
            if (budget == null) throw new ArgumentNullException(nameof(budget));
            if (scheduler == null) throw new ArgumentNullException(nameof(scheduler));
            this.gateway = gateway;
            this.budget = budget;
            this.scheduler = scheduler;
        }

        /// <summary>
        /// Enqueue a low-priority matrix job. Estimated 100 tokens so it can run
        /// when the phone is cool and the queue is not busy with player dialogue.
        /// </summary>
        public void RequestSimulation(string childSummary, string climate)
        {
            var job = new AiJob
            {
                Kind = AiJobKind.VillageMatrix,
                Key = "village-matrix",
                Priority = 10,          // lower than player NPC talk
                EstimatedTokens = 100
            };
            scheduler.Enqueue(job);
        }

        /// <summary>
        /// Called by the game loop when the scheduler gives us a VillageMatrix job.
        /// Returns a short structured summary or null on failure.
        /// </summary>
        public async Task<string> RunOnceAsync(string childSummary, string climate)
        {
            string prompt =
                "You are the quiet mind of a small farming village.\n" +
                "Child climate: " + TextSanitizer.Clean(climate, 40) + "\n" +
                "Recent child: " + TextSanitizer.Clean(childSummary, 180) + "\n" +
                "Write 3 short lines only:\n" +
                "1. One sentence day mood of the village.\n" +
                "2. How the child seems today.\n" +
                "3. One small natural micro-event (no drama).\n" +
                "Keep total under 80 words. No lists, no JSON, plain text.";

            string result = await gateway.TryGenerateAsync(prompt, new GenParams
            {
                MaxTokens = 100,
                Temperature = 0.65f,
                TimeoutMs = 3500
            }).ConfigureAwait(false);

            return TextSanitizer.Clean(result, 400);
        }
    }
}
