# Finn blockout. Blender 3.6+.
# blender --background --python tools/blender/finn.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Finn",
    "height_m": 1.780,
    "shoulder": 1.050,
    "head": 1.000,
    "colors": ((0.12, 0.23, 0.37, 1), (0.96, 0.96, 0.94, 1), (0.85, 0.64, 0.25, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Finn", "Finn.fbx")
vb.build(PARAMS, OUT)
