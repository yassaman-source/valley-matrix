# PROMPT_SYSTEM.md - prompt-driven interface

**Date:** 2026-11-06
**Status:** final design for the Unity / iPad port
**Goal:** remove the traditional graphical UI completely and replace it with a light, smart prompt system.

---

## Summary

The player no longer has buttons and complex menus.
The player only builds a **prompt list**, and the game carries it out by itself.

- Only **one** prompt is active at a time.
- The game works on the active prompt (planting, harvesting, exploring, giving gifts, talking to characters).
- In the background the player writes and refines the next prompts.
- Animations stay complete. The traditional graphical UI is removed.

---

## Data structure (implemented, 2026-11-07)

The class `Prompt` was renamed **`PlayerPrompt`** (a class with the same name as its namespace is ambiguous in C#).
Everything lives in `UnityProject/Assets/Scripts/Core/Prompt/` and is pure C# (tested in CI).

```csharp
public class PlayerPrompt
{
    public string Id, RawText, OptimizedText, Lang;  // Lang: language code detected from the text
    public PromptStatus Status;                      // Draft | Queued | Active | Done | Failed
    public List<string> Steps;                       // execution plan, only from the closed vocabulary (below)
    public int StepIndex;                            // saved; after the app is closed it resumes from the same step
    public List<string> Suggestions;                 // 3 suggestions when the text is ambiguous (Draft status)
    public float Progress; public string LastNote;
}
```

Only one prompt can be `Active`. `Draft` means the text was ambiguous and the player must tap one of the 3 suggestions.

### Closed step vocabulary (`PromptStepGrammar`)

Each step is a string: `kind[:arg[:arg2]]`. Whoever plans (rules now, a small model later) only picks from this list, and the result is validated before it reaches the game. The model never invents new jobs.

| Step | Job |
|---|---|
| `chores` | farm chores (uses `AutopilotPlanner`) |
| `sort` | sort the bag (merge stacks, order by id) |
| `cook:cake` | cooking (cake, bread, pie, soup, meal); no ingredients required |
| `order` | order groceries by phone; courier 07:00 to 15:00 |
| `explore:gift` | look for a pretty gift (real exploration) |
| `give:jasmine` / `give:jasmine:dish_cake` | give a gift or a dish to a resident |
| `talk:jasmine` | talk to a resident |
| `family` | time with the child |

### Flow

1. The player writes text -> `PlayerInputGate` (prompt injection, personal information, adult topics, crisis). Rejected text never enters the queue. In a crisis the UI shows the fixed `CrisisReply` sentence.
2. `RulePromptClarifier` (no model, deterministic) turns the text into steps, in the order the player wrote them. "sort my bag, bake a cake, find a gift and give it to Jasmine" becomes `sort, cook:cake, explore:gift, give:jasmine`.
3. If it is ambiguous (for example "gift" with no name) -> `Draft` + 3 complete suggestions. Every suggestion is guaranteed to parse unambiguously again (covered by tests).
4. `PromptExecutor.Tick()` runs only the Active prompt, step by step. The Unity layer decides the Tick speed (animation speed).
5. The game works completely without any model. A model-based clarifier will later implement the same `IPromptClarifier` and may only return valid steps.

### Decisions made during implementation (please confirm or reject)

- **Child first:** if the child needs attention (the earlier Autopilot rule), a `family` step is added before every prompt. Otherwise the player could just bake cakes and ignore the child for days. This ties back to the parenting core of the game.
- **Courier:** the trip takes 45 minutes. An order placed before 07:00 waits until 07:45. If the trip would end after 15:00, it arrives the next morning. An order is currently **free** (5 `groceries` packs). Say so if it should cost Gold.
- **Gift search:** currently `SimpleWorldActions` (simulation): 120 minutes, fails after 20:00 ("it is dark"). Real forest exploration will come through `IWorldActions` in the Unity layer.
- **Caps:** 12 open prompts, 20 finished prompts kept in history (keeps saves light).
- **Child input:** strict mode is on by default until the player's age is wired to `AgeGate`.

### Not done yet

- A real `IWorldActions` (walking, animation, finding a gift in the forest). Only a simulator for now.
- Effect of prompts on the Matrix and on character memory, and the "prompt fingerprint".
- A model-based clarifier (a 0.5B model is weak at some languages; same pattern of choosing from a closed list).

---

## Two AI roles

### 1. Executor
- Runs only the Active prompt.
- Does farm chores automatically.
- When finished, moves to the next step or the next prompt.
- Triggers animations.

### 2. Clarifier
- Checks the next prompt in the queue before it becomes active.
- Resolves ambiguity.
- Offers three short suggestions when the command is ambiguous.
- Prepares the Optimized version so execution does not get stuck.

---

## Important game rules

### Everyday chores (light)
- Baking a cake, cooking, simple farm chores: no exact inventory needed.
- The player can order groceries from the phone.
- A male NPC (the courier) delivers orders on a 7-to-3 shift.

### Special and pretty things
- Only found by exploring the forest, nature walks, or combining several places.
- The sense of exploration and physical presence is kept.

### Story and Matrix
- Prompts change the town, the characters and the story.
- Every player has a unique story.
- No two players get the same story (a personality fingerprint built from prompts).

---

## Final UI (minimum possible)

| Element | Description |
|------|--------|
| Prompt list | top or side of the screen - the status of each one is visible |
| Text box | bottom of the screen - free text |
| Three suggestions | shown when there is ambiguity |
| Pause/resume button | only to control whether it is running |
| Animations | complete and alive |

There is no stick, traditional toolbar, large action button or complex menu.

---

## Effect on the Matrix

- Active and completed prompts -> change character memory and relationships.
- VillageMatrix still runs every 5 minutes.
- The story branches based on the player's fingerprint.

---

## Technical limits (keep it light)

- The AI only interprets the command, offers suggestions and tracks status.
- No complex physics simulation.
- No exact inventory for everyday chores.
- TokenBudget and a lightweight model are kept.

---

## Related files

- `docs/UI_TOUCH.md` -> updated to the prompt-driven version
- `UnityProject/Assets/Scripts/Core/Prompt/` -> `PlayerPrompt`, `PromptQueue`, `PromptSteps`, `PromptClarifier`, `PromptExecutor`
- `UnityProject/Assets/Scripts/UnityLayer/PromptController.cs`, `PromptDebugUI.cs` -> Unity glue and test UI
- `UnityProject/Assets/Tests/EditMode/PromptTests.cs` -> tests
- `UnityProject/Assets/Scripts/Core/Autopilot/` -> `chores` uses this planner
- `docs/UNITY_PORT.md` -> points to this document

---

**The C# core and test UI are implemented; the "Not done yet" items remain.**
