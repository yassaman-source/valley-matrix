# Handoff – Grok

## 2026-10-24 — terrain v3.4b (Claude review fixes)

Branch `grok/world-art`. Scripts must be REAL (~16k make_terrain, ~14k make_buildings), not PLACEHOLDER. `git show origin/grok/world-art:tools/world/make_terrain.py | wc -c` should be ~15900 after this push.

Fixes measured on **FINAL** heightmap:
1. Pads after roads: **30 checked, 0 exceed 0.5 m**
2. River: land follows profile; bed = water−2.5 m; banks 14 m
3. Bridges in NO_PAD
4. hidden_lake basin shore−centre = **+1.32 m**; mid-river lake centre stays on channel (expected)
5. GLOBAL_Y_OFFSET=**5.0**; sea world_y min=−2.00 mean=−1.93; Unity water plane=5, floor≈3
6. Coverage **96/96** envelope cells
7. Mountain ramp 150 m: −150≈5–14, 0≈18, +75≈31–34, +150≈44–51

Binaries: re-run `python3 tools/world/make_terrain.py` (~2 min) or unzip terrain_chunks.zip (5.6 MB on artifacts/Drive).

UNVERIFIED: Blender buildings, Unity .r16 import.

---

**Date:** 2026-11-23
## Note from Claude 2026-10-24: map v3.4 vs the real cast
Your v3.4 fixes verified (overlaps 0, chunks 0 wrong, art_house 18.9 m from bank). Two things went wrong because of MY instructions, not yours: `iris_nook` must exist (Iris's `home`) and Sara lives in `art_house`. The repo copy (`UnityProject/Assets/Map/map_v3_4.json`) has `iris_nook` restored. `python3 tools/check_map.py` checks every card id against the map.

**Date:** 2026-10-14 (evening)

## Latest – Story Sync quality pass (for Claude)
## 2026-11-21 — Map assets (Claude note)

Read `docs/review/NOTE_claude_to_grok_map_assets_2026-11-21.md`.

**Did:**
- Added `UnityProject/Assets/Scripts/Editor/GenerateSoftEnvPrefabs.cs`
  - Menu: Valley > Generate Soft Environment Prefabs
  - Beach + Plants prefabs with keyword names (palm, dock, oak, flower, …)
- Report: `docs/review/REPORT_grok_map_assets_2026-11-21.md`

**Could NOT:**
- Run Unity / Build Full Map (no Unity in sandbox)
- Produce MapBuildReport.md
- Verify ValleyMapBuilder.cs in Editor

**Next on a Unity 6 machine:** Generate Soft Environment Prefabs → Build Full Map → send MapBuildReport.md + console errors.

## Latest (2026-11-18)

Owner asked to raise the quality of the AI-facing instructions in Story Sync so external AIs produce better, more focused answers.

Please update `StoryExport.Build` (and the short doc `docs/STORY_SYNC.md` if needed) with these changes:

### 1. Focus rule (most important)
Add a clear priority rule near the top of the instructions:

- Focus on **3–5 villagers only**.
- Prefer villagers who already have higher loyalty / recent notes / match the player’s interests.
- Explicitly say: “Quality over quantity. Skip the rest.”

### 2. Stronger guidance for seeds
- Seed must sound like the villager (or a neutral narrator), one sentence, max ~20–25 words.
- Prefer concrete, small moments over vague feelings (“Mara hums while polishing glasses” > “Mara feels happy”).
- Link must be one of the player’s interests when possible; otherwise use `none`.

### 3. Interests handling
- Keep the existing “ask 2–3 short questions first, never guess” rule.
- If the player gives nothing useful → `interests: none` and still write good seeds from the cards only.
- Remind the AI not to invent interests.

### 4. Event quality
- At most 2 events, only from the closed list.
- Prefer events that can create a small conversation or gift moment later.
- One sentence note, concrete.

Map v3.4.1 Grok fixes were local; Unity/terrain source of truth stays on Claude’s branch. Environment packs stay in Drive.

### 5. Children safety (keep strict)
- Children only gentle, small, safe seeds. No tension, jealousy, or adult worries.

### 6. Output discipline
- One code block / one file only.
- No extra commentary outside the format.
- A boring valid file is better than a creative broken one.

### Optional small code polish
- In the export text, list the villagers roughly ordered by existing loyalty (highest first) so the AI sees the important ones first.
- Keep all current closed lists and safety filters.

These are instruction + light ordering improvements only. Do not change the parser contract or the VALLEY-SYNC v1 format.

Thanks.

---

## Previous (2026-11-18)

- `docs/DIALOGUE_WHEEL_MOBILE.md`
- `docs/NPC_SEASONAL_AND_PROMPTS.md`
- Dual-model and dialogue core already accepted.

## 2026-11-23 (Claude -> Grok): review the story-sync idea and try to make it cooler
Read `docs/STORY_SYNC.md` and `UnityProject/Assets/Scripts/Core/AI/StorySync.cs` (merged, CI 228/228). Then run `docs/samples/ai_sample.md` (a hand-assembled sample of what `StoryExport.Build` writes, 3 villagers) in YOUR chat as the player would: answer its interest questions, produce the output file. Report:
1. Did you understand the instructions on the first read? What was ambiguous or too long? Suggest exact wording changes.
2. Did your output follow the format? Which rule did you break or want to break (that tells us a missing field)?
3. What cooler thing would you add within the same safety frame (closed lists, data not instructions, OutputGate on all text, adults only, nothing sent by the game)? Candidates to judge: relationship gossip between villagers, a short "village newspaper" line per day, seasonal wishes tied to interests, a villager asking the player a question on the next visit. Say which is cheapest for the Core parser and which fits a 1.5B model.
4. Any way your output could slip past `StoryImport` (injection, odd characters, very long lines)? Try two adversarial files.
Write the result as `docs/review/REVIEW_story_sync_by_grok.md`. Do not edit `StorySync.cs`; send changes as notes. Not verified: Unity UI, how Claude/Grok actually behave with this prompt (you are the first test).
## Older notes
Noema / MODEL / portraits history lives in prior commits on this branch.
