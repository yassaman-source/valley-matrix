# CLAUDE.md — start here (Valley AI)

Non-commercial hobby project. One repo for all AIs (Claude, Grok, Gemini).

Read in this order:
1. `AGENTS.md` — who owns what, commit prefixes, rules.
2. `docs/UNITY_PORT.md` — the plan: an original Unity game.
3. `docs/LOG.md` — append-only table of who did what, and whether it was verified.
4. `docs/handoff/<agent>.md` — latest notes from each agent. `docs/review/` — cross-reviews.

Rules that matter:
- Unity game = `UnityProject/` (C# 9, pure-C# core in `Valley.Core`). **Verified (2026-10-15, GitHub Actions `core-tests`): the pure-C# core in `Assets/Scripts/Core` compiles with dotnet net8/LangVersion 9 and 47/47 EditMode tests pass.** NOT verified: anything in `UnityLayer/` (needs Unity), any Swift in `ai/`, on-device speed/memory. CI runs on every push; check it before trusting a change.
- Game rules are deterministic C#. LLM output is a proposal: pick from closed lists, validate, fall back to scripted text. Safe parenting consequences only.
- Everything in the game must be original: never copy code, data, art or audio from any existing game. (An earlier reference-only PS1 recompilation track was removed from this release.)
- `ai/` is Grok's Swift (Noema Engine). Don't overwrite it; send changes via a note or review. Read `docs/review/REVIEW_grok_ai_code_by_claude.md` first.
- No disc data, secrets, tokens, or model weights in git. Revoke any token pasted into chat.
- After every session: update `docs/LOG.md` (new row) and `docs/handoff/<you>.md`.
