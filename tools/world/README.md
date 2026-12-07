# tools/world

`make_terrain.py` generates the terrain height chunks (`UnityProject/Assets/Terrain/chunk_<cx>_<cz>.r16`) and splat maps
from the map JSON (`UnityProject/Assets/Map/map_v3_4.json`):

```sh
python3 tools/world/make_terrain.py [path/to/map.json]   # needs numpy + Pillow
```

See `docs/WORLD_ART.md` for GLOBAL_Y_OFFSET=5 and the check numbers.
