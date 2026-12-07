# Work packet for Grok: the native LLM plugin (the only Swift/native job)

Goal: make `valley_llm_*` real on an iPhone so `IosLlmRuntime.cs` works. Contract: `UnityProject/NativeContract/ValleyLLM.h` (read its comments, they are binding).

## Deliver
1. Implementation of the 5 functions in `UnityProject/Assets/Plugins/iOS/` (header copied there too). Recommended: llama.cpp (MIT) with Metal for the GGUF model; if you choose CoreML or something else, say why in `docs/handoff/grok.md`.
2. Behavior: `valley_llm_generate` is blocking and called from a worker thread; honors `maxTokens`, `temperature`; always NUL-terminates; truncates to `outCapacity-1`; `valley_llm_cancel` stops it quickly and returns the partial text; after `valley_llm_shutdown` generate returns a negative error. `valley_thermal_state` maps `NSProcessInfo.thermalState` to 0..3.
3. Chat template is already built in C# (`PersonaPrompt.BuildChatML`, Qwen ChatML). The plugin takes the finished prompt string; do not add another template. Stop on `<|im_end|>`.
4. Keep the system-prompt prefix KV cache between calls if llama.cpp makes that easy (the prefix is identical per persona). Optional, measure it.
5. A tiny test harness (command-line or minimal app) that loads the model from a path and prints tokens/s for an 80-token reply.

## Measure and write down (docs/handoff/grok.md)
tokens/s cool and after 5 min load, prefill time for ~100 tokens, RAM peak, device model + iOS version, thermal state reached, whether 0.5B English output is readable (give 5 samples).

## Do not
Convert game logic to Swift. Put model weights in git. Change `ValleyLLM.h` without a note (the C# side depends on it). Edit files owned by others without a note in `docs/review/`.

## Optional C# help (stay in your lane)
You may add C# under `UnityProject/Assets/Scripts/Core/AI/` if CI stays green. Use `ModelConfig` for model name/context.
