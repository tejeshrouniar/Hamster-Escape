"""Generate all Android-optimized semi-realistic miniature-diorama 3D models
for Squeak Out (Cardboard Nightmare) in Blender 5.3.1.

Exports binary FBXs to Assets/Models/Generated/ with:
  - Hero / trap props < 3,000 tris
  - Modular cardboard pieces < 800 tris
  - Clean MAT_* Principled BSDF materials
  - Grounded pivot (bottom center at Z=0 in Blender -> Y=0 in Unity)
  - -Z forward / +Y up export orientation
"""
import json
import math
import os
import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

OUT_DIR = "/home/justy/Documents/GitHub/Hamster-Escape/Assets/Models/Generated"
REPORT_PATH = "/home/justy/Documents/GitHub/Hamster-Escape/Tools/ModelPipeline/squeak_out_models_report.json"


def srgb_to_linear(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_rgb, roughness=0.75, metallic=0.0, emission_hex=None, emission_strength=0.0, alpha=1.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_linear(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = alpha
        if emission_hex is not None and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = srgb_to_linear(emission_hex)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def assign_mat(obj, mat):
    obj.data.materials.clear()
    if mat:
        obj.data.materials.append(mat)


def add_box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0, segments=1):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = segments
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign_mat(obj, mat)
    return obj


def add_cyl(name, radius, depth, verts=12, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, smooth=True, r_top=None):
    if r_top is not None:
        bpy.ops.mesh.primitive_cone_add(
            vertices=verts, radius1=radius, radius2=r_top, depth=depth, location=loc, rotation=rot
        )
    else:
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot
        )
    obj = bpy.context.active_object
    obj.name = name
    for p in obj.data.polygons:
        p.use_smooth = smooth
    assign_mat(obj, mat)
    return obj


def add_sphere(name, radius, segs=12, rings=8, loc=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), mat=None, smooth=True):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    if scale != (1, 1, 1):
        obj.scale = scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for p in obj.data.polygons:
        p.use_smooth = smooth
    assign_mat(obj, mat)
    return obj


def add_torus(name, major_r, minor_r, maj_seg=16, min_seg=6, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), mat=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=maj_seg, minor_segments=min_seg,
        location=loc, rotation=rot,
    )
    obj = bpy.context.active_object
    obj.name = name
    if scale != (1, 1, 1):
        obj.scale = scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for p in obj.data.polygons:
        p.use_smooth = True
    assign_mat(obj, mat)
    return obj


def count_tris(obj):
    return sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh, do_unlink=True)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat, do_unlink=True)


def finalize_and_export(parts, name, budget=3000, center_x=True, center_y=True, ground_z=True, smooth_keep=True):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        if p is not None:
            p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    verts = [v.co for v in obj.data.vertices]
    cx = -0.5 * (min(v.x for v in verts) + max(v.x for v in verts)) if center_x else 0.0
    cy = -0.5 * (min(v.y for v in verts) + max(v.y for v in verts)) if center_y else 0.0
    gz = -min(v.z for v in verts) if ground_z else 0.0
    for v in obj.data.vertices:
        v.co += Vector((cx, cy, gz))
    obj.data.update()

    tris = count_tris(obj)
    verts_after = [v.co for v in obj.data.vertices]
    dims = (
        round(max(v.x for v in verts_after) - min(v.x for v in verts_after), 3),
        round(max(v.y for v in verts_after) - min(v.y for v in verts_after), 3),
        round(max(v.z for v in verts_after) - min(v.z for v in verts_after), 3),
    )
    os.makedirs(OUT_DIR, exist_ok=True)
    out_path = os.path.join(OUT_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        mesh_smooth_type="FACE" if smooth_keep else "OFF",
        add_leaf_bones=False,
        bake_anim=False,
    )
    status = "OK" if tris <= budget else f"OVER({tris}>{budget})"
    print(f"[SqueakOut] {name}: {tris} tris (budget {budget}) {status} | size={dims}")
    return {"name": name, "tris": tris, "budget": budget, "status": status, "size": dims, "path": out_path}


# ---------------------------------------------------------------------------
# CHARACTERS & THREATS
# ---------------------------------------------------------------------------

def build_hamster_pancake():
    clear_scene()
    m_fur = make_mat("MAT_Hamster_Fur", 0xE68F3C, roughness=0.88)
    m_belly = make_mat("MAT_Hamster_Belly", 0xF7E8D0, roughness=0.90)
    m_pink = make_mat("MAT_Hamster_Pink", 0xE88B98, roughness=0.65)
    m_eye = make_mat("MAT_Hamster_Eye", 0x1E1510, roughness=0.15)
    m_tooth = make_mat("MAT_Hamster_Tooth", 0xFFF7E8, roughness=0.40)

    parts = []
    # Comically flat oval body pancake!
    parts.append(add_cyl("PancakeBody", 0.42, 0.045, verts=16, loc=(0, 0, 0.025), mat=m_fur, smooth=True))
    parts[-1].scale = (1.05, 1.32, 1.0)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    parts.append(add_cyl("BellyPatch", 0.28, 0.050, verts=12, loc=(0, -0.02, 0.026), mat=m_belly, smooth=True))
    # Splayed stubby paws sticking out flat
    for sx in (-1, 1):
        for sy in (-0.34, 0.28):
            parts.append(add_cyl(f"Paw_{sx}_{sy}", 0.075, 0.032, verts=8, loc=(sx * 0.40, sy, 0.020), mat=m_pink))
    # Flattened round ears
    for sx in (-1, 1):
        parts.append(add_cyl(f"Ear_{sx}", 0.105, 0.032, verts=10, loc=(sx * 0.26, 0.42, 0.022), mat=m_fur))
        parts.append(add_cyl(f"InnerEar_{sx}", 0.068, 0.038, verts=8, loc=(sx * 0.26, 0.42, 0.024), mat=m_pink))
    # Wide flat X/spiral dizzy eyes & buck teeth
    for sx in (-1, 1):
        parts.append(add_box(f"EyeA_{sx}", (0.11, 0.024, 0.020), loc=(sx * 0.13, 0.28, 0.052), rot=(0, 0, 0.78), mat=m_eye))
        parts.append(add_box(f"EyeB_{sx}", (0.11, 0.024, 0.020), loc=(sx * 0.13, 0.28, 0.052), rot=(0, 0, -0.78), mat=m_eye))
    parts.append(add_sphere("Nose", 0.042, segs=8, rings=6, loc=(0, 0.40, 0.048), mat=m_pink))
    for sx in (-1, 1):
        parts.append(add_box(f"Tooth_{sx}", (0.042, 0.065, 0.018), loc=(sx * 0.026, 0.47, 0.036), mat=m_tooth))
    # Tiny tail stub
    parts.append(add_sphere("Tail", 0.055, segs=8, rings=5, loc=(0, -0.56, 0.028), mat=m_belly))
    return finalize_and_export(parts, "SM_Hamster_Pancake", budget=3000)


