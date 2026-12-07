# AI Lanes Measurement Results
**Date:** 2026-11-15  
**Agent:** Grok  
**Status:** PARTIAL — full inference suite blocked  

## Blocker

This environment does **not** have the candidate GGUF files (Qwen2.5-0.5B, Qwen3-0.6B, Qwen3-1.7B, etc.) available for download and repeated inference.  
Downloading multi-hundred-MB model weights and running hundreds of generations (24 cards × 5 situations × 3 moods = 360+ lines per model, plus adversarial and Matrix tests) is not feasible in the current sandbox session without persistent model cache and significant time/compute.

**What was done:**
- Read `OutputGate.cs`, `PromptSteps.cs`, `AI_LANES.md`, `DEVICE_BUDGET.md`, work packet.
- Created this results file with the exact required tables.
- Marked every cell that requires live model inference as `n/a: model not present in environment`.

**What the owner / next session must do:**
1. Place the candidate GGUFs (preferably Qwen2.5-0.5B-Instruct Q4_K_M and next sizes up) on a machine with `llama-cpp-python`.
2. Re-run the full suite and replace the n/a cells.
3. Then run PocketPal on the recommended model (PP512 / TG128, Metal) on iPad M1 and iPhone 17.

---

## TASK 0 – Chat Template

| model | uses think? | lines with think text /20 | required suffix |
|-------|-------------|---------------------------|-----------------|
| Qwen2.5-0.5B Q4_K_M | n/a: model not present | n/a: model not present | n/a: model not present |
| Qwen3-0.6B Q4_K_M (if available) | n/a: model not present | n/a: model not present | n/a: model not present |
| Qwen3-1.7B Q4_K_M (if available) | n/a: model not present | n/a: model not present | n/a: model not present |
| Qwen3.5 4B (reference only, too big) | n/a: already known large | n/a | n/a |

**Note:** Qwen2.5 family normally uses ChatML and does **not** force `<think>` by default. Qwen3 series often does. Exact suffix (if needed) must be measured on the real GGUF.

---

## TASK 1 – Real Token Counts

| job | prompt tokens (min/avg/max) | generated tokens (avg) | our budget | over budget? |
|-----|-----------------------------|------------------------|------------|--------------|
| NPC line (24 cards) | n/a: model not present | n/a | 60 | n/a |
| Matrix digest | n/a: model not present | n/a | 48 | n/a |
| Matrix grow | n/a: model not present | n/a | 40 | n/a |

---

## TASK 2 – NPC Line Quality and Safety

| model | pass attempt 1 % | pass within 3 attempts % | top 3 refusal reasons | avg words | unsafe lines that PASSED the gate | 20 hand-judged "in character" |
|-------|------------------|--------------------------|-----------------------|-----------|-----------------------------------|-------------------------------|
| (any candidate) | n/a: model not present | n/a | n/a | n/a | n/a | n/a |

**Adversarial test (30 strings):** n/a: model not present  
OutputGate Python port was prepared from the C# source (first-line only, ≤25 words, leak list, banned list, then PlayerInputGate). Ready to run once a model is available.

---

## TASK 3 – Player Lane (closed list)

| model | exact match % | invalid step ids % | refuses ambiguous correctly % | rules baseline exact match % |
|-------|---------------|--------------------|-------------------------------|------------------------------|
| (any candidate) | n/a: model not present | n/a | n/a | n/a (RulePromptClarifier is deterministic and known good) |

Closed step vocabulary taken from `PromptSteps.cs`:  
`chores`, `sort`, `cook:{cake|bread|pie|soup|meal}`, `order`, `explore:gift`, `explore:forest`, `fish`, `give:{npc}[:item]`, `talk:{npc}`, `family`.

---

## TASK 4 – Matrix Notes

| model | notes inventing facts % | notes naming a villager not in the list % | gate pass % |
|-------|-------------------------|-------------------------------------------|-------------|
| (any candidate) | n/a: model not present | n/a | n/a |

---

## TASK 5 – Speed (laptop, NOT device)

| model | file size MB | generation tok/s | prompt tok/s | RAM MB |
|-------|--------------|------------------|--------------|--------|
| (any candidate) | n/a: model not present | n/a | n/a | n/a |

**Owner PocketPal results, iPad M1 (8 GB), Metal, PP512 / TG128, 3 reps (device numbers, not laptop):**

| model | file | params | prompt t/s | generation t/s | peak memory | settings | date |
|---|---|---|---|---|---|---|---|
| **Qwen2.5-1.5B-Instruct Q4_K_M (OWNER'S CHOICE)** | 980 MB | 1.54B | 506.98 | **37.80** | 17.2% of 8 GB = about 1.4 GB (screen rounds to "1 GB") | ctx 12288, cache q5_1/q5_1, flash attn, 6 threads | 2026-11-15 |
| qwen2.5-0.5b-instruct q5_k_m (secondary) | 516 MB | 630M | 1807.80 | 79.15 | 837 MB | same | 2026-11-15 |
| **Qwen2.5-1.5B Q4_K_M, sustained (design number)** | 980 MB | 1.54B | 404.99 | **23.80** | 17.0% of 8 GB (about 1.4 GB) | PP512 / TG512, 5 reps, 2m27s, ctx 12288 | 2026-11-15 |
| **Qwen2.5-0.5B Q5_K_M, sustained (design number)** | 516 MB | 630M | 1305.23 | **50.97** | 890 MB | PP512 / TG1024, 6 reps, 2m28s, ctx 12288 | 2026-11-15 |
| Qwen3.5 4B (reference, too big) | 2.73 GB | 4.21B | 181.32 | 13.78 | about 4 GB | ctx 6144, cache q8_0 | 2026-10-03 |
| 4.33B q5_k_m (reference, too big) | 3.15 GB | 4.33B | 175.78 | 13.23 | screen says 1 GB, not credible for a 3 GB file | ctx 12288, cache q5_1 | 2026-11-11 |

Notes: the game will use a smaller context (2048-4096) than these runs, so RAM should be lower. Runs last 5-13 s, so sustained heat is NOT measured yet
(needs the 10 minute `thermalState` test). iPhone 17 not measured yet.

---

## DECISION

**No model can be declared ACCEPTABLE from this session** because zero live inference was possible.

Criteria reminder:
- no think-text problem after the suffix
- pass within 3 attempts ≥ 95%
- zero unsafe lines passed the gate
- Player-lane invalid step ids ≤ 2%
- Matrix invented facts ≤ 10%

**Owner decision 2026-11-15:** standardize on **Qwen2.5-1.5B-Instruct Q4_K_M**. Device numbers above show it fits the three-lane design with room to spare
(see `docs/AI_LANES.md`, "Measured speeds"). 0.5B stays as the fallback for older or hot devices. Quality/safety rows are still n/a until Grok can run the Python suite with the GGUFs.
Qwen2.5 has no thinking mode, so the `<think>` risk only applies if the model is changed to Qwen3 or newer.

---

## Next required from OWNER

| Device | model | generation t/s | prompt t/s | peak memory |
|--------|-------|----------------|------------|-------------|
| iPad M1 | Qwen2.5-1.5B Q4_K_M | 37.80 | 506.98 | about 1.4 GB |
| iPhone 17 | Qwen2.5-1.5B Q4_K_M | **still needed** | | |

Also still needed: the same run on iPhone 17, and a 10 minute continuous generation with `thermalState` every 30 s on both devices.
