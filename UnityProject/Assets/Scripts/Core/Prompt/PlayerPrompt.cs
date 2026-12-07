using System;
using System.Collections.Generic;

namespace Valley.Prompt
{
    public enum PromptStatus
    {
        Draft,    // typed, but the Clarifier needs the player to pick one of the Suggestions
        Queued,   // clear and waiting its turn
        Active,   // being executed right now (only one at a time)
        Done,
        Failed
    }

    /// <summary>
    /// One player-authored task. Only one can be Active at a time.
    /// RawText = what the player typed. OptimizedText = readable summary of what the game will do.
    /// Steps = the closed-vocabulary plan, e.g. "cook:cake", "explore:gift", "give:jasmine" (see PromptStepGrammar).
    /// Plain public fields and Lists on purpose: Unity's JsonUtility needs them (the whole queue is saved).
    /// Renamed from "Prompt": a class with the same name as its namespace (Valley.Prompt.Prompt) is ambiguous in C#.
    /// </summary>
    [Serializable]
    public class PlayerPrompt
    {
        public string Id;
        public string RawText;
        public string OptimizedText;
        public string Lang = "en";            // language code; only "en" is supported
        public PromptStatus Status = PromptStatus.Draft;
        public List<string> Steps = new List<string>();
        public int StepIndex;                 // next step to run; saved, so an Active prompt resumes after an app kill
        public List<string> Suggestions = new List<string>(); // up to 3 clear alternatives when the text is ambiguous
        public float Progress;                // 0..1
        public string LastNote;               // what is happening now, or why it failed
        public string LastResult;             // short human-readable outcome, written when the prompt finishes (PromptResult)
        public long CreatedAt;
        public long ActivatedAt;

        public PlayerPrompt()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public PlayerPrompt(string rawText) : this()
        {
            RawText = rawText ?? string.Empty;
            OptimizedText = RawText;
        }

        public bool IsReadyForExecution
        {
            get { return Status == PromptStatus.Queued && Steps != null && Steps.Count > 0; }
        }

        public bool IsFinished { get { return Status == PromptStatus.Done || Status == PromptStatus.Failed; } }

        /// <summary>Independent copy (same Id). The save snapshot must not share lists with the live game.</summary>
        public PlayerPrompt Clone()
        {
            var c = new PlayerPrompt
            {
                Id = Id, RawText = RawText, OptimizedText = OptimizedText, Lang = Lang, Status = Status,
                Steps = new List<string>(Steps ?? new List<string>()), StepIndex = StepIndex,
                Suggestions = new List<string>(Suggestions ?? new List<string>()),
                Progress = Progress, LastNote = LastNote, LastResult = LastResult, CreatedAt = CreatedAt, ActivatedAt = ActivatedAt
            };
            return c;
        }
    }
}