def build_giant_hand_hero():
    clear_scene()
    m_skin = make_mat("MAT_Hand_Skin", 0xE7B390, roughness=0.62)
    m_nail = make_mat("MAT_Hand_Nail", 0xF5D9CB, roughness=0.35)
    m_sleeve = make_mat("MAT_Hand_Sleeve", 0x3D5B78, roughness=0.88)
    m_cuff = make_mat("MAT_Hand_Cuff", 0xE8EEF2, roughness=0.80)

    parts = []
    # Rolled forearm sleeve pointing upward (+Z)
    parts.append(add_cyl("Sleeve", 0.42, 1.35, verts=12, loc=(0, -0.05, 1.95), r_top=0.46, mat=m_sleeve))
    parts.append(add_torus("Cuff", 0.40, 0.065, maj_seg=14, min_seg=6, loc=(0, -0.05, 1.32), mat=m_cuff))
    # Wrist & forearm
    parts.append(add_cyl("Wrist", 0.30, 0.72, verts=10, loc=(0, -0.04, 1.12), r_top=0.34, mat=m_skin))
    # Slightly wider palm & visible forearm cuff silhouette
    parts.append(add_box("Palm", (0.82, 0.26, 0.72), loc=(0, 0.0, 0.62), mat=m_skin, bevel=0.08, segments=2))
    # Five articulated slightly curled fingers grabbing downward!
    finger_specs = [
        (-0.29, 0.04, 0.34, 0.072, 0.14),   # index
        (-0.10, 0.02, 0.38, 0.076, 0.04),   # middle
        (0.10, 0.03, 0.35, 0.072, -0.04),   # ring
        (0.28, 0.05, 0.28, 0.062, -0.14),   # pinky
    ]
    for i, (fx, fy, flen, frad, spread) in enumerate(finger_specs):
        # Proximal segment
        parts.append(add_cyl(f"F{i}_A", frad, flen * 0.56, verts=8, loc=(fx, fy + 0.06, 0.26 - flen * 0.18), rot=(0.35, spread, 0), r_top=frad * 0.9, mat=m_skin))
        # Distal segment curled inward
        tip_y = fy + 0.18
        tip_z = 0.06
        parts.append(add_cyl(f"F{i}_B", frad * 0.85, flen * 0.50, verts=8, loc=(fx, tip_y, tip_z), rot=(0.78, spread, 0), r_top=frad * 0.72, mat=m_skin))
        # Fingernail glint
        parts.append(add_box(f"Nail_{i}", (frad * 1.15, 0.025, 0.075), loc=(fx, tip_y - 0.045, tip_z - 0.04), rot=(0.78, spread, 0), mat=m_nail))
    # Opposable thumb
    parts.append(add_cyl("Thumb_A", 0.088, 0.26, verts=8, loc=(-0.44, 0.08, 0.50), rot=(0.45, 0.75, 0), mat=m_skin))
    parts.append(add_cyl("Thumb_B", 0.074, 0.22, verts=8, loc=(-0.50, 0.20, 0.32), rot=(0.82, 0.45, 0), mat=m_skin))
    parts.append(add_box("ThumbNail", (0.085, 0.025, 0.07), loc=(-0.52, 0.22, 0.24), rot=(0.82, 0.45, 0), mat=m_nail))
    return finalize_and_export(parts, "SM_Giant_Hand_Hero", budget=3000)


def build_owner_silhouette():
    clear_scene()
    m_shirt = make_mat("MAT_Owner_Shirt", 0xF2D492, roughness=0.85)
    m_skin = make_mat("MAT_Owner_Skin", 0xE7B390, roughness=0.65)
    m_hair = make_mat("MAT_Owner_Hair", 0x3B291E, roughness=0.90)
    m_smile = make_mat("MAT_Owner_Smile", 0xFFF8EE, roughness=0.35)
    m_eye = make_mat("MAT_Owner_Eye", 0x1E1713, roughness=0.20)
    m_pants = make_mat("MAT_Owner_Pants", 0x41566E, roughness=0.88)

    parts = []
    # Cozy sweater torso + legs
    parts.append(add_box("Legs", (0.62, 0.34, 0.90), loc=(0, 0, 0.45), mat=m_pants, bevel=0.06))
    parts.append(add_box("Torso", (0.86, 0.48, 0.98), loc=(0, 0, 1.38), mat=m_shirt, bevel=0.10, segments=2))
    # Neck + stylized friendly head
    parts.append(add_cyl("Neck", 0.13, 0.22, verts=10, loc=(0, 0, 1.94), mat=m_skin))
    parts.append(add_sphere("Head", 0.34, segs=12, rings=8, loc=(0, 0, 2.28), scale=(0.94, 0.92, 1.06), mat=m_skin))
    # Swept hair cap (covers full crown!)
    parts.append(add_sphere("Hair", 0.37, segs=12, rings=8, loc=(0, -0.02, 2.40), scale=(1.04, 1.02, 0.80), mat=m_hair))
    # Friendly cartoon eyes & huge grin facing +Y
    for sx in (-1, 1):
        parts.append(add_sphere(f"Eye_{sx}", 0.042, segs=8, rings=6, loc=(sx * 0.12, 0.29, 2.32), mat=m_eye))
    parts.append(add_box("Smile", (0.24, 0.05, 0.065), loc=(0, 0.30, 2.16), mat=m_smile, bevel=0.015))
    # Raised arms holding the birthday sign!
    for sx in (-1, 1):
        parts.append(add_cyl(f"Arm_{sx}", 0.105, 0.72, verts=8, loc=(sx * 0.56, 0.24, 1.56), rot=(-1.05, 0, sx * -0.18), mat=m_shirt))
        parts.append(add_sphere(f"Hand_{sx}", 0.095, segs=8, rings=6, loc=(sx * 0.62, 0.54, 1.72), mat=m_skin))
    return finalize_and_export(parts, "SM_Owner_Silhouette", budget=3000)


