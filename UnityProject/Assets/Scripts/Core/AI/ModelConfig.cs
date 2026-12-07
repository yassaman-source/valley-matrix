using System;

namespace Valley.AI
{
    /// <summary>
    /// Configuration for the on-device model.
    /// Default is Qwen2.5-1.5B-Instruct Q4_K_M (~980 MB), the owner's choice on 2026-11-15 (docs/MODEL.md). Fallback: the 0.5B model.
    /// Later the player can choose another GGUF; this class stays the single place to change it.
    /// </summary>
    public sealed class ModelConfig
    {
        /// <summary>Human-readable name shown in settings.</summary>
        public string DisplayName = "Qwen2.5 1.5B";

        /// <summary>
        /// Relative path under Application.persistentDataPath or StreamingAssets.
        /// Example: "Models/Qwen2.5-1.5B-Instruct-Q4_K_M.gguf"
        /// </summary>
        public string ModelFileName = "Qwen2.5-1.5B-Instruct-Q4_K_M.gguf";

        /// <summary>Recommended context window for this small model (keep low to save RAM).</summary>
        public int ContextTokens = 2048;

        /// <summary>Default generation length for short game replies.</summary>
        public int DefaultMaxTokens = 80;

        /// <summary>Sustained generation speed measured on iPad M1, Metal (PocketPal long run, 1.5B Q4_K_M). A single short run gave 37.8. iPhone 17 not measured yet.</summary>
        public double AssumedTokensPerSecond = 24.0;

        public static ModelConfig DefaultFamilyModel()
        {
            return new ModelConfig();
        }

        /// <summary>The light model used when the device is hot (ActiveModelSelector). Sustained 51 tok/s on iPad M1.</summary>
        public static ModelConfig LightModel()
        {
            return new ModelConfig
            {
                DisplayName = "Qwen2.5 0.5B (light)",
                ModelFileName = "qwen2.5-0.5b-instruct-q5_k_m.gguf",
                ContextTokens = 2048,
                DefaultMaxTokens = 80,
                AssumedTokensPerSecond = 51.0
            };
        }
    }
}
