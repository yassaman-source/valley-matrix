# Superseded (2026-10-18)

The six villagers in this folder (Iris, Daphne, Margot, Marta, Finn, Orlando) were Grok's first character bible.
The owner rewrote the cast: see `docs/NPC_CHARACTERS.md` and `ai_schemas/personas/*.json` (18 characters, the single source of truth now).

- Nothing in this folder was deleted, because `ai/`, the Blender blockout scripts, the Unity dialogue demo and `CharacterPrefabSetup` still point at these six ids (`iris`, `daphne`, `margot`, `marta`, `finn`, `orlando`).
- Marta carries over into the new cast (now Ela's mother, age and store unchanged); the other five are retired.
- Next step for Grok / whoever owns Unity: port `characters/<id>/` specs for the new cast from the persona cards, then switch `DialogueRuntime.characterId` (default `iris`) and the id list in `Editor/CharacterPrefabSetup.cs` to the new ids, and remove the old folders.
