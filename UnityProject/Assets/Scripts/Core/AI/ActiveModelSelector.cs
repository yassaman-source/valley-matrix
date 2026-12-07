using System;

namespace Valley.AI
{
    public enum ModelTier { Quality = 0, Light = 1 }

    /// <summary>
    /// Decides which of the two installed models is active (docs/DUAL_MODEL_THERMAL.md). Pure C#: the native side only has to load the file
    /// named by <see cref="ActiveConfig"/> and say so through <see cref="Changed"/>.
    /// Hot (thermal "fair" or worse) switches to the light model at once. Going back needs <see cref="CoolSecondsToRecover"/> seconds of
    /// CONTINUOUS cool readings, so it never flaps. A live conversation the player waits for uses whatever is active; background work
    /// (<see cref="AllowsBackground"/>) only runs on the quality model.
    /// </summary>
    public sealed class ActiveModelSelector
    {
        public const int HotThermalState = 1;
        public const double CoolSecondsToRecover = 75.0;
        public const double NoticeSeconds = 6.0;
        public const string LightNotice = "Lighter model active: the device is hot. Prefer light activities so it can cool down.";
        public const string QualityNotice = "Back to full quality model";

        private double coolFor;

        public ModelConfig Quality { get; private set; }
        /// <summary>May be null (only one model installed): then the selector never switches.</summary>
        public ModelConfig Light { get; private set; }
        public ModelTier Active { get; private set; }

        /// <summary>Short text for the small non-blocking indicator at the top of the screen. Null when nothing should be shown.</summary>
        public string Notice { get; private set; }
        public double NoticeSecondsLeft { get; private set; }

        /// <summary>Fired once per switch with the new tier. The native side loads the new file here.</summary>
        public event Action<ModelTier> Changed;

        public ActiveModelSelector(ModelConfig quality, ModelConfig light)
        {
            if (quality == null) throw new ArgumentNullException(nameof(quality));
            Quality = quality;
            Light = light;
            Active = ModelTier.Quality;
        }

        public bool HasLight { get { return Light != null; } }
        public ModelConfig ActiveConfig { get { return Active == ModelTier.Light ? Light : Quality; } }
        public bool AllowsBackground { get { return Active == ModelTier.Quality; } }

        /// <summary>Call every frame with the device thermal state (0 nominal, 1 fair, 2 serious, 3 critical) and the seconds since the last call.</summary>
        public void Update(int thermalState, double seconds)
        {
            if (seconds < 0) seconds = 0;
            if (NoticeSecondsLeft > 0)
            {
                NoticeSecondsLeft = Math.Max(0.0, NoticeSecondsLeft - seconds);
                if (NoticeSecondsLeft <= 0) Notice = null;
            }
            if (Light == null) return;

            if (thermalState >= HotThermalState)
            {
                coolFor = 0;
                if (Active == ModelTier.Quality) Switch(ModelTier.Light, LightNotice);
                return;
            }
            if (Active == ModelTier.Light)
            {
                coolFor += seconds;
                if (coolFor >= CoolSecondsToRecover) Switch(ModelTier.Quality, QualityNotice);
            }
        }

        private void Switch(ModelTier tier, string notice)
        {
            Active = tier;
            coolFor = 0;
            Notice = notice;
            NoticeSecondsLeft = NoticeSeconds;
            if (Changed != null) Changed(tier);
        }
    }
}
