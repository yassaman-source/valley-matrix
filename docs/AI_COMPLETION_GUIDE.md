# Finish this game with an AI assistant

This guide is for you if you want to take Valley Matrix to a playable build and plan to do most of the work with an AI
coding assistant (Claude Code, Codex, Gemini CLI, Cursor, or similar). You do not need to read all the docs first.

## 1. What you have

An original, offline-AI parenting and farming life-sim for Unity (iOS). The design rule that makes it safe to build
with AI help: **game rules are plain C#; the language model only words dialogue and proposes choices from closed
lists, and every model call has a scripted fallback.** The game is fully playable with no model at all.

| Done (reviewed, CI-tested) | Written but never run in Unity | Not started |
|---|---|---|
| Pure-C# core: clock, farm, inventory, save, parenting rules, prompt queue, autopilot, AI gateway (`UnityProject/Assets/Scripts/Core`) | Unity layer: bootstrap, UI, dialogue wheel, map builder (`UnityProject/Assets/Scripts/UnityLayer`, `Editor`, `Map`, `Dialogue`) | Real art, audio, animation |
| 24 villager persona cards, validated (`ai_schemas/personas`, `tools/validate_personas.py`) | Native llama.cpp wrapper (`UnityProject/Native/ValleyLLM`) | Tuned game balance (all numbers are placeholders) |
| Map data + terrain tooling (`UnityProject/Assets/Map`, `tools/world`) | Everything on a real iPhone: speed, memory, heat | Store release (signing, privacy, age rating) |

CI in `.github/workflows/` runs the C# core tests and the persona validator on every push. Keep it green.

## 2. Set up (about 30 minutes)

1. Install the .NET 8 SDK and Python 3. Run `cd UnityProject/CoreTests && dotnet test` and `python3 tools/validate_personas.py`.
   If anything fails, fix that first: the core tests are your fast feedback loop, no Unity needed.
2. Install Unity `6000.3.27f1` with iOS Build Support (version is in `UnityProject/ProjectSettings/ProjectVersion.txt`).
   Open the `UnityProject/` folder. Fix compile errors in the Unity layer (expect a few; it was never compiled).
3. Put `GameBootstrap` on a GameObject in the first scene, then run Window > General > Test Runner > EditMode.
4. A Mac with Xcode is required to build for iOS. Without one, you can still run everything in the Unity editor.

## 3. Tell your AI how to work here

Point the assistant at `CLAUDE.md` and `AGENTS.md` (they are the project rules) and paste this as the first message:

> Read `CLAUDE.md`, `AGENTS.md`, `docs/UNITY_PORT.md` and `docs/ADR_001_ARCHITECTURE.md`. This is an original Unity
> game. Keep game rules as pure C# in `Valley.Core` (no UnityEngine, C# 9 only). The LLM only proposes; validate its
> output and always keep a scripted fallback. Never add code, data or assets from any existing game. After each change
> run `cd UnityProject/CoreTests && dotnet test` and `python3 tools/validate_personas.py`, and tell me what you could
> not verify. Work in small steps and commit after each one.

Rules that prevent most breakage (details in `UnityProject/README.md`): no namespace called `Time`; no namespace
equal to a type inside it; save data uses public fields, arrays and `List<T>` only; C# 9 only.

## 4. Suggested order of work

Each step ends with something you can see or test. Give the assistant one step at a time.

1. **Make it compile in Unity.** Fix errors in `UnityLayer/` and `Editor/`. Run the EditMode tests in the Test Runner.
2. **First playable scene.** Run `Valley > Build Test Map` (see `docs/MAP_BUILDER.md` and `docs/MAP_FULL_BUILD.md`).
   Walk around, open the prompt box (`docs/PROMPT_SYSTEM.md`), confirm a day passes and the game saves and loads.
3. **Run with the mock model.** The game must be fully playable with no real LLM. Check scripted fallbacks for all villagers.
4. **Real art.** Use only assets you own or that are licensed for games (`docs/ASSETS.md`, `docs/WORLD_ART.md`,
   `docs/ENVIRONMENT_ASSETS_PLAN.md`). Replace the placeholder prefabs the map builder reports in `Assets/Generated/MapBuildReport.md`.
5. **Connect the on-device model.** Build the native plugin (`docs/NATIVE_LLM.md`, `UnityProject/NativeContract/ValleyLLM.h`),
   pick a small quantized model (`docs/MODEL.md`). Model files are never committed; download them at runtime or ship them separately.
6. **Measure on a real device.** Tokens per second, memory, heat. Tune `TokenBudget` and thermal limits (`docs/DEVICE_BUDGET.md`,
   `docs/DUAL_MODEL_THERMAL.md`). The published numbers in the docs are assumptions until you measure.
7. **Balance and content.** Tune growth times, prices and parenting effects. Add story content (`docs/NPC_EVOLUTION.md`, `docs/STORY_SYNC.md`).
8. **Release.** Signing, privacy policy, age rating (the game has an age gate and a safe-content layer, see `docs/NPC_EVOLUTION.md`).

Known open items: bridge waypoints and roads on the east flats, hand-sculpted terrain, chunk streaming, interiors, NPC avatars.

## 5. Where things are

| I want to... | Look at |
|---|---|
| change a villager | `ai_schemas/personas/<id>.json`, then run the validator; schema in `ai_schemas/persona.schema.json` |
| change what the player can ask for | `Core/Prompt/` (`PromptClarifier`, `PromptSteps`, `PromptExecutor`) and `docs/PROMPT_SYSTEM.md` |
| change parenting rules | `Core/Psychology/Parenting.cs` (closed, safe consequence set; do not add harsh punishments) |
| change the day/season/festivals | `Core/Calendar/` |
| change how the model is called or limited | `Core/AI/` (`AiGateway`, `TokenBudget`, `OutputGate`, `PlayerInputGate`) |
| change the map | `UnityProject/Assets/Map/map_v3_4.json`, `tools/check_map.py`, `tools/world/` |
| understand past decisions | `docs/ADR_001_ARCHITECTURE.md`, `docs/LOG.md`, `docs/handoff/` |

## 6. Prompts you can reuse

- *Compile fix:* "Open the Unity console output below. Fix the compile errors in `UnityLayer/` without changing `Valley.Core`'s public API. Explain each fix in one line."
- *Feature:* "Implement <feature> as pure C# in `Valley.Core` with NUnit tests in `Assets/Tests/EditMode`, then a thin MonoBehaviour in `UnityLayer`. Run the core tests."
- *New villager:* "Add a villager like `ai_schemas/personas/rosa.json`: original name, ethics red lines, schedule, four scripted fallback lines. Add the id to `PromptCatalog`. Run the validator and tests."
- *Review:* "Review the diff for anything that lets model output change game state without validation, or removes a scripted fallback."

## 7. Rules to keep

- Everything is original. Do not add content, code or art from any existing game.
- The player may be a young person: keep content gentle, keep the input gate and output gate, keep the age gate.
- Never commit secrets, signing keys or model weights (`.gitignore` already blocks `*.gguf` and Core ML packages).
- English is the project language for code, docs and in-game text.
- Anything you did not compile or run, say so in `docs/LOG.md`. Honest "unverified" notes are how this project stays trustworthy.
