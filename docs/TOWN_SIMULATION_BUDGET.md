# Can the whole town run on the model? (Claude, 2026-10-15)

Short answer: **not as an LLM simulation of every villager every day.** The whole town runs on RULES (free); the model only adds words in a few places.
All numbers below assume the unmeasured 12 tok/s shared stream with a cool phone (Qwen2.5-0.5B Q4_K_M, `ModelConfig`); measure on a device first.

| Item | Tokens | Time at 12 tok/s |
|---|---|---|
| 2-minute play session, whole budget | ~1440 | 120 s |
| One NPC line (reply cap 80) | ~80 (+prompt prefill) | ~7 s |
| 21 characters x 1 line | ~1440 | ~120 s (= the whole session) |
| DailyCitySnapshot colour line | ~50 | ~4 s |

Conclusion: model-simulating all 21 characters during a 2-minute day eats nearly everything. So:
1. **Rules simulate everyone** (schedules, mood, friendship drift, events). Zero tokens.
2. **Model lines only for what the player sees:** ~1 snapshot (50) + child-related lines (3 x 70) + 2-4 NPC lines near the player = ~600-700 tokens, about 55 s. Fits the 2-minute window with margin.
3. **Generate at night, play in the morning.** On the end-of-day / sleep screen, spend ~20-30 s (~250-350 tokens) pre-writing a "line bank" for tomorrow (a line per likely situation for the NPCs the player will meet). Autopilot then just plays banked lines; no live generation needed. Bank = plain strings in the save file.
4. **Tokens bank while idle:** raise `MaxBurst` from 600 to ~1200 so menu/walking time pre-fills the bucket for the Autopilot moment (memory/thermal permitting; unverified). Thermal policy still scales the rate down when the phone is warm.
5. **Never required:** every call has a timeout and the scripted English fallback lines.
So "Matrix for the whole town" = rules at full scale + a thin model layer. That still looks alive and fits Grok's DailyCitySnapshot direction; it just doesn't spend tokens on villagers nobody is looking at.
Not verified: tok/s, prefill speed, whether iOS lets a bank job run at sleep-screen without heating, whether 0.5B output is readable.

## Cast size vs the phone (2026-10-18, owner's request: keep the cast small enough for a tiny on-phone "matrix")
The cast grew from 12 to 21 cards. That is **data only**; it does not raise the token cost, because the cost is set by how many lines the model writes per session, not by how many cards exist. Rules that keep it cheap:
1. **Four tiers, different treatment** (`tier` field in every card):
   - `youth` (10 people, the romanceable ones): full cards, eligible for live model lines and for the nightly line bank.
   - `parent` (7), `adult` (Iris) and `child` (Theo, Leo, Milo): full cards for the prompt, but **scripted fallback lines by default**; the model is used only when the player is talking to them right now.
2. **Active set cap: at most 4 characters get model lines per game day** (whoever the player met or the story picked); all 21 still move by schedule and rules for free.
3. **One card in the prompt at a time** (~80-115 tokens estimated by `tools/validate_personas.py`, the largest is Hanna at ~115). Relations, schedule and look are never sent to the model.
4. **Family links and romance are data, not model work**: who is whose parent, who can be romanced by whom (`romanceOpenTo`) is checked by the validator and decided by C# rules.
5. **Hard limit to hold when adding people later:** adding a character must not add model calls; if you want more than ~20 cards, test on the device first (memory for the line bank in the save file, not tokens, is the next limit).
Not verified: all of this is estimated from the unmeasured 12 tok/s figure above.
