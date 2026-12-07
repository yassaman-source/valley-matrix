# Valley Matrix - project notes

Non-commercial hobby project. All content is original.

## Vision

- Farming, relationships, a small village economy, and raising a child.
- Local on-device AI: free-form NPC conversation, child psychological tracking
  (encouragement, neglect, generosity), village events that react to the player.

## Plan

1. **Core:** deterministic pure-C# game rules (`UnityProject/Assets/Scripts/Core`).
2. **AI module:** one small quantized model shared by several roles; each NPC answers in its own voice from a persona card.
   Model/runtime choices are tracked in `docs/MODEL.md` and `docs/NATIVE_LLM.md`.
3. **Parenting module:** logs, scoring, reward / consequence rules in `ai_schemas/` and `Core/Psychology`.
4. **Target:** Unity (URP, Metal) on iOS.

## Layout

- `ai_schemas/`: JSON schemas and persona cards
- `UnityProject/`: the game
- `ai/`: reference Swift engine and prompts
- Art assets: original only; never commit third-party game data.
