# Asset log

| asset | source | license | used? |
|---|---|---|---|
| Drive `Characters/Ann.webp` | third-party game sprite sheet | not owned, not CC0, all rights reserved to the rightsholder | NO |
| Drive `Characters/Elli.webp` | same | same | NO |
| Drive `Characters/Karen.webp` | same | same | NO |
| Drive `Characters/Mary.webp` | same | same | NO |
| Drive `Characters/Popuri.webp` | same | same | NO |
| Drive `Characters/Ch_Popuri_(Harvest_Moon-_FoMT).png` | filename itself names the game | same | NO |
| Drive `Characters/text.txt` and Notes pasteboard | wiki-style text about those same characters | not a license to reproduce characters, plots, or schedules | read, not copied |
| `Assets/UI/Portraits/*_neutral.png` and four `*_happy.png` | original generations for this project, 2026-10-15, from the written look blocks in `ai_schemas/personas/` | original project art; confirm the image tool's terms before a store release | YES |
| Missing expression portraits | not generated (tool limit) | n/a | prompts only, in `characters/portraits_map.json` |
| Blender blockout FBX | not exported in this session (Blender is not installed here) | code is original | script only |
| GitHub tree before this commit | no character images, per `docs/NPC_CHARACTERS.md` | n/a | confirmed |

Do not add game-disc rips, third-party game textures, or traced turnarounds.

| ella, mary, jasmine busts (neutral + happy, 512×512) and concept_front; sherry_neutral 512×512 | imagine text-to-image (neutrals) and imagine image-to-image (happy + concept_front from the neutral), 2026-10-20. Seed: none returned; the tool has no seed parameter. Prompts below. | original, from look blocks. Confirm the image tool's terms before any store release | YES for the seven busts and three concepts listed; the rest of the twelve are not generated |

### Batch 2026-10-20 — ella, mary, jasmine, sherry neutral

Tool: imagine text-to-image for each neutral; imagine image-to-image for happy and concept_front, source = that character's neutral, so the face would match. Date: 2026-10-20. Seed: not exposed by the tool. Original, from look blocks. Confirm the image tool's terms before any store release.

The tool rendered soft stylized 3D, not hard-facet low-poly. Palette hex codes from each `look.palette` were in the prompt.

Neutral prompts (text-to-image, square):

- ella: Adult, about 23, slim. Very long thick glossy brown curls, pinned back on one side with one small clip. Warm brown lively eyes, long lashes. Heart-shaped face, small dimple on the left cheek. Neutral closed mouth. Light-warm skin with a hint of pink in the cheeks. Soft pink t-shirt #E8A0B4, cream flour-dusted store apron #F5E6D3, brown #7A4B2E at the waistband. Price-tag stickers on one sleeve. Palette only #E8A0B4, #7A4B2E, #F5E6D3. Shared style line: stylized low-poly 3D bust, cozy valley game, three-quarter, plain light-grey background, no text, original face, no extra features.
- mary: Adult, about 22, lean athletic. Short black pixie #2B2B2B, one strand over the forehead. Dark sharp eyes. Thin round glasses. Light olive skin, sun-touched nose, angular cheekbones. Neutral closed mouth. Olive work shirt #6B7F4E over a grey tee. Leather wrist cuff #C9B79C. Palette only #2B2B2B, #6B7F4E, #C9B79C.
- jasmine: Adult, about 24. Long wild violet curls #7B3FA0, ribbon. Large dark violet-brown eyes. Porcelain skin, rosy blush. Soft oval, full lips, tiny beauty mark by the mouth. Neutral closed mouth. Black bodice #1A1A1A over a plum blouse, lace gloves, silver locket, pale lilac #E8D5F0. Modest. Palette only #7B3FA0, #1A1A1A, #E8D5F0.
- sherry: Adult, about 25, slender. Long red hair, braided knot at the crown, back loose, wooden comb. Green eyes with gold flecks. Fair skin, light freckles, gentle oval, small nose. Neutral closed mouth. Cream embroidered blouse #EFE3CC, green laced wool vest #4F7A4B, herb pouch. Palette only #A8452C, #4F7A4B, #EFE3CC.

Happy prompts were image edits: same person and clothes, change only the expression (ella bright smile with left dimple; mary crooked half-smile; jasmine big warm smile).

Concept prompts were image edits to a full-body front A-pose with the rest of the written outfit (ella brown trousers and white sneakers; mary cargo trousers, scuffed boots, back-pocket book; jasmine long purple-black skirt and ankle boots).

Not in frame, not invented: mary's paperback is on the concept only as a back pocket and does not read clearly from the front. Ella's dimple is on the happy bust. Sherry's wicker basket and rust skirt are bust-cropped.

Image tool limit stopped the batch before sherry happy, sherry concept_front, and sara onward. Exact prompts for those are in `characters/portraits_map.json` under `MISSING`.
