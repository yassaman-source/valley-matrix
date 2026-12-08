# Valley Matrix

> **Raise a child in a living valley where every villager thinks, remembers and talks - powered by an AI that runs entirely on your phone.**

An offline-AI parenting and farming life-sim RPG prototype for Unity (URP, Metal) on iOS. No cloud, no accounts, no data leaves the device.

## Help wanted: finish this game

The rules, the 24 villagers, the map and the AI safety layer are built and tested. What is left is the fun part:
getting it running in Unity, art, sound, balance and on-device model tuning. The repo ships with a guide written for
people who want to finish it **with an AI coding assistant**: [`docs/AI_COMPLETION_GUIDE.md`](docs/AI_COMPLETION_GUIDE.md).
Fork it, point your AI at the guide, and take it as far as you like (MIT license).

The player raises a child in a small valley town. Every villager has a persona card, and an on-device language
model is used only to *word* dialogue and to *propose* choices. All game rules are deterministic C#: model output
is validated against closed lists and always has a scripted fallback, so the game is fully playable without any model.

## Highlights

- **Pure-C# core** (`Valley.Core`, no UnityEngine): calendar, farm grid, inventory, save/load, parenting and
  psychology rules with a closed set of safe, constructive consequences, a prompt queue, an autopilot, and an AI gateway
  (timeouts, validation, fallbacks).
- **Prompt-driven interface:** the player writes short prompts and the game carries them out (see `docs/PROMPT_SYSTEM.md`).
- **24 original villagers** as JSON persona cards with ethics red lines, schedules, relations and scripted fallback lines
  (`ai_schemas/personas/`, validated by `tools/validate_personas.py`).
- **On-device LLM plugin** contract (`UnityProject/NativeContract/ValleyLLM.h`) and a thin native wrapper over llama.cpp
  (`UnityProject/Native/ValleyLLM/`). Target: a ~0.5B-1.5B quantized model on a 6 GB+ iPhone/iPad.
- **Map and world tooling:** map data, terrain generation and a Unity map builder (`UnityProject/Assets/Map/`, `tools/world/`).
- **Noema Engine (Swift):** an earlier AI design, kept as reference only (`ai/`).

## Status

Verified in CI (`core-tests`): the pure-C# core in `UnityProject/Assets/Scripts/Core` compiles with dotnet net8 /
LangVersion 9 and its EditMode tests pass; the persona JSON validates.

**Not verified:** anything in `UnityProject/Assets/Scripts/UnityLayer/` and the Unity editor tooling (needs Unity),
the Swift code in `ai/`, the native plugin on a real device, and all on-device speed, memory and thermal numbers.
Gameplay numbers are placeholders, not tuned. Treat this as a prototype.

## Quick start

Run the core tests (no Unity needed, .NET 8 SDK):

```sh
cd UnityProject/CoreTests && dotnet test
```

Validate the persona cards (Python 3):

```sh
python3 tools/validate_personas.py
```

Open in Unity: install Unity `6000.3.27f1` (see `UnityProject/ProjectSettings/ProjectVersion.txt`) with the iOS Build
Support module, open the `UnityProject/` folder, put `GameBootstrap` on a GameObject in the first scene, and run
Window > General > Test Runner > EditMode. More detail in `UnityProject/README.md` and `docs/UNITY_BUILD_AUTOMATION.md`.
Building for iOS needs macOS + Xcode.

See `docs/AI_COMPLETION_GUIDE.md` for a step-by-step guide to finishing the game with an AI assistant.

## Repo layout

| Path | What |
|---|---|
| `UnityProject/` | the Unity game: pure-C# core, Unity layer, tests, native plugin contract |
| `ai_schemas/` | shared JSON schemas and the villager persona cards |
| `ai/` | Noema Engine (Swift) prompts and model notes - reference only, not compiled |
| `characters/` | character bible, voices, portrait map |
| `docs/` | plan (`UNITY_PORT`), architecture decision (`ADR_001`), prompt system, touch UI, budgets, map specs, `LOG.md`, `handoff/` |
| `tools/` | persona validator, map checks/export, terrain generation, Blender scripts |
| `.github/workflows/` | CI: core tests, native plugin build, optional Unity test runner |
| `CLAUDE.md`, `AGENTS.md` | working rules for the AI agents that built the project |

## Original content only

See `docs/CLEAN_ROOM_REFERENCE.md` for the clean-room rules and the minimal slice to build.


All names, characters, maps, art and code are original. No data, code or assets from any existing game are included,
and none may be added. Model weights (`*.gguf`, Core ML packages) and secrets are never committed.

## License

MIT, see `LICENSE`.
