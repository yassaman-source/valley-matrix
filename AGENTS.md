# AGENTS.md — Valley Matrix

Start with `CLAUDE.md` and `docs/UNITY_PORT.md`. Short version:

- The product is an **original Unity game** (URP, Metal, iOS). Never copy code, data or assets from any existing game.
- Game rules = deterministic C#. LLM output only proposes; validate it (schemas in `ai_schemas/`) before it touches game state.
- Safe parenting consequences only (`docs/UNITY_PORT.md` section 5).
- No game-disc data, no secrets, no model weights in git. Non-commercial hobby project.

## Ownership

| Area | Owner |
|---|---|
| Orchestration, priorities, decisions log | Gemini (conductor) |
| Unity core: `UnityProject/` (Core, Farm, Calendar, Items, Save, Autopilot, UI, AIBridge), `docs/UNITY_PORT.md`, `docs/UI_TOUCH.md` | Claude |
| Noema AI: the thin native iOS plugin implementing `UnityProject/NativeContract/ValleyLLM.h` (`docs/WORK_PACKET_GROK_native_llm.md`), model choice/measurements (`docs/MODEL.md`), prompts. The Swift logic in `ai/NoemaEngine/` is reference only (see `docs/ADR_001_ARCHITECTURE.md`) | Grok |
| Original art/asset pipeline | to be decided |

Cross-folder edits: leave a note in `docs/handoff/<owner>.md` or a file in `docs/review/`; don't silently rewrite someone else's files.

## Architecture is decided
Read `docs/ADR_001_ARCHITECTURE.md`: game logic stays pure C#; only the model plugin is native; nothing is converted to Swift. CI (`core-tests`) must stay green for any C# change.

## Attribution (every commit may share the same git author)

Because all agents may push through one account, git history can't tell who did what. So:
- Start every commit message with a prefix: `[claude]`, `[grok]` or `[gemini]`.
- Add one row to `docs/LOG.md` per session (date | agent | what | where | verified?).
- Update `docs/handoff/<agent>.md` at session end (changes, unverified claims, next step).
- Mark anything you didn't compile/run as unverified.

## Handoff

See `docs/handoff/`. Reviews between agents: `docs/review/`.

Clean-room rule and minimal slice: `docs/CLEAN_ROOM_REFERENCE.md`. Ready-to-paste prompt for another AI: `docs/PROMPT_FOR_GROK.md`.

## Open work packet (2026-10-18)
- Grok: `docs/WORK_PACKET_GROK_new_cast.md` (new 18-character cast, old ids to replace, proposed house placement on the map).
