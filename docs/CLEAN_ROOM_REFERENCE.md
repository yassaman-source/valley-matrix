# Clean-room reference: what a small farming-and-family sim needs

This replaces any study of existing commercial games. It is an original, generic checklist of the *genre*
(features no one owns), written so that implementers never need to look at, decompile or copy any other game.
Everything below must be built from scratch with original names, numbers, art and audio.

## Rules of the room
- Do not consult, decompile, record or trace a commercial game's code, data, maps, text, art or audio.
- Rules of a genre (grow crops over days, seasons, friendship points) are free to use. Specific expression
  (names, maps, dialogue, tuning tables, sprites, music) is not.
- If you are unsure whether something is too close to an existing game, change it until it is clearly your own.

## Minimal vertical slice (build in this order)
1. **Clock:** day, season, year; one tick advances crops, NPC schedules and the child's needs. (`Core/Calendar`)
2. **Farm:** till, plant, water, grow in stages, harvest, replant. (`Core/Farm`)
3. **Inventory and economy:** stackable slots, a shipping box, a daily income summary. (`Core/Items`)
4. **Villagers:** schedules, friendship values, 3-4 scripted lines per situation (the model only rewords them). (`ai_schemas/personas`)
5. **Child:** needs and mood, a closed set of safe parenting responses. (`Core/Psychology`)
6. **Prompts:** the player writes a short request, the game turns it into ordered steps and does them. (`Core/Prompt`)
7. **Save/load:** versioned JSON with a migration per version. (`Core/Save`)
8. **One festival and one weather type** to prove the calendar can drive events. (`Core/Calendar/FestivalCalendar`)

## Acceptance checklist for the slice
- A new game, 7 in-game days, a save and a load produce the same state.
- With the model disabled, every villager still answers (scripted fallbacks).
- No model output can change game state without passing a validator.
- `dotnet test` and `python3 tools/validate_personas.py` pass.

## Originality checklist before any release
- All character names, place names, item names and dialogue are your own (or generated and reviewed).
- All art and audio are original, or licensed for commercial game use with the license kept in `docs/ASSETS.md`.
- No file in the repo came from a game disc, a ROM, a ripped asset pack or a decompilation.
