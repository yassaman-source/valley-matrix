using System;
using System.Linq;
using UnityEngine;
using Valley.AI;
using Valley.Calendar;
using Valley.Prompt;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Glue for the three AI lanes (Player, NPC, Matrix): one scheduler, one dispatcher, one model stream.
    /// Put it on the SAME GameObject as GameBootstrap. Every frame it sets the power scale (thermal x profile x measured speed),
    /// feeds time to the scheduler, asks the Matrix worker to look at the village log, and runs the next job if the stream is free.
    /// Until the native plugin exists game.Ai is the mock model. UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class AiController : MonoBehaviour
    {
        [SerializeField] private GameBootstrap game;
        [Tooltip("Eco / Balanced / Full: how much of the device the AI may use. Will become the player's setting.")]
        [SerializeField] private PowerProfile profile = PowerProfile.Balanced;
        [Tooltip("Generation speed measured on this device in tokens per second (PocketPal benchmark, TG). 0 = unknown.")]
        [SerializeField] private float measuredTokensPerSecond = 0f;
        [Tooltip("Same for the light 0.5B model used when the device is hot. 0 = unknown.")]
        [SerializeField] private float measuredLightTokensPerSecond = 0f;
        [SerializeField] private float observeEverySeconds = 5f;

        private float sinceObserve;
        private bool pumping;

        public LaneScheduler Scheduler { get; private set; }
        public AiDispatcher Dispatcher { get; private set; }
        public MatrixWorker Matrix { get; private set; }
        public NpcConversation Conversation { get; private set; }
        /// <summary>Which model is active (quality 1.5B or light 0.5B). The native plugin must load ActiveConfig when Changed fires. UNVERIFIED.</summary>
        public ActiveModelSelector Models { get; private set; }
        public bool IsReady { get { return Conversation != null; } }

        public PowerProfile Profile
        {
            get { return profile; }
            set { profile = value; }
        }

        private void Awake()
        {
            if (game == null) game = GetComponent<GameBootstrap>();
        }

        private void Start()
        {
            if (game == null || game.State == null)
            {
                Debug.LogError("AiController needs a GameBootstrap on the same GameObject.");
                enabled = false;
                return;
            }
            Models = new ActiveModelSelector(ModelConfig.DefaultFamilyModel(), ModelConfig.LightModel());
            Scheduler = new LaneScheduler();
            Dispatcher = new AiDispatcher(Scheduler);
            var ids = PromptCatalog.Npcs.Select(n => n.Id).ToList();
            Matrix = new MatrixWorker(game.State.Log, game.State.Memories, Scheduler, game.Ai, ids, id => PromptCatalog.DisplayName(id, "en"));
            Conversation = new NpcConversation(game.Ai, Scheduler, game.State.Log, game.State.Memories);
            // Season + festival id go into every NPC/Matrix prompt so villagers never invent real-world holidays.
            Func<string> calendar = () => FestivalCalendar.CalendarLine(game.State.Clock);
            Matrix.CalendarLine = calendar;
            Conversation.CalendarLine = calendar;
        }

        private void Update()
        {
            if (Scheduler == null) return;
            float dt = Time.unscaledDeltaTime;
            int thermal = IosLlmRuntime.ThermalState;
            Models.Update(thermal, dt);
            float measured = Models.Active == ModelTier.Light ? measuredLightTokensPerSecond : measuredTokensPerSecond;
            Scheduler.SetScale(PowerGovernor.Scale(thermal, profile, measured));
            Scheduler.SetDutyCap(PowerGovernor.DutyCap(profile, thermal));                          // the "GPU lock"
            Scheduler.SetBackgroundPaused(!PowerGovernor.BackgroundAllowed(profile, thermal) || !Models.AllowsBackground);     // warm device: only the player's own waits run
            Scheduler.Advance(dt);

            sinceObserve += dt;
            if (sinceObserve >= observeEverySeconds) { sinceObserve = 0f; Matrix.Observe(); }

            if (!pumping && !Scheduler.IsBusy && Scheduler.PendingCount > 0) Pump();
        }

        // RunNextAsync never throws; async void is fine here. The continuation returns to the main thread (Unity's context).
        private async void Pump()
        {
            pumping = true;
            try { await Dispatcher.RunNextAsync(); }
            finally { pumping = false; }
        }
    }
}
