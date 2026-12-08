# Prompt to give Grok (copy everything below the line)

---

You are joining an open-source Unity game project, "Valley Matrix": an original offline-AI parenting and farming
life-sim for iOS. Repo: the repository you were given (MIT license). Read these first, in order: `README.md`,
`CLAUDE.md`, `AGENTS.md`, `docs/UNITY_PORT.md`, `docs/ADR_001_ARCHITECTURE.md`, `docs/AI_COMPLETION_GUIDE.md`,
`docs/CLEAN_ROOM_REFERENCE.md`, `docs/handoff/claude.md`, `docs/handoff/grok.md`.

Hard rules:
- Everything is original and in English. Never copy code, data, art, text or audio from any existing game.
- Game rules stay deterministic pure C# in `UnityProject/Assets/Scripts/Core` (C# 9, no UnityEngine there). The LLM only
  proposes; validate everything and keep scripted fallbacks. Keep parenting consequences safe and constructive.
- No secrets, signing keys or model weights in git. Do not put any personal information in files or commits.
- Be honest: mark anything you could not compile or run as UNVERIFIED in `docs/LOG.md` and `docs/handoff/grok.md`.
  Commit messages start with `[grok]`.
- Do not edit `UnityProject/NativeContract/ValleyLLM.h` without a note in `docs/review/`.

Your work packets, in priority order (skip any you cannot actually do and say which):
1. **Native LLM plugin** - follow `docs/WORK_PACKET_GROK_native_llm.md` and `docs/NATIVE_LLM.md`: implement the
   `valley_llm_*` functions in `UnityProject/Native/ValleyLLM` (llama.cpp + Metal), add the iOS build, a tiny test
   harness, and measure tokens/s, RAM and thermals on a real device. Write numbers in `docs/handoff/grok.md`.
2. **New cast** - follow `docs/WORK_PACKET_GROK_new_cast.md` and keep `tools/validate_personas.py` at 0 errors.
3. **Assets** - follow `docs/WORK_PACKET_GROK_3d_assets.md` and `docs/MAP_DRESSING_NEEDS.md`: original low-poly models and
   textures only; list real prefab names so the map builder can use an exact table.
4. **Python tests** - follow `docs/WORK_PACKET_GROK_python_tests.md`.
5. **Unity compile pass** - if you can run Unity 6 (`6000.3.27f1`), open `UnityProject/`, fix compile errors in
   `UnityLayer/` and `Editor/`, run the EditMode tests and `Valley > Build Test Map`, and report what happened.

After each packet: run `cd UnityProject/CoreTests && dotnet test` and `python3 tools/validate_personas.py`, update
`docs/LOG.md` (one row) and `docs/handoff/grok.md`, then summarize what is done, what is unverified, and what you need
from a human. Work in small commits. If something in the docs contradicts the code, trust the code and tell me.
