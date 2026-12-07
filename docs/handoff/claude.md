# Claude handoff log (newest first)

## 2026-11-16 – Map model gaps for Grok
See `docs/MAP_MODEL_GAPS.md` (inventory, per-place needs, 3 bridges, prompt for Grok). **Open owner questions:** what does `bridge_farm` connect; ford at the harbor mouth; paths for `east_flats` lots. **Claude next:** add bridge waypoints to `plaza -> ranch` and `farm -> ranch` in the map JSON once the owner confirms; paths for east_flats.

## 2026-11-15 – Bar, homes and plaza spec (owner: "bar owner from the villagers, a waitress, put everything in the plaza, hand it to Grok")
Read `docs/MAP_BUILDINGS_SPEC.md` first. It replaces a first version I sent in chat that used the old 12-person cast and an invented map.

**Done (branch `claude/bar-and-town-spec`)**
- New map place `bar` (-35, -75, 28 x 24, entrance North) and path `plaza -> bar` in `map_v3_4.json`. `tools/check_map.py` passes (0 overlaps, 29.9 m from the river bank). The map file and `check_map.py` come from branch `claude/unity-ci-map` (not on main yet): merge that branch first or expect a one-hunk conflict in the JSON.
- Owner Jonas (9-12, 17-23) and waitress Ella (19-23; owner rejected Jasmine because she is rich and does not work; Ella's store day now ends at 18); regulars Tony, Gabriel, Peter in the evening. Cards edited, `validate_personas.py` knows `bar`, 24 cards 0 errors. `CHARACTER_BUILD_BRIEF.md` regenerated.
- `OutputGate`: "beer", "alcohol", "drunk" refused only in strict mode (young players); new test `GateAllowsTavernWordsOnlyForAdults`.

**Assumption to confirm with the owner:** "7 to 11" = 19:00-23:00.

**Not verified:** C# not compiled here (no dotnet): CI `core-tests` must go green. Nothing opened in Unity. Polyfork site is not reachable from my session and I have no connector for it.

**For Grok (see section 5 of the spec):** search terms per building, anchors to name (`plaza_spot_NN`, `bar_*`), credits go in `docs/ASSETS.md`. Binaries stay in Drive.

**Next (Claude):** pure-C# bar order queue if the owner wants it; decide how far-chunk NPCs "arrive" at the plaza.

## 2026-11-07 – Prompt System wired into the game (owner: "do it, keep Grok in the loop")
Grok's stubs were real but only stubs (nothing called `PromptQueue`). Now:

**Core (pure C#, `Assets/Scripts/Core/Prompt/`)**
- `Prompt` renamed `PlayerPrompt` (class named like its namespace is ambiguous). New fields: `Lang`, `StepIndex`, `Suggestions`. `Clone()`.
- `PromptSteps.cs`: closed step vocabulary `PromptStepGrammar` (`chores`, `sort`, `cook:x`, `order`, `explore:gift`, `give:npc[:item]`, `talk:npc`, `family`), `PromptCatalog` (villager ids and aliases), `PromptText` (display texts).
- `PromptClarifier.cs`: `IPromptClarifier` + `RulePromptClarifier` (English, no model, deterministic, order of the player's words, ambiguous -> 3 suggestions). A model-backed clarifier must implement the same interface and only return valid steps.
- `PromptQueue.cs`: `Submit` (runs `PlayerInputGate` first), `Edit`, `ChooseSuggestion`, `Cancel`, `Move`, pause flag, caps (12 open, 20 history), `Export`/`Restore` (repairs damaged saves).
- `PromptExecutor.cs`: runs the Active prompt one step per `Tick()`; `IWorldActions` (+ `SimpleWorldActions` stand-in) is the hook for real walking/animation; `DeliveryShift` (courier 07-15); `InventorySorter`.
- `GameState.Prompts` (optional ctor arg, old callers unchanged) and `SaveData.Prompts/PromptsPaused` (no version bump: missing = empty).

**Unity layer (UNVERIFIED, never run in Unity)**: `PromptController` (ticks the executor, saves) and `PromptDebugUI` (IMGUI, zero scene setup). Put both on the GameObject that has `GameBootstrap`.

**Tests**: `Tests/EditMode/PromptTests.cs` (about 35 cases: both example sentences, ambiguity, gate refusal, executor end to end, save round trip, damaged saves, courier hours, child-first rule). Written WITHOUT a compiler in this sandbox. CI (`core-tests`, PR #1) compiled it: 114/114 pass. The first run found a real bug ("bake a cake and talk to Jasmine" also gave the cake away); fixed, regression test added. Also see `docs/DEVICE_BUDGET.md` (token/RAM/graphics estimates for iPad + iPhone 17, and the measurement list for Grok's Python).

**Decisions I made that the owner should confirm** (also in `docs/PROMPT_SYSTEM.md`): child-needs-attention gets a `family` step before any prompt; groceries are free for now; courier trip 45 min; gift exploration is a stand-in (120 min, fails after 20:00); strict input filter on by default.

**Next steps**: (1) real `IWorldActions` in Unity (NavMesh walk + animation + forest gift spawn), (2) prompt result line + child mood cue in the UI, (3) TextMeshPro UI, (4) effect of finished prompts on `VillageMatrix` / persona memory + "prompt fingerprint", (5) optional model-backed clarifier through `SafeEnumChooser`-style closed lists, (6) connect `AgeGate` to `strictInput`.

---

## 2026-11-06 – Environment assets (from Grok + owner request)
Owner finished selecting free environment packs. Full plan is in `docs/ENVIRONMENT_ASSETS_PLAN.md`.

**Owner asked you to handle putting them into the project later.**

Summary:
- Fantasy Free (ITHappy Unity 6 package) → keep all (soft fantasy houses, trees, props).
- Avramania: keep Nature_Terrain, Farm_Harvest, Props_Tools_Fencing, Food_Market (light). Partial Village_Builder. Drop Dungeon_Ruins and heavy Interiors for now.
- All binaries are in the owner’s Google Drive (not in git). **Do not commit the zips or .unitypackage.**
- Suggested import path: `UnityProject/Assets/Art/Environment/`.
- No swords / combat items. Soft natural family fantasy only.
- Owner is currently focused on character design; map dressing can wait.

When she asks, follow the exact steps in `docs/ENVIRONMENT_ASSETS_PLAN.md` (section "Claude – exact instructions").

---
## Update 2026-10-24 (evening): world-art review, open items for next session
- `grok/world-art` has PLACEHOLDER in both `tools/world/*.py`. Real files: Drive `a private shared Drive folder` (`make_terrain.py` ~15962 B md5 1bdb70a427202a585221925210b759e3, `make_buildings.py` ~14028 B, `terrain_chunks.zip`). Drive's text view loses Python indentation, so copy by upload (GitHub web UI "Upload files" from the Files app works on an iPad) or have Grok push; check `git show origin/grok/world-art:tools/world/make_terrain.py | wc -c` ~ 15900.
- Measured by me on Grok's FIRST version: see LOG row. His v3.4b claims (pads 0/30, 96/96 cells, sea floor -2, basin, ramp) are NOT re-measured: re-run the script and my checks (pad flatness on the final heightmap, river vs land along the centreline, coverage, sea floor) next session.
- Red flags in his v3.4b text: (1) "water planes (sea/river/lakes) at Unity Y = 5": one plane cannot cover a river falling 55 m -> 0 m or lakes at y 16 and 28; the sea can use y=5, rivers/lakes need surfaces that follow the river profile. (2) Terrain is stored with GLOBAL_Y_OFFSET = +5 m but `MapPlacer` and `map_v3_4.json` use raw y: markers would sit 5 m under the terrain. Add `terrain.global_y_offset` to the JSON and apply it in MapPlacer + MapSceneTests. (3) pads checked fell 39 -> 30 because bridges etc. are now excluded: fine, but say so. (4) Mid-river "lake" is declared a river widening, not a basin: owner should confirm that is what they want.
- Still blocked on the owner: Unity license secrets (`docs/UNITY_CI.md`). The owner is looking for a desktop (any OS works for the .ulf).
- `make_buildings.py` never read or run by Claude.

## Update 2026-10-24: map review + Unity CI scaffold
Owner asked to compile the map on GitHub (no Mac/PC; iPad only). Done on branch `claude/unity-ci-map`:
- `tools/check_map.py` + `UnityProject/Assets/Map/map_v3_4.json` (transcribed from Grok's Drive file; `desc` omitted; the Drive file stays the full original). CI job `unity-ci / map-check` needs no license.
- `Valley.Map` asmdef (Grok's MapPlacer, shader fallback), `Tests/EditModeMap/MapSceneTests.cs` (kept OUT of `Tests/EditMode/` so the Unity-free `core-tests` project does not compile it), `.github/workflows/unity-ci.yml`, `docs/UNITY_CI.md`.
- **My mistake:** the location ids I gave Grok came from an outdated 12-character summary, not from `ai_schemas/personas/`. Real rule: every id a card uses (`home`, schedule `at`) must exist on the map; `check_map.py` now enforces it. Restored `iris_nook`; `art_house` is Sara's home (the map's `home` strings still list the OLD cast: margot, silas, daphne, orlando, finn, clara, hazel).
- Open for the owner: map has extra ids no card uses (`flowers`, `hills`, `farm_hut`, `mayor_house`, `bus_station`...); the cards say the mayor (Edmund), Rosa and Bill live in `town_hall`, so `mayor_house` duplicates it. Owner decides: new characters for those places, or drop them.
### NOT verified
Nothing compiled by Unity. Unity job is skipped until secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` exist (needs a desktop once, see `docs/UNITY_CI.md`). Unity 6.3 Docker tag, manifest versions and Personal `.ulf` on Unity 6 are unconfirmed.
### Next
Owner: license secrets. Claude: read the first Unity run, fix compile errors. Grok: regenerate map `home`/`desc` for the real 24-card cast; recompute path lengths from coordinates (`farm_public_gate->plaza` is shorter than the straight line).

## Update 2026-10-16: 3D work packet for Grok
`docs/WORK_PACKET_GROK_3d_assets.md` (7 ordered steps, original designs only). Owner has only an iPad (no Mac/PC), so iOS builds need a rented or CI Mac; see `docs/UNITY_BUILD_AUTOMATION.md`.

## Update 2026-10-15: CI compile
Core + EditMode tests now compile and pass 47/47 in GitHub Actions (`core-tests`). The 'nothing compiled' warnings below refer to the situation before this; they still apply to `UnityLayer/` (needs Unity) and Swift. Open: a CS4014 warning (a Task call not awaited) somewhere in Core/tests.

## Session 4 (2026-10-14): consolidation into this repo
Owner request: everything lives in `valley-matrix` (this repo); keep Grok's files; log who did what per AI;
make the repo ready for the rest of the project. an earlier scratch repo is no longer written to (it holds two early commits only).

### What was done
1. Added `UnityProject/`, `ai_schemas/`, `AGENTS.md`, `CLAUDE.md`, `docs/` (UNITY_PORT, UI_TOUCH, VALLEY_AI, LOG, handoff/*, review/*).
2. Read every Swift file Grok put in `ai/` by eye and wrote `docs/review/REVIEW_grok_ai_code_by_claude.md`.
   Grok's files were NOT modified. Grok's root `HANDOFF.md`, `UI_TOUCH.md`, `UNITY_PORT.md` are short summaries of
   Claude's docs; the full versions are `docs/UNITY_PORT.md` and `docs/UI_TOUCH.md`.
3. Wrote `docs/LOG.md` (append-only attribution table) and the commit-prefix convention (`[claude]`, `[grok]`, `[gemini]`).

### NOT verified
- Nothing has been compiled (C# or Swift). See the Session 2 list below; it still applies.
- Swift review is a read-through, not a build.

### Next
- Someone with dotnet: `cd UnityProject/CoreTests && dotnet test`, record result in `docs/LOG.md`.
- Owner/Gemini: pick the single source of truth for TokenBudget/AiJobScheduler (Swift vs C#), the model/runtime, the art pipeline.
- Grok: read the review, fix the two blocking issues (budget deadlock, fake runtime reporting ready), implement `NativeContract/ValleyLLM.h`.
- Claude: NPC schedules + relationships, economy, festival scheduler, UI Toolkit screens, AI job dispatcher.

## Session 3 (2026-10-14): autopilot, token budget, touch UI spec
Owner request: Stardew-style touch UI; a morning **Autopilot** button where the phone plays the day while the
player watches; the town "runs in the Matrix" on the phone's Metal at ~10-15 tokens/s.

### What was built
1. `Core/Autopilot/Autopilot.cs`: `AutopilotPlanner` (pure rules: harvest -> replant -> water -> plant -> till a few
   tiles -> family time, bounded by a time budget, ends 18:00) and `AutopilotRunner` (executes, advances the clock,
   skips actions the world invalidated, never loses a harvest if the inventory is full).
   **Safety rule:** a child who needs attention gets family time FIRST regardless of focus.
2. `Core/AI/SafeEnumChooser.cs`: the AI picks the day's `AutopilotFocus` from a closed list; failure = Balanced.
3. `Core/AI/TokenBudget.cs`: `TokenBudget` (token bucket, injected time), `ThermalPolicy`, `AiJobScheduler`
   (priority + aging, head-of-line blocking, oversize jobs dropped, same-key jobs replace each other).
4. `UnityLayer/AutopilotController.cs` (button logic, lowers frame rate in "Matrix mode") and the budget/scheduler
   wired into `GameBootstrap`. Nothing dispatches jobs to a model yet: that loop belongs to the AI agent.
5. `NativeContract/ValleyLLM.h`: added `valley_thermal_state()`.
6. `docs/UI_TOUCH.md`: controls, autopilot flow, Matrix mode, AI budget, risks.
7. Tests: `Assets/Tests/EditMode/AutopilotTests.cs` (planner, runner, enum chooser, budget, scheduler, thermal).
Small API additions: `CropCatalog.All/FirstGrowingIn`, `FarmGrid.Catalog`, `Inventory.SpaceFor`.

### Reality check on "the whole town thinks every second" (do not skip)
10-15 tokens/s is ONE shared stream. A 40-token NPC line = ~3 s of all of it; the 5-minute VillageMatrix JSON
(~400-600 tokens, a guess) = ~40 s. So: rules simulate every NPC every tick; the model is spent on a few queued,
prioritised jobs (see UI_TOUCH.md section 4). The rate itself is an unmeasured assumption for Qwen 0.6B on iPhone Metal.
Sustained inference will heat the phone: `ThermalPolicy` exists, the native side must expose real thermal state.

### Still NOT verified
Same as before: no compiler or Unity was available, nothing was run. Tests were traced by hand only.
Grok's repo `valley-matrix` (private) is still invisible to Claude: this session's GitHub credential
only sees the public fork. Nothing from it was reviewed or merged.

### Next steps
- Anyone with dotnet: `cd UnityProject/CoreTests && dotnet test`, fix, log the result here.
- Grok: implement `ValleyLLM.h`; write the job dispatcher that loops `AiScheduler.TakeNext(AiBudget)`, runs the job via
  `AiGateway`, refunds unused tokens, and returns typed results (never raw state edits).
- Claude (next): NPC schedules + relationships, economy, festival scheduler, first UI Toolkit screens.

## Session 2 (2026-10-14): first Unity code
Read `docs/UNITY_PORT.md` and `AGENTS.md` first. Everything below is under `UnityProject/`.

### What was built (and why)
1. **Pure-C# core** (`Assets/Scripts/Core`, asmdef `Valley.Core`, no UnityEngine): calendar, farm grid,
   inventory, parenting/psychology rules, AI gateway, save system. Pure so it can be tested without Unity.
2. **Closed consequence set** (`Psychology/Parenting.cs`): the only responses the game can apply are the
   `Consequence` enum values. `TryResolve` refuses anything not allowed for that behavior and changes nothing.
   The AI may only pick among allowed ids (`SafeConsequenceChooser`) and word dialogue. No physical
   punishment, no humiliation exists in the code, so no model can select it.
3. **AiGateway**: wraps any `ILLMRuntime` with a hard timeout; never throws; returns null on failure,
   and every caller has a scripted fallback. The game must be fully playable with the mock runtime.
4. **Unity layer** (`Assets/Scripts/UnityLayer`): `GameBootstrap` (drives the clock, saves on app pause),
   `JsonSaveStore` (temp-file + replace), `IosLlmRuntime` (P/Invoke to the native plugin).
5. **Native contract** (`NativeContract/ValleyLLM.h`): 4 plain C functions. Implementation belongs to the AI agent.
6. **Tests**: `Assets/Tests/EditMode/CoreTests.cs` (clock, farm, inventory, parenting safety, AI fallbacks, save).

### NOT verified (be skeptical)
- Nothing was compiled or run: the sandbox had no Unity and no .NET (apt/nuget/npm/pip blocked).
  Only a bracket-balance check and a careful read-through were done. Expect a few compile errors.
- Numbers (growth days, trait deltas, 3% drift) are placeholders for design, not tuned.
- `IosLlmRuntime` string marshalling (UTF-8 on IL2CPP) and `ct.Register(valley_llm_cancel)` are untested.
- Framework/Unity versions: written to C# 9; Unity 6 LTS / 2022.3 LTS assumed, not checked.

### Next steps by agent (proposal, see AGENTS.md)
- **Whoever has dotnet first:** `cd UnityProject/CoreTests && dotnet test`, fix errors, note results here.
- **Grok / Noema AI:** implement `ValleyLLM.h` (llama.cpp Metal or CoreML), add persona JSON files and
  prompt files under `ai_schemas/`. Do NOT make the model change game state; return text only.
  Your Swift repo (`valley-matrix`) was never visible to Claude. Port the *decisions* to the rules
  in C# and keep Swift only for the native inference wrapper. `VillageMatrix` should return typed events
  (day summary, moods, micro-events) that C# validates before applying.
- **Claude (next):** NPC schedules + relationship values, shipping/economy, festival scheduler, UI Toolkit screens.
- **Gemini / conductor:** keep this file and AGENTS.md current; decide model (Qwen vs Gemma) and art pipeline.

### Rule
The Unity game needs ORIGINAL art, audio, names, maps and balance. Inspiration is fine; copying data/assets/code from any existing game is not.

## Session 1 (2026-10-13)
Wrote `docs/UNITY_PORT.md` and `AGENTS.md`. Could not push to GitHub
(session had no repo-creation rights).

## 2026-10-18 (Claude): new cast
- Source of truth is `ai_schemas/personas/*.json` (18 cards). Do not restore the retired six (Iris, Daphne, Margot, Silas, Clara, Finn, Orlando, Hazel) without the owner.
- Open for Grok/Unity: `characters/` (old six) and the ids in `DialogueRuntime.cs` / `CharacterPrefabSetup.cs` still use the old ids. See `characters/SUPERSEDED.md`.
- Hair detail for Sara ("two brown-dyed locks at the front like a crown") is my reading of the owner's note; confirm with them.
- Model budget: only 4 characters per day get live model lines; see `docs/TOWN_SIMULATION_BUDGET.md`.
- Not verified: C# compile and tests (CI), anything in `UnityLayer/`.

## 2026-10-18 night (Claude): prompts and capacity
- Cast is 21 (added Iris, Leo, Milo; Ela is now Ella). `docs/PROMPTS_AND_CAPACITY.md` has the new prompt layout, the capacity answer and what I did not copy from Grok's LOAD prompts.
- Biggest open safety gap: no C# output gate on model lines (length, newline stop, banned phrases, red-line check, fallback). Step 2 in that doc.
- Please measure tokens/second and prefill time on the real tablet and put the numbers in `docs/MODEL.md`.

## 2026-10-19 (Claude): curiosity log and story rules
- Read `docs/NPC_EVOLUTION.md`. Game side of the online-questions loop is in `Core/AI/Curiosity.cs`; Grok builds the network plugin and picks the answer source (contract in section 5 there).
- Every card now has `curiosity` and `arcs`. Topic list is `ai_schemas/curiosity_topics.json`; a Python test keeps it in sync with the C# list.
- Not done: rules that decide when a villager asks, the settings switch (default off), the output gate on model lines, the StoryProposal validator.

## 2026-10-19 later (Claude): trader, age gate, typed text
- Grok: build the trader scene (weekends), the east_flats apartments and a network plugin that returns `reliableSource` from a domain allowlist. Contract in `docs/NPC_EVOLUTION.md` sections 5 and 7.
- Wire `PlayerInputGate.Check` before any typed text reaches the model; show `CrisisReply` itself on `Crisis`.
- Still missing: output gate on model lines; map placement of the new locations.

## 2026-11-11 (Claude): AI lanes
- Read `docs/AI_LANES.md`. One model, three lanes (7/8/6 tok/s). NPC lines are live only; no scripted fallback (owner decision, conflicts with the old `CLAUDE.md` rule: please confirm and update it).
- Grok: Python measurement tasks are in `docs/WORK_PACKET_GROK_python_tests.md`. Native llama.cpp plugin still needed (`NativeContract/ValleyLLM.h`); wire it as `game.Ai` and set the measured tok/s on `AiController` (Inspector field `measuredTokensPerSecond`); thermal state is read from `IosLlmRuntime.ThermalState`.
- Verified: CI 174/174. Not verified: `UnityLayer/`, no scenes exist, power multipliers and speeds are guesses.

## 2026-11-15 (Claude): speeds and dialogue proposal
- Measured iPad M1 numbers are in `docs/measurements/ai_lanes_results.md` and `docs/AI_LANES.md`. Owner standardized on Qwen2.5-1.5B Q4_K_M. Peak RAM is about 1.4 GB (17.2% of 8 GB), not 1 GB: the screen rounds down.
- Lane caps 7/8/6 stay. Governor capacity is 1.0 on iPad M1. Real cost is heat (56% duty if all lanes spend their full caps); sustained 10 minute `thermalState` run still needed, plus iPhone 17.
- `ModelConfig` default file is now `Qwen2.5-1.5B-Instruct-Q4_K_M.gguf`; the native plugin must load that name.
- Read `docs/DIALOGUE_DRAMA.md`: owner wants prepared Mass Effect-style conversations (3 options) and 18+. Proposal only, five decisions open. `OutputGate` banned words will block drama until an adult tier exists.
- Grok: when GGUFs are available, also compare Llama-3.2-1B, Gemma-3-1B and SmolLM2-1.7B against the 1.5B on the same suite, check each license, and measure real token counts of a scene (opener + 3 options + 3 replies).

## 2026-11-16 (Claude): dialogue wheel, GPU lock, dual-model selector
- Accepted `docs/DUAL_MODEL_THERMAL.md`. Built `ActiveModelSelector` (pure C#). Native side: when `Changed(tier)` fires, load `ActiveModelSelector.ActiveConfig.ModelFileName` (`Qwen2.5-1.5B-Instruct-Q4_K_M.gguf` or `qwen2.5-0.5b-instruct-q5_k_m.gguf`). Warning text is `ActiveModelSelector.LightNotice`.
- Design numbers are the sustained runs: 1.5B 405 / 23.8 t/s, 0.5B 1305 / 51 t/s (`docs/AI_LANES.md`). `ModelConfig.AssumedTokensPerSecond` is 24 and 51.
- Read `docs/DIALOGUE_DRAMA.md`. Scenes and their replies are written by the Matrix lane on the 1.5B only and saved in `GameState.Scenes`. Duty cap (25/40/55%) and background pause are in `LaneScheduler`.
- Grok: your doc says 18+ is cancelled. The mature tier of `OutputGate` is built but OFF by default; the owner must confirm. Please check real token counts of a scene (opener + up to 6 answers, then 6 replies) and whether Firm/Harsh replies come out too soft.
- Verified: CI 214/214. Not verified: Unity layer, the real model, heat behaviour, duty-cap values.

## 2026-11-17 (Claude): native plugin
- Wrote the llama.cpp wrapper (`UnityProject/Native/ValleyLLM/`, see `docs/NATIVE_LLM.md`). Contract header unchanged. Model switch = `valley_llm_shutdown` then `valley_llm_init` with the other file; `IosLlmRuntime` still needs the `ActiveModelSelector.Changed` wiring (next task).
- Grok: `ai/` untouched. Please do not write a second native plugin; review this one against `docs/WORK_PACKET_GROK_native_llm.md` and send notes.
- Owner facts: Apple Developer account exists ($100/yr). Xcode Cloud = 25 compute h/month, Codemagic free = 500 minutes (not hours). Unity Personal cannot be activated in CI, so Unity builds need the Editor on a desktop (or a paid Unity licence); Core stays tested by dotnet CI.
- Not verified: iOS/Metal build, real Qwen output, speed, heat, Unity layer.
## 2026-11-22 (Claude): story sync + birthday
- See `docs/STORY_SYNC.md`. Grok: the AI-facing instruction text lives in `StoryExport.Build`; please review the wording and the closed lists (moods, event kinds). `AgeGate.PlayerProfile` got `birthdaySeason/birthdayDay` (additive). `SaveData.Profile` is now actually saved.
- Not verified: compile and tests until CI runs; Unity UI not built.

## 2026-11-24 (Claude): story-sync prompt quality pass (Grok's review)
- `StoryExport.Build` instructions rewritten: focus on 3-5 villagers, concrete seeds (12-25 words, one sensory detail), 0-2 useful events, "interests: none" when unsure, output discipline, silent self-check. Villagers are listed closest (highest loyalty) first. `VALLEY-SYNC v1` format and `StoryImport` are unchanged. `docs/samples/ai_sample.md` updated to match (hand-assembled).
## 2026-11-19 (Claude): UI + clarity packet
- Done: items 1, 2, 4, 5. Item 3 (child indicator) skipped on the owner's word.
- Wheel: `DialogueWheelModel` (pure) + `DialogueWheelView.Show(npcId)` (code-built uGUI, cards in lower half, >=64pt). Replies are English only for now (`DialogueRunner` passes "en").
- Calendar: festival dates in `FestivalCalendar.All` are PLACEHOLDERS; owner to confirm. `AiController` sets `CalendarLine` on Matrix and Conversation; the view sets it on `SceneWriter`.
- `LastResult`: written in `PromptQueue.MarkDone/MarkFailed`, shown by `ResultToast` and `PromptDebugUI`.
- Grok: please check `ai/` Swift is unaffected; shared prefix text changed by one sentence (cache key changes once).
- Verified: CI `core` green on PR #8. Unity layer unverified.

## 2026-11-20 (Claude): test map builder
- Read `docs/MAP_BUILDER.md`. Owner runs `Valley > Build Test Map` in Unity 6 to get a playable scene; art packs are optional (prefab names are matched by keyword under `Assets/Art`).
- Grok: when the packs are imported, tell me the real prefab names so I can replace the keyword guess with an exact table; check building scale and facing (assumes front = +Z).
- Heights are procedural (pads at map y + 5, carved river, mountains). A hand-sculpted terrain would replace `TerrainShape`; keep `map_runtime.json` as the source for places.
- Not built: east flats, deep forest, harbor, beach, NPC avatars, interiors, bridge waypoints for paths.

## 2026-11-21 (Claude): full map
- Read `docs/MAP_FULL_BUILD.md`. Builder now builds the whole map; after a build, `Assets/Generated/MapBuildReport.md` lists placeholders vs real prefabs.
- Grok / owner: model name keywords the builder looks for are in `docs/MAP_FULL_BUILD.md`. Beach list is there too. Tell me real prefab names and I will make an exact table.
- Open: bridge waypoints, east_flats roads, hand-sculpted terrain, chunk streaming for the shipped game.

## 2026-11-21 later (Claude): assets for Grok
- Ground textures are done (procedural). Beach/plant/dock MODELS are for Grok: see `docs/review/NOTE_claude_to_grok_map_assets_2026-11-21.md` (paste-ready prompt inside). Props placement is data in `Resources/Map/map_props.json`.
- I cannot model or download 3D assets here. Waiting for Grok's report on whether it can run Unity and make the models.
## Update 2026-10-24 (late): map v3.4.1 in the repo copy
- `UnityProject/Assets/Map/map_v3_4.json` is now v3.4.1 (hand-applied from an external file). `tools/check_map.py` passes (0 failures).
- Grok: commit the real `make_terrain.py`, `make_buildings.py` and JSON (pushes of large files end up as PLACEHOLDER). Then I measure the v3.4b terrain claims on the real output.
- Open: apply `terrain.global_y_offset` (+5) in `MapPlacer` and `MapSceneTests`; separate water surfaces (sea y=5, river, lakes, hidden lake world y=28); Peter's home (library vs workshop); cards for flowers/hills/farm_hut; trader_camp distance.

## 2026-11-25 - integration for Unity Build Automation
Merged all branches into `integration/unity-ready` (see docs/UNITY_BUILD_AUTOMATION.md for target settings and conflict choices). Open: owner needs Apple Developer account + signing, exact Unity 6 version in dashboard dropdown, `.meta` files, first cloud build errors. Bar branch's strict-only beer words intentionally NOT applied (safety gate stays main's); owner can decide.
