# Margot blockout. Blender 3.6+.
# blender --background --python tools/blender/margot.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Margot",
    "height_m": 1.680,
    "shoulder": 1.080,
    "head": 1.020,
    "colors": ((0.95, 0.9, 0.82, 1), (0.71, 0.26, 0.18, 1), (0.54, 0.35, 0.24, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Margot", "Margot.fbx")
vb.build(PARAMS, OUT)
