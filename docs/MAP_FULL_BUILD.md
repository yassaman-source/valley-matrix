# Full map build: what exists, what is missing

`Valley > Build Full Map` paints the WHOLE map (not a demo): 12 x 8 terrain tiles, sea, river, lake, hidden lake, all 46 places, trees, flowers. After a build read `Assets/Generated/MapBuildReport.md`: it lists every place as a real prefab or a PLACEHOLDER block, which ground textures came from packs, and which plant models are missing. That report is the "what is incomplete" list.

## Ground textures (8 layers)
NOW SHIPPED: 8 seamless procedural textures in `UnityProject/Assets/Art/Environment/GroundTextures/` (`tools/make_ground_textures.py`): grass, dirt, rock, sand, cobble, shoreline (wet sand), leaf litter (forest floor), snow. Soft and plain; swap in nicer pack textures any time (same name keywords).

Old text follows.
Grass, Dirt (roads, some farm soil), Rock (steep, far north), Sand (river banks, lake shores, dry beach), Paved (plaza and paved roads), WetSand (beach waterline), ForestFloor (inside the forest zone), Snow (peaks above 85 m). Textures come from `Assets/Art` if a file name contains grass / dirt|soil|ground|mud / rock|stone|cliff / sand / cobble|paving|path|brick, else a generated noise texture (flat colour). Not painted yet: path edges, mud near water, farm rows.

## Trees and flowers: how many you need
Instances are planted by the builder (cap 40 000 trees, 14 000 flowers). What you must supply are MODELS (species), each used thousands of times. Estimates, not measured:
- Forest zone is 1800 x 1400 m: about 17 000 trees. Mountains, meadow clusters and town edges add about 10 000. East flats get few (8 %).
- Tree models wanted: 5 broadleaf (2 oak-like, 1 birch, 1 blossom or fruit, 1 willow for the river), 3 conifer, 2 palm (beach), 1 old dead tree (hidden forest, old stone) = about 11. Bushes 4, rocks 6 (small, medium, large, cliff), logs / stumps 3.
- Flower models wanted: 8 (daisy, tulip, rose, lavender, sunflower, poppy, bluebell, wild patch). The flower garden place (22 x 20 m) gets roughly 150 to 300 plants; meadows get up to about 14 000 spread thin. Plus 2 grass tufts, 2 reed / cattail (river, lake), 2 mushrooms (hidden forest).
- The builder reads names: tree / oak / birch / maple, pine / fir / spruce / conifer, flower / tulip / daisy / rose. If your pack names differ, give me the names.

## Beach and harbor (still to get)
Palm x2, driftwood x3, shells and starfish x3, sea rocks x3, beach umbrella and chairs x3, rowing boat x2, modular dock / pier x3, crates / barrels / nets x3, fishing shed x1, optional lighthouse x1. Birds are already in. The beach strip is z -1610 to -1700 (sand), the sea starts near z -1700; the harbor place is at (30, -1600).

## Still not in the build
NPC avatars and routes, interiors, collisions, bridge waypoints on roads, building models that are still being drawn (placeholders marked in the report), hand-sculpted terrain (heights are procedural: pads at map height + 5 m, carved river, mountains in the north).

## Performance note
The full map is for LOOKING at the whole layout in the Editor or on a strong PC. The shipped iPhone/iPad game must stream 512 m chunks (see `chunks` in `map_v3_4.json`); the tile layout is already 512 m for that.

## Unity build minutes (cloud builds)
- I cannot use them: my sandbox cannot reach unity.com (403), so I cannot install the Unity CLI or drive Unity Cloud. The pasted "new-unity-project" prompt is for a coding tool on YOUR computer.
- Unity's support page says the free tier of Build Automation has 200 Windows build minutes, 5 GB storage and 2 concurrent machines. I could not confirm Mac / iOS minutes or whether it applies to Personal; one forum thread mentions 100 free Mac minutes after Q1 2026 (unverified). iOS builds need a Mac builder and your Apple signing.
- Prerequisite either way: the repo needs a COMPLETE Unity project (`ProjectSettings/`, `Packages/manifest.json`); today it only has `Assets/`. Create the project in Unity Hub, copy `Assets` in, commit those folders. Then connect the repo in Unity Cloud, or use GameCI in GitHub Actions (free Personal licence as a secret; I can write the workflow).

## Props file
`UnityProject/Assets/Resources/Map/map_props.json` places beach, harbor, reed, mushroom, log, bush and boulder props from data (see `docs/review/NOTE_claude_to_grok_map_assets_2026-11-21.md`). Missing models show as coloured placeholders and as NEED lines in the build report.
