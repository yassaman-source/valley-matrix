"""
Valley Matrix Matrix – week-scale calendar & routine picker
One game week ≈ 15–20 minutes real play.
Use game_week index, not real calendar days, for NPC focus and events.
Claude / Unity can import the JSON files and call these helpers.
"""
from __future__ import annotations

import json
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parent


def load_json(name: str) -> dict[str, Any]:
    path = ROOT / name
    with path.open(encoding="utf-8") as f:
        return json.load(f)


def game_week_index(total_play_minutes: float, minutes_per_week: float = 18.0) -> int:
    if minutes_per_week <= 0:
        return 0
    return max(0, int(total_play_minutes // minutes_per_week))


def rotation_for_week(week_index: int, routines: dict[str, Any] | None = None) -> dict[str, Any]:
    routines = routines or load_json("matrix_week_routines.json")
    rot = routines["weekly_rotation"]
    entry = rot[week_index % len(rot)]
    return {
        "game_week_index": week_index,
        "focus": list(entry["focus"]),
        "half": list(entry.get("half") or []),
        "slot_hint": routines.get("slots", {}),
    }


def routine_block(npc_id: str, routines: dict[str, Any] | None = None) -> dict[str, Any] | None:
    routines = routines or load_json("matrix_week_routines.json")
    return routines.get("routines", {}).get(npc_id)


def event_phase(event_id: str, weeks_until_event: int, calendar: dict[str, Any] | None = None) -> str:
    calendar = calendar or load_json("matrix_calendar.json")
    if event_id not in calendar.get("events", {}):
        return "none"
    if weeks_until_event >= 1:
        return "awareness"
    if weeks_until_event == 0:
        return "peak"
    if weeks_until_event == -1:
        return "after"
    return "none"


def active_npcs_for_event(
    event_id: str,
    phase: str,
    week_index: int,
    calendar: dict[str, Any] | None = None,
    routines: dict[str, Any] | None = None,
) -> list[str]:
    calendar = calendar or load_json("matrix_calendar.json")
    routines = routines or load_json("matrix_week_routines.json")
    ev = calendar.get("events", {}).get(event_id)
    if not ev:
        return []
    phase_cfg = ev.get("phases", {}).get(phase, {})
    max_n = int(phase_cfg.get("active_npcs_max", 2))
    rot = rotation_for_week(week_index, routines)
    ordered = rot["focus"] + rot["half"]
    prefer = []
    if event_id == "birthday":
        prefer = ["ella", "jasmine", "bill", "mary", "peter"]
    elif event_id == "valentine":
        prefer = ["jasmine", "ella", "sara", "bill"]
    elif event_id == "halloween":
        prefer = ["bill", "peter", "ella", "mary"]
    picked: list[str] = []
    for n in prefer + ordered:
        if n not in picked:
            picked.append(n)
        if len(picked) >= max_n:
            break
    return picked[:max_n]


def session_plan(
    total_play_minutes: float,
    weeks_until_birthday: int | None = None,
    weeks_until_valentine: int | None = None,
    weeks_until_halloween: int | None = None,
    minutes_per_week: float = 18.0,
) -> dict[str, Any]:
    week = game_week_index(total_play_minutes, minutes_per_week)
    rot = rotation_for_week(week)
    plan: dict[str, Any] = {
        "game_week_index": week,
        "focus_npcs": rot["focus"],
        "half_npcs": rot["half"],
        "events": {},
    }
    for eid, w in (
        ("birthday", weeks_until_birthday),
        ("valentine", weeks_until_valentine),
        ("halloween", weeks_until_halloween),
    ):
        if w is None:
            continue
        phase = event_phase(eid, w)
        if phase == "none":
            continue
        if w == 0:
            phase = "peak"
        plan["events"][eid] = {
            "phase": phase,
            "active_npcs": active_npcs_for_event(eid, phase, week),
        }
    return plan


if __name__ == "__main__":
    print(json.dumps(session_plan(40, weeks_until_birthday=0), indent=2))
