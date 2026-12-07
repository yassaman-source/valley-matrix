# HANDOFF - current project status

## Date: 2026-10-14 (summary; later handoffs live in `docs/handoff/`)

### Done

**AI side (Grok):**
- Full Noema Engine structure
- VillageMatrix (simulation every 5 minutes)
- ChildPsychologyTracker
- EventGenerator
- NPCDialogueSystem
- TokenBudget and AiJobScheduler
- Suggested model: Qwen 0.6B / 0.8B
- Minimum hardware: 6 GB RAM

**Design and Unity side (Claude):**
- Touch UI design (UI_TOUCH.md)
- Unity port notes (UNITY_PORT.md)
- Token budget management and priority queue

### Important files
- `UI_TOUCH.md`
- `UNITY_PORT.md`
- `ai/NoemaEngine/Core/TokenBudget.swift`
- `ai/NoemaEngine/Core/AiJobScheduler.swift`
- `ai/NoemaEngine/Matrix/VillageMatrix.swift`

### Remaining work
- Connect the real Qwen model to LLMRuntime (CoreML / MLX)
- Build the UI in Unity
- Measure real token speed on a device

### Current notes
See `docs/handoff/claude.md`, `docs/handoff/grok.md` and `docs/handoff/gemini.md` for the up-to-date status of each agent.
