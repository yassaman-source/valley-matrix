# Map Dressing Needs (v3.4.1)

**Date:** 2026-11-15  
**Goal:** finish visual map with free soft-fantasy assets already in Drive.

JSON layout (places/paths/heights) is ready. What remains is **import + place models** in Unity.

## Already in Drive (confirmed)

### Folder A – Fantasy Free (ITHappy)
- `Unity_6_Fantasy_Free_v2.1.unitypackage` ← use this
- FBX / OBJ / textures zips

**Use for:** soft houses, mushroom huts, fantasy trees, market stalls, carts, barrels, signs.

### Folder B – Avramania free packs
| Pack | Use? |
|------|------|
| Nature_Terrain_Free.zip | YES – trees, rocks, paths, flowers |
| Farm_Harvest_Free.zip | YES – crops, wheat, harvest props |
| Props_Tools_Fencing_Free.zip | YES – fences, tools, small props |
| Food_Market_Free.zip | YES (light) – stalls, baskets, food |
| Village_Builder_Free.zip | PARTIAL – only soft modular bits |
| Interiors_Furniture_Free.zip | NO for now |
| Dungeon_Ruins_Free.zip | NO |

## What the map still needs (by zone)

| Zone | Places | Asset need | Covered by |
|------|--------|------------|------------|
| City core | plaza, store, library, clinic, cafe, school, smithy… | soft buildings + market props | Fantasy Free + Food_Market |
| Farm | farm, farm_hut, player_house, gate, fences | crops, hut, fence, tools | Farm_Harvest + Props + Fantasy Free hut |
| North nature | lake, waterfall, mountains, bus_station, carpenter | trees, rocks, water edge | Nature_Terrain |
| West forest | forest, cave, hidden_lake, glowing_spring | dense trees, rocks, cave mouth | Nature_Terrain |
| South sea | harbor, beach, ranch, art_house | pier/props, open ground, simple house | Fantasy Free + Props |
| East dev | trader_camp, lots, cinema, fast_food | light modular / tents / simple shops | Fantasy Free + Village soft |

## Still missing / optional (nice later)

1. **Birds & small animals** (Polyfork free): chicken, duck, pigeon, crow, cat, sheep  
2. **Owner decision:** cabin option 2 at `x=-400, z=960, y=16.5` (or keep current hills/forest_cabin)  
3. **Water shader / simple plane** for lake, hidden_lake, sea (code/material, not a pack)  
4. **Import into Unity** on a machine that has Unity 6 – binaries stay in Drive, not git

## Do NOT buy / download more until

Current packs (~70–90 useful pieces) are enough for phase 1 dressing. Only add Polyfork animals if owner wants life on farm/plaza next.

## Claude / import checklist

1. Create `UnityProject/Assets/Art/Environment/{FantasyFree,Avramania/Nature,Farm,Props,Market}`
2. Import Unity 6 Fantasy Free package → FantasyFree/
3. Unpack kept Avramania zips into matching folders
4. Skip Dungeon + heavy Interiors + any swords
5. Update `docs/ASSETS.md` licenses after import
6. Do not commit binaries to git

## Map JSON status

Grok working copy fixes (Claude review 2026-11-15):
- hidden_lake height_notes → -1 / floor -4
- path hidden_lake→glowing_spring length → 25
- ground-snapped y: farm_hut 8.5, farm_public_gate 8, forest_cave 8.5, player_house 9.5

Repo `UnityProject/Assets/Map/map_v3_4.json` remains Claude source of truth for terrain pipeline until owner merges.
