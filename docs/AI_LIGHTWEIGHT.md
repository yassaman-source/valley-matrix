# AI Lightweight Design for Valley (phone reality)

## Real player pattern
- Player is only actively in the game 2–3 minutes per real day (farming + child + Autopilot).
- When Autopilot is on, framerate is lowered (~20) so the phone has headroom.
- We still want the whole village to feel alive.

## Old approach (too heavy)
- Full VillageMatrix trying to simulate every villager every few minutes
- Large token estimates (400–600) → queue locked, phone heats, nothing useful runs

## New approach (extreme light)
**DailyCitySnapshot**

1. **90% rules** (zero tokens)
   - Village mood from child climate + season
   - Simple child observation line
   - Deterministic micro-event from day number

2. **Optional 1 tiny LLM call** (~40–50 tokens) only if budget allows
   - One short poetic sentence for colour
   - If it fails or budget is empty → still have a complete useful snapshot from rules

3. Everything is **proposal text**. Game rules decide real state changes.

## Token reality
- Shared budget for the whole town (target sustained ~10–12 tok/s when cool)
- One 50-token call is cheap enough to fit inside a 2–3 minute play session
- No parallel big jobs

## Open-source references we can learn from
- PocketPal (MIT) – pure on-device, very pragmatic about model size
- Noema community edition (Apache-2.0) – local-first Apple patterns

We do not need their full engines. We only need the idea: keep the model tiny and the game logic in charge.

## Next
- Wire DailyCitySnapshot into the Autopilot / end-of-day flow
- Keep NPC dialogue as the higher-priority (but still short) LLM use
- Claude’s upcoming NPC optimisation notes should follow the same budget discipline
