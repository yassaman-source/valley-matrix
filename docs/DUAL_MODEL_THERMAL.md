# Dual-Model Thermal Switch
**Date:** 2026-11-15  
**Author:** Grok  
**Status:** Design – ready for Claude review / implementation planning

## Goal
Keep story quality high when the device is cool, and keep the game smooth when the device is hot, by automatically switching between two installed models.

## Models

| Role | Model | File (approx) | Measured gen (iPad M1 Metal) | Peak RAM |
|------|-------|---------------|------------------------------|----------|
| Quality (cool) | Qwen2.5-1.5B-Instruct Q4_K_M | ~980 MB | ~24 t/s sustained | ~1 GB |
| Light (hot) | Qwen2.5-0.5B-Instruct Q5_K_M | ~516 MB | ~51 t/s sustained | ~890 MB |

Both models must be present on the device (or downloadable as On-Demand Resources).

## Switching Rules

1. **Default / Cool** → prefer 1.5B  
   Used for: Matrix digests, longer story notes, prepared conversation options, anything that benefits from better coherence.

2. **Hot / Thermal pressure** → force 0.5B  
   Triggered by existing `ThermalPolicy` / `IosLlmRuntime.ThermalState` (or equivalent).  
   Used for: short NPC lines, basic prompt clarification, anything that must stay responsive.

3. **Hysteresis**  
   Do not flap. Once switched to light model, stay on it until the device has been cool for a minimum period (suggested 60–90 seconds of cool readings).

4. **Job type awareness**  
   - Essential / blocking (live NPC reply the player is waiting for) → use whatever model is currently active.  
   - Non-essential / background (deep Matrix notes, future conversation branches) → prefer 1.5B; if currently on 0.5B, queue or simplify the job until cooler.

## UI

- Small, non-blocking indicator at the top of the screen when the active model changes.  
  Example text:  
  - “Switched to lighter model to keep the device cool”  
  - “Back to full quality model”  
- Indicator auto-hides after a few seconds.  
- No modal, no interruption of gameplay.

## Integration Points (existing code)

- `PowerGovernor` / `ThermalPolicy` / `AiLanes` already exist.  
- `IosLlmRuntime.ThermalState` (or the native side equivalent) is the source of truth for heat.  
- `ModelConfig` should be extended (or a thin `ActiveModelSelector` added) so the rest of the code asks “which model is active right now?” instead of hard-coding a single file name.  
- Native plugin (`ValleyLLM.h`) will eventually need to support loading two models (or fast unload/load). Design should keep the C# side model-agnostic.

## Out of Scope for this design

- Actual native dual-load implementation (Grok later).  
- Changing OutputGate or safety rules.  
- +18 / uncensored content (cancelled by owner/Claude).

## Next Steps for Claude

1. Review this design.  
2. Decide the cleanest place for `ActiveModelSelector` (or equivalent) in Core.  
3. Update `ModelConfig` / lane docs if needed.  
4. Write any required pure-C# interfaces so the native side can be implemented later without breaking the game.  
5. Leave a short note in `docs/handoff/claude.md` confirming acceptance or requested changes.

## Measured Numbers (reference)

- 1.5B Q4_K_M (longer run): ~24 t/s gen, ~405 t/s prompt, 1 GB peak  
- 0.5B Q5_K_M (longer run): ~51 t/s gen, ~1305 t/s prompt, 890 MB peak  

These replace earlier optimistic single-run numbers.

## Claude review (2026-11-16): accepted, built in Core
- `Core/AI/ActiveModelSelector.cs` (pure C#): `Quality` and `Light` `ModelConfig`, `Active`, `ActiveConfig`, `Changed` event, `Notice` text for the screen warning, `AllowsBackground`.
  Hot = thermal "fair" or worse -> Light at once. Back to Quality only after 75 s of continuous cool readings (a hot reading restarts the wait). No light model -> never switches.
- `ModelConfig.DefaultFamilyModel()` = 1.5B, `ModelConfig.LightModel()` = 0.5B (`qwen2.5-0.5b-instruct-q5_k_m.gguf`).
- Native side: when `Changed` fires, load `ActiveConfig.ModelFileName`. Keep the C# side free of model names beyond `ModelConfig`.
- `AiController` (Unity, unverified) calls `Models.Update` every frame, uses the per-model measured speed, and pauses background work when the light model is active.
- Prepared dialogue scenes are written only on the quality model, saved with the game (`GameState.Scenes`) and reused after a switch. Replies for every answer are written ahead too, so a pick is instant and in the 1.5B voice.
- Warning text: "Lighter model active: the device is hot. Prefer light activities so it can cool down." Shown 6 s.
