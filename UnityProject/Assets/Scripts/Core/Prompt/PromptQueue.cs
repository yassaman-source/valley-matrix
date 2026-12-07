using System;
using System.Collections.Generic;
using System.Linq;
using Valley.AI;

namespace Valley.Prompt
{
    /// <summary>
    /// The player's prompt list. Pure C#, saved with the game.
    /// Rules:
    /// - Only one prompt can be Active.
    /// - Everything the player types goes through PlayerInputGate first (instructions, personal data, adult topics, crisis).
    /// - The Clarifier turns text into steps when the prompt is added or edited, so a Queued prompt is always runnable.
    /// - The Executor only runs the Active prompt.
    /// </summary>
    public sealed class PromptQueue
    {
        public const int MaxOpenPrompts = 12;      // Draft + Queued + Active
        public const int MaxFinishedKept = 20;     // Done + Failed history; older ones are dropped so the save stays small

        private readonly List<PlayerPrompt> prompts = new List<PlayerPrompt>();

        /// <summary>When true nothing new starts and the Executor does nothing. The Active prompt keeps its progress.</summary>
        public bool IsPaused { get; set; }

        public IReadOnlyList<PlayerPrompt> All { get { return prompts.AsReadOnly(); } }

        public PlayerPrompt Active
        {
            get { return prompts.FirstOrDefault(p => p.Status == PromptStatus.Active); }
        }

        public PlayerPrompt NextQueued
        {
            get { return prompts.FirstOrDefault(p => p.Status == PromptStatus.Queued); }
        }

        public int OpenCount
        {
            get { return prompts.Count(p => !p.IsFinished); }
        }

        public bool IsFull { get { return OpenCount >= MaxOpenPrompts; } }

        // ---- player input --------------------------------------------------------------------------------------------

        /// <summary>
        /// Adds what the player typed. Returns null if the text was refused: see <paramref name="verdict"/>
        /// (not Ok = the gate refused it; Ok with null = the list is full). On Crisis the UI must show PlayerInputGate.CrisisReply.
        /// </summary>
        public PlayerPrompt Submit(string rawText, IPromptClarifier clarifier, bool strict, out InputVerdict verdict)
        {
            if (clarifier == null) throw new ArgumentNullException(nameof(clarifier));
            verdict = PlayerInputGate.Check(rawText, strict);
            if (verdict != InputVerdict.Ok) return null;
            if (IsFull) return null;
            PlayerPrompt p = Add(TextSanitizer.Clean(rawText, PlayerInputGate.MaxChars));
            Apply(p, clarifier.Clarify(p.RawText));
            return p;
        }

        /// <summary>Change the text of a prompt that has not started (Draft, Queued) or failed (retry). It is clarified again.</summary>
        public bool Edit(string id, string newText, IPromptClarifier clarifier, bool strict, out InputVerdict verdict)
        {
            if (clarifier == null) throw new ArgumentNullException(nameof(clarifier));
            verdict = PlayerInputGate.Check(newText, strict);
            PlayerPrompt p = Find(id);
            if (p == null || p.Status == PromptStatus.Active || p.Status == PromptStatus.Done) return false;
            if (verdict != InputVerdict.Ok) return false;
            p.RawText = TextSanitizer.Clean(newText, PlayerInputGate.MaxChars);
            Apply(p, clarifier.Clarify(p.RawText));
            return true;
        }

        /// <summary>The player tapped one of the 3 suggestions of an ambiguous (Draft) prompt. The suggestions are ours, so no gate.</summary>
        public bool ChooseSuggestion(string id, int index, IPromptClarifier clarifier)
        {
            if (clarifier == null) throw new ArgumentNullException(nameof(clarifier));
            PlayerPrompt p = Find(id);
            if (p == null || p.Status != PromptStatus.Draft) return false;
            if (index < 0 || index >= p.Suggestions.Count) return false;
            p.RawText = p.Suggestions[index];
            Apply(p, clarifier.Clarify(p.RawText));
            return p.Status == PromptStatus.Queued;
        }

        /// <summary>Removes a waiting prompt; an Active one is stopped and kept in the history as Failed ("cancelled").</summary>
        public void Cancel(string id)
        {
            PlayerPrompt p = Find(id);
            if (p == null) return;
            if (p.Status == PromptStatus.Active) MarkFailed(id, "cancelled");
            else prompts.Remove(p);
        }

        /// <summary>Move a waiting prompt earlier (-1) or later (+1) among the open prompts.</summary>
        public void Move(string id, int delta)
        {
            int from = prompts.FindIndex(x => x.Id == id);
            if (from < 0 || delta == 0 || prompts[from].IsFinished) return;
            int step = delta < 0 ? -1 : 1;
            int to = from + step;
            while (to >= 0 && to < prompts.Count && prompts[to].IsFinished) to += step;
            if (to < 0 || to >= prompts.Count) return;
            PlayerPrompt tmp = prompts[from]; prompts[from] = prompts[to]; prompts[to] = tmp;
        }

        // ---- lower level (also used by the Executor and tests) --------------------------------------------------------

        public PlayerPrompt Add(string rawText)
        {
            var p = new PlayerPrompt(rawText);
            prompts.Add(p);
            return p;
        }

