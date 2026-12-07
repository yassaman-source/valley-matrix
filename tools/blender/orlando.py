# Orlando blockout. Blender 3.6+.
# blender --background --python tools/blender/orlando.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Orlando",
    "height_m": 1.800,
    "shoulder": 0.960,
    "head": 1.000,
    "colors": ((0.17, 0.23, 0.4, 1), (0.79, 0.64, 0.15, 1), (0.42, 0.42, 0.42, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Orlando", "Orlando.fbx")
vb.build(PARAMS, OUT)
