# DEVICE_BUDGET.md - tokens, RAM and graphics for iPad and iPhone 17 (Claude, 2026-11-07)

**Status:** estimated calculation. No number has been measured on a real device. The "Measurement" section below says what to measure where.
Basis: `docs/TOWN_SIMULATION_BUDGET.md`, `docs/PROMPTS_AND_CAPACITY.md`, `docs/MODEL.md` (Qwen2.5-0.5B Q4_K_M, about 491 MB).

## Update 2026-11-16: real iPad M1 numbers under load (PocketPal, Metal, 2.5-minute run)

This section replaces the "three hypothetical scenarios" of section 2 for iPad. A short 13-second run gave 37.8 and 79; the design number is this long run. iPhone 17 has not been measured yet.

| Model | Size | prompt t/s | generation t/s | peak RAM |
|---|---|---|---|---|
| **Qwen2.5-1.5B Q4_K_M (quality, when cool)** | 980 MB | 405 | **23.8** | 17% of 8 GB, about 1.4 GB |
| **Qwen2.5-0.5B Q5_K_M (light, when hot)** | 516 MB | 1305 | **51.0** | 890 MB |

- Project owner decision: install both models. The 1.5B builds game jobs, notes and the dialogue wheel. When the phone gets hot, `ActiveModelSelector` switches to the 0.5B and shows a warning asking the player to do light activities so the phone can cool down. Prepared scenes are stored and are still used after the switch.
- One NPC line takes about **2.1 seconds** on the 1.5B (0.6 + 1.5) and about 0.9 seconds on the 0.5B.
- The main problem is heat: if all three roles use their whole share, the 1.5B is busy about 87% of the time. So a "GPU lock" was added (cap on busy time in the last minute: Eco 25%, Balanced 40%, Full 55%) plus pausing background work when hot. These percentages are guesses.
- The RAM in these tests was measured with a context of 12288; the game uses 2048 to 4096. RAM with both models installed has not been measured yet.
- Still needed: iPhone 17.

## 1. What the three "engines" really are

