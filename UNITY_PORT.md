# UNITY_PORT.md - porting the Noema Engine to Unity (iOS) (summary)

**Full, current version:** `docs/UNITY_PORT.md`

## Goal
Connect the offline AI engine (Noema) to the Unity project with URP rendering and Metal.

## Suggested structure in Unity

```
Assets/
├── Scripts/
│   ├── AI/
│   │   ├── NoemaRuntime.cs          // main interface to the model
│   │   ├── VillageMatrix.cs         // 5-minute simulation
│   │   ├── ChildPsychology.cs
│   │   ├── EventGenerator.cs
│   │   ├── TokenBudget.cs           // token budget management
│   │   └── AiJobScheduler.cs        // priority queue of jobs
│   └── UI/
│       └── TouchControls.cs
└── StreamingAssets/
    └── Models/                      // quantized Qwen models
```

## Key points

1. **Run the model on the ANE** so the GPU stays free for rendering.
2. At least 6 GB RAM is required.
3. VillageMatrix runs once every 5 minutes (not every frame).
4. Use a priority queue so more important jobs run first.

## AI job priority (AiJobScheduler)

1. VillageMatrix (every 5 minutes)
2. Child-related event
3. Dialogue of the NPC nearest the player
4. All other background jobs

## TokenBudget

- Shared budget for the whole town: about 10-15 tokens per second
- A 40-token sentence is about 3 seconds of budget
- A VillageMatrix summary (400-600 tokens) is about 40 seconds
- When the phone gets hot, speed should drop automatically.
