# Daphne blockout. Blender 3.6+.
# blender --background --python tools/blender/daphne.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Daphne",
    "height_m": 1.630,
    "shoulder": 0.880,
    "head": 1.040,
    "colors": ((0.5, 0.64, 0.5, 1), (0.71, 0.33, 0.18, 1), (0.96, 0.84, 0.55, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Daphne", "Daphne.fbx")
vb.build(PARAMS, OUT)