def build_roomba_bot():
    clear_scene()
    m_body = make_mat("MAT_Roomba_Body", 0x26292E, roughness=0.35, metallic=0.25)
    m_top = make_mat("MAT_Roomba_Top", 0x3A3F47, roughness=0.22, metallic=0.45)
    m_bumper = make_mat("MAT_Roomba_Bumper", 0x181A1E, roughness=0.55)
    m_led = make_mat("MAT_Roomba_LED", 0x39E56F, roughness=0.25, emission_hex=0x39E56F, emission_strength=3.0)
    m_brush = make_mat("MAT_Roomba_Brush", 0xE8B938, roughness=0.65)

    parts = []
    parts.append(add_cyl("Chassis", 0.54, 0.14, verts=20, loc=(0, 0, 0.09), mat=m_body))
    parts.append(add_cyl("TopPlate", 0.44, 0.04, verts=20, loc=(0, 0, 0.17), mat=m_top))
    parts.append(add_torus("Bumper", 0.53, 0.045, maj_seg=20, min_seg=6, loc=(0, 0, 0.08), mat=m_bumper))
    # Glowing clean button ring on top
    parts.append(add_cyl("PowerRing", 0.105, 0.03, verts=14, loc=(0, 0.08, 0.195), mat=m_led))
    parts.append(add_cyl("PowerCenter", 0.065, 0.036, verts=12, loc=(0, 0.08, 0.197), mat=m_body))
    # Front sensor dome
    parts.append(add_box("IRSensor", (0.14, 0.07, 0.055), loc=(0, 0.50, 0.155), mat=m_bumper, bevel=0.01))
    # Spinning side whisk brush
    for i in range(3):
        ang = i * (2.0 * math.pi / 3.0)
        bx = 0.36 + math.cos(ang) * 0.14
        by = 0.34 + math.sin(ang) * 0.14
        parts.append(add_box(f"Brush_{i}", (0.28, 0.03, 0.018), loc=(bx, by, 0.02), rot=(0, 0, ang), mat=m_brush))
    # Two chunky drive wheels underneath
    for sx in (-1, 1):
        parts.append(add_cyl(f"Wheel_{sx}", 0.075, 0.055, verts=10, loc=(sx * 0.34, -0.02, 0.04), rot=(0, math.pi / 2, 0), mat=m_bumper))
    return finalize_and_export(parts, "SM_Roomba_Bot", budget=3000)


# ---------------------------------------------------------------------------
# MODULAR CARDBOARD ENVIRONMENT (< 800 tris each!)
# ---------------------------------------------------------------------------

def build_cardboard_wall_dry(stage="full"):
    clear_scene()
    m_tan = make_mat("MAT_CB_Dry", 0xC9985A, roughness=0.90)
    m_flute = make_mat("MAT_CB_Flute", 0x8E6435, roughness=0.95)
    parts = []
    if stage == "full":
        parts.append(add_box("Slab", (2.4, 0.24, 1.8), loc=(0, 0, 0.9), mat=m_tan, bevel=0.015))
        # Corrugated flute ribs along top edge
        for i in range(7):
            x = -0.96 + i * 0.32
            parts.append(add_box(f"Flute_{i}", (0.14, 0.26, 0.05), loc=(x, 0, 1.80), mat=m_flute))
        return finalize_and_export(parts, "SM_Cardboard_Wall_Dry", budget=800, smooth_keep=False)
    elif stage == "50":
        # Left & right pillars + upper bridge with a chunky gnawed bite hole halfway through!
        parts.append(add_box("Left", (0.72, 0.24, 1.8), loc=(-0.84, 0, 0.9), mat=m_tan, bevel=0.012))
        parts.append(add_box("Right", (0.72, 0.24, 1.8), loc=(0.84, 0, 0.9), mat=m_tan, bevel=0.012))
        parts.append(add_box("Top", (1.02, 0.24, 0.85), loc=(0, 0, 1.375), mat=m_tan, bevel=0.012))
        parts.append(add_box("BiteSill", (0.96, 0.22, 0.28), loc=(0, 0, 0.14), mat=m_flute))
        # Jagged chewed tooth notches
        for i, (x, z, a) in enumerate([(-0.42, 0.56, 0.28), (0.42, 0.58, -0.32), (-0.18, 0.92, -0.22), (0.20, 0.90, 0.25)]):
            parts.append(add_box(f"Tooth_{i}", (0.22, 0.20, 0.20), loc=(x, 0, z), rot=(0, a, 0), mat=m_flute))
        return finalize_and_export(parts, "SM_Cardboard_Wall_Dry_50", budget=800, smooth_keep=False)
    else:
        # Fully chewed-through passable archway!
        parts.append(add_box("Left", (0.58, 0.24, 1.8), loc=(-0.91, 0, 0.9), mat=m_tan, bevel=0.012))
        parts.append(add_box("Right", (0.58, 0.24, 1.8), loc=(0.91, 0, 0.9), mat=m_tan, bevel=0.012))
        parts.append(add_box("Top", (1.32, 0.24, 0.46), loc=(0, 0, 1.57), mat=m_tan, bevel=0.012))
        for i, (x, z, a) in enumerate([(-0.56, 0.72, 0.3), (0.58, 0.64, -0.25), (-0.36, 1.28, -0.35), (0.34, 1.26, 0.3)]):
            parts.append(add_box(f"Rim_{i}", (0.18, 0.20, 0.22), loc=(x, 0, z), rot=(0, a, 0), mat=m_flute))
        return finalize_and_export(parts, "SM_Cardboard_Wall_Dry_Hole", budget=800, smooth_keep=False)


