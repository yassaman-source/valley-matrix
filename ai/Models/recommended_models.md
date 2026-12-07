# Recommended Models for Valley Matrix / Noema Engine

## Hardware Gate
**Minimum 6 GB RAM required.**  
Devices below 6 GB are not supported so the AI can sustain 8–10+ tokens/sec while the game is running.

## Primary Choice (Unlocked & Preferred)
- **Qwen 0.6B / Qwen 3.5 0.8B**
  - Extremely lightweight
  - Excellent multilingual performance (English + many languages) – already unlocked and tested in Noema
  - Strong instruction following for event generation, NPC dialogue and VillageMatrix
  - Ideal for CoreML (ANE) – very low memory footprint (~180–250 MB)
  - Leaves plenty of RAM and almost all Metal GPU for Unity graphics

## Secondary Options
- Qwen 3.5 2B (when slightly more reasoning power is needed)
- (Gemma 4 is powerful but not suitable for child audience)

## Runtime Priority for iOS
1. **CoreML + ANE** (best battery, lowest memory, GPU stays free for Metal)
2. MLX (highest throughput when needed)
3. llama.cpp with Metal

## Notes
- All models must work fully offline after initial download.
- Quantized versions (4-bit / INT8) preferred.
- Target: real iPhone performance (6 GB+) without making the game lag.
- Goal: the intelligence inside Valley should make the smartphone’s built-in AI feel limited.
