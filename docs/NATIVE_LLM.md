# Native LLM plugin (Valley AI)

Own thin wrapper over **llama.cpp (MIT), pinned to tag `b12466`**. It implements `UnityProject/NativeContract/ValleyLLM.h` unchanged.
PocketPal (llama.rn) and Noema are also built on llama.cpp, so there is nothing to copy from them; the models are plain GGUF files.

Files: `UnityProject/Native/ValleyLLM/` — `valley_llm.cpp` (engine), `valley_thermal.mm` (Apple thermal state), `CMakeLists.txt`, `tests/`.

Behaviour: one model at a time (switch = `valley_llm_shutdown` then `valley_llm_init`); Metal (all layers) on Apple, CPU elsewhere;
ChatML special tokens parsed; the KV prefix shared with the previous prompt is reused (fast repeated system prompts);
stops on end-of-generation or `<|im_end|>`; cancel returns partial text; UTF-8 never cut in the middle; errors: -1 not initialised,
-2 bad args, -3 load/tokenise failure, -4 prompt too long / context init failure, -5 decode failure.

## Verified / not verified
- VERIFIED locally (Linux CPU): builds, `valley_llm_test` passes on a tiny random GGUF (make_tiny_gguf.py, no downloads): not-initialised error, bad path, deterministic greedy, KV-prefix reuse, truncation, too-long prompt, cancel, shutdown + re-init.
- CI: `native-llm` (Linux, every change under `UnityProject/Native/`).
- NOT verified: Metal / iOS build (`native-llm-ios`, manual workflow), real Qwen output quality, speed and heat on iPad. Needs a Mac build + the real GGUFs.

## Models
Real GGUFs are never in git. Development: download from Hugging Face (Qwen/Qwen2.5-1.5B-Instruct-GGUF `q4_k_m`, Qwen/Qwen2.5-0.5B-Instruct-GGUF `q5_k_m`). Production hosting (first-launch download / Background Assets) is still to be decided.
