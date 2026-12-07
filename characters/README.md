# Valley character bible

Six original villagers for Valley AI. Source of truth for prose is this folder.
Machine stats live in each `character.json`. Unity reads a copy under
`UnityProject/Assets/StreamingAssets/Characters/`.

This cast is **original**. It is not a port of any existing farming game.
Names, faces, families, and plots in `Drive/valley/Characters` that belong to
another game were read and **rejected**. See `../docs/ASSETS.md`.

## Layout

```
characters/
  README.md
  _world.md
  _relationships.md
  _assumptions.md
  portraits_map.json
  <id>/
    profile.md
    voice.md
    ai_persona.md
    memory_schema.json
    character.json
    model_spec.md
tools/blender/<id>.py          # blockout only
UnityProject/Assets/Scripts/Dialogue/
UnityProject/Assets/Scripts/Editor/
UnityProject/Assets/UI/Portraits/
UnityProject/Assets/StreamingAssets/Characters/
```

Ids are lowercase (`iris`). Unity asset names are PascalCase (`Iris`).

## How to run the blockout

Requires Blender 3.6+ with the default bpy build. From the repo root:

```
blender --background --python tools/blender/iris.py
```

FBX lands in `UnityProject/Assets/Characters/Iris/Iris.fbx`.
Then in Unity: **Valley → Import Character Blockouts** and
**Valley → Build Dialogue Demo Scene**.

The mesh is a coded blockout (primitives, Humanoid-named bones, shape keys).
It is not a finished sculpt. Each `model_spec.md` lists the manual TODOs.

## How to add a 7th character

1. Pick a new lowercase id that is not one of the twelve persona cards unless you are promoting an existing card (`silas`, `magnus`, `hale`, `clara`, `theo`, `hazel` already exist as thin cards in `ai_schemas/personas/`).
2. Copy `characters/iris/` to `characters/<id>/` and rewrite every file. Do not reuse another villager's catchphrases.
3. Add a row to `_relationships.md` and a paragraph to `_world.md`.
4. Add `<id>` to `tools/blender/_roster.py` and run `python3 tools/blender/emit_scripts.py` (or copy `iris.py` and change the PARAMS block).
5. Add portrait keys to `portraits_map.json`. Only original or CC0/permissive images. If a face is missing, add a `MISSING` prompt. Do not trace another game.
6. Copy the five text files into `UnityProject/Assets/StreamingAssets/Characters/<id>/`.
7. Run **Valley → Build Dialogue Demo Scene** so the prefab and animator exist.
8. Add one sample Q&A block of at least 15 pairs to `ai_persona.md`, and a line in `docs/ASSETS.md`.

## Dialogue contract

The model must answer only:

```json
{"text": "one or two sentences", "emotion": "neutral"}
```

`emotion` is one of `neutral`, `happy`, `sad`, `angry`, `surprised`, `shy`.
C# rejects anything else and falls back to a scripted line.