def build_cardboard_wall_reinforced():
    clear_scene()
    m_dark = make_mat("MAT_CB_Reinforced", 0x5E3F24, roughness=0.92)
    m_rib = make_mat("MAT_CB_DoubleRib", 0x3D2816, roughness=0.95)
    m_metal = make_mat("MAT_CB_CornerCap", 0x677078, roughness=0.45, metallic=0.65)
    m_warn = make_mat("MAT_CB_HazardYellow", 0xE6B83A, roughness=0.55)
    parts = [add_box("Core", (2.4, 0.36, 1.9), loc=(0, 0, 0.95), mat=m_dark, bevel=0.015)]
    # Thick double-corrugated vertical reinforcement ridges
    for x in (-0.85, -0.28, 0.28, 0.85):
        parts.append(add_box(f"Rib_{x}", (0.14, 0.42, 1.88), loc=(x, 0, 0.94), mat=m_rib))
    # Metal corner brackets
    for sx in (-1, 1):
        for sz in (0.16, 1.74):
            parts.append(add_box(f"Cap_{sx}_{sz}", (0.26, 0.44, 0.26), loc=(sx * 1.09, 0, sz), mat=m_metal))
    # Subtle yellow safety bar across middle
    parts.append(add_box("Stripe", (2.18, 0.40, 0.14), loc=(0, 0, 0.92), mat=m_warn))
    return finalize_and_export(parts, "SM_Cardboard_Wall_Reinforced", budget=800, smooth_keep=False)


def build_cardboard_floor(wet=False):
    clear_scene()
    if not wet:
        m_top = make_mat("MAT_Floor_Dry", 0xBA8B52, roughness=0.88)
        m_edge = make_mat("MAT_Floor_DryEdge", 0x7A542B, roughness=0.94)
        parts = [
            add_box("Tile", (2.0, 2.0, 0.16), loc=(0, 0, 0.08), mat=m_top, bevel=0.01),
            add_box("Seam", (2.02, 0.08, 0.17), loc=(0, 0, 0.085), mat=m_edge),
        ]
        return finalize_and_export(parts, "SM_Cardboard_Floor_Dry", budget=800, smooth_keep=False)
    else:
        m_wet = make_mat("MAT_Floor_Wet", 0x453528, roughness=0.18)
        m_puddle = make_mat("MAT_Floor_Puddle", 0x3F8299, roughness=0.08, metallic=0.15)
        parts = [
            add_box("WetTile", (2.0, 2.0, 0.14), loc=(0, 0, 0.07), rot=(0.04, -0.03, 0), mat=m_wet, bevel=0.012),
            add_cyl("PuddleA", 0.62, 0.025, verts=14, loc=(-0.18, 0.12, 0.155), mat=m_puddle),
            add_cyl("PuddleB", 0.36, 0.025, verts=10, loc=(0.45, -0.35, 0.145), mat=m_puddle),
        ]
        return finalize_and_export(parts, "SM_Cardboard_Floor_Wet", budget=800, smooth_keep=False)


def build_cardboard_ramp():
    clear_scene()
    m_tan = make_mat("MAT_CB_Dry", 0xC9985A, roughness=0.90)
    m_flute = make_mat("MAT_CB_Flute", 0x8E6435, roughness=0.95)
    parts = [
        add_box("Deck", (2.0, 3.2, 0.16), loc=(0, 0, 0.62), rot=(0.38, 0, 0), mat=m_tan, bevel=0.012),
        add_box("RailL", (0.12, 3.16, 0.24), loc=(-0.96, 0, 0.72), rot=(0.38, 0, 0), mat=m_flute),
        add_box("RailR", (0.12, 3.16, 0.24), loc=(0.96, 0, 0.72), rot=(0.38, 0, 0), mat=m_flute),
        add_box("Support", (1.92, 0.26, 1.05), loc=(0, 1.32, 0.52), mat=m_flute),
    ]
    return finalize_and_export(parts, "SM_Cardboard_Ramp_Bridge", budget=800, smooth_keep=False)


def build_tape_strip():
    clear_scene()
    m_tape = make_mat("MAT_Tape_Glossy", 0xD8D4B8, roughness=0.22)
    parts = [
        add_box("Main", (1.2, 0.32, 0.025), loc=(0, 0, 0.012), mat=m_tape),
        add_box("Curl", (0.28, 0.32, 0.025), loc=(0.68, 0, 0.095), rot=(0, -0.58, 0), mat=m_tape),
    ]
    return finalize_and_export(parts, "SM_Tape_Strip", budget=800, smooth_keep=False)


def build_shredded_bedding():
    clear_scene()
    m_paper_a = make_mat("MAT_Bedding_Cream", 0xF5E9D0, roughness=0.95)
    m_paper_b = make_mat("MAT_Bedding_Pink", 0xEAC5C8, roughness=0.95)
    parts = []
    for i in range(14):
        ang = i * (2.0 * math.pi / 14.0)
        r = 0.26 + (i % 3) * 0.14
        x, y = math.cos(ang) * r, math.sin(ang) * r
        mat = m_paper_a if i % 2 == 0 else m_paper_b
        parts.append(add_box(f"Shred_{i}", (0.34, 0.085, 0.045), loc=(x, y, 0.04 + (i % 3) * 0.03), rot=(0.15 * (i % 2), -0.18, ang + 0.6), mat=mat))
    return finalize_and_export(parts, "SM_Shredded_Bedding", budget=800, smooth_keep=False)


# ---------------------------------------------------------------------------
# TRAPS, INTERACTABLES, ENDING PROPS & BLOOD SPLAT (< 3,000 tris)
# ---------------------------------------------------------------------------

