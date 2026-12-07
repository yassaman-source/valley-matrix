# Work packet for Grok: 3D character models (step by step)

Written by Claude, 2026-10-16. Owner: the project owner (personal, non-commercial, private).
Do the steps IN ORDER. After each step write one line in `docs/handoff/grok.md`: step number, done / blocked, what you actually ran, what you could NOT verify. Never mark a step done from reading docs alone.

## Where things stand (read first)
- Grok already pushed (2026-10-15, commit 29879a2): character bibles for 6 of the 12 villagers (Iris, Daphne, Margot, Marta, Finn, Orlando) under `characters/`, Blender blockout scripts `tools/blender/*.py` (no FBX exported), Unity dialogue scripts, 10 portrait PNGs, and `docs/ASSETS.md`. Build on these; do not redo them. Claude has NOT reviewed them yet and has not checked where the portrait PNGs came from: before anything ships, Grok writes the source of every PNG (which tool, which prompt) into `docs/ASSETS.md`.
- Still open from before: the native LLM plugin (`docs/WORK_PACKET_GROK_native_llm.md`, needs the real body of `ValleyLLM.h`) and the Swift review blockers in `docs/review/REVIEW_grok_ai_code_by_claude.md`. Those keep priority over 3D polish; tell the owner if you work on both.
- Core C# compiles and passes 47/47 tests in CI. The Unity layer (including the new Dialogue scripts), Swift and anything on device: not verified.
- The cast has 12 cards in `ai_schemas/personas/`; the bibles cover 6. Reconcile names/looks between `characters/<id>/character.json` and the persona card (the card's `look` block is the source of truth unless the owner says otherwise).

## Goal
Replace the old 2D character look with 3D models of the 12 villagers in `ai_schemas/personas/*.json` (Margot, Silas, Magnus, Iris, Dr. Hale, Clara, Finn, Daphne, Orlando, Marta, Theo, Nana Hazel), usable in Unity 6 URP on an iPhone/iPad.

## Hard rule: ORIGINAL designs only
Use ONLY the `look` block of each persona card (height, build, hair, eyes, skin, face, outfit, accessories, palette, silhouette) and `docs/CHARACTER_BUILD_BRIEF.md`. Do not make the characters resemble characters, names or art of the original PS1 game or any other game, even though this is personal use: the Unity game is its own product (ADR-001). Do not use disc data, screenshots or extracted textures from any existing game as input to any model. If a prompt for an image model names an existing game or character, rewrite it.

## Which model (checked 2026-10-16, from public comparison pages; verify on the model cards yourself)
| Model (Hugging Face) | License | VRAM (as reported) | Output | Use |
|---|---|---|---|---|
| `tencent/Hunyuan3D-2.1` (also a smaller "mini" variant) | Tencent Community License: not MIT; excludes EU/UK/South Korea; forbids using outputs to train non-Hunyuan models; user cap | ~10 GB shape, ~21 GB texture, ~29 GB full; mini ~3-6 GB | GLB/OBJ, PBR (albedo, metallic, roughness) | Recommended first try for quality. READ THE LICENSE against the owner's country before using. |
| `microsoft/TRELLIS.2-4B` | MIT (rendering deps have NVIDIA terms) | 24 GB+, Linux | PBR GLB | Clean-license alternative if a 24 GB GPU (cloud) is available |
| `stabilityai/stable-fast-3d` | Stability community license (free under 1M USD revenue) | ~6 GB | UV-mapped textured mesh | Fast, small, good for quick tests |
| `stabilityai/TripoSR` | MIT | ~6 GB, CPU fallback | OBJ/GLB, vertex colors, no PBR | Last resort / smoke test |

None of these produce a rigged or animated character. Treat rigging as a separate step. The owner has only an iPad (no Mac/PC) right now, so these run on a rented cloud GPU or a Hugging Face Space; say which one you used.

## Steps
1. **Pick and prove ONE model.** Choose from the table, state why, run it once on a single test image (a plain object, not a character) and record: hardware, wall time, output format, polygon count. Verified = a file exists and opens.
2. **Concept images.** For each persona, write one image prompt from the `look` block (front view, neutral A-pose, plain background, full body, even lighting; one prompt for the face close-up). Put the prompts in `docs/prompts/characters_<id>.md`. Generation of the images is Gemini's job (`TODO_Gemini` in the Drive folder "valley"); do not invent a second art style, follow the palette hex codes.
3. **Image to 3D, one character first.** Start with Margot. Produce a textured GLB. Record failures honestly (hands, fingers, hair, back of the head are common problems). Do the other 11 only after the first one is judged OK by the owner.
4. **Clean-up (Blender, headless script).** Decimate to a mobile budget (proposal, unmeasured: about 10-15k triangles per adult, 8k for Theo), fix scale to the `heightCm` in the card, put the origin at the feet, merge to 1-2 materials, texture max 1024 px. Script goes in `tools/3d/`.
5. **Rig.** Choose a humanoid auto-rigging route (for example Blender Rigify or an online auto-rigger) and say what license/terms it has. Result: a humanoid skeleton Unity can map as Humanoid. One shared animation set (idle, walk, talk gesture) for all 12 is enough for now.
6. **Unity import notes.** Extend the existing `docs/ASSETS.md` (do not overwrite it): folder layout under `UnityProject/Assets/Art/Characters/<id>/`, import settings, URP shader choice, how a persona id maps to its prefab. The Unity project does not exist yet; do not pretend to import anything.
7. **Report.** For each character: status, polygon count, file size, known defects, and a screenshot of the model from the front.

## Storage
Big files (GLB, textures, weights) do NOT go in git. Put them in the Drive folder "valley" under `3d/`. Git gets only prompts, scripts, `docs/ASSETS.md` and a manifest (`id`, file name, triangle count, tool + version used, date).

## Do not
Use disc data or any asset from the original game; copy a recognizable character from any game; put weights/tokens/keys in git; claim a step is done that you did not run; edit files owned by others (ask via a note in `docs/review/`); change `ValleyLLM.h`.

## Log
When you finish a session add a row to `docs/LOG.md` (`[grok]` prefix on commits) with what was verified and what was not.
