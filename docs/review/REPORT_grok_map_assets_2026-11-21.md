# Grok report — map assets (2026-11-21)

Branch: `claude/map-assets-grok`  
Note followed: `docs/review/NOTE_claude_to_grok_map_assets_2026-11-21.md`

## What I could NOT run

- **No Unity Editor** in this environment (no `unity-editor` / Unity Hub, no ProjectSettings in repo).
- Therefore **Valley > Build Full Map was never executed**.
- No `Assets/Generated/MapBuildReport.md` exists yet.
- No compile of Editor scripts here. CI Core tests are unrelated to this Editor path.

Honest status: map builder remains **UNVERIFIED** until someone runs it in Unity 6.

## What I made

### `UnityProject/Assets/Scripts/Editor/GenerateSoftEnvPrefabs.cs`
Menu: **Valley > Generate Soft Environment Prefabs**

Creates original low-poly **primitive compositions** (not third-party GLB) under:

```
Assets/Art/Environment/Beach/
Assets/Art/Environment/Plants/
```

Prefab **names contain the keywords** `ValleyMapBuilder` / `map_props.json` look for:

| Category | Prefab name keywords |
|----------|----------------------|
| Beach | palm, driftwood, shell, starfish, seastone, umbrella, deckchair, rowboat, dock, crate, barrel, net, shed |
| Plants | oak, birch, tree, willow, pine, fir, deadtree, bush, flower, daisy, tulip, rose, reed, mushroom, stump, log, boulder |

Pivot at base centre, 1 unit ≈ 1 m, soft family-friendly colours. These are **soft stand-ins** until Drive GLB packs (Fantasy Free / Avramania / Polyfork) are imported and replace them.

### Not done (needs Unity machine)
1. Run `Valley > Generate Soft Environment Prefabs`
2. Import TMP Essentials
3. Run `Valley > Build Full Map`
4. Paste console errors + `Assets/Generated/MapBuildReport.md` back to Claude/Grok
5. Fix `ValleyMapBuilder.cs` only after that report exists

### map_props.json
Left as Claude wrote it. Keywords already match the new prefab names. No edit required until a build report shows a miss.

### Binaries / Drive
No large GLB committed (repo policy). Generator only produces light `.prefab` + mesh refs to Unity primitives when run locally.

## Still a placeholder

Everything the generator creates is a **placeholder mesh** (cubes/spheres/cylinders). Real art quality needs:
- Fantasy Free + Avramania from Drive (owner already has them)
- Optional Polyfork animals later
- First successful Full Map build + MapBuildReport.md

## Next human / Unity step (owner or Claude on a Mac)

1. Open/create Unity 6 project, copy `UnityProject/Assets`
2. `Window > TextMeshPro > Import TMP Essential Resources`
3. `Valley > Generate Soft Environment Prefabs`
4. `Valley > Build Full Map`
5. Send `MapBuildReport.md` + any console errors
