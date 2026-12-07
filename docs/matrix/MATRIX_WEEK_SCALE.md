# Valley Matrix – Matrix on game-week scale (not real days)

**Why:** One in-game week ≈ **15–20 minutes** of real play.
If we plan by “Monday / Tuesday”, a player who opens the game once a week never sees a full routine.
So **all routines and holiday phases use `game_week`**, not wall-clock days.

## Files
| File | Role |
|------|------|
| `matrix_calendar.json` | Events (birthday, valentine, halloween, ice) + phases |
| `matrix_week_routines.json` | Romanceable weekly focus rotation + slot actions |
| `matrix_calendar.py` | Helpers: `session_plan()`, rotation, event phase |
| This doc | For Claude / Unity |

## Time model
- `game_week_index = floor(total_play_minutes / 18)`
- Matrix tick can stay ~5 real minutes; several ticks fit in one game-week.
- **Low play:** still run one `focus` set per session; never require 7 real logins.

## Holiday phases (week-scale)
| Phase | When |
|-------|------|
| awareness | 1 game-week before |
| prepare | early in event game-week |
| peak | event game-week (main moment) |
| after | next game-week |

Birthday uses player’s saved birth date → convert to `weeks_until_birthday` in game-weeks.

## Rotation
Over 7 game-weeks, all 10 romanceable NPCs get a full focus block at least once
(see `weekly_rotation` in JSON).

## Claude
- Load JSON; call `session_plan(total_play_minutes, weeks_until_*)` each session.
- Do not invent daily Mon–Sun schedules for Matrix.
- Keep family-friendly rules from calendar JSON.

## Map
Place IDs match MAP_v3.2 (`store`, `ranch`, `plaza`, `harbor`, `forest_cabin`, …).
