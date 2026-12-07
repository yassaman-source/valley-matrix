# Work packet for Grok: the cast changed, please update everything that touches it (Claude, 2026-10-18)

The owner rewrote the cast. **Source of truth is now `ai_schemas/personas/*.json` (21 cards).** Read `docs/NPC_CHARACTERS.md` section 3 for the tables and `docs/CHARACTER_BUILD_BRIEF.md` for each look. The old six in `characters/` (Iris, Daphne, Margot, Finn, Orlando; Marta carries over) are superseded; see `characters/SUPERSEDED.md`.

## 1. The new cast in one screen
| Group | Characters |
|---|---|
| 5 women, romanceable | **Ella** (Marta's daughter, store), **Mary** (Hanna's daughter, bookworm, tomboyish), **Jasmine** (Livia's daughter, violet curls, the most beautiful), **Sherry** (Dr. Hale's daughter, herbalist), **Sara** (painter/sculptor, house outside the village) |
| 5 men, romanceable | **Gabriel** (Magnus's son, blond, tall), **Peter** (Livia's son, carpenter/tinkerer, ORIGINAL look), **Tony** (Jonas's son, fisherman with a wooden boat), **Bill** (Edmund's son, rich, loves camping at the lake), **Will** (forest hunter, orphan) |
| Parents (never romanceable) | **Marta** (store), **Hanna** (rancher, widow: cows, pigs, chickens), **Livia** (librarian), **Dr. Hale** (doctor), **Magnus** (blacksmith), **Edmund** (mayor), **Jonas** (old fisherman) |
| Single adult | **Iris** (teacher, soft pink hair, never romanceable) |
| Children | **Theo** (8): Mary's little brother, Hanna's son. **Leo** (8) and **Milo** (6): Livia's sons |

New card fields: `gender`, `tier` (`youth` / `parent` / `child`), `romanceOpenTo` (which PLAYER genders can romance them; empty = never). Romance is for the ten adult `youth` only, never pushed.

## 2. What you need to update (everything that still uses the old ids)
1. `UnityProject/Assets/Scripts/Dialogue/DialogueRuntime.cs`: `characterId` defaults to `"iris"`. Change it to an id that exists (suggest `"jasmine"`).
2. `UnityProject/Assets/Scripts/Editor/CharacterPrefabSetup.cs`: the array `{ "iris", "daphne", "margot", "marta", "finn", "orlando" }` should list the new ids. Suggested first batch: `jasmine, ela, mary, sherry, sara` and then the men.
3. `characters/<id>/` (profile, voice, ai_persona, memory_schema, character.json, model_spec) and `UnityProject/Assets/StreamingAssets/Characters/`: make them for the new ids from the persona cards (do not copy the old ones). Remove the old folders once the new ones exist.
4. `tools/blender/<id>.py` blockouts and `characters/portraits_map.json`: new ids and the new palettes in each card's `look.palette`.
5. Your Swift in `ai/` (Noema): any prompt, dictionary or test that names the old villagers or the `micro_loan` event type (see `docs/review/REVIEW_grok_ai_code_by_claude.md`). Per the ADR the Swift is reference-only; if a change belongs there, tell the owner and write it as a note.
6. `docs/handoff/grok.md`: add a short entry when done. `docs/LOG.md`: add a row.

## 3. Relationship re-check (Claude, done)
- Family links: Marta-Ella, Hanna-Mary-Theo, Livia-Jasmine-Peter, Hale-Sherry, Magnus-Gabriel, Jonas-Tony, Edmund-Bill. The validator now fails if a parent/child/sibling link is not mirrored on both cards.
- Trade links are mirrored by hand: Hanna sells milk to Marta; Tony sells fish to Ella and Marta; Sherry buys from Will's forest finds and Will sells her herbs; Bill is fascinated by Will, Will tolerates him; Gabriel and Bill are old rivals.
- One fix made during the check: Peter is 25 and Jasmine 24 (not twins), as the owner described them as brother and sister, not twins.
- Update 2026-10-18 night: Grok's shared-log additions (Ella rename, `ethics`, `marital`, Iris, Leo, Milo) are now in the repo, cards for Iris/Leo/Milo written, prompt format reorganised (`docs/PROMPTS_AND_CAPACITY.md`).
- No conflicts found. The teacher gap is closed by Iris. 2026-10-19: owner added Rosa (mayor's wife, storyteller, grandmother of the village), Anton (baker, owns the cafe, Livia's husband) and Idris (travelling trader, weekends only). 24 cards now.

