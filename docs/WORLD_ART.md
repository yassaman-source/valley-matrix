# Valley Matrix World Art Pipeline

Soft natural fantasy — green, gentle light. **Original design only**.

## Scripts

| Script | Runtime | Status |
|--------|---------|--------|
| `tools/world/make_terrain.py` | Python 3 + numpy + PIL | **RAN** 2026-10-24 (v3.4b fixes) |
| `tools/world/make_buildings.py` | Blender 4.x `bpy` | not included in this release |

### Terrain (`make_terrain.py`)

```bash
python3 tools/world/make_terrain.py [UnityProject/Assets/Map/map_v3_4.json]
```

Outputs (every envelope cell, **96** chunks):
- `UnityProject/Assets/Terrain/chunk_<cx>_<cz>.r16` — 16-bit LE RAW, 257×257
- `UnityProject/Assets/Terrain/chunk_<cx>_<cz>_splat.png`
- `docs/map/terrain_preview.png`

**GLOBAL_Y_OFFSET = 5.0 m**
Unity Terrain cannot store height < 0. Encode: `stored = world_y + 5`.
Water planes at Unity Y = 5. Sea floor world_y ≈ −2 → Unity ≈ 3.

Height rules (v3.4b):
1. Land follows river profile within ~200 m; channel bed = water − 2.5 m; banks 14 m
2. Pads applied **after** roads on FINAL heightmap; bridges excluded (`NO_PAD`)
3. Lake basin forced after river carve (channel cells keep river bed)
4. Sea floor world_y ≈ −2; shore ramp
5. Mountain front ramp over 150 m (not a cliff)
6. All 96 envelope cells written

### Checks (real numbers, FINAL heightmap)

```
PAD FLATNESS: 30 pads checked, exceeding 0.5 m: 0  → OK
RIVER water-bed depth: 2.5 m; land-water typically −0.4..+1.0
hidden_lake basin: centre=26.08 shore=27.40 (shore-centre=+1.32)
lake (mid-river): centre on channel bed (expected for river widening)
SEA: world_y min=-2.00 max=-1.86 mean=-1.93; Unity water=5, floor≈3
MOUNTAIN RAMP: −150 m ~5–14 → 0 ~18 → +75 ~31–34 → +150 ~44–51
COVERAGE: 96 / 96
```

### Buildings

```bash
blender --background --python tools/world/make_buildings.py
```

Budget **UNVERIFIED**: ≤1500 tris, footprint ≤5%, one 4×4 palette.

Palette: `#E8D9B5 #C4A574 #8B6914 #5C4033 #F5F0E6 #D4C4A8 #A89070 #6B5344 #7A9E7E #5A7A5C #3D5C40 #2A3F2C #6B8CAE #4A6A8A #C9A227 #8B3A3A`

Branch: `grok/world-art`. Prefix `[grok]`. No `ai_schemas/` edits.
