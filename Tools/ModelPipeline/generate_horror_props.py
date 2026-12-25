"""Generate additional 3D horror-diorama props in Blender 5.3 for Hamster Escape:
  * Environment/Props/Models/SM_CardboardTunnel.fbx  (corrugated arched hiding tunnel)
  * Environment/Props/Models/SM_HorrorCageBar.fbx    (towering rusted pet-shop cage bars)
"""
import math
import os
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
ART_OUT = os.path.join(ROOT, "Assets", "_Project", "Art")


def srgb_to_linear(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0
    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_rgb, roughness=0.85, metallic=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_linear(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
    return mat


def add_box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if mat:
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    return obj


def finalize_and_export(parts, name, rel_dst):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for poly in obj.data.polygons:
        poly.use_smooth = False

    verts = [v.co for v in obj.data.vertices]
    cx = -0.5 * (min(v.x for v in verts) + max(v.x for v in verts))
    cy = -0.5 * (min(v.y for v in verts) + max(v.y for v in verts))
    gz = -min(v.z for v in verts)
    for v in obj.data.vertices:
        v.co += Vector((cx, cy, gz))
    obj.data.update()

    out_path = os.path.join(ART_OUT, rel_dst)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
    )
    print(f"[Generated] {rel_dst}")


def build_cardboard_tunnel():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_outer = make_mat("MAT_Tunnel_Kraft", 0x8C5A2B, roughness=0.90)
    m_inner = make_mat("MAT_Tunnel_Rib", 0x5A3A1E, roughness=0.92)
    m_tape = make_mat("MAT_Tunnel_Tape", 0xC9CED1, roughness=0.72)

    parts = []
    segs = 9
    r = 0.92
    length = 2.6
    for i in range(segs):
        ang = math.pi * (i / (segs - 1))
        x = math.cos(ang) * r
        z = math.sin(ang) * r + 0.08
        parts.append(add_box(f"Arch_{i}", (0.34, length, 0.14), loc=(x, 0.0, z), rot=(0.0, -(ang - math.pi / 2), 0.0), mat=m_outer, bevel=0.015))
    # Corrugated trim rings on front/back entrances
    for y in (-length * 0.48, length * 0.48):
        for i in range(segs):
            ang = math.pi * (i / (segs - 1))
            x = math.cos(ang) * (r + 0.05)
            z = math.sin(ang) * (r + 0.05) + 0.08
            parts.append(add_box(f"Ring_{y}_{i}", (0.36, 0.14, 0.10), loc=(x, y, z), rot=(0.0, -(ang - math.pi / 2), 0.0), mat=m_inner))
    # Packing tape strip across the top spine
    parts.append(add_box("TopTape", (0.42, length + 0.04, 0.04), loc=(0.0, 0.0, r + 0.18), mat=m_tape))
    finalize_and_export(parts, "SM_CardboardTunnel", "Environment/Props/Models/SM_CardboardTunnel.fbx")


def build_horror_cage_bar():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_rust = make_mat("MAT_Cage_Rust", 0x4A3A32, roughness=0.78, metallic=0.45)
    m_dark = make_mat("MAT_Cage_Iron", 0x2E2826, roughness=0.65, metallic=0.55)

    parts = []
    # Tall vertical prison-like pet-shop cage bars
    for i in range(5):
        x = -1.6 + i * 0.8
        parts.append(add_box(f"Bar_{i}", (0.12, 0.12, 5.4), loc=(x, 0.0, 2.7), mat=m_dark, bevel=0.015))
    # Horizontal crossbars
    for z in (0.6, 2.6, 4.8):
        parts.append(add_box(f"Cross_{z}", (3.8, 0.18, 0.18), loc=(0.0, 0.0, z), mat=m_rust, bevel=0.02))
    finalize_and_export(parts, "SM_HorrorCageBar", "Environment/Props/Models/SM_HorrorCageBar.fbx")


if __name__ == "__main__":
    build_cardboard_tunnel()
    build_horror_cage_bar()
