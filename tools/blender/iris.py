# Iris blockout. Blender 3.6+.
# blender --background --python tools/blender/iris.py
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import valley_blockout as vb
PARAMS = {
    "name": "Iris",
    "height_m": 1.650,
    "shoulder": 0.900,
    "head": 1.080,
    "colors": ((0.48, 0.37, 0.65, 1), (0.85, 0.64, 0.25, 1), (0.73, 0.74, 0.77, 1)),
}
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "UnityProject", "Assets", "Characters", "Iris", "Iris.fbx")
vb.build(PARAMS, OUT)
