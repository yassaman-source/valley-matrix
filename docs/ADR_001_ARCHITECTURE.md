# ADR-001: Who writes what language (decision, 2026-10-15)

Status: ACCEPTED by owner. Grok confirmed it in writing the same day. Claude wrote it down so nobody argues again.

## Decision
1. **Game logic = pure C#** (`UnityProject/Assets/Scripts/Core`). Compiled and tested in CI (`core-tests`, 47/47 passing). Nobody converts game logic to Swift.
2. **On-device model = one thin native iOS plugin** that implements `UnityProject/NativeContract/ValleyLLM.h` (5 C functions). It may be written in Swift (`@_cdecl`), Objective-C or C++ (llama.cpp is the natural fit for GGUF; that is Grok's call).
3. **Unity talks to it through `DllImport("__Internal")`** (`UnityLayer/IosLlmRuntime.cs`). Everything above that is C#: prompts, personas, token budget, scheduler, validation, fallbacks.
4. **Model:** Qwen2.5-0.5B-Instruct Q4_K_M (`docs/MODEL.md`, `ModelConfig`). Weights are never in git.

## Consequences
- The Swift files in `ai/NoemaEngine/{Core,Events,Matrix,NPC,Psychology}` are **reference only / superseded**: their jobs now live in C# (`TokenBudget`, `AiJobScheduler`, `VillageMatrix`, `DailyCitySnapshot`, `PersonaPrompt`, `ParentingSystem`). Do not extend them. Grok may archive or delete them; anything still useful is ported to C#, not the other way round.
- One source of truth for budget, priorities, safety and prompts: C#.
- Any C# change by any agent must keep CI green (`.github/workflows/core-tests.yml`). CI is the referee, not opinions.

## What is NOT part of the plan
Converting the game to Swift; running game rules inside the plugin; letting the model change game state; shipping the model inside git.
