# Model spec — Finn

Style for all six villagers: **stylized low-poly**. Not realistic, not chibi, not anime-traced. Cozy farming valley, readable silhouette on a phone, 3/4 gameplay camera. One look across the cast.

## Proportions

- Height 178 cm in world scale (1 unit = 1 meter, so 1.78 m to the top of the head).
- Build: lean, athletic, restless.
- Shoulder width scale 1.05. Head scale 1.0.
- Hair bone chain length hint: 0.16 m of extra bones, not a mesh card pasted from a photo.

## Budget

- Production mesh: **8,000–15,000 triangles** after sculpt. The Blender script ships a blockout under ~4k on purpose.
- **One material**, one **2048×2048** atlas (ASTC on device). Palette: #1E3A5E, #F4F4EF, #D8A33F.
- Humanoid rig. Extra bones for hair and the signature prop are not mapped to Humanoid muscles.

## Blendshapes (on the face mesh)

blink, smile, sad, angry, surprised, viseme A / E / I / O / U.
Shy is a pose (shoulders, gaze), not its own shape. Neutral is the basis.

## What the Python script actually builds

`tools/blender/finn.py` (via `valley_blockout.py`):

- Primitive body volumes parented to a Humanoid-named armature.
- A UV sphere head with those shape keys at mild values.
- Hair chain bones.
- FBX export to `UnityProject/Assets/Characters/Finn/Finn.fbx`.

## TODO (manual, do not skip before shipping art)

1. Replace primitives with a sculpt or a retopo in the same proportions. Do not trace any existing game model.
2. Paint the 2048 atlas from the palette. Bake AO. No photographs of actors.
3. Weight-paint the hair bones and add a simple cloth/physics constraint on the last two bones only.
4. Author real clips for Idle, Talk, and the five emotes. The editor script makes empty clips so the controller imports.
5. Check the Humanoid avatar maps (Hips, Spine, Chest, Neck, Head, arms, legs, feet) and set the avatar as Humanoid in the importer. `CharacterImportPreset.cs` requests that.
6. Confirm triangle count in Blender stats before the FBX leaves the machine.
