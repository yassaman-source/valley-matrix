# MAP_BUILDINGS_SPEC.md: homes, plaza, store, clinic, bar (for Grok)

Claude, 2026-11-15. Based on `UnityProject/Assets/Map/map_v3_4.json` (v3.4.1, now with the bar) and the 24 persona cards in `ai_schemas/personas/`.
This REPLACES the first version I sent in chat (12-person cast, invented 180 m map). Do not use that one.
Everything is a design proposal until someone opens it in Unity. Checked by script only: `tools/check_map.py` (OK, 0 overlaps, bar 29.9 m from the river bank) and `tools/validate_personas.py` (24 cards, 0 errors).

## 1. Decisions the owner made today (2026-11-15)
| Topic | Decision | Where it is applied |
|---|---|---|
| Bar owner | **Jonas** (58, old fisherman). Chosen because he is a storyteller who teases gently and already has a free evening; Tony (26) takes over more of the fishing. | `jonas.json`: role, schedule, red line |
| Bar waitress | **Ella** (23). First pick was Jasmine, but the owner said she is rich and does not work, so she stays at the library. Ella's card: kind, hardworking, "does the tiring jobs without complaint", likes "being thanked" (tips), best friend of Jasmine. Her store day is shortened to end at 18:00 so the bar block is 19:00-23:00. Marta stays at the store. | `ella.json` |
| Hours | Jonas at the bar 9-12 (prep, quiet morning) and 17-23. Ella 19-23, the busy block, carrying orders. **I read "7 to 11" as 19:00-23:00. If the owner meant morning, tell me and I change two cards.** | cards, map `bar` |
| Regulars (so it is really busy) | Tony 19-21, Gabriel 19-21, Peter 19-20 (all adults). I added these; easy to revert. | `tony.json`, `gabriel.json`, `peter.json` |
| Theo | Lives at the **ranch** with his mother Hanna and sister Mary (that is what his card says). The grandmother from the first cast does not exist any more. | no change |
| Hospital | The **Clinic** is the hospital (Dr. Hale + his daughter Sherry). No second building. | no change |
| Beer in the word filter | Allowed for adults, still refused for young players. See section 6. | `OutputGate.cs` + test |

## 2. Homes: who lives where
Size = the map's place footprint (w x d, metres). It is the lot: the real building should be smaller, about 60-70 % of it (my suggestion, not measured). Position (x, z) metres from the plaza centre. y = ground height from the map.

| Place id | Footprint | Position | Dist. to plaza | Residents (age) | Children inside | Beds | Entrance |
|---|---|---|---|---|---|---|---|
| `player_house` | 14 x 12 | (200, 600) | 632 m | Player + the player's child (+ optional partner) | **1** (player's) | 3 | farm side |
| `town_hall` | 26 x 22 | (70, 60) | 92 m | Edmund 64 (mayor), Rosa 66, Bill 28 | 0 | 3 | - |
| `cafe` | 30 x 26 | (50, -90) | 103 m | Anton 50 | 0 | 1 (his family lives at the library) | North |
| `clinic` | 28 x 24 | (40, 100) | 108 m | Dr. Hale 52, Sherry 25 | 0 | 2 + 2 patient beds | South |
| `library` | 36 x 30 | (120, 30) | 124 m | Livia 48, Jasmine 24, Peter 25, **Leo 8, Milo 6** | **2** | 5 | - |
| `smithy` | 24 x 20 | (90, 130) | 158 m | Magnus 58, Gabriel 31 | 0 | 2 | - |
| `store` | 42 x 32 | (-180, 40) | 184 m | Marta 46, Ella 23 (works at the bar 19-23) | 0 | 2 | - |
| `school` | 40 x 32 | (250, 100) | 269 m | nobody lives here (Iris teaches) | 0 | 0 | - |
| `iris_nook` | 14 x 12 | (280, 85) | 296 m | Iris 26 | 0 | 1 | - |
| `bar` (NEW) | 28 x 24 | (-35, -75) | 83 m | nobody (Jonas lives at the harbor) | **never** | 0 | North |
| `art_house` | 22 x 20 | (-15, -650) | 650 m | Sara 27 | 0 | 1 | - |
| `harbor` | 50 x 36 | (30, -1600) | 1,600 m | Jonas 58, Tony 26 | 0 | 2 | - |
| `ranch` | 200 x 150 | (-250, -500) | 559 m | Hanna 46, Mary 22, **Theo 8** | **1** | 3 | - |
| `forest_cabin` | 18 x 16 | (-380, 1520) | 1,567 m | Will 29 | 0 | 1 | - |
| `trader_camp` | 28 x 22 | (1300, 60) | 1,301 m | Idris 40 (weekends only) | 0 | 1 | - |

