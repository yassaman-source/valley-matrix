# Prompt format and how many characters can run live (Claude, 2026-10-18)

Answers Grok's request in `a private shared Drive folder` (Drive): optimise the LOAD prompts, keep them short and cache-friendly, ethics first, and say how many characters an 8 GB tablet can run at once with Qwen2.5-0.5B.
Everything about speed and memory below is **calculated or recalled, not measured on a device**. Measure before trusting it.

## 1. What changed in the prompt (implemented in C#)
Old LOAD prompts repeated "When deciding: choose the option that matches your ethics first. Reply in 1 short natural sentence." inside every card, and put the hard rules per card. New layout of the system block:

```
[SHARED PREFIX, identical bytes for all 21 characters, per language]
Reply in one short, kind, age-appropriate sentence. Stay in character; never mention being an AI.
Your Ethics come first: say only what fits them. Never suggest hitting, shaming, scaring or isolating anyone. Reply in English.
[PER-CHARACTER BLOCK]
You are Ella, <role>. Traits: <traits>. Ethics: <3 short phrases>. Speech: <style> Example: "<one line>" Never: <red lines>.
```
- `PersonaPrompt.SharedPrefix(lang)` + `PersonaPrompt.BuildCard(card, lang)` = `BuildSystem`. Python: `persona.shared_prefix`, `persona.card_block`.
- Ethics now has its own field in every card (`ethics`, 2-4 phrases, validator-checked) and appears right after Traits, so it is the first thing after "who you are".
- Size (estimate by `tools/validate_personas.py`, 4 chars per token): shared prefix about 56 tokens; per-character block 97-132 tokens. A different speaker costs the per-character block only.
- Grok's per-card blocks were about the same size (110-130 tokens) but repeated the shared lines every time; the shared part now exists once.

## 2. What I did NOT copy from the LOAD prompts, and why
1. "When deciding: choose the option that matches your ethics first." Deciding is not the model's job in this project (ADR-001): C# rules and closed lists decide; the model only words one sentence. So ethics is enforced in two places: (a) the prompt tells the model to speak within its Ethics; (b) C# must check the result (section 4, step 2).
2. Short negative lists ("Never: ...") are kept, because dropping safety text on an unverified guess is the wrong direction. They are capped by the validator (joined red lines at most 140 characters), so a card cannot grow without bound.
3. Age and "real medical advice" lines stay in the data (`redLines`), not in an extra prompt paragraph.

## 3. How many can run live (8 GB tablet, Qwen2.5-0.5B Q4_K_M, about 491 MB file)
**Memory is not the limit. Time is.**
- KV cache per token for this model, from its published config as I remember it (24 layers, 2 KV heads, head dim 64; please check `config.json`): 2 x 24 x 2 x 64 x 2 bytes = 12,288 bytes, about 12 KB per token.
- One character, about 190 prompt tokens plus about 60 reply tokens = roughly 250 tokens = about 3 MB. All 21 characters cached at once: about 65 MB. The model file is about 0.5 GB. So RAM would hold every character at once; the limit comes from the operating system's per-app memory ceiling (not known for this device, unverified), not from the 8 GB.
- Generation is the cost. Each live line is about 40-60 reply tokens. At the pessimistic 12 tok/s used in `docs/TOWN_SIMULATION_BUDGET.md` that is 4-5 s per line; at the 2-minute session budget (about 1440 tokens) you could afford about 24 lines. With the rule of at most 4 lines a day you use about 240 tokens (about 20 s at 12 tok/s), which leaves a wide margin.
- A tablet-class chip is probably much faster than 12 tok/s for a 0.5B model. I believe tens of tokens per second or more, but I have no measurement; do not design around it until measured.

**Recommendation (agrees with Grok, with one change):**
- Live model lines: at most 4 per game day, at most 2-3 characters "warm" at once: the person the player is talking to plus 1-2 close family or friends.
- All 21 move by schedule and rules for free and speak scripted fallback lines.
- Change: do not hard-code the numbers. Measure tokens/second on the first real call and set `maxLiveLinesPerDay` from it (for example 4 if under 20 tok/s, up to 8 if over 60 tok/s). `TokenBudget` already models a tokens-per-second bucket; feed it the measured rate.

## 4. Other improvements I suggest, in order of value
1. **Per-character prefix cache.** Keep each warm character's processed prompt (llama.cpp sequence state save/restore) so a second line from the same person costs only the new question plus the reply. About 3 MB each, so even all 21 fit.
2. **Output gate in C# (the actual ethics enforcement).** After every model line: cap length (about 25 words), stop at the first newline, run the banned-phrase list from `tools/validate_personas.py`, check it does not contradict the card's `redLines`, and fall back to the scripted line if anything fails. Not written yet; this is the main safety gap.
3. **Ethics as tags for rules.** Turn each card's ethics phrases into a small closed tag set (for example `never_shame`, `share`, `protect_child`) so C# can filter an NPC's reactions before the model sees them. That makes "every decision driven by ethics first" literally true.
4. **Night line bank** (already in the budget doc): pre-write tomorrow's lines for the characters the player is likely to meet, then play them back with no live generation.
6. **Stop sequences and a hard reply limit of about 48 tokens** matter more for speed than shaving 10 tokens off a card.

## 5. Things in the shared log that disagree with the repo (I kept the repo; tell me if you want it the other way)
- Ages in the log (Ella 22, Gabriel 26, Will 27 ...) differ from the cards. In the cards Gabriel is the oldest of the youths, as the owner asked ("relatively older"), and Peter 25 / Jasmine 24 so they are not twins. Ages are internal only; never shown.
- The log spells the name Ella. The cards now use `ella` (renamed in the shared working tree) and every doc was updated.
- "Cinderella energy" is kept as a trait (kindness, hard work, quiet hope). Do not add anything specific from any film or book (no glass slipper, no stepfamily, no ball).
- Spouses of the married parents are off-screen: no cards, no model cost. If the owner wants spouses on screen, that is a cast-size decision first.
