# Valley Matrix - Unity project

Status: **source files only, never opened in Unity, never compiled.** No Unity editor and no
.NET SDK were available when this was written. Treat every file as "reviewed by eye, unverified".

## Open it
1. Install Unity 6 LTS (or 2022.3 LTS) with the iOS Build Support module. Create a new **3D (URP)** project
   named `UnityProject` in an empty folder, then copy this folder's `Assets/` over its `Assets/`
   (or open this folder directly and let Unity generate `ProjectSettings/`, `Packages/`).
2. Put `GameBootstrap` on one GameObject in the first scene.
3. Window > General > Test Runner > EditMode > Run All.

## Run the tests without Unity
```sh
cd UnityProject/CoreTests && dotnet test
```
Compiles `Assets/Scripts/Core` + `Assets/Tests/EditMode` with plain .NET (LangVersion 9 = Unity's C#).
This is the fastest feedback loop for any agent without Unity. **Not yet run by anyone.**

## Layout
```
Assets/Scripts/Core/            Valley.Core asmdef, noEngineReferences = true  (PURE C#, unit-tested)
  Calendar/GameClock.cs         seasons/days/minutes, DayStarted event
  Farm/                         CropDefinition, CropCatalog, FarmGrid
  Items/Inventory.cs            stackable fixed-slot inventory
  Psychology/Parenting.cs       ChildState, ParentingSystem, SAFE closed Consequence set
  AI/Llm.cs                     ILLMRuntime, AiGateway (timeout, never throws), SafeConsequenceChooser, NpcDialogue
  AI/SafeEnumChooser.cs         model picks one value from a closed list, else fallback
  AI/TokenBudget.cs             TokenBudget, ThermalPolicy, AiJobScheduler (shared by the whole town)
  Autopilot/Autopilot.cs        AutopilotPlanner + AutopilotRunner (rules only)
  Save/                         SaveData DTOs, GameState, SaveService (capture/restore/migrate)
Assets/Scripts/UnityLayer/      Valley.Unity asmdef (MonoBehaviours, JsonUtility, native bridge)
Assets/Tests/EditMode/          NUnit tests (Editor only)
CoreTests/CoreTests.csproj      same tests via `dotnet test`
NativeContract/ValleyLLM.h      C API the iOS LLM plugin must implement
../ai_schemas/                  shared JSON schemas (persona so far)
```

## Rules that keep this compiling (learned the hard way, before even compiling)
- **No namespace named `Time`.** `Valley.Time` would shadow `UnityEngine.Time`. The calendar is `Valley.Calendar`.
- **No namespace equal to a type inside it.** `Valley.Inventory.Inventory` fails (CS0118). It is `Valley.Items.Inventory`.
- **Valley.Core must not reference UnityEngine.** Put anything touching Unity in `Valley.UnityLayer`.
- Save DTOs: public fields, `List<T>`/arrays only, `[Serializable]`. No properties, no Dictionary (JsonUtility).
- C# 9 only (no `record`, `init`, file-scoped namespaces, nullable annotations).
- Anything the LLM returns is **proposal text**; game state changes only through rule methods
  (`ParentingSystem.TryResolve` rejects anything outside the allowed set).
