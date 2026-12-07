#!/usr/bin/env python3
"""Flattens UnityProject/Assets/Map/map_v3_4.json into Resources/Map/map_runtime.json.
Unity's JsonUtility cannot read nested arrays (river centerline) and the game needs a 'kind' per place.
Run from the repo root:  python3 tools/export_map_runtime.py   (add --check to only verify the file is up to date)"""
import json, sys, os

SRC = "UnityProject/Assets/Map/map_v3_4.json"
DST = "UnityProject/Assets/Resources/Map/map_runtime.json"

ZONES = {"beach", "mountains", "forest", "east_flats", "trader_camp_zone"}
WATER = {"lake", "hidden_lake", "glowing_spring", "waterfall"}
STRUCT = {"bridge_north", "bridge_south", "bridge_farm"}
POI = {"hills", "old_stone", "forest_cave", "farm_viewpoint", "farm_public_gate", "iris_nook", "flowers", "mine"}


def kind(pid):
    if pid in ZONES: return "zone"
    if pid in WATER: return "water"
    if pid in STRUCT: return "bridge"
    if pid == "farm": return "farm"
    if pid == "plaza": return "plaza"
    if pid in POI: return "poi"
    return "building"


def water_y(p, d):
    """Map-space water surface of a lake (0 for everything else)."""
    if p["id"] == "lake": return p["y"]
    if p["id"] == "hidden_lake": return d["terrain"]["hidden_lake_water_y"]
    return 0


def build():
    d = json.load(open(SRC))
    out = {
        "offsetY": d["terrain"]["global_y_offset"],
        "riverWidth": d["main_river"]["width_m"],
        "river": [{"x": x, "z": z, "y": y} for x, z, y in d["main_river"]["centerline_xz_y"]],
        "seaY": d["terrain"]["sea_level_y"],
        "places": [{"id": p["id"], "kind": kind(p["id"]), "x": p["x"], "z": p["z"], "y": p["y"], "w": p["w"], "d": p["d"],
                    "wy": water_y(p, d), "entrance": p.get("entrance", ""), "home": p.get("home", "")} for p in d["places"]],
        "paths": [{"from": p["from"], "to": p["to"], "surface": p["surface"]} for p in d["paths"]],
    }
    ids = {p["id"] for p in out["places"]}
    for p in out["paths"]:
        assert p["from"] in ids and p["to"] in ids, p
    return json.dumps(out, indent=1, ensure_ascii=False) + "\n"


if __name__ == "__main__":
    text = build()
    if "--check" in sys.argv:
        ok = os.path.exists(DST) and open(DST).read() == text
        print("up to date" if ok else "OUT OF DATE: run python3 tools/export_map_runtime.py")
        sys.exit(0 if ok else 1)
    os.makedirs(os.path.dirname(DST), exist_ok=True)
    open(DST, "w").write(text)
    print("wrote", DST)
