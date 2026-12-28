"""Rebuild SM_Kittu_Splashed.fbx cleanly WITHOUT blocky red octagon discs.
The organic glossy crimson blood splash is rendered underneath by TEX_Blood_Splat.png decal!"""
import math
import os
import bpy
from mathutils import Vector

OUT_PATH = "/home/justy/Documents/GitHub/Hamster-Escape/Assets/Models/Generated/SM_Kittu_Splashed.fbx"
PREVIEW_PNG = "/home/justy/Documents/GitHub/Hamster-Escape/Tools/ModelPipeline/previews/kittu_splashed_v2.png"


def srgb_to_linear(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0
    def lin(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (lin(r), lin(g), lin(b), 1.0)


def make_mat(name, hex_rgb, roughness=0.68):
    m = bpy.data.materials.new(name=name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_linear(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
    return m


def add_part(kind, name, mat, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), smooth=True, **kw):
    if kind == "cyl":
        bpy.ops.mesh.primitive_cylinder_add(location=loc, rotation=rot, **kw)
    elif kind == "box":
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_uv_sphere_add(location=loc, rotation=rot, **kw)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for p in o.data.polygons:
        p.use_smooth = smooth
    o.data.materials.clear()
    o.data.materials.append(mat)
    return o


def main():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    m_fur = make_mat("MAT_Kittu_Fur", 0xDC8433, roughness=0.78)
    m_cream = make_mat("MAT_Kittu_Cream", 0xF3EBDD, roughness=0.82)
    m_pink = make_mat("MAT_Kittu_Pink", 0xEA8C9A, roughness=0.55)
    m_eye = make_mat("MAT_Kittu_Eye", 0x161210, roughness=0.18)

    parts = []
    # Smooth flattened golden-and-cream Syrian hamster (matches Pip's colors!)
    parts.append(add_part("sphere", "BodyFlat", m_fur, loc=(0, 0.02, 0.042), scale=(0.48, 0.62, 0.068), segments=18, ring_count=10))
    parts.append(add_part("sphere", "SaddleStripe", m_cream, loc=(0, 0.05, 0.052), scale=(0.49, 0.24, 0.064), segments=16, ring_count=8))
    parts.append(add_part("sphere", "HeadFlat", m_fur, loc=(0, -0.42, 0.048), scale=(0.34, 0.28, 0.066), segments=16, ring_count=10))
    parts.append(add_part("sphere", "MuzzleFlat", m_cream, loc=(0, -0.58, 0.044), scale=(0.18, 0.11, 0.048), segments=12, ring_count=8))
    # Splayed cute rounded paws
    for sx in (-1, 1):
        parts.append(add_part("sphere", f"FrontPaw_{sx}", m_pink, loc=(sx * 0.44, -0.22, 0.026), rot=(0, 0, sx * 0.42), scale=(0.14, 0.07, 0.028), segments=10, ring_count=6))
        parts.append(add_part("sphere", f"BackPaw_{sx}", m_pink, loc=(sx * 0.42, 0.32, 0.026), rot=(0, 0, -sx * 0.38), scale=(0.15, 0.075, 0.028), segments=10, ring_count=6))
        parts.append(add_part("cyl", f"Ear_{sx}", m_fur, loc=(sx * 0.24, -0.54, 0.036), scale=(0.105, 0.105, 0.026), vertices=12, radius=1.0, depth=1.0))
        parts.append(add_part("cyl", f"InnerEar_{sx}", m_pink, loc=(sx * 0.24, -0.54, 0.042), scale=(0.068, 0.068, 0.026), vertices=10, radius=1.0, depth=1.0))
        # Crisp flat X dizzy eyes
        parts.append(add_part("box", f"EyeA_{sx}", m_eye, loc=(sx * 0.12, -0.45, 0.108), rot=(0, 0, 0.78), scale=(0.11, 0.024, 0.018), smooth=False))
        parts.append(add_part("box", f"EyeB_{sx}", m_eye, loc=(sx * 0.12, -0.45, 0.108), rot=(0, 0, -0.78), scale=(0.11, 0.024, 0.018), smooth=False))
    parts.append(add_part("sphere", "Nose", m_pink, loc=(0, -0.62, 0.072), scale=(0.048, 0.038, 0.028), segments=10, ring_count=6))
    parts.append(add_part("sphere", "Tail", m_cream, loc=(0, 0.62, 0.036), scale=(0.065, 0.065, 0.042), segments=10, ring_count=6))

    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = "SM_Kittu_Splashed"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    gz = -min(v.co.z for v in obj.data.vertices)
    for v in obj.data.vertices: v.co.z += gz
    obj.data.update()

    bpy.ops.export_scene.fbx(
        filepath=OUT_PATH, use_selection=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", object_types={"MESH"},
        mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 640; scene.render.resolution_y = 480
    world = bpy.data.worlds.new("W"); scene.world = world; world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.20, 0.18, 0.22, 1.0)
    sun = bpy.data.objects.new("Key", bpy.data.lights.new("Key", "SUN"))
    sun.data.energy = 3.5; scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(40), math.radians(-20), math.radians(24))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = 50; scene.collection.objects.link(cam); scene.camera = cam
    cam.location = (0.0, -1.5, 1.8)
    cam.rotation_euler = (Vector((0, -0.05, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = PREVIEW_PNG
    bpy.ops.render.render(write_still=True)
    print("[KittuSplashed v2] Exported clean FBX:", OUT_PATH)


if __name__ == "__main__":
    main()
