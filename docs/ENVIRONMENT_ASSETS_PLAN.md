# Environment Assets Plan (Map Phase 1)

**Date:** 2026-11-06 (updated 2026-11-15)  
**Owner decision:** soft natural fantasy, family-friendly, green, low-poly. No weapons, no heavy medieval castle / dungeon look.

All heavy binary packs stay in **Google Drive** (not git). This file only records what was chosen and where it lives.

## Source packs currently in Drive

### Fantasy Free (ITHappy) – KEEP ALL
- `Unity_6_Fantasy_Free_v2.1.unitypackage` ← primary
- `Fantasy_Free_fbx.zip`
- `Fantasy_Free_obj.zip`
- `textures.zip`

Content: 26 low-poly soft fantasy pieces (houses, mushroom huts, trees, market props, carts, barrels…). Perfect match for our theme.

### Avramania free packs – SELECTIVE
| Zip in Drive | Keep? | Reason |
|---|---|---|
| Nature_Terrain_Free.zip | YES | trees, rocks, paths, flowers, ground – core nature |
| Farm_Harvest_Free.zip | YES | crops, wheat, harvest props – farm heart |
| Props_Tools_Fencing_Free.zip | YES | fences, tools, small props |
| Food_Market_Free.zip | YES (light) | market stalls, food props that fit soft look |
| Village_Builder_Free.zip | PARTIAL | only the softest modular pieces if needed; skip heavy stone |
| Interiors_Furniture_Free.zip | NO for now | interiors later |
| Dungeon_Ruins_Free.zip | NO | wrong tone (dark / ruins) |

No swords or combat items from any pack.

## Recommended folder layout (when Claude or owner imports)
```
UnityProject/Assets/Art/Environment/
  FantasyFree/          ← import the Unity 6 package here
  Avramania/
    Nature/
    Farm/
    Props/
    Market/
```

## Rough quantity target (Phase 1)
- Nature / trees / rocks: 15–20
- Farm / crops / fences: 12–18
- Soft buildings / huts: 10–15 (mostly Fantasy Free)
- Props / market / signs: 10–15
- Total useful: ~70–90 pieces

Enough to dress the main farm, plaza, forest edge, waterfall path and east lots without clutter.

## Polyfork (later – birds & small creatures)
When owner has time, pull a few free low-poly animals that fit the soft world:
- Chicken / Village Chicken
- Duck
- Pigeon / Crow (small)
- Owl (optional night)
- Cat, Sheep, Rabbit if available and cute

Do **not** pull fantasy monsters or weapons.

## Claude – exact instructions (read this)

Owner asked that you handle putting the assets into the project when the time comes.

1. **Binaries stay in Google Drive.**  
   Do **not** commit `.unitypackage`, `.zip`, `.glb`, `.fbx` or any large binary into git. Repo policy forbids it.

2. **What you can / should do:**
   - Create the folder structure above under `UnityProject/Assets/Art/Environment/` if it does not exist.
   - Write a short import checklist or script notes so the owner (or you later on a machine with Unity) can drag the packages in.
   - After the owner imports them on a machine that has Unity, update `docs/ASSETS.md` with license lines:
     - Fantasy Free = ITHappy free sample (check their license page)
     - Avramania packs = CC0

3. **Import order (when Unity is available):**
   1. Import `Unity_6_Fantasy_Free_v2.1.unitypackage` first → put contents into `FantasyFree/`
   2. Unzip the kept Avramania packs and place models into the matching subfolders (`Nature/`, `Farm/`, `Props/`, `Market/`)
   3. Delete or ignore any sword / dungeon / heavy stone pieces that slipped in

4. **Current status (2026-11-15):**  
   Owner wants the map finished. Drive packs re-confirmed. See `docs/MAP_DRESSING_NEEDS.md` for zone-by-zone coverage. JSON layout fixes from Claude review are done on Grok working copy; repo `map_v3_4.json` stays Claude terrain source of truth until owner merges.

## Status
- Selection approved by owner 2026-11-06
- Files confirmed present in Drive (again 2026-11-15)
- Ready for map dressing / Unity import
