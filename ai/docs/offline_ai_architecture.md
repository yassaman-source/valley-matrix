# Offline AI Architecture – Valley Matrix / Noema

## Goals
- Fully local inference after model is on device
- Multilingual by design (international release)
- Extremely responsive and human-feeling
- Low enough resource use that the phone’s own AI feels limited by comparison
- Seamless integration with Unity iOS (Metal) build
- Continuous living world via VillageMatrix

## Hardware Requirement
**Minimum 6 GB RAM.** Phones under 6 GB are excluded.

## Components
1. **LLMRuntime** – Abstract interface over CoreML / MLX / llama.cpp (Qwen 0.6/0.8B first)
2. **ChildPsychologyTracker** – Continuous log of player–child interactions
3. **EventGenerator** – Turns psychology signals into living village events
4. **NPC Dialogue System** – Context-aware, multilingual conversations
5. **VillageMatrix** – Every 5 real minutes compresses into one full realistic day for all villagers + the child
6. **Prompt Layer** – Strict system prompts that keep the model in character and smarter than phone AI

## Data Flow
Player actions → ParentingLog → Psychology Summary → LLM (Qwen 0.6/0.8B)
                                                      ↓
                                              VillageMatrix (every 5 min)
                                                      ↓
                                         Full-day simulation of whole village
                                                      ↓
                                              Game world updates

## Why the 5-minute Matrix?
- Keeps the entire town feeling alive without constant high token cost
- Turns real-time psychology into organic daily life
- Gives the game a living, breathing world that updates even when the player is not looking
- Perfect for the “make the phone feel dumb” goal

## Why Qwen 0.6 / 0.8B
- Proven strong multilingual capability
- Tiny enough for continuous background use
- Already validated and unlocked in Noema
- Leaves maximum headroom for graphics on 6 GB+ devices
