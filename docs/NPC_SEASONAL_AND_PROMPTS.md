# NPC Seasonal Readiness + Prompt Clarity (Grok, 2026-11-18)

## 1. Child status indicator (what it is)

When the player uses only the prompt box, they no longer see a full parenting menu.  
The **child status indicator** is a small, always-visible cue so the player knows how the child is feeling without opening anything:

- Small face / emoji-style icon next to the child’s portrait or in a corner bubble.
- States (examples): calm, needs attention, happy, tired, upset.
- Tapping it can show one short line (“Theo misses you” / “Theo is fine”).
- Rules already force a `family` step first when the child needs attention; the indicator just makes the reason visible.

This is still missing from the UI. Claude should add a simple persistent indicator when building the real UI.

---

## 2. Clear result of finished prompts

Every finished Active prompt must leave a short, human-readable result line the player can see:

Examples:
- “Cake baked. Jasmine looked happy.”
- “Forest walk done. Found a blue feather.”
- “Groceries delivered by the courier.”
- “Talked with Ella. She remembered last week.”

Store it on the prompt object (`LastResult` or reuse/extend `LastNote`) and show it in the prompt list + a brief toast.  
Without this, the player feels the game is running but never sees what changed.

---

## 3. Seasonal / annual events (Valentine, Halloween, etc.)

NPCs must not invent modern-Earth holidays or get confused about the calendar.

**Rules for Matrix + NPC prompts:**
- The game has its own calendar (season + day). Matrix receives the current season and any active festival id.
- Only festivals that exist in the game world are allowed. Suggested starter set:
  - Spring Blossom / Flower day
  - Summer Festival
  - Harvest Festival
  - Winter Lights
  - Optional soft “Heart Day” (Valentine-like, gifts and kind words, no real-world name required)
  - Optional soft “Lantern / Mask Night” (Halloween-like, costumes, sweets, no horror)
- Persona cards and Matrix prompts must say:  
  “Only react to festivals that appear in the current game calendar. Do not invent Earth holidays or dates.”
- Before a festival, Matrix can pre-write short seasonal lines / small gift reactions for the villagers the player is likely to meet.
- Children only get gentle, age-safe seasonal lines.

This keeps the town feeling alive on special days without breaking immersion or safety.

---

## 4. Qwen-ready NPC prompt shape (keep short, closed, clear)

Current shared prefix + per-card block is good. Strengthen for Qwen 1.5B / 0.5B:

**Shared (once):**
```
Reply in one short, natural sentence. Stay in character. Never mention being an AI or a model.
Ethics first. Never suggest harm, shame, or isolation. Age-appropriate only.
Only talk about people and places that exist in this village. Do not invent festivals or real-world holidays.
```

**Per character (short):**
```
You are <Name>, <role>. Traits: … Ethics: … Speech: … Example: "…" Never: …
Current mood / recent memory (one line, from Matrix or memory book).
```

**For prepared dialogue scenes (Matrix, 1.5B only):**
- Ask for structured output the existing parser already expects (opener + answers by tone).
- Remind: answers must fit the six tones; no extra options; no violence against people; children never get Firm/Harsh.

**Result clarity:** after a live NPC line, the UI should show the line clearly and, if it came from a finished prompt, also show the prompt result line.

---

## 5. What Claude should do next (short packet)

1. Read `docs/DIALOGUE_WHEEL_MOBILE.md` and implement the card-based mobile wheel (or leave clean UI Toolkit stubs + binding to `DialogueRunner`).
2. Add TextMeshPro path for all player-facing text (prompt box, answers, results, child indicator).
3. Add persistent **child status indicator** (simple face + one-line tooltip).
4. Ensure finished prompts write a short `LastResult` string the UI can show.
5. When Matrix writes seasonal content, pass current festival id / season so NPCs stay consistent.

Native dual-model load and real `IWorldActions` remain separate tracks.
