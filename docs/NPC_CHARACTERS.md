# NPC characters, ethics and the lean AI path (Claude, 2026-10-15; cast rewritten 2026-10-18 by the owner's brief)

Data: `ai_schemas/personas/*.json` (21 characters: 10 romanceable youths, 7 parents, 1 single teacher, 3 children; original, English). Validate: `python3 tools/validate_personas.py`
(21 cards, 0 errors). C#: `Core/AI/PersonaCard.cs`, `UnityLayer/PersonaLibrary.cs`, tests `PersonaTests.cs` (CI compiles and runs them).

## 1. Where the characters come from (IP decision)
The cast is ORIGINAL. The original game's villagers were looked up only as archetypes (shy bookworm, gruff smith, sunny florist...);
no names, lines, designs or relationships were copied. Reason: the game must ship original names and art. Do not "restore" original names.

## 2. Ethics code (applies to every villager, enforced in three places)
1. Kindness without sugar-coating: villagers can be gruff, shy, nosy or mischievous, never cruel.
2. No physical punishment, humiliation, threats, isolation or shaming of a child, ever. Parenting advice maps only to the closed
   `Consequence` set (praise, small reward, extra story time, talk it through, make amends, lose a privilege today, quiet time together).
3. No adult topics in child scenes; Theo (age 8) stays in a child's world and says "I don't know" honestly.
4. No real medical/psychological advice: Dr. Hale and Sherry speak about in-game states only and point to a real doctor otherwise; Livia (librarian) never claims to be a doctor or therapist.
5. No debt traps or manipulative economy (Marta: fair buy/sell only; the `micro_loan` event type in Grok's prompt should be removed).
6. Romance is never pushed on the player (every romanceable card has that red line, validator-enforced). Only the ten adult youths can be romanced; parents and the child never can.
7. Will (hunter): hunting stays off-screen, no gore, never for fun, never hands a child a weapon. Bill's snobbery never turns into cruelty.
Enforcement: (a) `redLines` per card + global rules in every system prompt (`PersonaPrompt.GlobalRules`); (b) scripted `fallbacks` in
both languages for 4 situations, so the model is never required; (c) `tools/validate_personas.py` scans everything an NPC may SAY for banned phrases.
Not enforced yet (TODO): an output filter on model text (`NpcDialogue.GenerateLineAsync(accept: ...)` supports it; the word list isn't written).

## 3. The cast (rewritten from the owner's brief, 2026-10-18)
Ages are not shown in the game; the data keeps an internal number only for the adults-only romance rule.
`romanceOpenTo` = genders of the PLAYER who can romance the character. Player gender is chosen by the player.

**Five women (romanceable)**
| id | Name | Who | Look in one line | Open to |
|---|---|---|---|---|
| ella | Ella | daughter of Marta (general store) | long curly brown hair, pink t-shirt, brown trousers | male players |
| mary | Mary | daughter of Hanna (rancher), sister of Theo | short black hair, bookworm, tomboy manner | any |
| jasmine | Jasmine | daughter of Livia (librarian), sister of Peter | wild violet curls, black corset, long skirt, very girly; the most beautiful | any |
| sherry | Sherry | daughter of Dr. Hale | red hair half-up, folk dress | male players |
| sara | Sara | painter and sculptor, house outside the village | black hair with two brown-dyed front locks, paint-splashed layers | male players |

**Five men (romanceable)**
| id | Name | Who | Look in one line | Open to |
|---|---|---|---|---|
| gabriel | Gabriel | son of Magnus (blacksmith), the oldest | tall, blond, blue shirt + jeans | any |
| peter | Peter | son of Livia, brother of Jasmine, carpenter and tinkerer | lean, messy brown hair, goggles, canvas jacket (original look) | female players |
| tony | Tony | son of Jonas, fisherman with a wooden boat | broad, tanned, wavy black hair | female players |
| bill | Bill | son of Edmund (mayor), rich and cocky, camper | groomed light-brown hair, green outdoor jacket | any |
| will | Will | hunter, lives alone in the forest, orphan | tall, jaw-length dark hair, short beard, leather vest | female players |

**Families and the child (not romanceable)**
| id | Name | Role | Kids |
|---|---|---|---|
| marta | Marta | general store | Ella |
| hanna | Hanna | rancher (cows, pigs, chickens), widow | Mary, Theo |
| livia | Livia | librarian | Jasmine, Peter, Leo, Milo |
| hale | Dr. Hale | village doctor | Sherry |
| magnus | Magnus | blacksmith | Gabriel |
| jonas | Jonas | old fisherman | Tony |
| edmund | Edmund | mayor | Bill |
| theo | Theo | child (8), brother of Mary | |
| leo | Leo | child (8), Livia's elder son: soft-hearted bookworm, rose-pink hair tips | |
| milo | Milo | child (6), Livia's younger son: very shy, stuffed rabbit | |

**Single adult (never romanceable)**
| id | Name | Role |
|---|---|---|
| iris | Iris | school teacher, soft pink hair, home `iris_nook` next to the school; teaches Theo, Leo, Milo |

Family links are checked both ways by the validator (a mother on one card needs a child on the other).
Retired from the first cast: Margot, Silas, Iris, Clara, Finn, Daphne, Orlando, Nana Hazel (still in git history).
Parents are married except Hanna (widow); spouses are off-screen (no cards). Every card has `ethics` (2-4 short phrases, the first thing every line/decision is checked against) and `marital`. Prompt format and phone capacity: `docs/PROMPTS_AND_CAPACITY.md`.
Missing roles you may want later: a baker or cafe, a carpenter elder (Peter covers the trade for now).
Each card also has: values, likes/dislikes, knowledge limits, parenting view, relations (ids), hourly schedule (location ids), 4 fallback lines x 2 languages.
New map locations used by schedules: store, ranch, library, clinic, smithy, harbor, town_hall, art_house, forest_cabin, workshop, plaza, beach, lake, forest, waterfall (mine behind it), mine, school, iris_nook.

## 4. Lean AI path (what was cut and why)
Goal: natural-feeling NPCs on a ~0.5-1.5B model at ~12 tok/s shared by the whole town.
- **Rules own behavior, model owns wording.** Schedules, moods, friendship tiers, what NPCs do = deterministic C#. The model only phrases one or two sentences.
- **Cut from prompts:** backstory essays, slogans, personality-type names, long examples, history. Kept: role, 3 trait phrases, speech rule, ONE example, red lines.
- **Static prefix / dynamic suffix:** system block (~80-100 tokens, estimated by `validate_personas.py`) is identical every call so a native runtime can reuse its KV cache; the per-call user block is mood + friendship + situation (<80 tokens). Cache reuse is a hypothesis to measure, not a verified gain.
- **Output cap 60-80 tokens**, hard timeout, scripted fallback. At 12 tok/s one line costs about 5-7 s of the shared stream; lines are queued by priority (`AiJobScheduler`), only the few NPCs near the player get model lines, the rest use scripted/rule text.
- **Qwen2.5 ChatML** template used in `PersonaPrompt.BuildChatML` (`<|im_start|>system ... <|im_end|>`). Model confirmed by Grok's commit e29adbb (`docs/MODEL.md`): **Qwen2.5-0.5B-Instruct Q4_K_M** (~491 MB, "k-m" = the Q4_K_M quant), context 2048, default reply 80 tokens (`ModelConfig`). Use `ModelConfig.DefaultMaxTokens` as the cap for NPC lines.
- Research hints used (small, indirect evidence only): showing traits through speech and strong intensity words works better than naming a personality type, and personas that don't feed decisions become "cheap talk" (PsyPlay, arXiv 2502.03821; PCSP, arXiv 2605.23652). Hence personas also drive schedule/relations data, not just text.

Scheduler priorities (higher = sooner in `AiJobScheduler`): proposal NpcLine 50 > ChildEvent 30 > VillageMatrix 10 (Grok's value) > Ambient 5. Grok's `DailyCitySnapshot`/`VillageMatrix` C# (commits 6bc251a, 0de12ca) calls the same `TokenBudget`/`AiGateway` API; I checked the member names match, not that it compiles.

## 5. Not done / next
- NPC runtime in C# (schedule movement, friendship tiers, mood), a fixed-seed picker for fallback variety, a model-output filter, friendship-gated openness (Will, Sara).
- Copy personas into `Resources/Personas/` (sync step), unit tests run.
- Grok: `NPCDialogueSystem.swift` should consume these cards instead of its own prompts (see `docs/review/`).

## Sources
- PsyPlay: Personality-Infused Role-Playing Conversational Agents, https://arxiv.org/pdf/2502.03821
- The NPC Personalization Scaling Gap (PCSP), https://www.alphaxiv.org/overview/2605.23652
