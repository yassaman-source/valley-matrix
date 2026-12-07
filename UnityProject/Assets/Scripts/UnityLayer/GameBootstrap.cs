using UnityEngine;
using Valley.AI;
using Valley.Farm;
using Valley.Save;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Thin MonoBehaviour that owns the pure-C# GameState. Put it on one GameObject in the first scene.
    /// Game rules live in Valley.Core; this class only drives time, saves, and shows nothing yet.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private float realSecondsPerGameMinute = 1f;
        [SerializeField] private string saveSlot = "slot1";
        [Tooltip("Sustained model speed shared by the WHOLE town. Start low; measure on a real device.")]
        [SerializeField] private float aiTokensPerSecond = 12f;
        [SerializeField] private float aiMaxBurstTokens = 600f;

        public GameState State { get; private set; }
        public AiGateway Ai { get; private set; }
        /// <summary>One shared token budget + one queue for every AI request in the town.</summary>
        public TokenBudget AiBudget { get; private set; }
        public AiJobScheduler AiScheduler { get; private set; }

        private CropCatalog catalog;
        private float accumulator;

        private void Awake()
        {
            catalog = CropCatalog.CreateDefault();
            SaveData saved;
            State = JsonSaveStore.TryRead(saveSlot, out saved)
                ? SaveService.Restore(saved, catalog)
                : GameState.NewGame(catalog);
            // Mock until the native model is ready; the game must play fully without any AI.
            Ai = new AiGateway(new MockLLMRuntime());
            AiBudget = new TokenBudget(aiTokensPerSecond, aiMaxBurstTokens);
            AiScheduler = new AiJobScheduler();
        }

        private void Update()
        {
            AiBudget.Advance(Time.deltaTime);
            AiScheduler.Advance(Time.deltaTime);
            accumulator += Time.deltaTime;
            while (accumulator >= realSecondsPerGameMinute)
            {
                accumulator -= realSecondsPerGameMinute;
                State.Clock.Advance(1);
            }
        }

        // iOS can kill the app right after it is backgrounded: save here, not on quit.
        private void OnApplicationPause(bool paused) { if (paused) Save(); }
        private void OnApplicationQuit() { Save(); }

        public void Save()
        {
            if (State != null) JsonSaveStore.Write(saveSlot, SaveService.Capture(State));
        }
    }
}