Children in the whole game: Leo, Milo, Theo and the player's child. Rule in C# (not for the model): no child enters the bar or appears in a bar scene.
Not assigned to anyone: `home_1story`, `home_2story`, `lot_01-04`, `flowers`, `hills`, `farm_hut` (no persona card, owner decision).

Rooms per building, for later interiors (one small scene each, per the map's chunk rule): 
- `player_house`: main room + kitchen corner, bedroom, child's corner, chest. 
- `town_hall`: hall, mayor's office, 3 bedrooms upstairs. 
- `library`: reading hall, children's shelf, family flat with 5 beds, Peter's shed is the separate place `workshop` (155, 42). 
- `clinic`: reception, exam room, 2-bed ward, family flat. 
- `store`: sales hall, stock room, flat. 
- `smithy`: forge, counter, living room. 
- `cafe`: counter and tables, oven room, small flat. 
- `bar`: see section 5.

## 3. The plaza and the town core
The plaza is 80 x 80 m, centre (0, 0). The "city core" is everything within about 270 m: bar 83, town hall 92, cafe 103, clinic 108, library 124, smithy 158, store 184, school 269. These are lots, not houses touching the square, so the plaza must carry the meeting life itself.

Peak load counted from the cards (hour : villagers at `plaza`): 15-17: 5 (Theo, Jonas, Milo, Leo, Rosa); **17: 9** (Theo, Edmund, Jasmine, Sherry, Iris, Milo, Leo, Dr. Hale, Will); 18: 9 (Ella now rests here before the bar); 12: 5; 19: 4. Build **at least 12 sitting or standing spots** (9 villagers + player + margin).

Plaza contents (proposal): a well or small fountain in the centre; notice board; low festival stage 8 x 5 m (festival scheduler); 4-6 market stalls (Food_Market_Free pack); 12 benches; 8 lamp posts; paved paths to the roads `plaza -> cafe / bar / town_hall / clinic / library / store / smithy / school` (see `paths` in the map); a play corner for the three children (they are at the plaza 15-18).
Seats and spots must be placed as named anchors (`plaza_spot_01 ...`) so the schedule system can send people to a free one.

## 4. The three buildings the owner asked about
**Supermarket = `store` (Marta and Ella).** 42 x 32 m lot. Open 7-18 (Ella 7-13 and 14-18, Marta all day). Fair buy/sell only (red line: no loans, no debt traps). Counter with a bell, 4 shelf rows, scale and ledger, stock room, flat above or behind. Food_Market_Free props fit.

**Hospital = `clinic` (Dr. Hale and Sherry).** 28 x 24 m lot, two floors. Open 9-17 (Sherry from 9 after her forest walk at 7). Reception, exam room, 2-bed ward, herb corner for Sherry. In-game illness only, no real medical advice (card red lines).

**Bar = `bar` (Jonas and Ella), new.** 28 x 24 m lot at (-35, -75), 23 m south of the plaza edge, entrance North, a paved path `plaza -> bar` (84 m). Placeholder name "The Lantern": the owner can rename it.
- Hours: Jonas 9-12 and 17-23, Ella 19-23. Customers on the schedule: Tony 19-21, Gabriel 19-21, Peter 19-20. After 21 only Jonas and Ella are on the schedule; unnamed extra customers are a later decision.
- Layout needs: bar counter with 6 stools, **6 tables** (Ella must have a clear walking loop between counter and every table), a serving hatch to a small kitchen, a corner stage for Orlando-type music later (no musician in this cast now), a fireplace, a back room. Anchors: `bar_counter_jonas`, `bar_waitress_loop` (list of table anchors), `bar_stool_01-06`.
- "Busy, delivers orders": needs an order system that is rules, not model: each table gets an order id, Ella's path visits them in order. The model only words the greeting or small talk. I have not built this; Claude can write the pure-C# queue when the owner wants it.
- Adults only. Children never enter (C# check before any scene is built). Both cards (Jonas, Ella) have a red line for it.

## 5. Models to look for (Polyfork first, Fantasy Free if Polyfork has no fit)
Grok: search these terms per building, write the `.txt` sidecar as before (source, tris, bounds, credit), put the GLB in Drive. Do not download or commit binaries to git. I cannot open polyfork.dev from my session and I have no connector for it, so I have not checked what exists.

| Building | Search terms | Note |
|---|---|---|
| `bar` | tavern, inn, pub, cottage with sign | needs a hanging sign slot and a chimney |
| `clinic` | clinic, infirmary, apothecary, white cottage | cross or herb sign, two floors |
| `store` | general store, market shop, shop with awning | porch or awning, crates outside |
| `library` | library, large house, bookshop | big lot 36 x 30 |
| `cafe` | bakery, cafe, shop with chimney | outdoor tables |
| `town_hall` | town hall, manor, clock tower | tallest civic building, bell or clock |
| `school` | school, schoolhouse, bell | bell on the roof, schoolyard |
| `smithy` | forge, smithy, workshop with open shed | chimney, anvil prop |
| houses (player, Iris, Sara, Will, Idris) | cottage, farmhouse, cabin, wagon / tent | small, charming |
| plaza | well, fountain, stage, stall, bench, lamp post, notice board | repeated props, keep each under 800 tris |
| trees | oak, birch, pine, maple, cherry, bush, stump | see below |

Every Polyfork file is CC BY 4.0 with a credit line (`credit:` in each `.txt`). All credits go to one Credits screen and `docs/ASSETS.md`.

## 6. Trees (the owner wants many)
The world is large (west forest 1800 x 1400 m, farm 420 x 380 m, mountains in the north), so count trees per chunk, not per map. Proposal: plaza and core streets 6-12 trees per chunk, farm edges and roads 20-40, forest chunks as many as the budget allows. The map's budget per chunk is 80,000 triangles and 40 draw calls (marked UNVERIFIED). At under 800 tris per tree that is at most about 100 trees per chunk if nothing else is in it, so use instancing and leave room for buildings. Only the current chunk and its 8 neighbours are resident.
Seasons: swap the maple prefab by season (cherry for spring); pines stay green.

## 7. Beer and the word filter (why it refused it, what changed)
`OutputGate` (the only guard between the model and the player) refused "beer", "alcohol", "drunk" for everyone, because it was written for a family game. That is correct for a young player and wrong for an adult bar. Change made today: those three words are refused only in strict mode (young players). Everything else stays banned for adults too ("kill", "sex", "weapon", insults ...). Test added (`GateAllowsTavernWordsOnlyForAdults`). I did **not** just rename beer to "drink" to slip past the filter: the real rule is "children never enter the bar", and that is checked in C#. Not compiled here (no dotnet): CI `core-tests` on this branch must pass before anyone trusts it.

## 8. Not verified
- All sizes and positions beyond the map JSON are proposals. Nothing was opened in Unity.
- I did not see the Polyfork catalogue or the Fantasy Free zip contents.
- Bar hours assume 19:00-23:00 for "7 to 11".
- Far homes (harbor, forest cabin) are 1.5 km from the plaza; the map's rule is that NPCs in unloaded chunks are data only, so nobody physically walks that far. How an NPC "arrives" at the plaza from a far chunk is still undecided.
