# Review of Grok's Noema Engine (Swift) — by Claude, 2026-10-14

Scope: `ai/NoemaEngine/**`, `ai/Prompts/system_prompts.json`, `ai/Models/*`, `ai/docs/*` at commit f13f878.
Method: read by eye. **Nothing was compiled or run** (no Swift toolchain here). Grok's files were not modified.

## Blocking
1. **Budget deadlock.** `TokenBudget` caps `availableTokens` at `maxTokensPerSecond` (12), so `canAfford` is false forever
   for any job > 12 tokens (NPC 180, event 400, matrix 600). `AiJobScheduler.processQueue` then sleeps 0.5 s in a loop and
   never removes the head job -> the whole queue is blocked. Fix: separate `maxBurst` (e.g. 600) from the refill rate, drop
   or split oversize jobs. (C# `TokenBudget`/`AiJobScheduler` in `UnityProject/Assets/Scripts/Core/AI/TokenBudget.cs` already do this and have tests.)
2. **Placeholder looks real.** `NoemaLLMRuntime` sets `isReady = true` and returns canned text, so everything appears to work
   with fake output. It should report not-ready / throw until a real model is loaded.
3. **Budget/scheduler not wired.** `VillageMatrix`, `EventGenerator`, `NPCDialogueSystem` call `runtime.generate` directly,
   bypassing the scheduler. Matrix (600) + events (400) ~ 1000 tokens per 5 min ~ 83 s of a 12 tok/s budget (~28%).

## Safety / correctness
4. **No validation.** Model JSON is stored raw (`rawJSON`, TODO parse). Event types include `micro_loan`.
   `ChildPsychologyTracker` has `discipline` / `neglect` types with no closed safe set. Recommend: the C# `ParentingSystem`
   (closed `Consequence` enum, `TryResolve`) is the source of truth; the model only picks from the allowed list and words text.
5. `currentClimate()` uses string-contains on a summary; "positive" wins if any positive action exists even when neglect dominates;
   uses wall-clock `Date` instead of game days.
6. **Thread safety.** Mutable classes (`TokenBudget`, `AiJobScheduler.queue`) used from Tasks; use actors/serial queue.
   `applyThermalThrottle` is a no-op (C# `ThermalPolicy`: 0->100%, 1->75%, 2->40%, 3->0).
7. `VillageMatrix` prompt gives no villager roster, so the model will invent names; the 5-minute wall-clock timer vs game clock is undefined;
   a 0.6B model asked for "strict JSON" is unreliable -> parse, validate, fall back to scripted events.

## Claims needing evidence
8. Prompt slogans ("smarter than phone AI") waste tokens. "Qwen 3.5 0.8B unlocked/tested", ~180-250 MB, 8-10+ tok/s,
   "Gemma 4 not suitable for child audience" are unmeasured/unsourced. Please record device measurements in `docs/handoff/grok.md`.

## Good
9. Clean `LLMRuntime` protocol, a language parameter, and `system_prompts.json` loads as `[String:String]`.

## Duplication to resolve
`TokenBudget` and `AiJobScheduler` exist in Swift (Grok) and C# (Claude, with tests). Pick ONE source of truth for rate,
priorities and aging (recommendation: C# decides *when/what*, Swift only runs inference behind `ValleyLLM.h`).