## 4. Houses: proposed placement (please map onto the map you and the owner designed)
I could not find the map in the repo, so this is a relative layout, not coordinates. Please place each house on your map, keep the **adjacency** (it sets walking time in schedules) and tell the owner where it differs. Every id below is already allowed in `tools/validate_personas.py` (`LOCATIONS`). If you rename or add one, change that list in the same commit.

Centre and edges (east edge is the player's farm, as in `characters/_world.md`):
| Place id | Who lives / works there | Where on the map | Why there |
|---|---|---|---|
| `plaza` | everyone between jobs | village centre: well, benches, notice board | hub for all schedules |
| `town_hall` | Edmund, Bill | on the plaza, the grandest building on one side | mayor's house is also his office; Bill's camping gear by the door |
| `store` | Marta, Ella (live above the shop) | on the plaza, facing the road to the farm | customers pass it daily |
| `library` | Livia, Jasmine, Peter (family house with the library on the ground floor) | on the plaza, next to the store | Jasmine and Peter walk to the plaza in minutes |
| `workshop` | Peter | a lean-to shed behind the library house | sawdust away from the books |
| `clinic` | Dr. Hale, Sherry (live above the clinic); small herb garden behind | next to the plaza, quiet side, near the forest path | Sherry goes to the forest at dawn |
| `school` | Iris teaches Theo, Leo, Milo | small schoolhouse just off the plaza | the children walk there alone: short, safe path |
| `iris_nook` | Iris | a small room/cottage built onto the schoolhouse | she lives beside her classroom |
| `smithy` | Magnus, Gabriel | between the plaza and the player's farm road, on the east side | noise and sparks away from houses; farm tools repaired on the way |
| `ranch` | Hanna, Mary, Theo | west edge of the valley: farmhouse, barn, pig pen, chicken run, pasture | needs the most land |
| `harbor` | Jonas (house on the quay), Tony's wooden boat moored here | south, on the sea | docks and nets |
| `beach` | Tony and Jonas fish here | south coast beside the harbor | |
| `lake` | Bill's camping spot (north shore), Sara paints here, Tony fishes here in the afternoon | north of the village | |
| `art_house` | Sara (a house outside the village) | on the path between the village and the lake, at the forest edge, on a small rise | light on the lake; neighbour to Will |
| `forest` | Will, Sherry (herbs at dawn), Bill (evening camping) | north-west, beyond the lake path | |
| `forest_cabin` | Will | deep in the forest, between the lake and the waterfall, one-room cabin with a smoke chimney | he is the one who knows the way |
| `waterfall` | Will visits in the afternoon | far north, end of the forest path | |
| `cafe` | Anton (bakes before dawn, lives above), Rosa (tells stories there at noon) | on the plaza, opposite the store | the village living room |
| `trader_camp` | Idris, only at weekends | forest edge or beach, a short walk from the plaza; owner chooses | where villagers hand in questions and collect answers a week later; Will is his neighbour if on the forest side |
| `east_flats` | married couples after the wedding (apartment buildings) | east part of the village, between the smithy and the farm road | owner: every couple moves east after marriage; each flat needs a door the player can enter |
| `mine` | no one lives there; the owner wants a mine behind the waterfall | behind the waterfall, entered through the water curtain | adult-only content gate not needed; no hazards for the child scenes |

Walking-time hints (for schedule validity): plaza to any building in the village ring: short. Plaza to `harbor`: medium. Plaza to `ranch`: medium. Plaza to `lake`: medium. `lake` to `forest_cabin`: medium. `forest_cabin` to `waterfall`: short. `art_house` to `lake`: short.

## 5. Guardrails (unchanged)
- All designs are original; do not use any existing game, film or comic character as reference (Peter has no costume, no mask, no red-and-blue palette).
- Romance optional and never pushed. Parents and Theo never romanceable. No hitting/shaming/threats/isolation of a child, no real medical advice, no debt traps. Will hunts off-screen.
- At most 4 characters per game day get live model lines; everyone else runs on rules and scripted lines (`docs/TOWN_SIMULATION_BUDGET.md`).
- Commit prefix `[grok]`. CI (`core-tests`) must stay green; run `python3 tools/validate_personas.py` before pushing.