def build_blender_trap():
    clear_scene()
    m_base = make_mat("MAT_Blender_Metal", 0x3D434A, roughness=0.32, metallic=0.72)
    m_glass = make_mat("MAT_Blender_Glass", 0xCFE8EE, roughness=0.08, metallic=0.05)
    m_blade = make_mat("MAT_Blender_Blade", 0xB8C2CC, roughness=0.20, metallic=0.92)
    m_red = make_mat("MAT_Blender_RedBtn", 0xE62228, roughness=0.22, emission_hex=0xFF1A22, emission_strength=2.2)
    m_lid = make_mat("MAT_Blender_Lid", 0x1F2328, roughness=0.45)
    m_berry = make_mat("MAT_Blender_Strawberry", 0xC91C2B, roughness=0.38)
    m_cord = make_mat("MAT_Blender_Cord", 0x17181B, roughness=0.75)

    parts = []
    # Heavy trapezoidal motor base
    parts.append(add_cyl("Base", 0.56, 0.58, verts=14, loc=(0, 0, 0.29), r_top=0.44, mat=m_base))
    parts.append(add_cyl("Collar", 0.42, 0.14, verts=14, loc=(0, 0, 0.62), mat=m_lid))
    # Big glowing red ON button on front (+Y)
    parts.append(add_box("BtnPanel", (0.34, 0.12, 0.20), loc=(0, 0.46, 0.26), rot=(-0.22, 0, 0), mat=m_lid))
    parts.append(add_cyl("RedButton", 0.085, 0.08, verts=12, loc=(0, 0.52, 0.26), rot=(math.pi / 2 - 0.22, 0, 0), mat=m_red))
    # Glass pitcher jar
    parts.append(add_cyl("Jar", 0.39, 1.05, verts=14, loc=(0, 0, 1.20), r_top=0.48, mat=m_glass))
    # Handle on right (+X)
    parts.append(add_box("HandleTop", (0.28, 0.09, 0.08), loc=(0.56, 0, 1.54), mat=m_lid))
    parts.append(add_box("HandleBar", (0.09, 0.09, 0.62), loc=(0.68, 0, 1.22), mat=m_lid))
    parts.append(add_box("HandleBot", (0.24, 0.09, 0.08), loc=(0.54, 0, 0.90), mat=m_lid))
    # Spinning cross-blades inside jar
    for i in range(4):
        ang = i * math.pi / 2
        parts.append(add_box(f"Blade_{i}", (0.34, 0.08, 0.025), loc=(math.cos(ang) * 0.16, math.sin(ang) * 0.16, 0.80), rot=(0.25, 0, ang), mat=m_blade))
    parts.append(add_cyl("BladeHub", 0.09, 0.14, verts=8, loc=(0, 0, 0.78), mat=m_blade))
    # Dark rubber lid + tiny strawberry smear on top!
    parts.append(add_cyl("Lid", 0.50, 0.12, verts=14, loc=(0, 0, 1.76), mat=m_lid))
    parts.append(add_cyl("LidCap", 0.15, 0.09, verts=10, loc=(0, 0, 1.84), mat=m_lid))
    parts.append(add_sphere("Strawberry", 0.095, segs=8, rings=6, loc=(0.18, 0.14, 1.84), scale=(1.1, 0.9, 0.65), mat=m_berry))
    # Cord stub out back
    parts.append(add_cyl("Cord", 0.04, 0.62, verts=8, loc=(0, -0.72, 0.08), rot=(math.pi / 2, 0, 0), mat=m_cord))
    return finalize_and_export(parts, "SM_Blender_Trap", budget=3000)


def build_vacuum_hose():
    clear_scene()
    m_hose = make_mat("MAT_Vac_Hose", 0x35383E, roughness=0.68)
    m_rib = make_mat("MAT_Vac_Rib", 0x22252A, roughness=0.78)
    m_nozzle = make_mat("MAT_Vac_Nozzle", 0x525864, roughness=0.45, metallic=0.35)
    m_accent = make_mat("MAT_Vac_Red", 0xBF2A2A, roughness=0.40)

    parts = []
    # Curved ribbed hose arc!
    for i in range(9):
        t = i / 8.0
        y = -1.2 + t * 1.4
        z = 0.25 + math.sin(t * math.pi) * 0.65
        pitch = math.cos(t * math.pi) * 0.95
        parts.append(add_cyl(f"Seg_{i}", 0.22, 0.22, verts=10, loc=(0, y, z), rot=(math.pi / 2 - pitch, 0, 0), mat=m_hose if i % 2 == 0 else m_rib))
    # Flared plastic vacuum head nozzle
    parts.append(add_box("NozzleNeck", (0.44, 0.42, 0.34), loc=(0, 0.35, 0.22), mat=m_nozzle, bevel=0.03))
    parts.append(add_box("NozzleLip", (0.96, 0.28, 0.28), loc=(0, 0.62, 0.16), mat=m_nozzle, bevel=0.025))
    parts.append(add_box("NozzleStripe", (0.92, 0.10, 0.06), loc=(0, 0.64, 0.31), mat=m_accent))
    return finalize_and_export(parts, "SM_Vacuum_Hose", budget=3000)


def build_ceiling_fan():
    clear_scene()
    m_wood = make_mat("MAT_Fan_Wood", 0x6B4426, roughness=0.72)
    m_brass = make_mat("MAT_Fan_Brass", 0xB89347, roughness=0.32, metallic=0.82)
    m_glow = make_mat("MAT_Fan_Bulb", 0xFFF0C2, roughness=0.20, emission_hex=0xFFE49E, emission_strength=2.5)
    parts = [
        add_cyl("Mount", 0.28, 0.12, verts=12, loc=(0, 0, 0.88), mat=m_brass),
        add_cyl("Downrod", 0.055, 0.56, verts=8, loc=(0, 0, 0.56), mat=m_brass),
        add_cyl("Motor", 0.38, 0.24, verts=14, loc=(0, 0, 0.22), mat=m_brass),
        add_sphere("LightGlobe", 0.20, segs=12, rings=8, loc=(0, 0, 0.04), scale=(1, 1, 0.72), mat=m_glow),
    ]
    for i in range(4):
        ang = i * (math.pi / 2.0)
        bx, by = math.cos(ang) * 0.92, math.sin(ang) * 0.92
        parts.append(add_box(f"Blade_{i}", (1.35, 0.28, 0.04), loc=(bx, by, 0.22), rot=(0.14, 0, ang), mat=m_wood, bevel=0.01))
        parts.append(add_box(f"Bracket_{i}", (0.28, 0.10, 0.05), loc=(math.cos(ang) * 0.42, math.sin(ang) * 0.42, 0.24), rot=(0, 0, ang), mat=m_brass))
    return finalize_and_export(parts, "SM_Ceiling_Fan", budget=3000)


