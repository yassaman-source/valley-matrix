# DIALOGUE_DRAMA.md: Mass Effect-style prepared conversations (Claude, updated 2026-11-16)

**Status: core built and CI-tested (`Core/AI/Dialogue.cs`). Not wired to any scene or UI yet (no scenes exist). The mature tier is OFF by default.**

## What the owner asked (2026-11-15/16)
Prepared conversations per villager, up to 5-6 answers like a dialogue wheel, sorted from warm to harsh, with loyalty and violence (pressure) as the two axes the answers move.
The 1.5B model prepares them ahead and they stay cached; the Matrix lane updates the villagers' cards; when the device is hot the game switches to the 0.5B (see `docs/DUAL_MODEL_THERMAL.md`) and warns the player.

## How it works
```
Matrix lane (1.5B only, cool, background)           Meeting
 scene job: OPENER + one answer per tone             show opener -> player picks one of 5-6 answers
 replies job: the villager's reply to each answer    cached reply = instant; missing = live (NPC lane, about 2 s on 1.5B)
 scenes saved with the game (GameState.Scenes)       rules apply the tone effect; a "chose" event goes to the village log
```
- **Six tones, wheel order:** Kind, Loyal, Neutral, Curious, Firm, Harsh. Loyal appears only once trust is 2 or more. An adult villager in a mature game gets 5, then 6 answers.
- **Effects are a fixed table, not the model:** Kind +1 loyalty; Loyal +2; Firm -1 loyalty and +1 menace; Harsh -2 and +2. Loyalty -10..10, menace 0..10, saved on the villager (`NpcMemory`).
- **Staleness:** a scene is stale when something new happens with that villager after it was written. Stale scenes are rewritten (Matrix lane) or the reply is live.
- **Failures:** a scene that fails the parser or the gate 3 times in a row pauses until 10 new events happen.
- Every line (opener, answers, replies) passes `OutputGate`. A refused line is dropped; a scene that lost more than one answer is thrown away. Nothing is hand-written.

## Safety rules in C# (not in the model)
1. **Children never get Firm/Harsh answers or the relaxed word list.** `DialogueRules.AllowsHardTones` is false for `tier == "child"`, for age under 18 and for an unknown age.
2. **Mature = off by default.** `SceneWriter.Mature` / `NpcConversation.Mature` must be switched on by the game for a confirmed adult (`Strict` false). A strict player never gets the hard answers.
3. **The gate's mature tier is small:** it only relaxes verbal menace and drink/weapon words ("kill", "shut up", "idiot", "hate you", "threaten", "weapon", "beer", "drunk", "alcohol", " gun"). Sex, nudity, drugs, and physical violence against people ("beat", "slap", "spank", "whip", "belt", "humiliat") stay refused for everyone.
4. Violence stays verbal/implied. The prompts forbid violence against people, sexual content and anything about children.

**Open question for the owner:** Grok's dual-model doc says "+18 / uncensored content (cancelled)". The mature tier is built but dormant until you confirm 18+ and the App Store age rating. The uncensored-model idea is not used.

## Cost (iPad M1 sustained: 1.5B = 405 prompt / 23.8 generation t/s)
| Job | Tokens out | GPU time |
|---|---|---|
| Scene (opener + up to 6 answers) | about 100 | about 5 s |
| Replies for all answers | about 180 | about 8 s |
| Live reply when missing | about 30 | about 2 s (1 s on the 0.5B) |

About 13 s of GPU per prepared villager. The Matrix lane gets about 6900 tokens per 24 minute game day (after the governor), so the whole cast fits in theory, but only villagers the player is likely to meet next should be prepared (heat). Estimates from benchmarks, not measured on real scenes; Grok's suite should count real tokens.

## Not done / next
- A scene to put it in, and UI for the wheel (TextMeshPro).
- Choosing which villagers to prepare (schedule/location), and calling `SceneWriter.Request` from `AiController`.
- Two-level trees (follow-up answers after a reply): not built; about 3x the cost.
- Dark roles (stalker, graveyard keeper): need persona cards with the same child red lines. Not started.
- The reply prompt still uses the shared "kind" rules for live replies; Grok's quality pass should check Firm/Harsh replies are not too soft.
