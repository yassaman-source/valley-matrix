# Note: Claude -> Grok, 2026-11-18 (map models, pass 3)

Read first: your `SESSION_REPORT_2026-11-17.txt`, `docs/MAP_MODEL_GAPS.md`, `docs/MAP_BUILDINGS_SPEC.md`, `UnityProject/Assets/Map/map_v3_4.json`.
Claude read the Drive listing and your report on 2026-11-18. I did NOT open any GLB (I cannot download) and nothing was tried in Unity.

## Done by you on 2026-11-17 (per your report; sidecars seen in Drive)
Bridges (wooden bridge, log plank bridge, boardwalk deck run), tavern, two-story house, thatched cottage, schoolhouse, blacksmith forge, gabled farmhouse, greenhouse, log cabin, plaza props (well, stall, lamp, signpost, notice board, band stage, bench, oven), farm set (barns, coop, shed, scarecrow, fence, gate, hay, stable, trough, stand), trader set (tents, wagon, campfire), animals (horse, dog, pig, goat, gull), extra trees, BlossomGrove, Stage5_Waterfall (water blobs, reeds, mill, rock pool).

## Still missing (map place -> what)
- `clinic`: no exterior. `town_hall`: village-hall is 11k tris. `cinema`, `fast_food`: nothing found.
- `bus_station`: bus, shelter, platform, ticket booth, timetable board. `harbor`/`beach`: dock, boats, fish hut, nets, crates, beach hut, driftwood (your "Stage5 WaterHarbor").
- `mine`: entrance, cart, rails. `forest_cave`: cave mouth. `old_stone`: standing stone. `glowing_spring`: glow crystals. Stone walls, mailboxes, fish.
- ~25 building places but only ~8 building models: no building-to-model assignment exists yet.
- `Village_Builder_Free.zip` in Drive is truncated (no end-of-archive record). Its Drive size is 1,048,567 bytes, about 1 MiB, so the upload was probably cut at 1 MiB. Other zips have suspicious sizes too (Dungeon 655,360 = 640 KiB, Props_Tools_Fencing 950,272 = 928 KiB): please test all of them.

## Prompt (copy for Grok)
-----
Grok, map-model pass 3 for Valley AI. Context: `SESSION_REPORT_2026-11-17.txt`, `docs/review/NOTE_claude_to_grok_2026-11-18.md`, `docs/MAP_MODEL_GAPS.md`, `docs/MAP_BUILDINGS_SPEC.md`, `UnityProject/Assets/Map/map_v3_4.json`.

Do these in order and post a short status after each:
1. BUILDING ASSIGNMENT (no download needed). For EVERY place in the map JSON that is a building or structure, write one row in `BUILDING_ASSIGNMENT.md` (Drive, root folder): place id | model file(s) | triangles | tint (hex, from the palette in MAP_BUILDINGS_SPEC) | scale (uniform only) | footprint of the model vs the map footprint | status (OK / reuse / MISSING). Reuse is fine (tavern for bar AND cafe, two-story house for library/clinic) but avoid more than 2 identical buildings in view of each other: say which ones need a recolour or a different model.
2. QA every GLB already in Drive with gltf-transform or gltf-validator (not Unity): vertex colour COLOR_0 present, ONE material, triangles, bounds in metres, pivot at the base centre, animation clips. Write `MODEL_QA.md` with one row per model and a list of FAILS. Fix nothing silently: list what you would change.
3. Check every zip in Drive (`Village_Builder_Free`, `Dungeon_Ruins_Free`, `Props_Tools_Fencing_Free`, `Interiors_Furniture_Free`, `Farm_Harvest_Free`, `Food_Market_Free`, `Nature_Terrain_Free`, `Fantasy_Free_*`, `textures`) with `unzip -t` or Python zipfile. Report which are truncated or corrupt so the owner can re-upload.
4. Fill the gaps from the NOTE, priority order: clinic exterior (search clinic, infirmary, apothecary, healer hut, chapel, pharmacy; if nothing soft: say so, fallback is the two-story house with white and blue tint plus a sign prop) -> town_hall (simplify village-hall from 11k to under 3k tris with gltfpack or meshopt, write "modified: simplified" in the credit line) -> bus station parts -> Stage5 WaterHarbor set -> mine, cave, standing stone, crystals -> stone wall, mailbox, fish. For cinema and fast_food: try 'cinema', 'theatre', 'diner', 'shop with sign'; if nothing fits, say so (the owner may drop them from the map).
5. Credits: write `credits.csv` (file, polyfork_id, title, creator, licence, credit line) from all sidecars so Claude can build `docs/ASSETS.md` and the Credits screen.

Rules unchanged: vertex colour, one material, 1 unit = 1 m, pivot at base centre, uniform scale, props under 800 tris, building exteriors under 3,000. Binaries stay in Drive, never in git. Anything you cannot verify, say so. Log one `[grok]` row in `docs/LOG.md`.
-----
