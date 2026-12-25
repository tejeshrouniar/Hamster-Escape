"""Generate all missing low-poly stylized FBX models for Hamster Escape using Blender 5.3.

Creates game-ready, flat-shaded, low-poly binary FBX models (Y-up, -Z forward,
applied transforms, grounded/centered pivots, clean MAT_* material names) directly
under Assets/_Project/Art/:

  * Characters/HumanHand/Models/SM_HumanHand.fbx       (replaces cat paw hazard)
  * Environment/Props/Models/SM_ExerciseWheel.fbx      (hamster wheel + spokes + hub)
  * Environment/Props/Models/SM_WaterBottle.fbx        (pet-shop bottle + cap + nozzle)
  * Environment/Props/Models/SM_PuzzleGate.fbx         (slatted roll-up gate + rails + latch lamp)
  * Environment/Props/Models/SM_PushableCrate.fbx      (wooden/cardboard crate + frame + label)
  * Environment/Props/Models/SM_SunflowerSeed.fbx      (teardrop striped seed pickup)
  * Environment/Props/Models/SM_CheckpointLantern.fbx  (cozy checkpoint lantern)
  * Environment/Props/Models/SM_ExitDoorway.fbx        (cardboard/wood exit archway)
  * Environment/Props/Models/SM_TapeWedge.fbx          (chewable jam wedge / cradle)

Run from the repo root:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup --python Tools/ModelPipeline/generate_missing_models.py
"""
import json
import math
import os

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
ART_OUT = os.path.join(ROOT, "Assets", "_Project", "Art")
REPORT_PATH = os.path.join(HERE, "generated_models_report.json")


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def srgb_to_linear(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0

    def to_lin(c):
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (to_lin(r), to_lin(g), to_lin(b), 1.0)


def make_mat(name, hex_rgb, roughness=0.82, metallic=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_linear(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
    return mat


def assign_mat(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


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
        assign_mat(obj, mat)
    return obj


def add_cylinder(name, radius, depth, loc=(0, 0, 0), rot=(0, 0, 0), verts=12, mat=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    if mat:
        assign_mat(obj, mat)
    return obj


def add_sphere(name, radius, loc=(0, 0, 0), scale=(1, 1, 1), segments=10, rings=8, mat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat:
        assign_mat(obj, mat)
    return obj


def add_torus(name, major_radius, minor_radius, loc=(0, 0, 0), rot=(0, 0, 0), major_seg=20, minor_seg=8, mat=None):
    bpy.ops.mesh.primitive_torus_add(
        major_segments=major_seg,
        minor_segments=minor_seg,
        major_radius=major_radius,
        minor_radius=minor_radius,
        location=loc,
        rotation=rot,
    )
    obj = bpy.context.active_object
    obj.name = name
    if mat:
        assign_mat(obj, mat)
    return obj


def join_and_finalize(objs, name, center_xy=True, ground_z=False, center_z=False):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    root = bpy.context.active_object
    root.name = name

    # Apply transforms cleanly
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Flat shading for low-poly facet look
    mesh = root.data
    for poly in mesh.polygons:
        poly.use_smooth = False

    # Compute world bounds
    verts = [v.co for v in mesh.vertices]
    min_x = min(v.x for v in verts)
    max_x = max(v.x for v in verts)
    min_y = min(v.y for v in verts)
    max_y = max(v.y for v in verts)
    min_z = min(v.z for v in verts)
    max_z = max(v.z for v in verts)

    shift = Vector((0.0, 0.0, 0.0))
    if center_xy:
        shift.x = -0.5 * (min_x + max_x)
        shift.y = -0.5 * (min_y + max_y)
    if ground_z:
        shift.z = -min_z
    elif center_z:
        shift.z = -0.5 * (min_z + max_z)

    for v in mesh.vertices:
        v.co += shift
    mesh.update()

    return root


def export_fbx(obj, rel_dst):
    out_path = os.path.join(ART_OUT, rel_dst)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
    )

    verts = [v.co for v in obj.data.vertices]
    dims = (
        round(max(v.x for v in verts) - min(v.x for v in verts), 3),
        round(max(v.y for v in verts) - min(v.y for v in verts), 3),
        round(max(v.z for v in verts) - min(v.z for v in verts), 3),
    )
    tris = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
    mats = [m.name for m in obj.data.materials if m]
    return {"file": rel_dst.replace("\\", "/"), "size_xyz_m": dims, "triangles": tris, "materials": mats}


# ---------------------------------------------------------------------------
# Model builders (Blender coords: +X right, +Z up, -Y toward camera)
# ---------------------------------------------------------------------------

def build_human_hand():
    clear_scene()
    m_skin = make_mat("MAT_Human_Skin", 0xE8B892, roughness=0.78)
    m_nail = make_mat("MAT_Human_Nail", 0xF7DFCE, roughness=0.55)
    m_sleeve = make_mat("MAT_Human_Sleeve", 0x3B6282, roughness=0.88)
    m_cuff = make_mat("MAT_Human_Cuff", 0xE8DFD0, roughness=0.86)

    parts = []
    # Forearm & sleeve (at top, reaching downward toward -Z)
    parts.append(add_box("Sleeve", (0.58, 0.34, 0.72), loc=(0, 0, 0.88), mat=m_sleeve, bevel=0.04))
    parts.append(add_box("Cuff", (0.62, 0.36, 0.14), loc=(0, 0, 0.50), mat=m_cuff, bevel=0.02))
    # Wrist & Palm
    parts.append(add_box("Wrist", (0.44, 0.24, 0.22), loc=(0, 0, 0.36), mat=m_skin, bevel=0.03))
    parts.append(add_box("Palm", (0.56, 0.22, 0.48), loc=(0, 0, 0.08), mat=m_skin, bevel=0.04))

    # Four articulated fingers reaching down with subtle curl toward viewer (-Y)
    specs = [
        (-0.20, 0.30, 0.115),  # index
        (-0.07, 0.36, 0.118),  # middle
        (0.07, 0.34, 0.115),   # ring
        (0.20, 0.26, 0.105),   # pinky
    ]
    for i, (fx, flen, fw) in enumerate(specs):
        parts.append(add_box(f"FingerBase_{i}", (fw, 0.12, flen * 0.58), loc=(fx, -0.02, -0.18 - flen * 0.18), rot=(0.14, 0, 0), mat=m_skin, bevel=0.022))
        tip_z = -0.18 - flen * 0.62
        parts.append(add_box(f"FingerTip_{i}", (fw * 0.92, 0.11, flen * 0.48), loc=(fx, -0.07, tip_z), rot=(0.38, 0, 0), mat=m_skin, bevel=0.022))
        parts.append(add_box(f"Nail_{i}", (fw * 0.62, 0.03, flen * 0.18), loc=(fx, -0.125, tip_z - flen * 0.10), rot=(0.38, 0, 0), mat=m_nail))

    # Thumb angled outward
    parts.append(add_box("ThumbBase", (0.14, 0.13, 0.22), loc=(-0.33, -0.04, 0.02), rot=(0.2, 0.0, 0.62), mat=m_skin, bevel=0.025))
    parts.append(add_box("ThumbTip", (0.125, 0.115, 0.18), loc=(-0.42, -0.09, -0.12), rot=(0.35, 0.0, 0.45), mat=m_skin, bevel=0.022))

    obj = join_and_finalize(parts, "SM_HumanHand", center_xy=True, center_z=True)
    return export_fbx(obj, "Characters/HumanHand/Models/SM_HumanHand.fbx")


def build_exercise_wheel():
    """Open-front ribbed hamster wheel drum matching the reference photo (no solid front blocker)."""
    clear_scene()
    m_track = make_mat("MAT_Wheel_Track", 0xF4F7F9, roughness=0.35)
    m_rim = make_mat("MAT_Wheel_Rim", 0xE8893A, roughness=0.52)
    m_rib = make_mat("MAT_Wheel_Rib", 0xC9CED1, roughness=0.45)
    m_hub = make_mat("MAT_Wheel_Hub", 0xDDB27A, roughness=0.72)
    m_metal = make_mat("MAT_Metal_Bearing", 0x545B63, roughness=0.35, metallic=0.65)

    parts = []
    # Open hollow drum built from 24 flat track segments around a 0.62m radius circle
    # Axis is Blender Y (becomes Unity Z when standing upright facing camera; open front faces -Y!)
    seg_count = 24
    radius = 0.62
    drum_depth = 0.52
    seg_len = 2.0 * math.pi * radius / seg_count + 0.015
    for i in range(seg_count):
        ang = i * (2.0 * math.pi / seg_count)
        cx = math.cos(ang) * radius
        cz = math.sin(ang) * radius
        # Outer translucent-white running track segment
        parts.append(add_box(f"Track_{i}", (0.04, drum_depth, seg_len), loc=(cx, 0.0, cz), rot=(0.0, -ang, 0.0), mat=m_track))
        # Raised inner running rib so wheel rotation reads SUPER clearly while spinning!
        rx = math.cos(ang) * (radius - 0.032)
        rz = math.sin(ang) * (radius - 0.032)
        rib_mat = m_rim if (i % 6 == 0) else m_rib
        parts.append(add_box(f"Rib_{i}", (0.035, drum_depth - 0.04, 0.045), loc=(rx, 0.0, rz), rot=(0.0, -ang, 0.0), mat=rib_mat))

    # Crisp orange front rim ring (frames the open hole so Kittu clearly sits INSIDE it!)
    parts.append(add_torus("FrontRim", major_radius=radius, minor_radius=0.042, loc=(0.0, -drum_depth * 0.5, 0.0), rot=(math.pi / 2, 0, 0), major_seg=24, minor_seg=8, mat=m_rim))
    # Rear rim ring
    parts.append(add_torus("RearRim", major_radius=radius, minor_radius=0.042, loc=(0.0, drum_depth * 0.5, 0.0), rot=(math.pi / 2, 0, 0), major_seg=24, minor_seg=8, mat=m_hub))
    # Back center spokes (only on the far +Y back wall so front stays 100% open!)
    for i in range(4):
        ang = i * (math.pi / 2.0)
        cx = math.cos(ang) * (radius * 0.52)
        cz = math.sin(ang) * (radius * 0.52)
        parts.append(add_box(f"BackSpoke_{i}", (radius * 0.72, 0.04, 0.06), loc=(cx, drum_depth * 0.5, cz), rot=(0.0, -ang, 0.0), mat=m_hub))

    # Wooden center hub + shiny steel bearing (like reference image)
    parts.append(add_cylinder("Hub", radius=0.145, depth=0.14, loc=(0.0, drum_depth * 0.44, 0.0), rot=(math.pi / 2, 0, 0), verts=14, mat=m_hub))
    parts.append(add_cylinder("Bearing", radius=0.065, depth=0.18, loc=(0.0, drum_depth * 0.42, 0.0), rot=(math.pi / 2, 0, 0), verts=10, mat=m_metal))

    obj = join_and_finalize(parts, "SM_ExerciseWheel", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_ExerciseWheel.fbx")


def build_exercise_wheel_stand():
    """Stationary wooden stand behind the open-front hamster wheel (does not spin)."""
    clear_scene()
    m_wood = make_mat("MAT_Stand_Wood", 0xC99F6E, roughness=0.78)
    m_base = make_mat("MAT_Stand_Base", 0x8C5A2B, roughness=0.84)

    parts = []
    # Vertical wooden pillar rising to the rear hub at (0, 0.34, 0)
    parts.append(add_box("Pillar", (0.24, 0.10, 0.82), loc=(0.0, 0.35, -0.34), mat=m_wood, bevel=0.015))
    # Sturdy base slab resting on the floor
    parts.append(add_box("Base", (0.86, 0.52, 0.10), loc=(0.0, 0.18, -0.74), mat=m_base, bevel=0.02))

    obj = join_and_finalize(parts, "SM_ExerciseWheel_Stand", center_xy=True, center_z=False)
    return export_fbx(obj, "Environment/Props/Models/SM_ExerciseWheel_Stand.fbx")


def build_water_bottle():
    clear_scene()
    m_glass = make_mat("MAT_Water_Body", 0x5FB6C6, roughness=0.35)
    m_water = make_mat("MAT_Water_Fill", 0x2F6F89, roughness=0.25)
    m_cap = make_mat("MAT_Bottle_Cap", 0xC9473F, roughness=0.55)
    m_metal = make_mat("MAT_Metal_Nozzle", 0x9AA3A8, roughness=0.35, metallic=0.65)
    m_label = make_mat("MAT_Bottle_Label", 0xFFF6E5, roughness=0.85)

    parts = []
    parts.append(add_cylinder("Body", radius=0.22, depth=0.62, loc=(0, 0, 0.34), verts=12, mat=m_glass))
    parts.append(add_cylinder("WaterBand", radius=0.205, depth=0.38, loc=(0, 0, 0.24), verts=12, mat=m_water))
    parts.append(add_cylinder("Label", radius=0.226, depth=0.20, loc=(0, 0, 0.40), verts=12, mat=m_label))
    parts.append(add_sphere("TopDome", radius=0.218, loc=(0, 0, 0.64), scale=(1, 1, 0.65), segments=12, rings=6, mat=m_glass))
    parts.append(add_cylinder("Cap", radius=0.14, depth=0.14, loc=(0, 0, 0.04), verts=10, mat=m_cap))
    parts.append(add_cylinder("Nozzle", radius=0.045, depth=0.22, loc=(0, 0, -0.10), verts=8, mat=m_metal))
    parts.append(add_sphere("TipBall", radius=0.048, loc=(0, 0, -0.21), segments=8, rings=6, mat=m_metal))

    obj = join_and_finalize(parts, "SM_WaterBottle", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_WaterBottle.fbx")


def build_puzzle_gate():
    clear_scene()
    m_frame = make_mat("MAT_Gate_Metal", 0x545B63, roughness=0.52, metallic=0.35)
    m_slat = make_mat("MAT_Gate_Slat", 0x7B848D, roughness=0.58, metallic=0.25)
    m_stripe = make_mat("MAT_Gate_Stripe", 0xF6C445, roughness=0.65)
    m_lamp = make_mat("MAT_Gate_Lamp", 0x4E7D3F, roughness=0.35)

    parts = []
    # Left & right vertical rails
    parts.append(add_box("RailL", (0.09, 0.24, 1.44), loc=(-0.22, 0, 0), mat=m_frame, bevel=0.015))
    parts.append(add_box("RailR", (0.09, 0.24, 1.44), loc=(0.22, 0, 0), mat=m_frame, bevel=0.015))
    # Horizontal slats
    for i in range(6):
        z = -0.55 + i * 0.22
        m = m_stripe if i in (0, 5) else m_slat
        parts.append(add_box(f"Slat_{i}", (0.38, 0.16, 0.15), loc=(0, 0, z), mat=m, bevel=0.01))
    # Top housing bar + latch lamp
    parts.append(add_box("Header", (0.56, 0.28, 0.14), loc=(0, 0, 0.72), mat=m_frame, bevel=0.02))
    parts.append(add_sphere("LatchLamp", radius=0.075, loc=(0, -0.14, 0.72), segments=10, rings=6, mat=m_lamp))

    obj = join_and_finalize(parts, "SM_PuzzleGate", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_PuzzleGate.fbx")


def build_pushable_crate():
    clear_scene()
    m_wood = make_mat("MAT_Crate_Wood", 0xC98B4B, roughness=0.85)
    m_trim = make_mat("MAT_Crate_Trim", 0x8C5A2B, roughness=0.88)
    m_label = make_mat("MAT_Crate_Label", 0xFFF6E5, roughness=0.82)
    m_arrow = make_mat("MAT_Crate_Arrow", 0x2E2118, roughness=0.90)

    parts = []
    # Main cube
    parts.append(add_box("Core", (0.44, 0.44, 0.44), mat=m_wood, bevel=0.016))
    # Raised rim bars on front (-Y) and back (+Y), cleanly proud of the core (no coplanar faces)
    for y in (-0.23, 0.23):
        parts.append(add_box(f"TopBar_{y}", (0.47, 0.035, 0.065), loc=(0, y, 0.195), mat=m_trim))
        parts.append(add_box(f"BotBar_{y}", (0.47, 0.035, 0.065), loc=(0, y, -0.195), mat=m_trim))
        parts.append(add_box(f"LeftBar_{y}", (0.065, 0.04, 0.34), loc=(-0.195, y, 0), mat=m_trim))
        parts.append(add_box(f"RightBar_{y}", (0.065, 0.04, 0.34), loc=(0.195, y, 0), mat=m_trim))
    # Shipping label + push arrow bar on front (-Y) and top (+Z)
    parts.append(add_box("LabelFront", (0.24, 0.025, 0.15), loc=(0, -0.235, 0.01), mat=m_label))
    parts.append(add_box("ArrowFront", (0.14, 0.02, 0.04), loc=(0, -0.252, 0.01), mat=m_arrow))
    parts.append(add_box("LabelTop", (0.24, 0.16, 0.025), loc=(0, 0, 0.235), mat=m_label))

    obj = join_and_finalize(parts, "SM_PushableCrate", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_PushableCrate.fbx")


def build_sunflower_seed():
    clear_scene()
    m_shell = make_mat("MAT_Seed_Gold", 0xF6C445, roughness=0.55)
    m_stripe = make_mat("MAT_Seed_Stripe", 0x4B3728, roughness=0.72)

    parts = []
    # Main plump teardrop body
    parts.append(add_sphere("SeedBody", radius=0.14, scale=(0.82, 0.56, 1.42), segments=10, rings=8, mat=m_shell))
    # Tip cone cap
    parts.append(add_sphere("SeedTip", radius=0.06, loc=(0, 0, 0.18), scale=(0.75, 0.55, 1.05), segments=8, rings=6, mat=m_shell))
    # Signature dark cocoa stripes along front and back
    for sx in (-0.055, 0.0, 0.055):
        for sy in (-0.072, 0.072):
            parts.append(add_box(f"Stripe_{sx}_{sy}", (0.022, 0.018, 0.26), loc=(sx, sy, -0.01), mat=m_stripe))

    obj = join_and_finalize(parts, "SM_SunflowerSeed", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_SunflowerSeed.fbx")


def build_checkpoint_lantern():
    clear_scene()
    m_frame = make_mat("MAT_Lantern_Frame", 0x2F6F89, roughness=0.52)
    m_glow = make_mat("MAT_Lantern_Glow", 0xFFD766, roughness=0.25)
    m_cap = make_mat("MAT_Lantern_Cap", 0x2E2118, roughness=0.75)

    parts = []
    parts.append(add_cylinder("Base", radius=0.16, depth=0.08, loc=(0, 0, 0.04), verts=8, mat=m_frame))
    parts.append(add_cylinder("GlassCore", radius=0.11, depth=0.24, loc=(0, 0, 0.20), verts=8, mat=m_glow))
    for i in range(4):
        ang = i * (math.pi / 2.0) + math.pi / 4.0
        parts.append(add_box(f"Bar_{i}", (0.03, 0.03, 0.26), loc=(math.cos(ang) * 0.13, math.sin(ang) * 0.13, 0.20), mat=m_cap))
    parts.append(add_cylinder("Roof", radius=0.19, depth=0.08, loc=(0, 0, 0.35), verts=8, mat=m_frame))
    parts.append(add_torus("Handle", major_radius=0.07, minor_radius=0.018, loc=(0, 0, 0.44), rot=(math.pi / 2, 0, 0), major_seg=12, minor_seg=6, mat=m_cap))

    obj = join_and_finalize(parts, "SM_CheckpointLantern", center_xy=True, ground_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_CheckpointLantern.fbx")


def build_exit_doorway():
    clear_scene()
    m_frame = make_mat("MAT_Exit_Frame", 0x8C5A2B, roughness=0.82)
    m_trim = make_mat("MAT_Exit_Trim", 0xDDB27A, roughness=0.80)
    m_glow = make_mat("MAT_Exit_Glow", 0x7DB25E, roughness=0.35)

    parts = []
    parts.append(add_box("PostL", (0.14, 0.32, 1.05), loc=(-0.34, 0, 0.525), mat=m_frame, bevel=0.018))
    parts.append(add_box("PostR", (0.14, 0.32, 1.05), loc=(0.34, 0, 0.525), mat=m_frame, bevel=0.018))
    parts.append(add_box("Lintel", (0.86, 0.36, 0.16), loc=(0, 0, 1.08), mat=m_trim, bevel=0.02))
    parts.append(add_box("Threshold", (0.84, 0.36, 0.08), loc=(0, 0, 0.04), mat=m_trim))
    parts.append(add_box("GlowPanel", (0.56, 0.10, 0.94), loc=(0, 0.08, 0.52), mat=m_glow))

    obj = join_and_finalize(parts, "SM_ExitDoorway", center_xy=True, ground_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_ExitDoorway.fbx")


def build_tape_wedge():
    clear_scene()
    m_kraft = make_mat("MAT_Wedge_Kraft", 0xC98B4B, roughness=0.86)
    m_tape = make_mat("MAT_Wedge_Tape", 0xF6C445, roughness=0.65)

    parts = []
    # Chunky triangular wedge built from a flattened box + angled cap
    bm = bmesh.new()
    v0 = bm.verts.new((-0.16, -0.14, -0.10))
    v1 = bm.verts.new((0.16, -0.14, -0.10))
    v2 = bm.verts.new((0.16, 0.14, -0.10))
    v3 = bm.verts.new((-0.16, 0.14, -0.10))
    v4 = bm.verts.new((-0.16, -0.14, 0.14))
    v5 = bm.verts.new((-0.16, 0.14, 0.14))
    bm.faces.new((v0, v1, v2, v3))
    bm.faces.new((v0, v3, v5, v4))
    bm.faces.new((v1, v4, v5, v2))
    bm.faces.new((v0, v4, v1))
    bm.faces.new((v3, v2, v5))
    mesh = bpy.data.meshes.new("WedgeMesh")
    bm.to_mesh(mesh)
    bm.free()
    wedge = bpy.data.objects.new("Wedge", mesh)
    bpy.context.collection.objects.link(wedge)
    assign_mat(wedge, m_kraft)
    parts.append(wedge)
    # Bright chew-me band on top
    parts.append(add_box("ChewBand", (0.14, 0.29, 0.04), loc=(-0.03, 0, 0.04), rot=(0, 0.65, 0), mat=m_tape))

    obj = join_and_finalize(parts, "SM_TapeWedge", center_xy=True, center_z=True)
    return export_fbx(obj, "Environment/Props/Models/SM_TapeWedge.fbx")


def main():
    builders = [
        ("HumanHand", build_human_hand),
        ("ExerciseWheel", build_exercise_wheel),
        ("ExerciseWheel_Stand", build_exercise_wheel_stand),
        ("WaterBottle", build_water_bottle),
        ("PuzzleGate", build_puzzle_gate),
        ("PushableCrate", build_pushable_crate),
        ("SunflowerSeed", build_sunflower_seed),
        ("CheckpointLantern", build_checkpoint_lantern),
        ("ExitDoorway", build_exit_doorway),
        ("TapeWedge", build_tape_wedge),
    ]

    report = []
    for label, fn in builders:
        info = fn()
        info["id"] = label
        report.append(info)
        print(f"[Generated] {label}: {info['file']}  dims={info['size_xyz_m']}  tris={info['triangles']}")

    with open(REPORT_PATH, "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    print(f"[Done] Wrote report to {REPORT_PATH}")


if __name__ == "__main__":
    main()
