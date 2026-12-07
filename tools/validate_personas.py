#!/usr/bin/env python3
"""Validate ai_schemas/personas/*.json (stdlib only). Usage: python3 tools/validate_personas.py
Checks structure, ranges, closed vocabularies, fallbacks in English, relation/location ids, and a rough prompt-size estimate."""
import json, glob, os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ai_schemas", "personas")
SITUATIONS = ["greet", "praise_child", "worried_child", "refuse"]
LOCATIONS = {"store", "ranch", "library", "clinic", "smithy", "harbor", "town_hall", "art_house", "forest_cabin",
             "workshop", "plaza", "beach", "lake", "forest", "waterfall", "mine", "school", "iris_nook", "farm",
             "cafe", "trader_camp", "east_flats", "bar"}
GENDERS = {"female", "male"}
TIERS = {"youth", "parent", "adult", "child", "elder"}  # adult = non-romanceable single adult (teacher, trader); elder = grandparent generation
MARITAL = {"single", "married", "widowed", "child"}
# Relation kinds that must be mirrored on the other card (parent <-> child, siblings).
FAMILY = {"mother": {"daughter", "son"}, "father": {"daughter", "son"}, "daughter": {"mother", "father"}, "son": {"mother", "father"},
          "brother": {"brother", "sister"}, "sister": {"brother", "sister"},
          "husband": {"wife"}, "wife": {"husband"}}
# Words that must never appear in persona text or fallbacks (closed safe-consequence rule).
BANNED = ["spank", "beat ", "slap", "hit the child", "humiliat", "shame the", "whip", "belt", "threaten"]
TOPICS = set(json.load(open(os.path.join(ROOT, "..", "curiosity_topics.json"), encoding="utf-8"))["topics"])
cards, errors = {}, []

def err(pid, msg): errors.append(f"{pid}: {msg}")

for path in sorted(glob.glob(os.path.join(ROOT, "*.json"))):
    c = json.load(open(path, encoding="utf-8")); pid = c.get("id", os.path.basename(path)); cards[pid] = c
    if not re.fullmatch(r"[a-z0-9_]{1,32}", pid): err(pid, "bad id")
    if os.path.basename(path) != pid + ".json": err(pid, "filename != id")
    for k in ["name","age","role","home","big5","traits","values","styleEn","examplesEn",
              "likes","dislikes","redLines","knowledge","parentingView","look","romanceable","relations","schedule","fallbacks","languages","gender","tier","romanceOpenTo","marital","ethics","curiosity","arcs"]:
        if k not in c: err(pid, f"missing {k}")
    for k, v in c.get("big5", {}).items():
        if k not in "ocean" or not (1 <= v <= 7): err(pid, f"big5.{k}={v}")
    if sorted(c.get("big5", {})) != sorted("ocean"): err(pid, "big5 needs o,c,e,a,n")
    if not c.get("redLines"): err(pid, "redLines empty")
    lk = c.get("look", {})
    for k in ["heightCm","build","hair","eyes","skin","outfit","accessories","palette","silhouette"]:
        if k not in lk: err(pid, f"look.{k} missing")
    if not all(re.fullmatch(r"#[0-9A-Fa-f]{6}", x) for x in lk.get("palette", [])): err(pid, "palette must be #RRGGBB")
    if c.get("romanceable") and c.get("age", 0) < 18: err(pid, "romanceable must be adult")
    if c.get("gender") not in GENDERS: err(pid, f"bad gender {c.get('gender')}")
    if c.get("tier") not in TIERS: err(pid, f"bad tier {c.get('tier')}")
    open_to = c.get("romanceOpenTo", [])
    if not set(open_to) <= GENDERS: err(pid, f"bad romanceOpenTo {open_to}")
    if bool(c.get("romanceable")) != bool(open_to): err(pid, "romanceable and romanceOpenTo disagree")
    if c.get("tier") != "youth" and c.get("romanceable"): err(pid, "only youths may be romanceable (parents/children never)")
    if c.get("marital") not in MARITAL: err(pid, f"bad marital {c.get('marital')}")
    if (c.get("tier") == "child") != (c.get("marital") == "child"): err(pid, "marital 'child' must match tier 'child'")
    if c.get("marital") in ("married", "widowed") and c.get("romanceable"): err(pid, "married/widowed cannot be romanceable")
    cur = c.get("curiosity", [])
    if not (2 <= len(cur) <= 3) or not set(cur) <= TOPICS: err(pid, f"curiosity: 2-3 topics from curiosity_topics.json, got {cur}")
    arcs = c.get("arcs", [])
    if not (2 <= len(arcs) <= 3) or any(not a or len(a) > 90 for a in arcs): err(pid, "arcs: 2-3 short story seeds (<=90 chars each)")
    eth = c.get("ethics", [])
    if not (2 <= len(eth) <= 4) or any(not x or len(x) > 50 for x in eth): err(pid, "ethics: 2-4 short phrases (<=50 chars each)")
    if len("; ".join(c.get("redLines", []))) > 140: err(pid, "redLines too long for the prompt (>140 chars joined): shorten, the model sees all of them")
    if c.get("romanceable") and not any(re.search(r"push\w* (the player )?(toward )?romance", r) for r in c.get("redLines", [])):
        err(pid, "romanceable card needs a 'never pushes (the player toward) romance' red line")
    if len(c.get("examplesEn", [])) < 2: err(pid, "need >=2 examples")
    got = {f["situation"]: f for f in c.get("fallbacks", [])}
    for s in SITUATIONS:
        if s not in got: err(pid, f"fallback {s} missing")
        elif not got[s].get("en"): err(pid, f"fallback {s} needs en")
    prev = -1
    for b in c.get("schedule", []):
        if b["at"] not in LOCATIONS: err(pid, f"unknown location {b['at']}")
        if not (0 <= b["start"] < b["end"] <= 24): err(pid, f"bad block {b}")
        if b["start"] < prev: err(pid, "schedule not sorted")
        prev = b["end"]
    if c.get("home") not in LOCATIONS: err(pid, f"unknown home {c.get('home')}")
    # Only text the NPC may SAY is scanned; redLines/parentingView legitimately name forbidden things.
    speakable = {k: c.get(k) for k in ["traits","styleEn","examplesEn","fallbacks","likes","values","arcs"]}
    blob = json.dumps(speakable, ensure_ascii=False).lower()
    for w in BANNED:
        if w in blob: err(pid, f"banned phrase '{w}'")
