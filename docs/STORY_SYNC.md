# Story sync by copy-paste (no server, no key)

Owner idea 2026-11-22. The player pastes a game-made file into THEIR OWN AI (Claude, Grok, ...), and pastes the answer back. The AI knows the player's interests, so villagers can care about them. Nothing is sent by the game.

## Flow
1. Screen with tick boxes and the `StoryExport.Warning` text (adults only: `StoryFormat.Allowed`). Options: scores, recent notes, "AI asks me about my interests", in-game birthday (off), player name (off).
2. `StoryExport.Build` -> `ai.md`: instructions for the AI, closed lists, output format, game date, the villager cards (+ scores/notes if ticked). It carries `export_id` (E0001...) and `stamp` (`yyyy-MM-dd HH:mm`, from the device clock) which the AI must copy exactly; the AI never uses its own clock. Any number of exports per day. The output file name is `output_<date>_<HHmm>.md`.
3. The AI first asks the player 2-3 short questions about what they like (never guesses from its memory; no health, money, religion, politics, sexuality, real names, work, school, location), then answers with the file.
4. `StoryImport.Apply`: wrong header / old `export_id` / wrong stamp = nothing changes. Bad single lines are skipped and listed in `Problems` (the player can hand them to the AI). Good lines are stored in `StorySyncState` (saved): interests (max 6 tags, sensitive ones dropped), per-villager `mood / topic / link / seed`, up to 2 planned village events (1-7 days).
5. `NpcConversation.Story` adds one short line (mood, interest, seed) to a villager's background. Seeds pass `OutputGate` (strict for children or a not-adult player).

## Format the AI writes
```
VALLEY-SYNC v1
export_id: E0007
stamp: 2026-11-22 18:30
interests: gardening, jazz
village_event: market_day | in 2 days | A traveller is selling rare seeds.
npc: mara | mood: wary | topic: music | link: jazz | seed: Mara hums a slow tune while she polishes the glasses.
```
Only these lines are read; everything else (chatter, code fences, "ignore previous rules") is ignored. The answer is data, never instructions.

## Also in this change
- Birthday in the GAME calendar (`PlayerProfile.birthdaySeason/birthdayDay`, `BirthdayRules`): on that day one village event "player birthday" goes into the `WorldLog` so the Matrix and NPC lanes can congratulate. Real birth year/month stay in `PlayerProfile` for age rules only. `GameState.Profile` and `GameState.Story` are now saved (`SaveData.Profile` was never captured before).

## Not built yet
Unity screens (tick boxes, paste box, "last sync" label), real-clock injection (pass `DateTime.Now`), and the NPC prompt wording for the birthday. Not verified in Unity.
