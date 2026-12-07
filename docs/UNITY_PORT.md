# Unity rewrite guide (read this before touching anything)

Audience: every AI/agent working on Valley Matrix (Claude, Grok, Gemini, others).
Decision: the game is **written from scratch in Unity (URP, Metal, iOS)**.


## Status (updated 2026-10-14)

First Unity source exists in `UnityProject/` (pure-C# core + tests + native-plugin contract).
Autopilot, token budget and the touch-UI spec (`docs/UI_TOUCH.md`) were added on 2026-10-14.
See `UnityProject/README.md` for the layout and `docs/handoff/claude.md` for what is unverified.
Two namespace traps already hit on paper: never name a namespace `Time`, and never name a namespace
the same as a type inside it (`Valley.Inventory.Inventory`).

## 0. Scope

This is an original game. All code, art, audio, names, maps and balance are written from scratch.
Inspiration from the farming-sim genre is fine; copying code, data or assets from any existing game is not.
(An earlier reference track that studied a third-party game was removed from this release.)

## 1. Engine notes

- Game state: a `GameState` enum + state machine (Title, SaveSelect, Play, Pause, Map, Minigame).
- Rendering: URP, Camera, SpriteRenderer/MeshRenderer, Shader Graph.
- Simulation: a fixed-step tick (e.g. 30 Hz) decoupled from the render rate.
- Save: JSON in `Application.persistentDataPath` (+ optional cloud).
- Audio: Unity audio (AudioMixer).
- Input: Input System actions with a touch UI.
- Content: Addressables groups + ScriptableObjects; additive scenes for minigames.

## 3. What to build first (gameplay spec, original implementation)

Write each as a small, testable C# module with EditMode tests.

1. `Time/` : day, season, year clock; one tick advances crops, animals, NPC schedules.
2. `Farm/` : grid (`FarmGrid`: columns x rows), tiles, tilling, planting, watering,
   growth stages, harvest. Pure C# (no MonoBehaviour) so it is unit-testable.
3. `Inventory/` : items, stacks, tools, shipping box, simple economy.
4. `NPC/` : schedules, relationship (friendship) values, dialogue triggers.
5. `Save/` : versioned JSON, migration step per version.
6. `Psychology/` : parenting log (encouragement, neglect, generosity, ...), see section 5.
7. `Events/` : festival and micro-event scheduler; AI may propose events, rules validate them.

Rule: **game rules are deterministic C#; the LLM only proposes**, and every LLM
output is validated against a JSON schema before it can change game state.

## 4. Suggested Unity layout

```
UnityProject/
  Assets/Scripts/{Core,Farm,Time,Inventory,NPC,Psychology,Events,Save,UI,AIBridge}/
  Assets/Tests/{EditMode,PlayMode}/
  Assets/Art/   (original assets only)
  Plugins/iOS/  (native AI plugin)
ai_schemas/     (shared JSON schemas, single source of truth)
```

URP, Metal, IL2CPP, iOS minimum chosen for the on-device AI (see section 5).
The Unity build needs macOS + Xcode; Apple Developer account for TestFlight/App Store.

## 5. AI layer

The Swift sources of the Noema Engine (`ai/NoemaEngine/{Core,Psychology,NPC,Events,Matrix}`),
prompts (`ai/Prompts/system_prompts.json`) and model notes are in `ai/`. They are reference
only and have not been compiled (see `docs/ADR_001_ARCHITECTURE.md`).

Design constraints agreed so far:

- Fully offline after model download; English first; other languages can be added later through the closed-list pattern.
- Model: Qwen 0.6B / ~0.8B quantized; a Gemma-family model per character is a
  candidate for later. Min device 6 GB RAM. Target 8-10 tokens/s while playing.
- CoreML + Neural Engine for the LLM so the GPU stays free for Metal graphics.
  If a runtime only uses the GPU (e.g. llama.cpp Metal), budget memory and
  frame time explicitly and run inference between frames, never on the main thread.
- `VillageMatrix`: every ~5 game/real minutes simulate the village + child and
  return structured JSON (day summary, child state, villager moods, micro-events).

Unity integration, simplest reliable path:

1. C# interface `ILLMRuntime { Task<string> GenerateAsync(string prompt, GenParams p); }`.
2. Native iOS plugin exposing a **plain C API** (`@_cdecl` from Swift or ObjC),
   called from C# via `DllImport("__Internal")`. Do not try to run Swift code inside Unity.
3. A `MockLLMRuntime` returning canned JSON so gameplay and tests never depend on a model.
4. Prompts and JSON schemas live in `ai_schemas/` and are shared by Swift and C#.
5. Always: timeout, JSON validation, safe fallback to scripted dialogue.

Per-character answers: each NPC has a persona card (traits, speech style,
knowledge limits, relationship state) injected into its prompt; the persona is
data (JSON), not code.

### Parenting: rewards and consequences (design rule)

The child-psychology tracker records behavior and responses. Consequences must be
constructive and age-appropriate (talk it through, lose a privilege, make amends,
earn trust back). **No depiction of physical punishment, humiliation, or abuse.**
The AI must never be able to select harmful consequences; the rules engine
offers a fixed safe set and the AI only chooses among them and words the dialogue.

## 6. Handoff protocol between AIs

- Each agent writes `docs/handoff/<agent>.md` at the end of a session: what changed,
  what is unverified, next step.
- One owner per folder (see `AGENTS.md`). Cross-folder edits go through a note.
- Never commit disc data, secrets, tokens, or keys. Revoke any token pasted in chat.

## 7. Open questions for the owner

- Final AI model/runtime (Qwen vs Gemma; CoreML vs llama.cpp Metal).
- Art direction and who produces original assets (offline AI-assisted upscaling or generation is fine for original art).
