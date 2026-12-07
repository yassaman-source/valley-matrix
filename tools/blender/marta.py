# Marta blockout. Blender 3.6+.
# blender --background --python tools/blender/marta.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Marta",
    "height_m": 1.650,
    "shoulder": 1.020,
    "head": 1.000,
    "colors": ((0.12, 0.48, 0.48, 1), (0.71, 0.26, 0.18, 1), (0.79, 0.64, 0.15, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Marta", "Marta.fbx")
vb.build(PARAMS, OUT)