def build_exposed_wire_spark():
    clear_scene()
    m_rubber = make_mat("MAT_Wire_Rubber", 0x1B1D20, roughness=0.68)
    m_copper = make_mat("MAT_Wire_Copper", 0xD97A36, roughness=0.25, metallic=0.92)
    m_spark = make_mat("MAT_Wire_Spark", 0x62E6FF, roughness=0.15, emission_hex=0x62E6FF, emission_strength=4.0)
    parts = [
        add_cyl("CableL", 0.09, 0.85, verts=10, loc=(-0.56, 0, 0.10), rot=(0, math.pi / 2, 0), mat=m_rubber),
        add_cyl("CableR", 0.09, 0.85, verts=10, loc=(0.56, 0, 0.10), rot=(0, math.pi / 2, 0), mat=m_rubber),
    ]
    for i, (y, z, r) in enumerate([(0.02, 0.12, 0.22), (-0.04, 0.08, -0.35), (0.04, 0.15, 0.12), (-0.02, 0.13, -0.18)]):
        parts.append(add_cyl(f"Copper_{i}", 0.022, 0.44, verts=6, loc=(0, y, z), rot=(0.2 * i, math.pi / 2 + r * 0.35, r), mat=m_copper))
    parts.append(add_sphere("SparkCore", 0.08, segs=8, rings=6, loc=(0, 0, 0.14), mat=m_spark))
    return finalize_and_export(parts, "SM_Exposed_Wire_Spark", budget=3000)


def build_hair_dryer_vent():
    clear_scene()
    m_body = make_mat("MAT_Dryer_Body", 0xC93A4B, roughness=0.28, metallic=0.15)
    m_trim = make_mat("MAT_Dryer_Trim", 0x222428, roughness=0.45)
    m_coil = make_mat("MAT_Dryer_Coil", 0xFF5A1A, roughness=0.25, emission_hex=0xFF4500, emission_strength=4.5)
    parts = [
        add_cyl("Barrel", 0.34, 1.15, verts=14, loc=(0, 0, 0.72), rot=(math.pi / 2, 0, 0), r_top=0.24, mat=m_body),
        # Hollow torus bezel so the glowing orange heating coils shine clearly out the front!
        add_torus("NozzleRing", 0.23, 0.048, maj_seg=16, min_seg=6, loc=(0, 0.58, 0.72), rot=(math.pi / 2, 0, 0), mat=m_trim),
        add_cyl("BackGrille", 0.32, 0.10, verts=14, loc=(0, -0.58, 0.72), rot=(math.pi / 2, 0, 0), mat=m_trim),
        # Glowing orange heat coils visible straight inside the barrel mouth
        add_torus("CoilA", 0.15, 0.032, maj_seg=12, min_seg=5, loc=(0, 0.59, 0.72), rot=(math.pi / 2, 0, 0), mat=m_coil),
        add_torus("CoilB", 0.075, 0.026, maj_seg=10, min_seg=5, loc=(0, 0.60, 0.72), rot=(math.pi / 2, 0, 0), mat=m_coil),
        # Pistol handle
        add_box("Handle", (0.20, 0.26, 0.66), loc=(0, -0.18, 0.32), rot=(-0.22, 0, 0), mat=m_body, bevel=0.03),
        add_box("Switch", (0.08, 0.06, 0.14), loc=(0, -0.02, 0.40), mat=m_trim),
    ]
    return finalize_and_export(parts, "SM_Hair_Dryer_Vent", budget=3000)


def build_glue_trap_strip():
    clear_scene()
    m_card = make_mat("MAT_Glue_Card", 0xE8DEC8, roughness=0.82)
    m_glue = make_mat("MAT_Glue_Pool", 0xD9A426, roughness=0.06)
    m_border = make_mat("MAT_Glue_Border", 0xB83C2E, roughness=0.65)
    parts = [
        add_box("Card", (1.6, 1.0, 0.035), loc=(0, 0, 0.018), mat=m_card),
        add_box("GluePool", (1.36, 0.78, 0.022), loc=(0, 0, 0.042), mat=m_glue),
        add_box("TrimF", (1.6, 0.06, 0.048), loc=(0, 0.47, 0.024), mat=m_border),
        add_box("TrimB", (1.6, 0.06, 0.048), loc=(0, -0.47, 0.024), mat=m_border),
    ]
    return finalize_and_export(parts, "SM_Glue_Trap_Strip", budget=800, smooth_keep=False)


def build_chocolate_chunk():
    clear_scene()
    m_choc = make_mat("MAT_Chocolate", 0x4A2614, roughness=0.32)
    parts = [
        add_box("Base", (0.48, 0.42, 0.16), loc=(0, 0, 0.08), mat=m_choc, bevel=0.02),
        add_box("PipL", (0.19, 0.16, 0.06), loc=(-0.11, 0.09, 0.18), mat=m_choc, bevel=0.015),
        add_box("PipR", (0.19, 0.16, 0.06), loc=(0.11, -0.09, 0.18), mat=m_choc, bevel=0.015),
    ]
    return finalize_and_export(parts, "SM_Chocolate_Chunk", budget=800, smooth_keep=False)


