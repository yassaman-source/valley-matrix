using System;
using System.Globalization;
using UnityEngine;
using Valley.AI;
using Valley.Autopilot;
using Valley.Psychology;

namespace Valley.UnityLayer
{
    /// <summary>
    /// "Autopilot" button logic. The AI may only choose the day's FOCUS from a closed list;
    /// the plan and every action come from deterministic rules (Valley.Autopilot).
    /// While active it lowers the frame rate ("Matrix mode") so the GPU/battery budget goes to the model.
    /// UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class AutopilotController : MonoBehaviour
    {
        [SerializeField] private GameBootstrap game;
        [SerializeField] private float actionsPerSecond = 4f;
        [SerializeField] private int matrixModeFrameRate = 20;

        private AutopilotRunner runner;
        private float accumulator;
        private int savedFrameRate;
        private bool starting;

        public bool IsActive { get { return runner != null; } }
        public AutopilotFocus Focus { get; private set; }
        public event Action<bool> ActiveChanged;

        public void Begin(AutopilotFocus focus)
        {
            if (IsActive || game == null || game.State == null) return;
            Focus = focus;
            runner = new AutopilotRunner(game.State, AutopilotPlanner.Plan(game.State, focus));
            savedFrameRate = Application.targetFrameRate;
            Application.targetFrameRate = matrixModeFrameRate;
            accumulator = 0f;
            if (ActiveChanged != null) ActiveChanged(true);
        }

        /// <summary>Asks the model for a focus; any failure or timeout falls back to Balanced.</summary>
        public async void BeginWithAiFocus()
        {
            if (IsActive || starting || game == null || game.State == null) return;
            starting = true;
            AutopilotFocus focus = AutopilotFocus.Balanced;
            try
            {
                var options = new[] { AutopilotFocus.Balanced, AutopilotFocus.Farming, AutopilotFocus.Family };
                focus = await SafeEnumChooser.ChooseAsync(game.Ai, Describe(), options, AutopilotFocus.Balanced);
            }
            catch (Exception e) { Debug.LogException(e); }
            starting = false;
            Begin(focus);
        }

        public void Stop()
        {
            if (runner == null) return;
            runner = null;
            Application.targetFrameRate = savedFrameRate;
            game.Save();
            if (ActiveChanged != null) ActiveChanged(false);
        }

        private void Update()
        {
            if (runner == null) return;
            accumulator += Time.deltaTime * actionsPerSecond;
            while (accumulator >= 1f && runner != null)
            {
                accumulator -= 1f;
                if (!runner.Step()) Stop();
            }
        }

        private void OnDisable() { Stop(); }

        private string Describe()
        {
            var c = game.State.Parenting.Child;
            Func<Trait, string> f = t => c.Get(t).ToString("0.00", CultureInfo.InvariantCulture);
            return "Morning on the farm. Season " + game.State.Clock.Season + ", day " + game.State.Clock.Day +
                   ". Child trust " + f(Trait.Trust) + ", security " + f(Trait.Security) + ", stress " + f(Trait.Stress) +
                   ". Pick today's focus.";
        }
    }
}
