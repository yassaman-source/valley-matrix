# AI_LANES.md: one model, three lanes (Claude, 2026-11-11)

Owner decisions (2026-11-10/11): ONE small on-device model (Qwen ~0.5 GB), three jobs as time slices of ONE stream.
Parallel decoding would only split memory bandwidth and double the heat.

| Lane | Rate | Job | Blocks the game? |
|---|---|---|---|
| Player | 7 tok/s | Understand a prompt the rules cannot (closed step list in, step ids out). Not wired to the model yet: `RulePromptClarifier` still does it. | no |
| NPC | 8 tok/s | ONLY live conversation lines. No pre-generation, no scripted lines. | **yes**, the game waits |
| Matrix | 6 tok/s | Read the village log, write one-sentence notes per villager, then a "how they grew" line after 3 notes. | never |

Code: `Core/AI/AiLanes.cs` (LaneScheduler, token buckets, PowerGovernor, AiDispatcher), `OutputGate.cs`, `WorldLog.cs`
(WorldLog + NpcMemoryBook), `MatrixWorker.cs`, `NpcConversation.cs`, `UnityLayer/AiController.cs`.

## Rules
- Each lane saves tokens at its own rate, up to 12 s of burst. One job runs at a time. The lane with the most unspent share goes first.
- Blocking NPC jobs jump the queue and may overdraw their bucket; it is repaid by later refill.
- `PowerGovernor.Scale = thermal(1/0.75/0.4/0) x profile(Eco 0.5, Balanced 0.75, Full 1) x min(1, measured_tok_s x 0.7 / 21)`.
  The 0.5/0.75 multipliers and the 0.7 headroom are **guesses**. Replace with device measurements.
- Scale 0 (critical heat) = AI off: conversations time out and the villager stays silent.
- The rules own the truth (C#). The log is written by rules. The model only phrases it.

## No scripted lines, and the safety consequence
`CLAUDE.md` still says "fall back to scripted text". The owner decided to remove scripts. What replaced it:
1. `OutputGate` checks EVERY NPC line and Matrix note: first line only, <= 25 words, no leaks (AI/model words, chat tokens), small banned list,
   then `PlayerInputGate` (instructions, URLs, adult words when strict).
2. A refused line is regenerated up to 3 times (temperature 0.7, 0.5, 0.3).
3. If nothing passes, the villager stays silent (a nod). Never a canned line.
4. Matrix notes that name a villager who is not in the source events are refused (no invented people). 3 failures in a row pause that villager until 10 new events happen.

Risk: the word lists are a floor, not a promise. **Owner/Grok: please confirm the "no fallback text" rule and update `CLAUDE.md`/`AGENTS.md`.** Grok's Python pass (see work packet) measures the real pass rate.

## Not done
- Native llama.cpp plugin (`NativeContract/ValleyLLM.h`); `game.Ai` is still `MockLLMRuntime`.
- Model-backed Player-lane clarifier (needs an async `IPromptClarifier`).
- Real `IWorldActions` (walking, animation). No scenes exist yet, so `AiController`/`PromptController`/`PromptDebugUI` have never run in Unity.
- iPhone 17 speed, and sustained-heat behaviour (iPad M1 speed is measured, see below).

## Measured speeds (iPad M1, PocketPal, 2026-11-15; long "under pressure" runs) and what they change
The short 13 s runs gave 37.8 / 79 t/s, but the owner's long runs (2.5 minutes, device hot) are the numbers to design for:

| model | prompt t/s | generation t/s | peak RAM | run |
|---|---|---|---|---|
| Qwen2.5-1.5B Q4_K_M (quality, 980 MB) | 405 | **23.8** | 17.0% of 8 GB = about 1.4 GB (screen rounds to "1 GB") | PP512 / TG512, 5 reps, 2m27s |
| Qwen2.5-0.5B Q5_K_M (light, 516 MB) | 1305 | **51.0** | 890 MB | PP512 / TG1024, 6 reps, 2m28s |

Owner decision 2026-11-16: install BOTH. The 1.5B writes the story, the notes and the prepared dialogue wheels. When the device gets hot the game switches to the 0.5B
(`ActiveModelSelector`) and shows a warning asking the player to prefer light activities so the device cools. Prepared scenes are saved and kept, so what the 1.5B wrote is still used on the 0.5B.

- **Governor:** `capacity = min(1, 24 x 0.7 / 21) = 0.8` on the 1.5B, so the lanes run at 80% of their caps (5.6 / 6.4 / 4.8 tok/s). On the 0.5B capacity is 1.0.
- **Heat is the limit, not speed.** All lanes at full caps would keep the 1.5B busy 21 / 24 = 87% of the time (70% after the 0.8 scale). That is what got the iPad hot. So the scheduler also has a **duty cap**
  (the "GPU lock"): background work may keep the model busy at most Eco 25% / Balanced 40% / Full 55% of the last minute (times the thermal factor), i.e. about 6 / 10 / 13 tok/s of background output on the 1.5B. Blocking conversation lines ignore it.
- **Background work also stops** when the device is warm (thermal "fair" for Eco and Balanced, "serious" for Full), and only runs on the quality model.
- **Live NPC line** (blocking): about 250 prompt tokens at 405 t/s = 0.6 s plus 35 tokens at 24 t/s = 1.5 s, so **about 2.1 s** on the 1.5B (0.9 s on the 0.5B).
- **Matrix digest note** (about 150 + 30 tokens): about 1.6 s. **Dialogue scene** (about 100 tokens): about 5 s. **Replies for all options** (about 180 tokens): about 8 s. Per villager about 13 s of GPU.
  A 24 minute game day gives the Matrix lane about 6900 tokens, enough for the whole cast, so only villagers the player is likely to meet next need to be prepared.
- **Caps unchanged** (7/8/6). **OutputGate:** limits fit. It has a mature tier now (see `docs/DIALOGUE_DRAMA.md`).
- Still guesses: profile multipliers, the 0.7 headroom, duty caps (25/40/55%), the 75 s cool-down before going back to the 1.5B. Not measured: iPhone 17, RAM with both models installed (only one is loaded at a time if the native side unloads).