def build_mouse_trap_bar():
    clear_scene()
    m_wood = make_mat("MAT_Trap_Wood", 0xC99E67, roughness=0.80)
    m_metal = make_mat("MAT_Trap_Metal", 0x8F98A1, roughness=0.28, metallic=0.88)
    m_brass = make_mat("MAT_Trap_Brass", 0xCFA03A, roughness=0.30, metallic=0.85)
    parts = [
        add_box("Board", (0.95, 1.85, 0.10), loc=(0, 0, 0.05), mat=m_wood, bevel=0.012),
        # Brass trigger pedal + bait hook
        add_box("Pedal", (0.58, 0.36, 0.045), loc=(0, 0.56, 0.12), mat=m_brass, bevel=0.008),
        # Coil spring in center
        add_cyl("Spring", 0.075, 0.72, verts=10, loc=(0, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_brass),
        # U-shaped snap bar raised slightly in menacing ready pose!
        add_cyl("BarL", 0.028, 0.92, verts=8, loc=(-0.40, -0.34, 0.32), rot=(1.08, 0, 0), mat=m_metal),
        add_cyl("BarR", 0.028, 0.92, verts=8, loc=(0.40, -0.34, 0.32), rot=(1.08, 0, 0), mat=m_metal),
        add_cyl("BarTop", 0.030, 0.84, verts=8, loc=(0, -0.74, 0.54), rot=(0, math.pi / 2, 0), mat=m_metal),
    ]
    return finalize_and_export(parts, "SM_Mouse_Trap_Bar", budget=3000)


def build_giant_book_prop():
    clear_scene()
    m_cover = make_mat("MAT_Book_Cover", 0x5E1A22, roughness=0.72)
    m_pages = make_mat("MAT_Book_Pages", 0xF2E6C9, roughness=0.90)
    m_gold = make_mat("MAT_Book_Gold", 0xDFB64C, roughness=0.30, metallic=0.80)
    parts = [
        add_box("CoverBot", (1.65, 2.25, 0.08), loc=(0, 0, 0.04), mat=m_cover, bevel=0.01),
        add_box("Pages", (1.52, 2.12, 0.44), loc=(0.04, 0, 0.30), mat=m_pages),
        add_box("CoverTop", (1.65, 2.25, 0.08), loc=(0, 0, 0.56), mat=m_cover, bevel=0.01),
        add_box("Spine", (0.14, 2.26, 0.60), loc=(-0.78, 0, 0.30), mat=m_cover, bevel=0.02),
        # Gold spine title bands
        add_box("BandA", (0.15, 0.14, 0.61), loc=(-0.78, 0.62, 0.30), mat=m_gold),
        add_box("BandB", (0.15, 0.14, 0.61), loc=(-0.78, -0.58, 0.30), mat=m_gold),
    ]
    return finalize_and_export(parts, "SM_Giant_Book_Prop", budget=800, smooth_keep=False)


def build_tv_set_small():
    clear_scene()
    m_case = make_mat("MAT_TV_Case", 0x3A302B, roughness=0.58)
    m_bezel = make_mat("MAT_TV_Bezel", 0x1E1B1A, roughness=0.45)
    m_screen = make_mat("MAT_TV_Screen", 0xB8ECFF, roughness=0.12, emission_hex=0x9EE2FF, emission_strength=3.0)
    m_knob = make_mat("MAT_TV_Knob", 0x8F9499, roughness=0.35, metallic=0.65)
    parts = [
        add_box("Body", (1.45, 1.05, 1.15), loc=(0, 0, 0.58), mat=m_case, bevel=0.05),
        add_box("Bezel", (1.02, 0.12, 0.88), loc=(-0.14, 0.50, 0.60), mat=m_bezel, bevel=0.02),
        add_box("Screen", (0.88, 0.06, 0.72), loc=(-0.14, 0.55, 0.60), mat=m_screen),
        # Two retro dials
        add_cyl("KnobA", 0.085, 0.09, verts=10, loc=(0.54, 0.54, 0.78), rot=(math.pi / 2, 0, 0), mat=m_knob),
        add_cyl("KnobB", 0.085, 0.09, verts=10, loc=(0.54, 0.54, 0.48), rot=(math.pi / 2, 0, 0), mat=m_knob),
        # Bunny ear antennas
        add_cyl("AntL", 0.022, 0.92, verts=6, loc=(-0.18, 0, 1.54), rot=(0, -0.52, 0), mat=m_knob),
        add_cyl("AntR", 0.022, 0.92, verts=6, loc=(0.18, 0, 1.54), rot=(0, 0.52, 0), mat=m_knob),
    ]
    return finalize_and_export(parts, "SM_TV_Set_Small", budget=3000)


def build_bowl_seeds_ending():
    clear_scene()
    m_ceramic = make_mat("MAT_Bowl_Ceramic", 0xF5EFE2, roughness=0.22)
    m_stripe = make_mat("MAT_Bowl_Stripe", 0xE67E45, roughness=0.25)
    m_seed = make_mat("MAT_Seed_Dark", 0x3D2D20, roughness=0.72)
    m_seed_gold = make_mat("MAT_Seed_Gold", 0xF0C24A, roughness=0.60)
    m_carrot = make_mat("MAT_Carrot_Cube", 0xED7F2A, roughness=0.55)
    parts = [
        add_cyl("BowlOuter", 0.85, 0.58, verts=18, loc=(0, 0, 0.29), r_top=1.18, mat=m_ceramic),
        add_torus("RimStripe", 1.15, 0.055, maj_seg=18, min_seg=6, loc=(0, 0, 0.57), mat=m_stripe),
        add_cyl("SeedMound", 0.98, 0.22, verts=16, loc=(0, 0, 0.52), mat=m_seed),
    ]
    for i in range(14):
        ang = i * 2.399
        r = math.sqrt(i / 14.0) * 0.78
        x, y = math.cos(ang) * r, math.sin(ang) * r
        if i % 4 == 0:
            parts.append(add_box(f"Carrot_{i}", (0.14, 0.14, 0.11), loc=(x, y, 0.65), rot=(0.2, 0.3, ang), mat=m_carrot))
        else:
            parts.append(add_sphere(f"Seed_{i}", 0.085, segs=8, rings=5, loc=(x, y, 0.64), scale=(1.5, 0.75, 0.55), rot=(0, 0, ang), mat=m_seed_gold if i % 2 == 0 else m_seed))
    return finalize_and_export(parts, "SM_Bowl_Seeds_Ending", budget=3000)


def build_carrot_slice():
    clear_scene()
    m_outer = make_mat("MAT_Carrot_Cube", 0xED7F2A, roughness=0.55)
    m_core = make_mat("MAT_Carrot_Core", 0xF7B05B, roughness=0.60)
    parts = [
        add_cyl("Slice", 0.26, 0.09, verts=12, loc=(0, 0, 0.045), mat=m_outer),
        add_cyl("Core", 0.11, 0.10, verts=10, loc=(0, 0, 0.045), mat=m_core),
    ]
    return finalize_and_export(parts, "SM_Carrot_Slice", budget=800)


def build_tiny_party_hat():
    clear_scene()
    m_pink = make_mat("MAT_Hat_Pink", 0xF277A8, roughness=0.65)
    m_trim = make_mat("MAT_Hat_Gold", 0xFFD24D, roughness=0.35)
    m_pom = make_mat("MAT_Hat_Pom", 0xFFF3B0, roughness=0.92)
    parts = [
        add_cyl("Cone", 0.24, 0.58, verts=14, loc=(0, 0, 0.30), r_top=0.018, mat=m_pink),
        add_torus("Brim", 0.24, 0.036, maj_seg=14, min_seg=6, loc=(0, 0, 0.036), mat=m_trim),
        add_sphere("PomPom", 0.088, segs=10, rings=7, loc=(0, 0, 0.61), mat=m_pom),
    ]
    return finalize_and_export(parts, "SM_Tiny_Party_Hat", budget=800)


def build_birthday_sign():
    clear_scene()
    m_cb = make_mat("MAT_CB_Dry", 0xC9985A, roughness=0.90)
    m_face = make_mat("MAT_Sign_Cream", 0xFFF5DE, roughness=0.80)
    m_ribbon = make_mat("MAT_Hat_Pink", 0xF277A8, roughness=0.55)
    parts = [
        add_box("Board", (2.6, 0.14, 1.15), loc=(0, 0, 0.62), mat=m_cb, bevel=0.015),
        add_box("Poster", (2.36, 0.04, 0.92), loc=(0, 0.08, 0.62), mat=m_face),
        add_box("BannerTop", (2.42, 0.06, 0.12), loc=(0, 0.09, 1.06), mat=m_ribbon),
        add_box("PropStand", (0.28, 0.65, 0.72), loc=(0, -0.34, 0.36), rot=(0.45, 0, 0), mat=m_cb),
    ]
    return finalize_and_export(parts, "SM_Birthday_Cardboard_Sign", budget=800, smooth_keep=False)


def build_heavy_mug_cover():
    clear_scene()
    m_mug = make_mat("MAT_Mug_Ceramic", 0x3D6E8F, roughness=0.22)
    m_rim = make_mat("MAT_Mug_Cream", 0xF5EFE2, roughness=0.25)
    parts = [
        # Closed ceramic bottom base matching the exact arch height (no overhang!)
        add_box("MugBackLower", (1.64, 0.14, 0.24), loc=(0, -0.78, 0.12), mat=m_mug),
    ]
    # Smooth curved arch shell (11 segments wrapping bottom-left over top to bottom-right)
    segs = 11
    r = 0.80
    for i in range(segs):
        ang = math.pi * (i / (segs - 1))
        x = math.cos(ang) * r
        z = math.sin(ang) * r + 0.18
        parts.append(add_box(f"Shell_{i}", (0.26, 1.56, 0.12), loc=(x, 0.0, z), rot=(0.0, -(ang - math.pi / 2), 0.0), mat=m_mug))
    # Matching semi-circular back plug inside arch
    for i in range(segs):
        ang = math.pi * (i / (segs - 1))
        x = math.cos(ang) * (r * 0.5)
        z = math.sin(ang) * (r * 0.5) + 0.18
        parts.append(add_box(f"BackPlug_{i}", (0.42, 0.14, 0.84), loc=(x * 0.85, -0.78, z * 0.55 + 0.24), mat=m_mug))
    # Flush half-rim lip around opening (+Y)
    for i in range(segs):
        ang = math.pi * (i / (segs - 1))
        x = math.cos(ang) * r
        z = math.sin(ang) * r + 0.18
        parts.append(add_box(f"Rim_{i}", (0.28, 0.12, 0.15), loc=(x, 0.78, z), rot=(0.0, -(ang - math.pi / 2), 0.0), mat=m_rim))
    # Chunky mug handle on the right side
    parts.append(add_torus("Handle", 0.30, 0.075, maj_seg=12, min_seg=6, loc=(0.94, 0, 0.58), rot=(0, math.pi / 2, 0), mat=m_mug))
    return finalize_and_export(parts, "SM_Heavy_Mug_Cover", budget=3000)


def build_blood_splat_mesh():
    clear_scene()
    m_blood = make_mat("MAT_Blood_Crimson", 0xB80914, roughness=0.10, emission_hex=0x5C0208, emission_strength=0.35)
    parts = [
        add_cyl("PoolMain", 0.56, 0.018, verts=16, loc=(0, 0, 0.009), mat=m_blood),
    ]
    blobs = [
        (0.54, 0.20, 0.22), (-0.48, 0.30, 0.19), (0.18, -0.56, 0.24),
        (-0.56, -0.24, 0.17), (0.68, -0.34, 0.12), (-0.22, 0.72, 0.11),
        (0.42, 0.62, 0.09), (-0.74, 0.08, 0.08), (0.04, -0.84, 0.09),
        (0.84, 0.26, 0.07), (-0.66, -0.54, 0.08),
    ]
    for i, (bx, by, br) in enumerate(blobs):
        parts.append(add_cyl(f"Blob_{i}", br, 0.016, verts=10, loc=(bx, by, 0.008), mat=m_blood))
    return finalize_and_export(parts, "SM_Blood_Splat_Mesh", budget=800)


def main():
    builders = [
        build_hamster_pancake,
        build_giant_hand_hero,
        build_owner_silhouette,
        build_roomba_bot,
        lambda: build_cardboard_wall_dry("full"),
        lambda: build_cardboard_wall_dry("50"),
        lambda: build_cardboard_wall_dry("hole"),
        build_cardboard_wall_reinforced,
        lambda: build_cardboard_floor(False),
        lambda: build_cardboard_floor(True),
        build_cardboard_ramp,
        build_tape_strip,
        build_shredded_bedding,
        build_blender_trap,
        build_vacuum_hose,
        build_ceiling_fan,
        build_exposed_wire_spark,
        build_hair_dryer_vent,
        build_glue_trap_strip,
        build_chocolate_chunk,
        build_mouse_trap_bar,
        build_giant_book_prop,
        build_tv_set_small,
        build_bowl_seeds_ending,
        build_carrot_slice,
        build_tiny_party_hat,
        build_birthday_sign,
        build_heavy_mug_cover,
        build_blood_splat_mesh,
    ]
    results = [fn() for fn in builders]
    os.makedirs(os.path.dirname(REPORT_PATH), exist_ok=True)
    with open(REPORT_PATH, "w", encoding="utf-8") as f:
        json.dump(results, f, indent=2)
    over = [r["name"] for r in results if r["status"] != "OK"]
    print(f"[SqueakOut] Exported {len(results)} FBXs to {OUT_DIR}. Over budget: {over}")


if __name__ == "__main__":
    main()
