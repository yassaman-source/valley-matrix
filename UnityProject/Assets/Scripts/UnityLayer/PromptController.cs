using System;
using UnityEngine;
using Valley.AI;
using Valley.Prompt;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Drives the prompt system (docs/PROMPT_SYSTEM.md): owns the Executor and ticks it at a steady pace.
    /// Put it on the SAME GameObject as GameBootstrap. All rules live in Valley.Prompt (pure C#, tested in CI); this class is only glue.
    /// To make the character really walk and play animations, assign an IWorldActions to <see cref="World"/> before Start.
    /// UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class PromptController : MonoBehaviour
    {
        [SerializeField] private GameBootstrap game;
        [Tooltip("Executor steps per real second. This sets how fast the character works through a prompt (and how fast animations must play).")]
        [SerializeField] private float stepsPerSecond = 2f;
        [Tooltip("Strict input rules (no adult topics). Keep ON until the age gate is wired in: unknown age = strict.")]
        [SerializeField] private bool strictInput = true;

        private PromptExecutor executor;
        private float accumulator;

        public IPromptClarifier Clarifier { get; set; }
        /// <summary>Real world actions (walking, gifts, talking). Null = SimpleWorldActions: instant, no animation.</summary>
        public IWorldActions World { get; set; }
        /// <summary>Fired when a prompt ends (Done or Failed). p.LastResult holds the short human-readable outcome.</summary>
        public event System.Action<PlayerPrompt> Finished;
        public bool IsReady { get { return executor != null; } }
        public PromptQueue Queue { get { return game.State.Prompts; } }
        public bool IsPaused { get { return Queue.IsPaused; } }

        /// <summary>Raised whenever the list or a prompt's progress changed. The UI redraws on it.</summary>
        public event Action Changed;

        private void Awake()
        {
            if (game == null) game = GetComponent<GameBootstrap>();
        }

        private void Start()
        {
            if (game == null || game.State == null)
            {
                Debug.LogError("PromptController needs a GameBootstrap on the same GameObject.");
                enabled = false;
                return;
            }
            if (Clarifier == null) Clarifier = new RulePromptClarifier();
            executor = new PromptExecutor(game.State, World);
            executor.PromptFinished += OnPromptFinished;
        }

        private void Update()
        {
            if (executor == null) return;
            accumulator += Time.deltaTime * stepsPerSecond;
            bool any = false;
            while (accumulator >= 1f)
            {
                accumulator -= 1f;
                if (executor.Tick()) any = true; else { accumulator = 0f; break; }
            }
            if (any) RaiseChanged();
        }

        private void OnPromptFinished(PlayerPrompt p)
        {
            game.Save();   // a finished errand is worth keeping even if iOS kills the app a second later
            if (Finished != null) Finished(p);
        }

        public InputVerdict Submit(string text, out PlayerPrompt created)
        {
            InputVerdict v;
            created = Queue.Submit(text, Clarifier, strictInput, out v);
            if (created != null) { game.Save(); RaiseChanged(); }
            return v;
        }

        public InputVerdict Edit(string id, string text, out bool changed)
        {
            InputVerdict v;
            changed = Queue.Edit(id, text, Clarifier, strictInput, out v);
            if (changed) { game.Save(); RaiseChanged(); }
            return v;
        }

        public void ChooseSuggestion(string id, int index)
        {
            if (Queue.ChooseSuggestion(id, index, Clarifier)) { game.Save(); RaiseChanged(); }
        }

        public void Cancel(string id) { Queue.Cancel(id); game.Save(); RaiseChanged(); }
        public void Move(string id, int delta) { Queue.Move(id, delta); RaiseChanged(); }
        public void SetPaused(bool paused) { Queue.IsPaused = paused; game.Save(); RaiseChanged(); }

        private void RaiseChanged() { if (Changed != null) Changed(); }
    }
}
