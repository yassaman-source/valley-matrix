# On-device Model for Valley AI

## Current default (owner decision 2026-11-15)

- **Name:** Qwen2.5-1.5B-Instruct
- **Quant:** Q4_K_M
- **File:** `Qwen2.5-1.5B-Instruct-Q4_K_M.gguf` (the owner's file name from PocketPal)
- **Size:** ~980 MB, peak RAM about 1.4 GB in the benchmark (context 12288; the game uses less)
- **Speed (iPad M1, Metal, sustained 2.5 min run):** prompt 405 t/s, generation 23.8 t/s (a 13 s run gave 37.8). iPhone 17: not measured yet.
- **Why:** 2.7x faster than the 4B models and fits the three lanes (`docs/AI_LANES.md`). Qwen2.5 has no thinking mode (Qwen3 does).
- **Light model (owner decision 2026-11-16, installed together with the 1.5B):** `qwen2.5-0.5b-instruct-q5_k_m.gguf` (516 MB, sustained 51 t/s, 890 MB peak). Used while the device is hot; `ActiveModelSelector` switches with a 75 s cool-down and a screen warning. See `docs/DUAL_MODEL_THERMAL.md`.
- **Open:** other makers' 1B-class models (Llama 3.2 1B, Gemma 3 1B, SmolLM2 1.7B) are untested for our tasks. Grok's Python suite can compare them. Licenses must be checked per model before shipping.

## How the game loads it

1. Player (or build) places the `.gguf` file in a known folder (e.g. `persistentDataPath/Models/` or StreamingAssets).
2. `ModelConfig` holds the file name and settings.
3. Native iOS plugin (implements `ValleyLLM.h`) loads that path.
4. C# `IosLlmRuntime` talks to the plugin.

Later we can expose a simple settings UI so the player picks another GGUF. The rest of the code already goes through `ModelConfig` + `ILLMRuntime`, so swapping models does not require rewriting the game logic.

## Safety

All model output is treated as **proposal only**. Game rules and Safe* choosers decide what actually happens. System prompts keep the tone warm, rural, and age-appropriate.