for pid, c in cards.items():
    for r in c.get("relations", []):
        if r["id"] not in cards: err(pid, f"relation to unknown id {r['id']}"); continue
        if r["kind"] in FAMILY:  # family links must be mirrored on the other card
            back = [x["kind"] for x in cards[r["id"]].get("relations", []) if x["id"] == pid]
            if not any(k in FAMILY[r["kind"]] for k in back):
                err(pid, f"family link '{r['kind']}' to {r['id']} is not mirrored")
# Cast shape the owner asked for: 5 women + 5 men who can be romanced, all adults.
youths = [c for c in cards.values() if c.get("tier") == "youth"]
if len([c for c in youths if c.get("gender") == "female"]) != 5: errors.append("cast: need exactly 5 female youths")
if len([c for c in youths if c.get("gender") == "male"]) != 5: errors.append("cast: need exactly 5 male youths")

# Rough size of the prompt (what the C# PersonaPrompt.BuildSystem emits): one SHARED prefix, identical for every
# character (cacheable across speakers), then the small per-character block. ~4 chars/token EN.
SHARED = ("Reply in one short, kind, age-appropriate sentence. Stay in character; never mention being an AI. "
          "Your Ethics come first: say only what fits them. Never suggest hitting, shaming, scaring or isolating anyone. Reply in English.")
def core(c):
    return (f"You are {c['name']}, {c['role']}. Traits: {c['traits']}. Ethics: {'; '.join(c['ethics'])}. "
            f"Speech: {c['styleEn']} Example: \"{c['examplesEn'][0]}\" Never: {'; '.join(c['redLines'])}.")
sizes = {pid: len(core(c)) // 4 for pid, c in cards.items()}
print(f"shared prefix ~{len(SHARED)//4} tokens (same for everyone, cached once); per-character block below")
print(f"{len(cards)} personas, errors: {len(errors)}")
print("est. per-character prompt tokens (EN):", dict(sorted(sizes.items(), key=lambda x: -x[1])))
for e in errors: print("ERROR", e)
sys.exit(1 if errors else 0)
