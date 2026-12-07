#!/usr/bin/env python3
"""Check the map layout JSON (stdlib only; runs in CI without Unity).

Usage: python3 tools/check_map.py [UnityProject/Assets/Map/map_v3_4.json]

HARD failures (exit 1):
  * a place id that a persona card uses (`home` or a schedule `at`) is missing from the map
  * two places overlap (footprint rectangles) unless one is declared `inside` the other
  * `inside` is declared but the child footprint is not fully inside the parent
  * `chunk` differs from floor(x/512)_floor(z/512) of the centre
  * a building is closer than 15 m to the river bank (river width / 2 from the centreline)
WARNINGS (exit 0): stated path length shorter than the straight line; places spanning several chunk cells.

All numbers in the map are design estimates until measured in Unity. Passing this check proves only that the data is consistent.
"""
import glob, json, math, os, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
DEFAULT = os.path.join(ROOT, "UnityProject", "Assets", "Map", "map_v3_4.json")
MIN_BANK_M = 15.0
# Things that legitimately touch or cross the water, or are huge terrain zones.
RIVER_EXEMPT = {"bridge_north", "bridge_south", "bridge_farm", "harbor", "lake", "waterfall", "mine", "beach", "mountains",
                "forest", "east_flats", "ranch", "hidden_lake", "glowing_spring", "mountain_stream_inlet", "forest_cabin",
                "forest_cave", "old_stone"}


def rect(p):
    return (p["x"] - p["w"] / 2, p["x"] + p["w"] / 2, p["z"] - p["d"] / 2, p["z"] + p["d"] / 2)


def overlap(a, b):
    ax0, ax1, az0, az1 = rect(a); bx0, bx1, bz0, bz1 = rect(b)
    return ax0 < bx1 and bx0 < ax1 and az0 < bz1 and bz0 < az1


def chain(p, by):
    """Ids of every ancestor via `inside` (transitive: spring inside lake inside forest)."""
    out, seen = [], set()
    while p.get("inside") and p["inside"] in by and p["inside"] not in seen:
        seen.add(p["inside"]); out.append(p["inside"]); p = by[p["inside"]]
    return out


def contains(parent, child):
    px0, px1, pz0, pz1 = rect(parent); cx0, cx1, cz0, cz1 = rect(child)
    return cx0 >= px0 and cx1 <= px1 and cz0 >= pz0 and cz1 <= pz1


def seg_dist(px, pz, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((px - a[0]) * dx + (pz - a[1]) * dz) / (dx * dx + dz * dz)))
    return math.hypot(px - (a[0] + t * dx), pz - (a[1] + t * dz))


def river_edge_dist(p, line):
    x0, x1, z0, z1 = rect(p); best = 1e18
    for i in range(len(line) - 1):
        for k in range(9):
            for m in range(9):
                best = min(best, seg_dist(x0 + (x1 - x0) * k / 8, z0 + (z1 - z0) * m / 8, line[i], line[i + 1]))
    return best


def persona_locations():
    """Every location id the persona cards use: `home` and each schedule block's `at`."""
    used = {}
    for path in sorted(glob.glob(os.path.join(ROOT, "ai_schemas", "personas", "*.json"))):
        card = json.load(open(path, encoding="utf-8"))
        pid = card.get("id", os.path.basename(path))
        ids = {card.get("home")}
        for blk in card.get("schedule", []):
            ids.add(blk.get("at"))
        for i in ids:
            if i:
                used.setdefault(i, set()).add(pid)
    return used


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else DEFAULT
    data = json.load(open(path, encoding="utf-8"))
    places = data["places"]
    by = {p["id"]: p for p in places}
    cell = data["chunks"]["cell_size_m"]
    line = [(x, z) for x, z, _ in data["main_river"]["centerline_xz_y"]]
    half = data["main_river"]["width_m"] / 2
    fails, warns = [], []

    print(f"map: {path}\nplaces: {len(places)}  paths: {len(data['paths'])}")

    ids = [p["id"] for p in places]
    for i in {i for i in ids if ids.count(i) > 1}:
        fails.append(f"duplicate id {i}")

    print("\n== PERSONA LOCATIONS PRESENT IN MAP ==")
    used = persona_locations()
    for loc in sorted(used):
        if loc not in by:
            fails.append(f"persona location '{loc}' (used by {', '.join(sorted(used[loc]))}) is not on the map")
    print(f"  {len(used)} ids used by cards; missing: {[l for l in used if l not in by] or 'none'}")

    print("\n== OVERLAPS (not declared inside) ==")
    n = 0
    for i, a in enumerate(places):
        for b in places[i + 1:]:
            if b["id"] in chain(a, by) or a["id"] in chain(b, by):
                continue
            if overlap(a, b):
                n += 1; fails.append(f"overlap {a['id']} x {b['id']}")
    print(f"  overlaps: {n}")

    print("\n== inside: child footprint must lie in parent ==")
    for p in places:
        par = p.get("inside")
        if par:
            if par not in by:
                fails.append(f"{p['id']}: inside '{par}' does not exist")
            elif not contains(by[par], p):
                fails.append(f"{p['id']}: declared inside {par} but footprint is not fully inside")

    print("\n== CHUNK IDS ==")
    bad = 0
    for p in places:
        want = f"{math.floor(p['x'] / cell)}_{math.floor(p['z'] / cell)}"
        if p.get("chunk") != want:
            bad += 1; fails.append(f"chunk of {p['id']} is {p.get('chunk')}, formula says {want}")
        x0, x1, z0, z1 = rect(p)
        cells = (math.floor(x1 / cell) - math.floor(x0 / cell) + 1) * (math.floor(z1 / cell) - math.floor(z0 / cell) + 1)
        if cells > 1 and p["id"] not in ("lot_01",):
            warns.append(f"{p['id']} spans {cells} chunk cells (its single chunk id is only the centre cell)")
    print(f"  wrong: {bad}")

    print(f"\n== RIVER BANK DISTANCE (>= {MIN_BANK_M:.0f} m from bank, bank = centreline +/- {half:.0f}) ==")
    for p in places:
        if p["id"] in RIVER_EXEMPT or p.get("inside") in ("forest", "mountains"):
            continue
        bank = river_edge_dist(p, line) - half
        if bank < MIN_BANK_M:
            fails.append(f"{p['id']} is {bank:.1f} m from the river bank")
        elif bank < 30:
            print(f"  {p['id']}: {bank:.1f} m from bank (ok)")

    print("\n== PATH LENGTHS vs straight line ==")
    for pa in data["paths"]:
        a, b = by.get(pa["from"]), by.get(pa["to"])
        if not a or not b:
            fails.append(f"path {pa['from']}->{pa['to']}: unknown place"); continue
        d = math.hypot(a["x"] - b["x"], a["z"] - b["z"])
        if pa["length"] < d - 1:
            warns.append(f"path {pa['from']}->{pa['to']} stated {pa['length']} m but straight line is {d:.0f} m")

    for w in warns:
        print("WARN:", w)
    if fails:
        print("\nFAILED:")
        for f in fails:
            print("  -", f)
        sys.exit(1)
    print("\nOK: map data is consistent (UNVERIFIED in Unity).")


if __name__ == "__main__":
    main()
