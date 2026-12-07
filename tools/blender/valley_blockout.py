# Shared stylized low-poly blockout. Not a finished character.
# Run from a per-character script, or: blender --background --python thisfile -- --id iris
import bpy, math, os, sys
from mathutils import Vector

def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for block in (bpy.data.meshes, bpy.data.armatures, bpy.data.materials):
        for d in list(block):
            if d.users == 0:
                block.remove(d)

def mat(name, rgba):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = 0.72
    return m

def bone(arm, name, head, tail, parent=None):
    b = arm.edit_bones.new(name)
    b.head = Vector(head)
    b.tail = Vector(tail)
    if parent:
        b.parent = parent
    return b

def build(params, out_path):
    clear()
    h = params["height_m"]
    sh = params["shoulder"]
    hs = params["head"]
    cols = params["colors"]
    name = params["name"]
    body_m = mat(name + "_Body", cols[0])
    accent_m = mat(name + "_Accent", cols[1])
    hair_m = mat(name + "_Hair", cols[2])

    arm_data = bpy.data.armatures.new(name + "_Arm")
    arm_obj = bpy.data.objects.new(name + "_Armature", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_data.edit_bones
    hip_z = h * 0.53
    hips = bone(eb, "Hips", (0, 0, hip_z), (0, 0.04, hip_z + 0.02))
    spine = bone(eb, "Spine", (0, 0, hip_z + 0.02), (0, 0, hip_z + h * 0.12), hips)
    chest = bone(eb, "Chest", (0, 0, hip_z + h * 0.12), (0, 0, hip_z + h * 0.28), spine)
    neck = bone(eb, "Neck", (0, 0, hip_z + h * 0.28), (0, 0, h * 0.86), chest)
    head = bone(eb, "Head", (0, 0, h * 0.86), (0, 0, h * 0.98), neck)
    hair1 = bone(eb, "Hair_01", (0, -0.02, h * 0.96), (0, -0.06, h * 0.88), head)
    bone(eb, "Hair_02", (0, -0.06, h * 0.88), (0, -0.1, h * 0.78), hair1)
    def arm(side, x):
        s = "Left" if side > 0 else "Right"
        u = bone(eb, s + "UpperArm", (x * sh * 0.18, 0, h * 0.78), (x * sh * 0.28, 0, h * 0.62), chest)
        l = bone(eb, s + "LowerArm", (x * sh * 0.28, 0, h * 0.62), (x * sh * 0.34, 0, h * 0.48), u)
        bone(eb, s + "Hand", (x * sh * 0.34, 0, h * 0.48), (x * sh * 0.38, 0, h * 0.42), l)
    arm(1, 1); arm(-1, 1)
    def leg(side):
        s = "Left" if side > 0 else "Right"
        x = side * 0.08
        u = bone(eb, s + "UpperLeg", (x, 0, hip_z), (x, 0, h * 0.28), hips)
        l = bone(eb, s + "LowerLeg", (x, 0, h * 0.28), (x, 0, h * 0.08), u)
        bone(eb, s + "Foot", (x, 0, h * 0.08), (x, 0.08, h * 0.02), l)
    leg(1); leg(-1)
    bpy.ops.object.mode_set(mode="OBJECT")

    def part(pname, loc, scale, material, prim="uv"):
        if prim == "uv":
            bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, location=loc)
        else:
            bpy.ops.mesh.primitive_cube_add(location=loc)
        ob = bpy.context.active_object
        ob.name = name + "_" + pname
        ob.scale = scale
        bpy.ops.object.transform_apply(scale=True)
        ob.data.materials.append(material)
        return ob

    head_ob = part("Head", (0, 0, h * 0.93), (0.11 * hs, 0.12 * hs, 0.13 * hs), hair_m)
    # shape keys on the head — mild, so a later sculpt can replace the mesh and keep the names
    head_ob.shape_key_add(name="Basis")
    keys = {
        "blink": [(v, Vector((0, 0, -0.004))) for v in []],
    }
    # Move a band of upper vertices for each key so the keys are not empty.
    import bmesh
    mesh = head_ob.data
    def shape(key_name, zmin, zmax, offset):
        sk = head_ob.shape_key_add(name=key_name)
        for i, v in enumerate(mesh.vertices):
            if zmin <= v.co.z <= zmax:
                sk.data[i].co = v.co + Vector(offset)
    # Head vertices are local around the origin after the primitive is created at loc and scale is applied.
    shape("blink", 0.02, 0.06, (0, -0.004, -0.006))
    shape("smile", -0.03, 0.01, (0, -0.01, 0.004))
    shape("sad", -0.03, 0.01, (0, 0.006, -0.006))
    shape("angry", 0.03, 0.07, (0, -0.006, -0.008))
    shape("surprised", -0.04, 0.02, (0, -0.012, 0))
    shape("viseme_A", -0.05, -0.005, (0, -0.01, -0.01))
    shape("viseme_E", -0.04, 0.0, (0, -0.008, -0.002))
    shape("viseme_I", -0.03, 0.01, (0.004, -0.004, 0))
    shape("viseme_O", -0.045, 0.0, (0, -0.014, -0.004))
    shape("viseme_U", -0.04, 0.0, (0, -0.01, 0.002))

    part("Torso", (0, 0, h * 0.68), (0.16 * sh, 0.1, 0.16), body_m, "cube")
    part("Hips", (0, 0, h * 0.52), (0.14, 0.09, 0.1), accent_m, "cube")
    part("HairCap", (0, -0.02, h * 0.98), (0.12 * hs, 0.12 * hs, 0.08), hair_m)

    # parent meshes to armature with automatic weights — good enough for a blockout, TODO retopo
    for ob in list(bpy.context.scene.objects):
        if ob.type == "MESH":
            ob.select_set(True)
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    for ob in bpy.context.scene.objects:
        if ob.type == "MESH":
            ob.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        object_types={"MESH", "ARMATURE"},
        add_leaf_bones=False,
        bake_anim=False,
        mesh_smooth_type="FACE",
        axis_forward="-Z",
        axis_up="Y",
        path_mode="AUTO",
    )
    print("exported", out_path)

if __name__ == "__main__":
    # Allow `blender --python valley_blockout.py -- --id iris` once PARAMS is injected.
    print("import build() from a character script")
