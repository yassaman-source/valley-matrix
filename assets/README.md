# Assets

This folder is where the project's original 3D models and character art live. Binary files are added here by hand
(see "How to add files"). Keep every file original or properly licensed, and record each batch in `docs/ASSETS.md`.

## Layout

```
assets/
  models/
    animals/        farm and wild animals (glb)
    farm/           barns, coop, stable, fences, gates, tools, hay, scarecrow (glb)
    buildings/      houses, cabins, mill, stands (glb)
    nature/         trees, rocks, flowers, reeds, water pieces (glb)
    tiles/          ground tiles: grass, dirt, tilled soil, paths (glb)
    props/          tents, campfire, wagon, bridges (glb)
  characters/
    portraits/      <id>_neutral.png, <id>_happy.png (512x512)
    concepts/       full-body concept images
```

File names are lowercase with hyphens, for example `red-barn.glb`. Character ids must match
`ai_schemas/personas/<id>.json`. The map builder finds prefabs by keyword (`docs/MAP_FULL_BUILD.md`), so descriptive
names help.

## What may be added

- Models and images you generated yourself or that are free for commercial game use. Write the tool, the date and the
  license in `docs/ASSETS.md` (generator terms differ, check them).
- Nothing ripped from a game, nothing traced from a game, no sprite sheets or art of another game's characters, and
  no asset packs whose license forbids redistribution (many store packs do: check before committing).

## How to add files

Through the GitHub website: open this folder, choose Add file > Upload files, drop a folder of files (the browser
limit is 25 MB per file, 100 files per upload), and commit. For large files (over 25 MB), or many megabytes in total,
use `git lfs track "*.glb"` from a computer, or attach a zip to a GitHub Release and link it from here.
Model weights (`*.gguf` and similar) never go in git; see `docs/MODEL.md` for how the game gets its model.

After adding models, run `Valley > Build Test Map` in Unity and read `Assets/Generated/MapBuildReport.md` to see which
placeholders were replaced.
