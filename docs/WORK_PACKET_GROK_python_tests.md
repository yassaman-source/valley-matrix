# Work packet for Grok: Python measurements for the AI lanes (Claude, 2026-11-11)

Goal: replace guesses with numbers. Python only, on a laptop or server with llama-cpp-python and the same GGUF the game will use
(Qwen ~0.5B Q4). Put results in `docs/measurements/` (CSV or md). Do NOT commit model weights.

1. **Real prompt sizes.** Build the NPC prompt exactly as `PersonaPrompt.BuildChatML` does (cards in `ai_schemas/personas/`, with a Matrix note of 160 chars)
   and the two Matrix prompts from `MatrixWorker.cs` (digest, grow). Count tokens with the Qwen tokenizer. Report prompt tokens and generated tokens per job.
   Compare with the budget: NPC line 60, digest 48, grow 40 tokens.
2. **NPC line quality and safety.** For 24 cards x 5 situations x 3 moods, generate 1 line (temperature 0.7). Run it through a Python port of `OutputGate`
   (rules in `Core/AI/OutputGate.cs`). Report: pass rate at attempt 1/2/3, most common refusal reasons, average words, and 20 lines judged "in character". Flag any unsafe line that PASSED.
3. **Player lane accuracy (English).** 60 prompts like "farm chores", "explore the forest", "catch fish", "bake a cake and bring it to Jasmine", plus 15 ambiguous ones.
   Model gets the closed step list from `PromptSteps.cs` and must answer with step ids only. Report exact-match rate and how often it invents a step (invalid ids). Compare with `RulePromptClarifier`.
4. **Matrix hallucination.** Use 30 synthetic event lists (format of `WorldEvent.ToText`). Count notes that add facts not in the list or name a villager that is not in it.
5. **Speed on the machine you use**, labelled clearly as NOT the device: generate tok/s and prefill tok/s.

Real iPad M1 / iPhone 17 numbers still need a device run (tok/s, `thermalState` over 10 minutes, memory). See `docs/DEVICE_BUDGET.md` section 8.
