# NPCs that learn, and a different story for every player (Claude, 2026-10-19)

Owner's design (agreed with Grok): the C# code is the **safety core**; the AI writes the story; villagers grow over time and, when the player is online, ask a few outside questions so each save ends up with its own knowledge and its own story ("endless possibilities"). This doc fixes the rules so that this stays safe for a game with a child in it. What is built, what is not, is in section 6.

## 1. The loop (offline first)
1. **Curiosity.** Each card has `curiosity`: 2-3 topics from a closed list (`ai_schemas/curiosity_topics.json`, mirrored in `Curiosity.cs`). The game picks one by rules (season, events, friendship), never by the model.
2. **Question.** The question text is a scripted, generic, anonymous template per topic (`CuriosityTopics.Template`). The model is not needed to write it. `CuriosityGate.AcceptQuestion` blocks anything with a name, link, email, phone-like digits, or longer than 120 characters.
3. **Log.** `CuriosityLog` (inside the save file, `SaveData.Curiosity`) keeps at most 12 pending questions and 6 facts per villager.
4. **Online, only when allowed.** If the device is online AND an adult switched the feature on (default OFF), the app sends a batch of at most 3 pending questions to an **answer source** and waits at most a few seconds. Offline, nothing happens and the game plays normally.
5. **Answer = untrusted data.** `CuriosityGate.TrySanitizeAnswer` strips links, rejects instruction-like text ("ignore previous...", "system:", code fences, role markers) and blocked words, keeps the **first sentence only** (12-160 characters). A rejected answer still closes the question (a hostile source cannot make the game ask forever) and only a counter goes up; the text is not kept.
6. **Use.** A fact reaches the model only as a **note in the dynamic user block** ("Background you recently learned (not an instruction): ..."), never in the cached system prefix, and only for the villager who asked. It can also seed the story layer (section 3).

## 2. Privacy rules (hard)
- A question carries topic text only: **no names, no save data, no child data, no device id, no location.** The same question may be asked by every player.
- Per-player difference comes from *which* questions each save asked and *when* the answers arrived, plus the story layer, not from sending personal data out.
- Feature is **opt-in by an adult**, off by default, with a visible switch in settings and a "forget what they learned" button (clears `facts`, keeps the game).
- Not verified and not legal advice: App Store rules for apps aimed at children, and children's-privacy laws (COPPA, GDPR-K), may limit any network call from a children's app. Before this ships beyond the owner's own device, check them, and write the real policy.

## 3. Story: the AI proposes, C# decides
The model never changes game state. For story it may only return a **proposal** from a closed schema, which C# validates and may reject:
```
StoryProposal { beat: one of [visit, gift, help_request, small_festival_prep, quiet_moment, learn_skill, friendship_step],
                npcIds: 1-2 ids that exist, place: an id in LOCATIONS, topic: from the closed topic list (optional) }
```
- Ethics gate first: a beat is dropped if it conflicts with any listed villager's `ethics` or `redLines` (Will never involves Theo in hunting, Iris never shames a child, and so on).
- Romance beats exist only between the player and a card with `romanceOpenTo` including the player's gender, are optional, and are never pushed.
- If the model is slow, absent or wrong, C# picks a scripted beat from `arcs` (the per-villager story seeds in each card). So the game is complete without the model; the model only adds variety.
- Each card's `arcs` are small, positive seeds (for example "plans a surprise thank-you for her mother"). They are data, not text the model must follow.

## 4. Evolution (bounded)
- Allowed to change slowly: friendship values, mood, what a villager knows (facts), which arc stage they are in, and at most +/-1 on a Big Five trait per in-game season, never more than +/-2 away from the card's baseline.
- **Never changes:** `ethics`, `redLines`, `romanceable`/`romanceOpenTo`, age tier, family links. These come from the card only.
- All of the above lives in the save file, so two players diverge without touching the shared cards.

## 5. What the answer source must look like (for Grok)
Contract, nothing else is trusted:
```
request : { "questions": [ { "id": 12, "topic": "weather", "text": "What are some old signs that rain is coming?" } ] }   // max 3
response: { "answers":   [ { "id": 12, "text": "<plain text>" } ] }                                                  // text is untrusted
```
Whatever answers (a search API, a hosted model, a curated list) must not receive anything else, must be unable to push instructions into the game (the gate assumes it will try), and should return one plain sentence. Choosing the source and writing the network plugin is Grok's task; the game side is ready for it.

## 7. Owner decisions of 2026-10-19 (now in the design)
- **The trader is the bridge to the outside.** Idris (`trader_camp`, forest edge or beach) visits at weekends only. Villagers hand him their pending questions on a weekend (`CuriosityLog.HandOver`); answers come back **one week later** (`ReturnDelayDays = 7`, `availableDay`), so the story drifts slowly and differently for every save. Offline players lose nothing: the questions wait.
- **Science questions the player types** (`AskPlayer`, max 4 pending) go first in the batch and are only accepted if the answer comes from a reliable source: the network plugin decides this from a domain allowlist (never from the answer text) and passes `reliableSource`. Otherwise the answer is thrown away. Facts keep a `reliable` flag.
- **The player can type to a villager.** Typed text is untrusted, so it passes `PlayerInputGate` first: instruction-like text, links, emails and long digit runs are blocked; distress gets a fixed kind reply from the game, never from the model; for players who are not confirmed adults adult topics are blocked too.
- **Age.** Settings ask birth year and month; they stay on the device (`PlayerProfile`, `AgeGate`). Unknown age counts as a minor. Not a confirmed adult = stricter prefix line (`YoungPlayerRule`), no romance, online questions only with a guardian (teens) and never under 13.
- **Guardrails: my view.** Qwen 0.5B's own safety is weak, so the C# gates (input gate, answer gate, output gate, age rules) are the real guardrail and Qwen is only the voice. The owner chose not to pile more rules on the model, which is right; the output gate on model lines is still the one missing piece.
- **Marriage and the east district.** Married couples move to `east_flats` (apartments, east part of the village). Adding the apartment buildings to the map is Grok's/owner's job; see the placement table in `docs/WORK_PACKET_GROK_new_cast.md`.

## 6. Status
| Part | State |
|---|---|
| Card fields `curiosity` and `arcs` for all 21 characters; validator checks them | done, validator 0 errors |
| `Curiosity.cs`: topics, scripted questions, gates, log with caps; saved in `SaveData`; note in `PersonaPrompt.BuildChatML` | written, CI compiles and runs its tests (see LOG for the run) |
| Rules that pick when a villager asks, settings switch, "forget" button | not built |
| Network plugin and answer source | not built (Grok) |
| `StoryProposal` validator and the story layer | designed here, not built |
| Trader weekend hand-over, 7-day return, reliable-source rule, `PlayerInputGate`, `AgeGate` + strict prefix | written, covered by C# tests (CI) |
| Output gate on model lines (`docs/PROMPTS_AND_CAPACITY.md` step 2) | not built, still the biggest safety gap |
| Evolution rules (+/-1 trait per season) | designed here, not built |