| Role | Job | Needs a model? |
|---|---|---|
| NPC / Matrix | residents talking, town summary | yes (words only; decisions are made by C# rules) |
| Player avatar | running prompts (chores) + avatar talking | chores no (rules), **talking yes** |
| Clarifier | understanding the player's text | not now (`RulePromptClarifier`); a model only for languages the rules do not know |

So in practice it is **1 model engine + 3 roles**, not 3 models. One set of model weights in RAM, three roles with separate prefix and context (KV cache), one queue.
(llama.cpp: one shared `llama_model` and several `llama_context`s.)

## 2. Cost of one spoken line (estimate)

One line: prompt (prefill) + reply (generation). Cold = first time with this character, warm = cached prefix.
Cold: P=250 tokens, G=50. Warm: P=40, G=50. (Total: shared prefix 56 + card 97-132 + memory/today's state 40-80 + player's words ~20.)

Three scenarios for device speed (**hypothetical**, the columns must be measured):

| | generation | prefill | cold line | warm line | first word (cold) |
|---|---|---|---|---|---|
| pessimistic | 12 tok/s | 100 tok/s | 6.7 s | 4.6 s | 2.5 s |
| likely | 30 | 300 | 2.5 s | 1.8 s | 0.8 s |
| good | 60 | 600 | 1.3 s | 0.9 s | 0.4 s |

Non-English text: the Qwen tokenizer probably needs **about 2x** more tokens for non-Latin scripts than for English (estimate, must be counted). So a reply cap of 60 tokens and "one short sentence" is mandatory for every non-Latin language.

**Result:** minimum acceptable is about 15 tok/s, target about 30 tok/s for *one* foreground stream.

## 3. Getting a character "ready" before the meeting

- The character card is fixed (data). "Getting ready" means building one status line of <= 60 tokens from rules: mood, relationship, today's event. **0 generated tokens.**
- Preparation cost = one prefill of about 250 tokens, only for each new character per session. About 0.8 s in the likely scenario.
- **Pre-warming:** when the player (or avatar) starts walking toward an NPC (2-5 seconds before the meeting), start the prefill. The player feels nothing. Cap: 3 warm characters at the same time (the earlier rule).
- After the meeting, store memory with rule-based tags (0 tokens); an optional model summary of ~40 tokens in the background.

## 4. Total load of one game day (24 real minutes at 1 second = 1 minute)

| Job | prefill | generation |
|---|---|---|
| 4 NPC exchanges (3 cold + 1 warm) | 790 | 200 |
| 4 avatar lines | 240 | 200 |
| Model clarifier (3 times, only when the rules did not understand) | 450 | 36 |
| DailyCitySnapshot | 150 | 50 |
| Night line bank (6 lines) | 600 | 300 |
| **Total** | **2230** | **786** |

Compute time: pessimistic 88 s, likely 34 s, good 17 s, i.e. 1.2% to 6% of the day. Average load: **about 0.6 tokens/second generation and 1.5 prefill**.
So the three roles do not add up: they are never needed at the same time. The required speed is set by "how long the player waits for one line", not by the sum of the roles.

## 5. RAM

| Item | one shared model | three separate copies |
|---|---|---|
| 0.5B Q4_K_M weights | 491 MB | 1.47 GB |
| KV (about 12 KB/token; 3 NPCs x 512 + avatar 512 + clarifier 256) | about 27 MB | about 27 MB |
| Compute buffers (assumed) | 100-200 MB | 3 x (100-200) |
| **Total** | **about 0.7 GB** | **about 2 GB** |

- Read the RAM ceiling of an iOS app from the device itself: `os_proc_available_memory()`. Do not hard-code a guessed number. (There is also the "Increased Memory Limit" entitlement.)
- **Model choice in Settings:** only show models where `weights x 1.25 + KV <= 60% of os_proc_available_memory()`. With one shared model, the 1.5B model (~1 GB) is feasible; with three copies it is not.
- The current `AiJobScheduler` + `TokenBudget` already follow this pattern: a single queue. Priority: the NPC line the player is waiting for > avatar line > clarifier > snapshot/bank. Background work stops when `thermalState >= fair` (`ThermalPolicy`).

## 6. Graphics (starting target, not measured)

The GPU and the model share heat and RAM, so the graphics must be deliberately light:
- Mobile URP, **30 fps cap** (20 fps in Matrix mode, the same `AutopilotController`), render scale 0.7-0.8.
- Low-poly style with baked lighting. No live shadows (blob shadows), no heavy post-processing.
- <= ~150k triangles in view, <= ~150 draw calls, textures <= 1024 compressed (ASTC), characters <= ~4k triangles, at most ~6 animated characters at once.
- Must be tested on device: inference on Metal (competes with rendering) or CPU only (2 performance cores); how much each one hurts fps and temperature.

## 7. Language: "language-independent interface"

- The rule-based clarifier currently only knows English. For other languages the model must pick from the **closed step list** (`PromptStepGrammar`), and the 0.5B model is weak in low-resource languages (untested). If it does not understand: 3 pre-translated suggestions for ~10 widely used languages, not free generation.
- Showing text for each line (for example CJK or Thai) needs a fallback font; a full CJK font increases app size. Prefer the iOS system font.
- Input: the iOS keyboard and dictation support any language.

## 8. Measurement (Grok's Python work and on-device work)

**Grok (Python, on a laptop/server, independent of device speed):**
1. Count tokens of 20 identical sentences in English, Turkish, Spanish, Chinese and other languages with the Qwen2.5 tokenizer -> inflation factor per language.
2. Accuracy of choosing from the closed step list: 50 sentences x 6 languages, Qwen2.5-0.5B vs 1.5B (llama-cpp-python). Which languages are acceptable?
3. Quality of one NPC sentence with the current cards (readable? safe? under 25 words?).

**On iPhone 17 and iPad (only a real device can answer):**
1. Generation tok/s (128 tokens), prefill tok/s (250-token prompt), time to first token cold and warm.
2. `os_proc_available_memory()` before and after loading the model; peak RAM.
3. `thermalState` every 30 seconds during 10 minutes of continuous generation.
4. fps of a simple scene with and without the model, Metal vs CPU.
After these, replace the pessimistic/likely/good columns above with real numbers and tune `maxLiveLinesPerDay` from them (the same earlier suggestion).

## 9. Big release obstacle

Publishing to the App Store needs Xcode (macOS), and the project owner only has an iPad. Options: GitHub Actions with a Mac runner + Unity (GameCI), Xcode Cloud, or renting a cloud Mac. An Apple Developer account is also required. Either put the 491 MB model inside the app or download it after install with Background Assets / On-Demand Resources. This must be settled before anything else because it decides when testing on iPhone is possible at all.
