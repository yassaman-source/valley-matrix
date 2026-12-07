# MAP_MODEL_GAPS.md: what the map needs vs what is in Drive, and a prompt for Grok

Claude, 2026-11-16. Source of truth for the map: `UnityProject/Assets/Map/map_v3_4.json` (v3.4.1 + the bar, 47 places, 42 paths). Source for "what exists": the Drive folder `a private shared Drive folder` (listing read 2026-11-16).
Nothing here was opened in Unity. I cannot open polyfork.dev (no connector, site blocked from my session), so I do not know which of the missing items Polyfork can supply: Grok decides that.

## 1. What is already in Drive (Polyfork, Grok, 2026-11-15)
| Folder | Items (each has `.glb` + `.txt` sidecar) |
|---|---|
| `Stage4_NatureForest/Trees` | cherry blossom (spring), maple in 4 seasons (summer green, turning, autumn gold, winter bare), tall pine, young pine, birch, broadleaf oak (at least 9; the listing had one more page I did not read) |
| `.../Dressing` | toadstool, tree stump, fallen log, round bush, medium rock, small rock, fern, wildflower, grass tuft |
| `.../Ground` | slab path stone, round path stone, dirt trail strip, dirt terrain blob, grass terrain blob |
| `.../CityGreen` | residential street tile, sidewalk slab tile, clipped hedge run, ornamental front-yard tree, broad-canopy shade tree |
| `Stage1_Animals` | cow, forest deer, owl, duck, chicken, forest rabbit, sheep, cat, pigeon (at least 9; 3 have animation clips) |
| `Fantasyfree files` | Fantasy Free (ITHappy) unitypackage, fbx, obj, textures. I cannot open these. |
| `Avramania` | Nature_Terrain, Farm_Harvest, Props_Tools_Fencing, Food_Market, Village_Builder (+ Interiors, Dungeon_Ruins parked). I cannot open these. |

**Not one building is in the Polyfork folders.** Every house, shop and public building is still missing from Polyfork (some may come from Fantasy Free / Village_Builder: Grok must list what those really contain).

## 2. Bridges (the owner's example)
The map has three bridge places with no model yet. Size is the map footprint (x by z, metres); the river is 16 m wide, so a 28 m span leaves 6 m of bank on each side. River surface y values come from `main_river.centerline_xz_y`, height above the sea.

| Place | Position (x, z) | Footprint | River y there | Role |
|---|---|---|---|---|
| `bridge_north` | (-90, 30) | 28 x 10 | about 8 | plaza to the store (path `plaza -> store`, crosses at (-92, 20), 10 m away: OK) |
| `bridge_south` | (-85, -140) | 28 x 10 | about 5.5 | plaza and farm to the ranch |
| `bridge_farm` | (-125, 450) | 28 x 10 | about 11 | farm road. Farm and plaza are both on the EAST bank, so no listed path needs it. Owner: what does it connect (hills, ranch)? |

Bridge model needs: one wooden bridge (deck + two rails, flat top, 10 m wide), pivot at the centre of the deck, 28 m long variant or a tileable middle piece plus two ends, collider-friendly (a plain flat deck). Vertex colour like the rest. Two styles are fine (village wood, one stone arch) but not required.

## 3. Defects in the map DATA (not models)
Found by script (straight-line path vs river polyline). Claude can fix the JSON after the owner answers.
1. **Paths do not go through the bridges.** `plaza -> ranch` crosses the river at (-84, -168), 28 m from `bridge_south`; `farm -> ranch` crosses at (-86, -100), 40 m away. Straight lines are a known simplification (the file says real walks wind, about x1.3), but these two need a waypoint at the bridge or NPCs will walk through water.
2. **`bridge_farm` has two paths but no job** (see table above).
3. **River mouth:** the river ends at the harbor (30, -1600). `plaza -> harbor`, `harbor -> beach` and `art_house -> harbor` all "cross" the river at its last point. Probably fine (the harbor is at the mouth) but a ford or small footbridge at the harbor is a decision for the owner.
4. **Lake / waterfall paths** (`plaza -> lake`, `lake -> waterfall`, `waterfall -> mine`, `forest_cabin -> waterfall`) touch the river only because the lake and waterfall ARE on it: no bridge needed.
5. **Dead ends:** `hills` (west bank, -420, 780) has one path, to the lake. `home_1story`, `home_2story`, `lot_01-04` have no path at all (they sit inside `east_flats`). `flowers` has no persona and no owner. `farm_hut`, `hills`: no persona (owner decision, noted in the map).
6. **Water has no art plan.** Sea plane, river (a falling ribbon, y 55 to 0), lake, waterfall, hidden lake are Unity water, not GLB. Needs a URP water shader or a simple animated plane, decided with the owner. Claude can write the data and placement; the look is Grok's/owner's.

## 4. Models needed per place (status = nothing yet unless noted)
Priority: **A** = needed for the first walkable village (plaza core, 83-300 m from the plaza), **B** = farm, harbor, ranch (500-1600 m), **C** = far zones (forest, mountains, east flats).

