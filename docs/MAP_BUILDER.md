# Map builder: first playable test scene

One menu command builds a test scene from the map data. **Never run in Unity yet** (written without an Editor). The pure parts (`TerrainShape`) are tested in CI; the Editor script and the views are not.

## What you get
`Valley > Build Full Map` (whole 6.1 x 4.1 km, 12 x 8 tiles of 512 m) or `Valley > Build Test Slice (center only)` (4 x 6 tiles) creates `Assets/Scenes/ValleyTest.unity` (and `Assets/Generated/`, safe to delete):
- Terrain in 512 m tiles (257 x 257 heights = 2 m per sample). Full map: x -3072..3072, z -2048..2048, with sea in the south, hidden lake in the west forest, east flats. See `docs/MAP_FULL_BUILD.md` for what is still missing.
- Ground heights from `Core/World/TerrainShape.cs`: flat pads under every place at its map height (+5 m offset), river carved along `main_river`, lake bowl with a rim, mountains rising in the north (z > 1150). Not hand-sculpted: judge the layout, not the shape.
- 5 ground textures painted from the map: grass, dirt (roads, some farm), rock (steep, far north), sand (river and lake shore), paved (plaza, paved roads). Uses textures from `Assets/Art` when a name contains grass / dirt / rock / sand / cobble, else generated noise textures.
- River ribbon (falls downstream), lake disc, bridges (flat decks), buildings, farm plots (12 soil patches around the player house), up to 6000 trees (denser to the west), a blue capsule "You" in front of the player house, follow camera.
- Buildings: a prefab under `Assets/Art` whose name contains house / hut / cabin / cottage / shop / tavern / inn / building, scaled to the footprint and turned to the entrance side (assumes the model's front is +Z). If none: a coloured block with a gable roof and a dark door. Every place has a floating name label.
- A `Game` object with GameBootstrap, AiController, PromptController, PromptDebugUI (IMGUI list + text box), ResultToast.

## Steps
1. Make a Unity 6 project (3D / URP template is fine). Copy this repo's `UnityProject/Assets` into it (the repo has no ProjectSettings).
2. `Window > TextMeshPro > Import TMP Essential Resources` (needed by the result toast and the dialogue wheel).
3. Optional art: import Fantasy Free and the Avramania packs under `Assets/Art/...` (see `docs/ENVIRONMENT_ASSETS_PLAN.md`; the zips are in Drive).
4. `Valley > Build Full Map` (or `Build Full Map (placeholders only)` to ignore Assets/Art). It takes a few minutes; the result report is `Assets/Generated/MapBuildReport.md`. The first run sets Active Input Handling to Both: restart Unity once.
5. Press Play. Camera: wheel / pinch to zoom, WASD or one-finger drag to pan, Space to go back to the player. Type a prompt in the IMGUI box (for example "bake a cake and give it to Jasmine").

## Changing the map
Edit `Assets/Map/map_v3_4.json`, run `python3 tools/export_map_runtime.py` (CI checks that `Resources/Map/map_runtime.json` is up to date), then build again.

## Known limits
- Characters are not placed: NPC avatars and routes are not part of this build. The player does not walk; prompts act instantly (`SimpleWorldActions`).
- No collision except the terrain. No interiors. Bridges are decks only; paths are painted, not meshes.
- Water is opaque blue. Lighting is the default sun. Materials use URP Lit when available, else Standard.
- If a tree/building pack looks wrong (scale, facing), tell Claude the prefab names and I will add an exact mapping table.