        private static void Apply(PlayerPrompt p, ClarifyResult r)
        {
            p.Lang = r.Lang;
            p.Progress = 0f;
            p.StepIndex = 0;
            p.LastNote = null;
            if (r.Clear)
            {
                p.Steps = PromptStepGrammar.Sanitize(r.Steps);
                p.OptimizedText = r.Optimized;
                p.Suggestions = new List<string>();
                p.Status = p.Steps.Count > 0 ? PromptStatus.Queued : PromptStatus.Draft;
            }
            else
            {
                p.Steps = new List<string>();
                p.OptimizedText = p.RawText;
                p.Suggestions = new List<string>(r.Suggestions);
                p.Status = PromptStatus.Draft;
            }
        }

        /// <summary>Queue a Draft or Failed prompt by hand. Only works if it has steps.</summary>
        public void SetQueued(string id)
        {
            var p = Find(id);
            if (p == null || p.Steps == null || p.Steps.Count == 0) return;
            if (p.Status == PromptStatus.Draft || p.Status == PromptStatus.Failed)
            {
                p.Status = PromptStatus.Queued;
                p.StepIndex = 0;
                p.Progress = 0f;
            }
        }

        /// <summary>Activate the next ready prompt. Returns false if paused, none is ready, or another is already active.</summary>
        public bool TryActivateNext()
        {
            if (IsPaused || Active != null) return false;

            var next = prompts.FirstOrDefault(p => p.IsReadyForExecution);
            if (next == null) return false;

            next.Status = PromptStatus.Active;
            next.ActivatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            next.Progress = 0f;
            next.StepIndex = 0;
            return true;
        }

        public void MarkDone(string id, string note = null)
        {
            var p = Find(id);
            if (p == null) return;
            p.Status = PromptStatus.Done;
            p.Progress = 1f;
            if (!string.IsNullOrEmpty(note)) p.LastNote = note;
            p.LastResult = PromptResult.Compose(p, true, null);
            TrimFinished();
        }

        public void MarkFailed(string id, string note)
        {
            var p = Find(id);
            if (p == null) return;
            p.Status = PromptStatus.Failed;
            p.LastNote = note ?? "failed";
            p.LastResult = PromptResult.Compose(p, false, p.LastNote);
            TrimFinished();
        }

        public void UpdateProgress(string id, float progress, string note = null)
        {
            var p = Find(id);
            if (p == null) return;
            p.Progress = Math.Max(0f, Math.Min(1f, progress));
            if (!string.IsNullOrEmpty(note)) p.LastNote = note;
        }

        /// <summary>For a model-backed clarifier: replaces the plan. Steps that are not in the closed vocabulary are dropped.</summary>
        public void SetOptimized(string id, string optimizedText, List<string> steps = null)
        {
            var p = Find(id);
            if (p == null) return;
            p.OptimizedText = optimizedText ?? p.RawText;
            if (steps != null) p.Steps = PromptStepGrammar.Sanitize(steps);
        }

        public PlayerPrompt Find(string id)
        {
            return prompts.FirstOrDefault(p => p.Id == id);
        }

        public void Remove(string id)
        {
            var p = Find(id);
            if (p != null) prompts.Remove(p);
        }

        private void TrimFinished()
        {
            int finished = prompts.Count(p => p.IsFinished);
            for (int i = 0; i < prompts.Count && finished > MaxFinishedKept; )
            {
                if (prompts[i].IsFinished) { prompts.RemoveAt(i); finished--; }
                else i++;
            }
        }

        // ---- save / load ---------------------------------------------------------------------------------------------

        /// <summary>The prompts to write into the save file.</summary>
        public List<PlayerPrompt> Export()
        {
            var copy = new List<PlayerPrompt>(prompts.Count);
            for (int i = 0; i < prompts.Count; i++) copy.Add(prompts[i].Clone());
            return copy;
        }

        /// <summary>Loads prompts from a save. Tolerates missing or damaged data: bad steps are dropped, extra Active prompts go back to Queued.</summary>
        public void Restore(IEnumerable<PlayerPrompt> saved, bool paused)
        {
            prompts.Clear();
            IsPaused = paused;
            if (saved == null) return;
            bool haveActive = false;
            foreach (PlayerPrompt p in saved)
            {
                if (p == null || string.IsNullOrEmpty(p.Id)) continue;
                if (p.Steps == null) p.Steps = new List<string>();
                if (p.Suggestions == null) p.Suggestions = new List<string>();
                p.Steps = PromptStepGrammar.Sanitize(p.Steps);
                if (p.StepIndex < 0 || p.StepIndex > p.Steps.Count) p.StepIndex = 0;
                p.Lang = "en";
                if (p.Status == PromptStatus.Active)
                {
                    if (haveActive || p.Steps.Count == 0) p.Status = p.Steps.Count > 0 ? PromptStatus.Queued : PromptStatus.Draft;
                    else haveActive = true;
                }
                if (p.Status == PromptStatus.Queued && p.Steps.Count == 0) p.Status = PromptStatus.Draft;
                prompts.Add(p);
            }
        }
    }
}