| Place | Needs (exterior) | Pri. | Have |
|---|---|---|---|
| `plaza` | well or fountain, notice board, festival stage 8x5, 4-6 market stalls, 12 benches, 8 lamp posts, signposts | A | trees, path stones, Food_Market (Avramania) |
| `store` | general store with awning + crates | A | - |
| `clinic` | white cottage with cross or herb sign, 2 floors | A | - |
| `library` | big two-floor house, door with books sign | A | - |
| `cafe` | bakery/cafe with chimney + outdoor tables | A | - |
| `bar` | tavern with hanging sign, chimney, lit windows | A | - |
| `town_hall` | tallest civic building, clock or bell | A | - |
| `smithy` | forge with open shed, chimney, anvil prop | A | - |
| `school` | schoolhouse with bell + schoolyard fence | A | - |
| `iris_nook`, `workshop`, `flowers` | small cottage; wood shed; flower shop + greenhouse | A | - |
| `bridge_north/south/farm` | see section 2 | A | - |
| `farm`, `player_house`, `farm_hut`, `farm_public_gate`, `farm_viewpoint` | farmhouse, hut, wooden gate, lookout post, fences, scarecrow, barn, coop, silo | B | Farm_Harvest, Props_Tools_Fencing (Avramania), cow, sheep, chicken |
| `bus_station` | platform, ticket booth, shelter, timetable board, bus | B | - |
| `ranch` | barn, stable, fence ring, hay, troughs; **horse**, pig, goat | B | cow, sheep, chicken; no horse |
| `harbor`, `beach` | wooden dock, fish hut, boats, nets, crates; sand props, driftwood, umbrella, huts; seagull, fish | B | - |
| `art_house` | painter's cottage with easel, studio window | B | - |
| `carpenter` | workshop building near the mountain road | B | - |
| `lake`, `waterfall`, `mine`, `hills` | small jetty; waterfall rocks; mine entrance + rails + carts; caravan (wagon) + campfire | C | rocks |
| `forest_cabin`, `forest_cave`, `old_stone`, `hidden_lake`, `glowing_spring` | log cabin; cave mouth; standing stone; glow crystals/spring rim | C | trees, stumps, logs, mushrooms |
| `trader_camp` | tents, wagon, stalls, campfire | C | - |
| `east_flats` (`cinema`, `fast_food`, `home_1story`, `home_2story`, `lot_01-04`) | cinema, fast-food, two house types, fences, mailboxes, streetlights, parking | C | CityGreen street, sidewalk, hedge, trees |
| `mountains` | rock cliffs and snow caps, far-LOD only | C | - |

Missing everywhere: roads and lane pieces for the paved routes (`plaza -> X`), dirt road ends, crossroads, fences, mailboxes, signposts, stone walls, river-bank reeds and rocks, and **animals still missing: horse, dog, pig, goat, fish, seagull, butterfly.**

## 5. Rules every model must follow (from Grok's own notes + the map)
Vertex colours, one material, no textures; 1 unit = 1 m; pivot at the base centre; no non-uniform scale; under about 800 triangles for props and about 3,000 for a building exterior (the chunk budget is 80,000 triangles and 40 draw calls, UNVERIFIED); one `.txt` sidecar per model (name, polyfork_id, source, glb url, triangles, bounds_m, kit, clips, credit, license, why, unity). Animals and anything animated: keep the clips. Credits go in `docs/ASSETS.md`. **Binaries stay in Drive, never in git.**

## 6. Prompt to give Grok (copy everything between the lines)
-----
Grok, map-model pass 2 for Valley AI. Read these first: `docs/MAP_MODEL_GAPS.md` (this file), `docs/MAP_BUILDINGS_SPEC.md`, `UnityProject/Assets/Map/map_v3_4.json`. Drive folder: `a private shared Drive folder`.

Goal: close the gaps in section 4 of `docs/MAP_MODEL_GAPS.md`, in this order: (1) the three bridges, (2) every priority-A building and the plaza props, (3) priority B, (4) priority C. Work in batches of at most 15 models and post a short status after each batch.

For each model: search Polyfork (and Fantasy Free / Village_Builder in the Drive packs if Polyfork has nothing), pick the best fit for a small friendly valley village, same style as the trees you already delivered. Put the `.glb` and its `.txt` sidecar (same fields as before) in a new Drive folder per group (`Stage5_Buildings`, `Stage6_Plaza`, `Stage7_Bridges`, `Stage8_Farm_Ranch`, `Stage9_Harbor_Beach`, ...). Keep animation clips.

Rules: vertex colour, one material, 1 unit = 1 m, pivot at the base centre, uniform scale only, props under 800 triangles, building exteriors under 3,000. No binaries in git. If Polyfork has no fit, say so in the sidecar (`why:`) and name the fallback (Fantasy Free part, grey box). Do not invent a model that is not in the catalogue.

Bridges (first batch): wooden deck bridge, 10 m wide, flat top, 28 m span (a single piece or a middle tile + 2 ends), pivot at the deck centre. Needed at `bridge_north` (-90, 30), `bridge_south` (-85, -140), `bridge_farm` (-125, 450). Also tell me if the catalogue has a stone arch bridge.

Also report back, in one table: (a) what Fantasy Free and Village_Builder really contain (building names, triangle counts), because Claude cannot open those zips; (b) the animals still missing (horse, dog, pig, goat, fish, seagull); (c) every model you could not find. Log one `[grok]` row in `docs/LOG.md` with what you did NOT verify.
-----

## 7. Not verified
- All sizes are the map's footprints, not measured models.
- The Drive listing of Trees and Stage4 had more pages I did not read, so the "have" column may be short by a few items.
- Which items Polyfork can actually supply: unknown to me.
- River heights at the bridges are read off the centreline table (rough).
