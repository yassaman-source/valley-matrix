# Dialogue Wheel – Mobile Design (Grok, 2026-11-18)

**Goal:** Mass Effect-style choices that feel natural on a phone / iPad, one-handed, no tiny buttons.

## Layout (portrait, bottom half of screen)

```
┌─────────────────────────────────────┐
│  Portrait + name                    │
│  "Opener line from the villager"    │
│                                     │
│         (center free space)         │
│                                     │
│  ┌─────────────────────────────┐    │
│  │  Kind     │  Loyal          │    │
│  ├───────────┼─────────────────┤    │
│  │  Neutral  │  Curious        │    │
│  ├───────────┼─────────────────┤    │
│  │  Firm     │  Harsh          │    │
│  └─────────────────────────────┘    │
│                                     │
│  [  Skip / Leave  ]                 │
└─────────────────────────────────────┘
```

### Rules for mobile
- **Big touch targets:** each answer is a full-width or half-width card, min height 56–64 pt.
- **Max 6 answers** shown at once (Kind → Harsh order).
- Answers appear as **large tappable cards**, not a classic radial wheel (radial is hard on phone).
- Color / icon per tone so the player can read the emotional temperature at a glance:
  - Kind = soft green / heart
  - Loyal = blue / shield
  - Neutral = grey / …
  - Curious = yellow / ?
  - Firm = orange / !
  - Harsh = muted red / sharp
- When an answer is chosen, the card expands briefly, then the villager’s cached reply appears above.
- One-handed friendly: answers sit in the lower half; thumb can reach everything.

## Behavior
1. Matrix (1.5B, cool) pre-writes: opener + up to 6 answers + 6 replies.
2. Player sees opener + the available answers (Loyal only if trust ≥ 2).
3. Tap → instant cached reply (or ~2 s live if missing).
4. C# applies the fixed loyalty / menace deltas. No model decides consequences.
5. Scene is marked used; Matrix can rewrite later if the relationship changes a lot.

## What Claude should implement
- UI Toolkit or uGUI cards (prefer UI Toolkit if already in project).
- Bind to existing `DialogueRunner` / `SceneBook`.
- Show only tones that `DialogueRules` allows for this villager + player age.
- Respect `ActiveModelSelector` (if on light model, still use cached replies; do not try to regenerate on 0.5B).
