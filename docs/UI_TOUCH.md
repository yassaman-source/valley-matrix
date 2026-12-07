# UI_TOUCH.md - prompt-driven interface (final version)

**Status:** final design - replaces the traditional interface
**Main reference:** `docs/PROMPT_SYSTEM.md`

---

## Philosophy

The traditional graphical UI (stick, toolbar, large action button) is removed.
The player only writes prompts. The game carries them out by itself.
Animations stay complete.

---

## UI elements (minimum possible)

| Element | Place | Description |
|------|-----|--------|
| Prompt list | top or side | Status: Draft / Queued / Active / Done |
| Text box | bottom of the screen | free text |
| Three suggestions | under the box | only when the command is ambiguous |
| Pause / resume button | corner | controls whether the current prompt is running |
| Event ticker | optional | summary of work in progress |

There is no virtual stick, traditional hotbar or large action button.

---

## Player flow

1. From the pause menu the player writes or edits a new prompt.
2. Only **one** prompt can be Active.
3. The game works on the Active prompt (automatic farming + movement + interaction).
4. In the background the player refines the next prompts and queues them.
5. The AI clarifier resolves ambiguity before the next prompt becomes active.

---

## Farm and everyday chores

- Planting, tending, harvesting: fully automatic on the active prompt.
- Cooking and simple chores: no exact inventory needed. Ordering from the supermarket is possible.
- A courier (male NPC, 7-to-3 shift) delivers orders.

---

## Special things

- Pretty gifts and special items are only found by exploring the forest and nature walks.
- The sense of exploration is kept.

---

## Matrix and story

- Prompts change the town, the characters and the story.
- Every player has a unique story (personality fingerprint).
- VillageMatrix stays active.

---

## Lightness limits

- The AI only interprets + suggests + tracks status.
- No complex physics.
- TokenBudget and a lightweight model are kept.

---

## iPad test build (2026-11-07)

`UnityLayer/PromptController.cs` + `PromptDebugUI.cs`: put both on the same GameObject that has `GameBootstrap` and press Play. No prefab or scene is needed (IMGUI).
Prompt list, one text box, Send, Pause/Resume, edit, up/down, cancel and 3 suggestions for ambiguous text.

## What is still missing (Claude's opinion)

1. **Result feedback.** When everything is automatic, the player must see "what happened". Every finished prompt needs one result line ("the cake was baked, Jasmine is happy"). Right now there is only a technical `LastNote`.
2. **The child's state is not visible.** Without a menu the player does not know how the child is doing. We need an always-visible cue (face/bubble next to the child, not a number). The "child first" rule prevents the worst case, but the player must understand why.
3. **Typing is hard for a child.** Tappable suggestions (chips) for common jobs, a "same as yesterday" button, and relying on iPad keyboard dictation (microphone). Without this, the player's laziness hits the same typing wall.
4. **Clock and money.** The game clock and Gold currently exist only in the test UI. A supermarket order without Gold has no economic meaning (decision open).
5. **Emergency stop and replacement.** "Stop" and "Edit and retry" exist, but "replace the current prompt with this one" (immediate prioritization) does not.
6. **Input and children.** Everything goes through `PlayerInputGate` and strict mode is on, but the player's age is not yet wired to `AgeGate`.
7. **Sense of presence.** We promised "pretty gift = real exploration". Until a real `IWorldActions` exists, this is only a timer.

---

**The prompt core is implemented; the test UI is ready. The final UI remains.**
