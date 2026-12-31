"""Upgrade and generate stylized low-poly 3D props in Blender 5.3.1 for Kittu / Hamster Escape (Wave 1A).

All exported FBXs strictly bake non-zero location, rotation, and scale directly into mesh vertices:
  - Single-mesh props: o.location == (0,0,0), o.rotation_euler == (0,0,0), o.scale == (1,1,1), min Z == 0.
  - Asymmetric attachments (Roomba brush, Vent collar, Switch lever/gland, Outlet conduit):
    origins stay strictly centered on the primary functional body (chassis / grate / pedestal / housing)
    so runtime rotation & particle alignment NEVER wobble off-axis!
  - Multi-state chew props (SM_Book_Rope_Retainer): shared anchor alignment across State_100/50/0,
    o.location == (0,0,0), o.scale == (1,1,1), triplet min Z == 0.
  - Articulated props (SM_MouseTrap_Snap): MouseTrap_Base baked with loc=(0,0,0), min Z == 0;
    MouseTrap_SnapBar keeps hinge origin cleanly centered at axle (0, 0, 0.31), cocked toward Blender +Y
    (= Unity -Z) with Cheese bait toward Blender -Y (= Unity +Z) so Unity's +165 deg X rotation slams
    the bar UP over the top (+Y) and DOWN onto the cheese at +Z!

Export uses axis_forward='-Z', axis_up='Y', bake_space_transform=False.
Exact Blender -> Unity mapping (Blender default from_forward='Y', from_up='Z' + Unity RH->LH X-flip):
  Blender (+X, +Y, +Z) -> Unity (-X, +Z, -Y)
  i.e., Blender -Y -> Unity +Z (forward), Blender +Z -> Unity +Y (up), Blender +X -> Unity -X (left).

Outputs:
  - Assets/Models/Generated/*.fbx (14 upgraded/new props)
  - Tools/ModelPipeline/previews/wave1_upgraded_sheet.png
  - Tools/ModelPipeline/previews/wave1_hero_closeup.png
  - Tools/ModelPipeline/previews/wave1_assembly_check.png (verified with SM_WaterBottle, PP_Book & Outlet/Plug!)
  - Tools/ModelPipeline/wave1_coords_report.json
"""
import json
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Models", "Generated")
PREVIEW_DIR = os.path.join(HERE, "previews")
TEX_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures", "SqueakOut")
REPORT_PATH = os.path.join(HERE, "wave1_coords_report.json")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

REPORT = {}


def blender_to_unity(p):
    return [round(-float(p[0]), 4), round(float(p[2]), 4), round(-float(p[1]), 4)]


def srgb_to_lin(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0
    fn = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (fn(r), fn(g), fn(b), 1.0)


def make_mat(name, hex_rgb, roughness=0.72, metallic=0.0, emission_hex=None, emission_strength=0.0,
             albedo_tex=None, normal_tex=None, normal_strength=1.0):
    m = bpy.data.materials.new(name=name)
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_lin(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if emission_hex is not None and emission_strength > 0.0:
            bsdf.inputs["Emission Color"].default_value = srgb_to_lin(emission_hex)
            bsdf.inputs["Emission Strength"].default_value = emission_strength
        if albedo_tex and os.path.exists(albedo_tex):
            t_node = nt.nodes.new("ShaderNodeTexImage")
            t_node.image = bpy.data.images.load(albedo_tex, check_existing=True)
            nt.links.new(t_node.outputs["Color"], bsdf.inputs["Base Color"])
        if normal_tex and os.path.exists(normal_tex):
            n_img = nt.nodes.new("ShaderNodeTexImage")
            n_img.image = bpy.data.images.load(normal_tex, check_existing=True)
            n_img.image.colorspace_settings.name = "Non-Color"
            n_map = nt.nodes.new("ShaderNodeNormalMap")
            n_map.inputs["Strength"].default_value = normal_strength
            nt.links.new(n_img.outputs["Color"], n_map.inputs["Color"])
            nt.links.new(n_map.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def assign_mat(obj, mat):
    if mat:
        obj.data.materials.clear()
        obj.data.materials.append(mat)


def add_box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0, segs=1):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = o.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segs
        mod.limit_method = "NONE"
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign_mat(o, mat)
    return o


def add_cyl(name, radius, depth, verts=12, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0, r_top=None):
    if r_top is not None:
        bpy.ops.mesh.primitive_cone_add(
            vertices=verts, radius1=radius, radius2=r_top, depth=depth, location=loc, rotation=rot
        )
    else:
        bpy.ops.mesh.primitive_cylinder_add(
            vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot
        )
    o = bpy.context.active_object
    o.name = name
    if bevel > 0.0:
        mod = o.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    assign_mat(o, mat)
    return o


def add_sphere(name, radius, segs=12, rings=8, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), mat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(o, mat)
    return o


def add_torus(name, major_r, minor_r, maj_seg=16, min_seg=6, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), mat=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r,
        major_segments=maj_seg, minor_segments=min_seg,
        location=loc, rotation=rot,
    )
    o = bpy.context.active_object
    o.name = name
    if scale != (1, 1, 1):
        o.scale = scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign_mat(o, mat)
    return o


def add_wedge_cheese(name, size=(0.44, 0.36, 0.24), loc=(0, 0, 0), rot=(0, 0, 0), mat=None, mat_hole=None):
    """Chunky low-poly triangular Swiss cheese wedge with recessed hole dimples."""
    w, d, h = size
    bm = bmesh.new()
    v0 = bm.verts.new((-w * 0.5, -d * 0.5, -h * 0.5))
    v1 = bm.verts.new((w * 0.5, -d * 0.5, -h * 0.5))
    v2 = bm.verts.new((w * 0.5, d * 0.5, -h * 0.5))
    v3 = bm.verts.new((-w * 0.5, d * 0.5, -h * 0.5))
    v4 = bm.verts.new((-w * 0.5, d * 0.5, h * 0.5))
    v5 = bm.verts.new((w * 0.5, d * 0.5, h * 0.5))
    bm.faces.new((v0, v3, v2, v1))  # bottom
    bm.faces.new((v3, v4, v5, v2))  # back
    bm.faces.new((v0, v1, v5, v4))  # sloped top
    bm.faces.new((v0, v4, v3))      # left tri
    bm.faces.new((v1, v2, v5))      # right tri
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.018, segments=1, affect="EDGES", clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    o = bpy.data.objects.new(name, mesh)
    o.location = loc
    o.rotation_euler = rot
    bpy.context.collection.objects.link(o)
    assign_mat(o, mat)
    parts = [o]
    if mat_hole:
        hole_specs = [
            ((-0.09, 0.04, 0.02), 0.048),
            ((0.11, 0.09, 0.04), 0.038),
            ((0.02, -0.04, -0.03), 0.032),
        ]
        m_euler = Euler(rot)
        for i, (hl, hr) in enumerate(hole_specs):
            wp = Vector(loc) + m_euler.to_matrix() @ Vector(hl)
            parts.append(add_sphere(f"{name}_Hole_{i}", hr, segs=8, rings=6, loc=wp, scale=(1.0, 1.0, 0.45), mat=mat_hole))
    return parts


def add_cylinder_between(name, p1, p2, radius, verts=10, mat=None, r_top=None):
    v1 = Vector(p1)
    v2 = Vector(p2)
    diff = v2 - v1
    length = diff.length
    mid = (v1 + v2) * 0.5
    quat = diff.normalized().to_track_quat("Z", "Y")
    return add_cyl(name, radius, length, verts=verts, loc=mid, rot=quat.to_euler(), mat=mat, r_top=r_top)


def apply_bake_object(obj):
    mat = obj.matrix_world.copy()
    obj.data.transform(mat)
    obj.data.update()
    obj.matrix_world = Matrix.Identity(4)


def shift_verts(obj, delta):
    dv = Vector(delta)
    for v in obj.data.vertices:
        v.co += dv
    obj.data.update()


def join_parts(parts, name, smooth=False):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    apply_bake_object(o)
    for poly in o.data.polygons:
        poly.use_smooth = smooth
    return o


def compute_shift_to_center_ground(objs, center_x=True, center_y=True, ground_z=True):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    cx = -0.5 * (min(p.x for p in pts) + max(p.x for p in pts)) if center_x else 0.0
    cy = -0.5 * (min(p.y for p in pts) + max(p.y for p in pts)) if center_y else 0.0
    gz = -min(p.z for p in pts) if ground_z else 0.0
    return Vector((cx, cy, gz))


def export_fbx(objs, filename, features_blender=None, notes=""):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]

    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        object_types={"MESH"},
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        bake_anim=False,
    )
    tris = sum(sum(max(0, len(p.vertices) - 2) for p in o.data.polygons) for o in objs)
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    bmin = [round(min(p.x for p in pts), 4), round(min(p.y for p in pts), 4), round(min(p.z for p in pts), 4)]
    bmax = [round(max(p.x for p in pts), 4), round(max(p.y for p in pts), 4), round(max(p.z for p in pts), 4)]
    size_b = [round(bmax[i] - bmin[i], 4) for i in range(3)]
    size_u = [round(size_b[0], 4), round(size_b[2], 4), round(size_b[1], 4)]

    feat_u = {}
    if features_blender:
        for k, v in features_blender.items():
            feat_u[k] = {"blender": [round(float(c), 4) for c in v], "unity": blender_to_unity(v)}

    REPORT[filename] = {
        "tris": tris,
        "objs": [
            {
                "name": o.name,
                "loc": [round(float(x), 4) for x in o.location],
                "scale": [round(float(x), 4) for x in o.scale],
            }
            for o in objs
        ],
        "bounds_blender_min": bmin,
        "bounds_blender_max": bmax,
        "size_blender": size_b,
        "size_unity": size_u,
        "features": feat_u,
        "notes": notes,
    }
    print(f"[Wave1A] Exported {filename:32s} | {tris:4d} tris | size_U={size_u} | objs={len(objs)}")


def ground_center_bake(objs, filename, center_x=True, center_y=True, ground_z=True, features=None, notes=""):
    shift = compute_shift_to_center_ground(objs, center_x=center_x, center_y=center_y, ground_z=ground_z)
    for o in objs:
        shift_verts(o, shift)
    shifted_feats = {k: (Vector(v) + shift) for k, v in (features or {}).items()}
    export_fbx(objs, filename, shifted_feats, notes)
    return shift


# ---------------------------------------------------------------------------
# 1. SM_Wall_Outlet_Socket.fbx (centered on housing X=0, Y=0, grounded Z=0)
# ---------------------------------------------------------------------------
def build_wall_outlet_socket():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_plate = make_mat("MAT_Outlet_Cream", 0xEDE5D5, roughness=0.38)
    m_plate_edge = make_mat("MAT_Outlet_Trim", 0xC9BFAA, roughness=0.52)
    m_stand = make_mat("MAT_Outlet_Box", 0x3A3F47, roughness=0.55, metallic=0.45)
    m_foot = make_mat("MAT_Outlet_Foot", 0x24282E, roughness=0.68, metallic=0.30)
    m_slot = make_mat("MAT_Outlet_Slot", 0x09080B, roughness=0.96)
    m_brass = make_mat("MAT_Outlet_Brass", 0xD9A638, roughness=0.32, metallic=0.88)
    m_conduit = make_mat("MAT_Outlet_Conduit", 0x5B626B, roughness=0.42, metallic=0.78)
    m_led = make_mat("MAT_Outlet_Led", 0xD61212, roughness=0.18, emission_hex=0xE81010, emission_strength=1.8)

    parts = []
    parts.append(add_box("FootPlinth", (1.22, 0.72, 0.10), loc=(0, 0, 0.05), mat=m_foot, bevel=0.02))
    parts.append(add_box("Housing", (1.08, 0.56, 1.18), loc=(0, 0, 0.67), mat=m_stand, bevel=0.04, segs=2))

    # Deep recessed receptacle bay facing Blender -Y (= Unity +Z)
    parts.append(add_box("RecessBack", (0.76, 0.05, 0.90), loc=(0, -0.285, 0.64), mat=m_slot))
    parts.append(add_box("PlateOuterTop", (0.90, 0.09, 0.30), loc=(0, -0.33, 1.00), mat=m_plate, bevel=0.022, segs=2))
    parts.append(add_box("PlateOuterBot", (0.90, 0.09, 0.24), loc=(0, -0.33, 0.22), mat=m_plate, bevel=0.022, segs=2))
    parts.append(add_box("PlateOuterL", (0.25, 0.09, 0.66), loc=(-0.325, -0.33, 0.62), mat=m_plate, bevel=0.015, segs=1))
    parts.append(add_box("PlateOuterR", (0.25, 0.09, 0.66), loc=(0.325, -0.33, 0.62), mat=m_plate, bevel=0.015, segs=1))
    parts.append(add_box("CenterBridge", (0.235, 0.09, 0.62), loc=(0, -0.33, 0.62), mat=m_plate))
    parts.append(add_box("SlotTopBar", (0.50, 0.09, 0.20), loc=(0, -0.33, 0.84), mat=m_plate))
    parts.append(add_box("SlotBotBar", (0.50, 0.09, 0.11), loc=(0, -0.33, 0.445), mat=m_plate))
    parts.append(add_box("GroundMaskL", (0.175, 0.09, 0.15), loc=(-0.152, -0.33, 0.37), mat=m_plate))
    parts.append(add_box("GroundMaskR", (0.175, 0.09, 0.15), loc=(0.152, -0.33, 0.37), mat=m_plate))
    parts.append(add_torus("GroundRim", 0.068, 0.016, 12, 6, loc=(0, -0.365, 0.39), rot=(math.pi / 2, 0, 0), mat=m_plate_edge))
    parts.append(add_cyl("GroundHole", 0.056, 0.06, 10, loc=(0, -0.315, 0.39), rot=(math.pi / 2, 0, 0), mat=m_slot))
    for sx in (-0.16, 0.16):
        parts.append(add_box("SlotLipL", (0.014, 0.025, 0.25), loc=(sx - 0.048, -0.368, 0.62), mat=m_plate_edge))
        parts.append(add_box("SlotLipR", (0.014, 0.025, 0.25), loc=(sx + 0.048, -0.368, 0.62), mat=m_plate_edge))
    for sz in (0.21, 1.03):
        parts.append(add_cyl("Screw", 0.042, 0.04, 8, loc=(0, -0.372, sz), rot=(math.pi / 2, 0, 0), mat=m_brass))
        parts.append(add_box("ScrewSlot", (0.065, 0.014, 0.014), loc=(0, -0.392, sz), mat=m_slot))

    # Top status LED bezel hood + rich ruby-red indicator lens
    parts.append(add_cyl("LedHood", 0.145, 0.10, 14, loc=(0, -0.18, 1.29), mat=m_foot, bevel=0.012))
    parts.append(add_cyl("LedBezel", 0.112, 0.14, 14, loc=(0, -0.18, 1.32), mat=m_brass))
    parts.append(add_sphere("LedLens", 0.088, 12, 8, loc=(0, -0.18, 1.39), scale=(1, 1, 0.72), mat=m_led))

    # Rear conduit pipe dropping into floor (+Y_B = -Z_U)
    parts.append(add_cyl("RearConduit", 0.095, 0.88, 12, loc=(0, 0.34, 0.44), mat=m_conduit))
    parts.append(add_cyl("ConduitElbow", 0.12, 0.20, 12, loc=(0, 0.29, 0.88), rot=(math.pi / 2, 0, 0), mat=m_foot))
    parts.append(add_cyl("FloorFlange", 0.17, 0.06, 12, loc=(0, 0.34, 0.03), mat=m_foot))

    obj = join_parts(parts, "SM_Wall_Outlet_Socket")
    features = {
        "OutletFrontFace": (0.0, -0.375, 0.62),
        "SlotCenter": (0.0, -0.34, 0.62),
        "SlotLeft": (-0.16, -0.34, 0.62),
        "SlotRight": (0.16, -0.34, 0.62),
        "GroundHole": (0.0, -0.34, 0.39),
        "LedBezelCenter": (0.0, -0.18, 1.39),
    }
    ground_center_bake(
        [obj], "SM_Wall_Outlet_Socket.fbx",
        center_x=True, center_y=False, ground_z=True, features=features,
        notes="Centered on main steel housing (0,0). Cream faceplate & recessed prong slots face Blender -Y (= Unity +Z). Rotate 180 deg Y in Unity to face -Z toward player.",
    )


# ---------------------------------------------------------------------------
# 2. SM_Power_Plug.fbx
# ---------------------------------------------------------------------------
def build_power_plug():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_yellow = make_mat("MAT_Plug_Rubber", 0xF2AE00, roughness=0.42)
    m_dark = make_mat("MAT_Plug_Boot", 0x1E2026, roughness=0.72)
    m_metal = make_mat("MAT_Plug_Prong", 0xCFD6DD, roughness=0.20, metallic=0.95)
    m_hole = make_mat("MAT_Plug_Hole", 0x141518, roughness=0.9)

    parts = []
    parts.append(add_box("Body", (0.54, 0.42, 0.30), loc=(0, 0.04, 0.15), mat=m_yellow, bevel=0.05, segs=2))
    parts.append(add_box("FaceCollar", (0.50, 0.06, 0.27), loc=(0, -0.18, 0.15), mat=m_dark, bevel=0.015))
    for sy in (-0.06, 0.04, 0.14):
        parts.append(add_box("Rib", (0.58, 0.045, 0.24), loc=(0, sy, 0.15), mat=m_dark, bevel=0.012))
    parts.append(add_cyl("BootBase", 0.11, 0.12, 12, loc=(0, 0.30, 0.15), rot=(math.pi / 2, 0, 0), mat=m_dark))
    parts.append(add_cyl("BootCone", 0.095, 0.22, 10, loc=(0, 0.45, 0.15), rot=(math.pi / 2, 0, 0), r_top=0.062, mat=m_dark))
    for sx in (-0.16, 0.16):
        parts.append(add_box("Prong", (0.048, 0.28, 0.17), loc=(sx, -0.34, 0.15), mat=m_metal, bevel=0.008))
        parts.append(add_cyl("ProngHole", 0.022, 0.054, 8, loc=(sx, -0.41, 0.15), rot=(0, math.pi / 2, 0), mat=m_hole))

    obj = join_parts(parts, "SM_Power_Plug")
    features = {
        "ProngTip": (0.0, -0.48, 0.15),
        "FaceCollarFront": (0.0, -0.21, 0.15),
        "BootTip": (0.0, 0.56, 0.15),
        "CenterGrip": (0.0, 0.04, 0.15),
    }
    ground_center_bake(
        [obj], "SM_Power_Plug.fbx",
        center_x=True, center_y=True, ground_z=True, features=features,
        notes="Prongs face Blender -Y (= Unity +Z) matching Pip forward; boot faces Blender +Y (= Unity -Z) for trailing cord. Spacing ±0.16m matches SM_Wall_Outlet_Socket.",
    )


# ---------------------------------------------------------------------------
# 3. SM_Book_Rope_Retainer.fbx (NEW chunky chewable 3-state rope strap!)
# ---------------------------------------------------------------------------
def _build_retainer_state(state_idx):
    m_wood = make_mat("MAT_Ret_Oak", 0x734924, roughness=0.80)
    m_iron = make_mat("MAT_Ret_Iron", 0x3A3F47, roughness=0.40, metallic=0.86)
    m_brass = make_mat("MAT_Ret_Brass", 0xD9A638, roughness=0.30, metallic=0.88)
    m_rope = make_mat("MAT_Ret_Rope", 0xD1AA6B, roughness=0.90)
    m_chew = make_mat("MAT_Ret_ChewBand", 0xF5B700, roughness=0.55, emission_hex=0xE89B00, emission_strength=0.45)

    parts = []
    # Chunky oak deck cleat/wedge + iron ring (anchored flush on DeckStart, zero shift across chew states!)
    parts.append(add_box("PegBase", (0.62, 0.44, 0.12), loc=(0, -0.42, 0.06), mat=m_wood, bevel=0.02))
    parts.append(add_cyl("PegPost", 0.115, 0.40, 10, loc=(0, -0.42, 0.28), rot=(-0.32, 0, 0), mat=m_wood, bevel=0.018))
    parts.append(add_cyl("PegCap", 0.13, 0.06, 10, loc=(0, -0.48, 0.46), rot=(-0.32, 0, 0), mat=m_iron))
    parts.append(add_torus("PegRing", 0.11, 0.032, 12, 6, loc=(0, -0.34, 0.31), rot=(0, math.pi / 2, 0), mat=m_iron))
    # Heavy book-side steel strap plate + brass eyelet hook flush against standing book face (+Y_B = -Z_U)
    parts.append(add_box("BookBracket", (0.48, 0.09, 0.28), loc=(0, 0.43, 0.98), mat=m_iron, bevel=0.016))
    for bx in (-0.16, 0.16):
        parts.append(add_cyl("Bolt", 0.032, 0.04, 6, loc=(bx, 0.38, 0.98), rot=(math.pi / 2, 0, 0), mat=m_brass))
    parts.append(add_torus("BookRing", 0.105, 0.030, 12, 6, loc=(0, 0.34, 0.98), rot=(0, math.pi / 2, 0), mat=m_brass))

    p_lo = Vector((0, -0.34, 0.31))
    p_hi = Vector((0, 0.34, 0.98))

    if state_idx == 0:
        # Chunky dual-strand braided hemp rope + bold glowing amber chewable center band!
        for off_x in (-0.040, 0.040):
            for s in range(7):
                t0, t1 = s / 7.0, (s + 1) / 7.0
                ang0, ang1 = t0 * math.pi * 4.5, t1 * math.pi * 4.5
                a = p_lo.lerp(p_hi, t0) + Vector((off_x * math.cos(ang0), 0, off_x * 0.65 * math.sin(ang0)))
                b = p_lo.lerp(p_hi, t1) + Vector((off_x * math.cos(ang1), 0, off_x * 0.65 * math.sin(ang1)))
                parts.append(add_cylinder_between(f"Strand_{s}", a, b, 0.048, verts=7, mat=m_rope))
        mid = p_lo.lerp(p_hi, 0.47)
        quat = (p_hi - p_lo).normalized().to_track_quat("Z", "Y")
        parts.append(add_cyl("ChewCollar", 0.095, 0.25, 10, loc=mid, rot=quat.to_euler(), mat=m_chew))
        parts.append(add_sphere("KnotLo", 0.095, 8, 6, loc=p_lo + Vector((0, 0.05, 0.05)), mat=m_rope))
        parts.append(add_sphere("KnotHi", 0.095, 8, 6, loc=p_hi + Vector((0, -0.05, -0.05)), mat=m_rope))
    elif state_idx == 1:
        p_mid_l = p_lo.lerp(p_hi, 0.36)
        p_mid_h = p_lo.lerp(p_hi, 0.64)
        parts.append(add_cylinder_between("SegLo", p_lo, p_mid_l, 0.062, verts=8, mat=m_rope))
        parts.append(add_cylinder_between("SegHi", p_mid_h, p_hi, 0.062, verts=8, mat=m_rope))
        parts.append(add_cylinder_between("CoreThread", p_mid_l, p_mid_h, 0.022, verts=6, mat=m_chew))
        for k, ang in enumerate((-0.8, -0.3, 0.3, 0.8)):
            parts.append(add_cylinder_between(f"FrayL_{k}", p_mid_l, p_mid_l + Vector((math.sin(ang) * 0.17, -0.07, 0.09 + 0.04 * (k % 2))), 0.018, verts=5, mat=m_rope))
            parts.append(add_cylinder_between(f"FrayH_{k}", p_mid_h, p_mid_h + Vector((math.sin(ang) * 0.17, 0.07, -0.09)), 0.018, verts=5, mat=m_rope))
    else:
        parts.append(add_cylinder_between("TailLo", p_lo, Vector((0.08, -0.06, 0.06)), 0.054, verts=7, mat=m_rope))
        parts.append(add_cylinder_between("TailEnd", Vector((0.08, -0.06, 0.06)), Vector((-0.10, 0.18, 0.05)), 0.042, verts=6, mat=m_rope))
        parts.append(add_cylinder_between("StubHi", p_hi, Vector((0.0, 0.31, 0.62)), 0.052, verts=7, mat=m_rope))
        parts.append(add_sphere("FrayTip", 0.060, 7, 5, loc=(0.0, 0.31, 0.61), mat=m_rope))

    return join_parts(parts, f"State_{[100, 50, 0][state_idx]}")


def build_book_rope_retainer():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s100 = _build_retainer_state(0)
    s50 = _build_retainer_state(1)
    s0 = _build_retainer_state(2)
    shift = compute_shift_to_center_ground([s100], center_x=True, center_y=True, ground_z=True)
    for o in (s100, s50, s0):
        shift_verts(o, shift)
    features = {
        "PegCenter": Vector((0, -0.42, 0.06)) + shift,
        "BookRingAnchor": Vector((0, 0.34, 0.98)) + shift,
        "ChewMiddle": Vector((0, 0.0, 0.64)) + shift,
    }
    export_fbx(
        [s100, s50, s0], "SM_Book_Rope_Retainer.fbx", features,
        notes="3 chew states (State_100/50/0) sharing exact chunky oak floor cleat & bolted book ring. Upper ring faces Blender +Y (= Unity -Z) toward standing book.",
    )


# ---------------------------------------------------------------------------
# 4. SM_Bottle_Stand.fbx (NEW rear cantilever holder with bottle cap clearance!)
# ---------------------------------------------------------------------------
def build_bottle_stand():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_wood = make_mat("MAT_Stand_Oak", 0x6E4826, roughness=0.80)
    m_wood_d = make_mat("MAT_Stand_DarkOak", 0x452B15, roughness=0.86)
    m_steel = make_mat("MAT_Stand_Steel", 0x4A515B, roughness=0.38, metallic=0.82)
    m_brass = make_mat("MAT_Stand_Brass", 0xD9A638, roughness=0.30, metallic=0.88)

    parts = []
    # Wide weighted oak base behind bottle swing plane (y_B = -0.82 -> Unity z = +0.82)
    parts.append(add_box("BasePlank", (2.16, 0.64, 0.14), loc=(0, -0.82, 0.07), mat=m_wood, bevel=0.025, segs=2))
    for sx in (-0.98, 0.98):
        parts.append(add_box("FootBar", (0.18, 0.88, 0.08), loc=(sx, -0.70, 0.04), mat=m_wood_d, bevel=0.015))
    # Twin vertical steel gantry uprights raised so bottle top (y=2.02) clears arm cleanly!
    for sx in (-0.86, 0.86):
        parts.append(add_cyl("Flange", 0.125, 0.07, 10, loc=(sx, -0.82, 0.17), mat=m_steel))
        parts.append(add_cyl("Post", 0.072, 2.34, 10, loc=(sx, -0.82, 1.32), mat=m_steel))
        parts.append(add_sphere("PostCap", 0.088, 10, 6, loc=(sx, -0.82, 2.50), mat=m_brass))
        parts.append(add_cylinder_between(f"Brace_{sx}", (sx, -0.82, 0.94), (sx, -0.44, 0.12), 0.044, verts=8, mat=m_steel))
    parts.append(add_cyl("CrossBar", 0.072, 1.88, 10, loc=(0, -0.82, 2.40), rot=(0, math.pi / 2, 0), mat=m_steel))
    # Horizontal forward cantilever arm reaching cleanly out OVER bottle pivot (z=2.36)
    parts.append(add_cyl("CantileverArm", 0.074, 0.92, 10, loc=(0, -0.39, 2.38), rot=(math.pi / 2, 0, 0), mat=m_steel))
    parts.append(add_cylinder_between("ArmGusset", (0, -0.82, 1.92), (0, -0.26, 2.37), 0.045, verts=8, mat=m_steel))
    # Brass collar + short drop stem + horizontal swing eyelet right ABOVE bottle top (z=2.05) so bottle never clips!
    parts.append(add_cyl("ArmCollar", 0.11, 0.16, 10, loc=(0, 0.0, 2.36), mat=m_brass))
    parts.append(add_cyl("HookStem", 0.044, 0.24, 8, loc=(0, 0.0, 2.22), mat=m_brass))
    parts.append(add_torus("SwingEyelet", 0.095, 0.028, 12, 6, loc=(0, 0.0, 2.05), rot=(math.pi / 2, 0, 0), mat=m_brass))

    obj = join_parts(parts, "SM_Bottle_Stand")
    features = {
        "BottleSwingPivot": (0.0, 0.0, 1.95),
        "SwingEyeletCenter": (0.0, 0.0, 2.05),
        "BaseCenter": (0.0, -0.82, 0.0),
    }
    ground_center_bake(
        [obj], "SM_Bottle_Stand.fbx",
        center_x=True, center_y=False, ground_z=True, features=features,
        notes="Origin sits directly below BottleSwingPivot (0,0,0 -> pivot at (0,1.95,0), brass eyelet ring at (0,2.05,0) clearing SM_WaterBottle top at y=2.02!). Rear gantry sits at Blender -Y (= Unity +Z = +0.82m).",
    )


# ---------------------------------------------------------------------------
# 5. SM_Glue_Trap_Board.fbx (Classic mouse glue tray + bold wavy amber pad!)
# ---------------------------------------------------------------------------
def build_glue_trap_board():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_card = make_mat("MAT_Glue_Tray", 0xF0E6CE, roughness=0.80)
    m_kraft = make_mat("MAT_Glue_Kraft", 0xC69F6D, roughness=0.88)
    m_rim = make_mat("MAT_Glue_RimRed", 0xC13328, roughness=0.56)
    m_glue = make_mat(
        "MAT_Glue_Amber", 0xE69E14, roughness=0.05, metallic=0.02,
        albedo_tex=os.path.join(TEX_DIR, "TEX_Glue_Amber.png"),
        normal_tex=os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png"),
        normal_strength=1.4,
    )
    m_crumb = make_mat("MAT_Glue_Crumb", 0x5C3E22, roughness=0.86)
    m_seed = make_mat("MAT_Glue_Seed", 0x24201C, roughness=0.72)

    parts = []
    # Cream cardboard tray base + folded kraft under-lip
    parts.append(add_box("TrayFloor", (2.10, 1.90, 0.048), loc=(0, 0, 0.024), mat=m_card, bevel=0.014))
    parts.append(add_box("TrayUnder", (2.14, 1.94, 0.018), loc=(0, 0, 0.009), mat=m_kraft, bevel=0.006))
    # Clean raised classic red-trimmed cardboard tray rim (no busy zebra stripes!)
    parts.append(add_box("RimN", (2.12, 0.11, 0.105), loc=(0, 0.905, 0.0525), mat=m_card, bevel=0.018))
    parts.append(add_box("RimS", (2.12, 0.11, 0.105), loc=(0, -0.905, 0.0525), mat=m_card, bevel=0.018))
    parts.append(add_box("RimE", (0.11, 1.72, 0.105), loc=(1.005, 0, 0.0525), mat=m_card, bevel=0.018))
    parts.append(add_box("RimW", (0.11, 1.72, 0.105), loc=(-1.005, 0, 0.0525), mat=m_card, bevel=0.018))
    # Thin subtle red warning stripe on top bevel of rim
    parts.append(add_box("TopStripeN", (2.06, 0.065, 0.018), loc=(0, 0.905, 0.105), mat=m_rim, bevel=0.004))
    parts.append(add_box("TopStripeS", (2.06, 0.065, 0.018), loc=(0, -0.905, 0.105), mat=m_rim, bevel=0.004))
    parts.append(add_box("TopStripeE", (0.065, 1.74, 0.018), loc=(1.005, 0, 0.105), mat=m_rim, bevel=0.004))
    parts.append(add_box("TopStripeW", (0.065, 1.74, 0.018), loc=(-1.005, 0, 0.105), mat=m_rim, bevel=0.004))

    # Bold wavy subdivided sticky amber adhesive pad with raised viscous meniscus & planar [0,1] UVs!
    nx, ny = 18, 16
    w_pad, d_pad = 1.90, 1.70
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    grid = []
    for iy in range(ny + 1):
        row = []
        v_coord = iy / ny
        py = (v_coord - 0.5) * d_pad
        for ix in range(nx + 1):
            u_coord = ix / nx
            px = (u_coord - 0.5) * w_pad
            edge_x = min(u_coord, 1.0 - u_coord) * 2.0
            edge_y = min(v_coord, 1.0 - v_coord) * 2.0
            e_dist = min(edge_x, edge_y)
            edge_lift = min(1.0, e_dist * 4.5)
            meniscus = 0.018 * math.exp(-((e_dist - 0.12) / 0.10) ** 2)
            wave = (
                0.019 * math.sin(px * 4.6) * math.cos(py * 4.1)
                + 0.012 * math.sin((px * 1.4 - py * 1.1) * 6.5)
                + 0.008 * math.cos(px * 9.0 + py * 5.0)
            )
            pz = 0.045 + (0.036 + wave + meniscus) * edge_lift
            row.append(bm.verts.new((px, py, pz)))
        grid.append(row)
    for iy in range(ny):
        for ix in range(nx):
            f = bm.faces.new((grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]))
            uvs = [
                (ix / nx, iy / ny),
                ((ix + 1) / nx, iy / ny),
                ((ix + 1) / nx, (iy + 1) / ny),
                (ix / nx, (iy + 1) / ny),
            ]
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("GluePad")
    bm.to_mesh(mesh)
    bm.free()
    glue_obj = bpy.data.objects.new("GluePad", mesh)
    bpy.context.collection.objects.link(glue_obj)
    assign_mat(glue_obj, m_glue)
    parts.append(glue_obj)

    # Trapped bait crumbs + tiny stuck sunflower seed!
    for cx, cy, cr in [(-0.46, 0.30, 0.042), (0.38, -0.34, 0.036), (0.14, 0.44, 0.030)]:
        parts.append(add_sphere("Crumb", cr, 6, 5, loc=(cx, cy, 0.095), scale=(1.2, 0.85, 0.6), mat=m_crumb))
    parts.append(add_sphere("Seed", 0.055, 8, 6, loc=(-0.18, -0.40, 0.098), rot=(0, 0, 0.6), scale=(1.6, 0.72, 0.42), mat=m_seed))

    obj = join_parts(parts, "SM_Glue_Trap_Board")
    glue_mat_idx = list(obj.data.materials).index(m_glue)
    for poly in obj.data.polygons:
        poly.use_smooth = (poly.material_index == glue_mat_idx)
    ground_center_bake(
        [obj], "SM_Glue_Trap_Board.fbx",
        features={"GlueCenter": (0.0, 0.0, 0.082)},
        notes="Classic cream/red cardboard glue tray with bold wavy amber adhesive pad (MAT_Glue_Amber has planar 0..1 UVs for TEX_Glue_Amber + normal map).",
    )


# ---------------------------------------------------------------------------
# 6. SM_Vacuum_Hose.fbx (Crisper floor nozzle hood + leaner Android hose!)
# ---------------------------------------------------------------------------
def build_vacuum_hose():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_hose = make_mat("MAT_Vac_Hose", 0x353A42, roughness=0.62)
    m_rib = make_mat("MAT_Vac_Rib", 0x1B1E24, roughness=0.78)
    m_hood = make_mat("MAT_Vac_HoodRed", 0xCE2828, roughness=0.32, metallic=0.14)
    m_nozzle = make_mat("MAT_Vac_Nozzle", 0x5A616E, roughness=0.40, metallic=0.55)
    m_cavity = make_mat("MAT_Vac_DarkCavity", 0x0B0A0E, roughness=0.96)
    m_roller = make_mat("MAT_Vac_Brush", 0xF2AE1A, roughness=0.60)
    m_chrome = make_mat("MAT_Vac_Chrome", 0xC4CBD4, roughness=0.22, metallic=0.92)

    parts = []
    parts.append(add_cyl("CanisterBase", 0.34, 0.30, 12, loc=(0, 1.05, 0.30), rot=(math.pi / 2, 0, 0), mat=m_nozzle, bevel=0.02))
    parts.append(add_cyl("RearClamp", 0.27, 0.12, 12, loc=(0, 0.88, 0.30), rot=(math.pi / 2, 0, 0), mat=m_chrome))

    n_seg = 10
    pts = []
    for i in range(n_seg + 1):
        t = i / n_seg
        py = 0.90 - t * 1.22
        pz = 0.30 + 0.56 * math.sin(t * math.pi)
        pts.append(Vector((0.0, py, pz)))
    for i in range(n_seg):
        parts.append(add_cylinder_between(f"HoseCore_{i}", pts[i], pts[i + 1], 0.185, verts=9, mat=m_hose))
        mid = pts[i].lerp(pts[i + 1], 0.5)
        quat = (pts[i + 1] - pts[i]).normalized().to_track_quat("Z", "Y")
        parts.append(add_torus(f"Rib_{i}", 0.196, 0.036, 9, 5, loc=mid, rot=quat.to_euler(), mat=m_rib))

    parts.append(add_cyl("NeckClamp", 0.23, 0.14, 10, loc=(0, -0.36, 0.30), rot=(0.45 + math.pi / 2, 0, 0), mat=m_chrome))
    parts.append(add_box("NeckHousing", (0.52, 0.42, 0.36), loc=(0, -0.50, 0.25), mat=m_nozzle, bevel=0.04, segs=2))

    # Wide unmistakable flared floor nozzle hood facing Blender -Y (= Unity +Z)
    parts.append(add_box("HoodTop", (1.28, 0.60, 0.23), loc=(0, -0.79, 0.31), mat=m_hood, bevel=0.045, segs=2))
    parts.append(add_box("HoodSideL", (0.14, 0.58, 0.36), loc=(-0.58, -0.79, 0.18), mat=m_hood, bevel=0.025))
    parts.append(add_box("HoodSideR", (0.14, 0.58, 0.36), loc=(0.58, -0.79, 0.18), mat=m_hood, bevel=0.025))
    parts.append(add_box("HoodBack", (1.20, 0.12, 0.34), loc=(0, -0.52, 0.17), mat=m_nozzle, bevel=0.02))
    parts.append(add_box("HoodLipBot", (1.24, 0.22, 0.07), loc=(0, -0.97, 0.035), mat=m_nozzle, bevel=0.012))
    parts.append(add_box("IntakeCavity", (1.02, 0.24, 0.24), loc=(0, -0.91, 0.18), mat=m_cavity))
    parts.append(add_cyl("BrushBar", 0.058, 0.98, 9, loc=(0, -0.95, 0.12), rot=(0, math.pi / 2, 0), mat=m_roller))
    parts.append(add_box("FrontAccent", (1.16, 0.085, 0.055), loc=(0, -1.05, 0.32), mat=m_chrome, bevel=0.01))
    # Top intake direction vents
    for vx in (-0.34, 0.0, 0.34):
        parts.append(add_box("TopVent", (0.20, 0.14, 0.025), loc=(vx, -0.74, 0.42), mat=m_cavity))
    for sx in (-0.68, 0.68):
        parts.append(add_cyl("Wheel", 0.115, 0.09, 10, loc=(sx, -0.62, 0.115), rot=(0, math.pi / 2, 0), mat=m_rib))
        parts.append(add_cyl("Hub", 0.052, 0.105, 8, loc=(sx, -0.62, 0.115), rot=(0, math.pi / 2, 0), mat=m_chrome))

    obj = join_parts(parts, "SM_Vacuum_Hose")
    features = {
        "NozzleMouthCenter": (0.0, -1.03, 0.18),
        "CanisterEnd": (0.0, 1.20, 0.30),
    }
    ground_center_bake(
        [obj], "SM_Vacuum_Hose.fbx", features=features,
        notes="Flared nozzle hood & intake mouth face Blender -Y (= Unity +Z). Rotate -90 deg Y in Unity to aim intake straight along +X suction lane.",
    )


# ---------------------------------------------------------------------------
# 7. SM_Hair_Dryer_Vent.fbx (STRICTLY centered on grate (0,0), open collar!)
# ---------------------------------------------------------------------------
def build_hair_dryer_vent():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_cast = make_mat("MAT_Vent_CastIron", 0x32363E, roughness=0.46, metallic=0.78)
    m_slat = make_mat("MAT_Vent_Steel", 0x7A828E, roughness=0.34, metallic=0.88)
    m_cavity = make_mat("MAT_Vent_Cavity", 0x180906, roughness=0.95)
    m_coil = make_mat("MAT_Vent_Coil", 0xD92B00, roughness=0.22, emission_hex=0xFF3300, emission_strength=2.9)
    m_collar = make_mat("MAT_Vent_Collar", 0xB8462C, roughness=0.42, metallic=0.55)

    parts = []
    parts.append(add_box("FrameN", (1.68, 0.20, 0.28), loc=(0, 0.74, 0.14), mat=m_cast, bevel=0.03))
    parts.append(add_box("FrameS", (1.68, 0.20, 0.28), loc=(0, -0.74, 0.14), mat=m_cast, bevel=0.03))
    parts.append(add_box("FrameE", (0.20, 1.28, 0.28), loc=(0.74, 0, 0.14), mat=m_cast, bevel=0.03))
    parts.append(add_box("FrameW", (0.20, 1.28, 0.28), loc=(-0.74, 0, 0.14), mat=m_cast, bevel=0.03))
    parts.append(add_box("Cavity", (1.36, 1.36, 0.05), loc=(0, 0, 0.025), mat=m_cavity))
    for sx in (-0.72, 0.72):
        for sy in (-0.72, 0.72):
            parts.append(add_cyl("Bolt", 0.068, 0.075, 6, loc=(sx, sy, 0.295), mat=m_slat))
    # Hot zig-zag coils clearly glowing through wide angled steel louvers
    ys = (-0.45, -0.15, 0.15, 0.45)
    for i, sy in enumerate(ys):
        parts.append(add_cyl(f"CoilBar_{i}", 0.068, 1.14, 8, loc=(0, sy, 0.135), rot=(0, math.pi / 2, 0), mat=m_coil))
        if i < len(ys) - 1:
            ex = 0.56 if i % 2 == 0 else -0.56
            parts.append(add_cyl(f"CoilElbow_{i}", 0.068, 0.30, 8, loc=(ex, 0.5 * (sy + ys[i + 1]), 0.135), rot=(math.pi / 2, 0, 0), mat=m_coil))
    for i in range(5):
        sy = -0.48 + i * 0.24
        parts.append(add_box(f"Louver_{i}", (1.32, 0.075, 0.036), loc=(0, sy, 0.255), rot=(0.56, 0, 0), mat=m_slat, bevel=0.008))
    # Side duct collar on Blender +X (= Unity -X) with DARK OPEN DUCT BORE!
    parts.append(add_cyl("SideCollar", 0.19, 0.28, 12, loc=(0.90, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_collar, bevel=0.018))
    parts.append(add_torus("CollarLip", 0.19, 0.025, 12, 6, loc=(1.04, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_cast))
    parts.append(add_cyl("CollarHole", 0.145, 0.04, 12, loc=(1.03, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_cavity))

    obj = join_parts(parts, "SM_Hair_Dryer_Vent")
    features = {
        "GrateCenter": (0.0, 0.0, 0.26),
        "CableCollar": (1.04, 0.0, 0.16),
    }
    ground_center_bake(
        [obj], "SM_Hair_Dryer_Vent.fbx",
        center_x=False, center_y=False, ground_z=True, features=features,
        notes="Centered strictly on grate frame (0,0) so updraft particles align dead-center! Open side collar points Blender +X (= Unity -X) toward switch cable.",
    )


# ---------------------------------------------------------------------------
# 8. SM_Roomba_Bot.fbx (STRICTLY centered on chassis (0,0), bold red visor/eyes!)
# ---------------------------------------------------------------------------
def build_roomba_bot():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_body = make_mat("MAT_Roomba_Body", 0x1D2027, roughness=0.34, metallic=0.36)
    m_top = make_mat("MAT_Roomba_Top", 0x38404D, roughness=0.24, metallic=0.60)
    m_red = make_mat("MAT_Roomba_Danger", 0xE61414, roughness=0.18, emission_hex=0xFF1414, emission_strength=2.2)
    m_amber = make_mat("MAT_Roomba_Ring", 0xF58A00, roughness=0.24, emission_hex=0xFF8C00, emission_strength=1.9)
    m_brush = make_mat("MAT_Roomba_Brush", 0xD92B3A, roughness=0.68)
    m_rubber = make_mat("MAT_Roomba_Rubber", 0x121418, roughness=0.88)
    m_brass = make_mat("MAT_Roomba_Contact", 0xD9A638, roughness=0.30, metallic=0.90)

    parts = []
    parts.append(add_cyl("Chassis", 0.64, 0.20, 22, loc=(0, 0, 0.125), mat=m_body, bevel=0.032))
    for sx in (-0.42, 0.42):
        parts.append(add_cyl("Wheel", 0.085, 0.09, 10, loc=(sx, 0.06, 0.085), rot=(0, math.pi / 2, 0), mat=m_rubber))
    parts.append(add_cyl("TopCap", 0.50, 0.05, 20, loc=(0, 0, 0.245), mat=m_top, bevel=0.014))
    parts.append(add_cyl("LidarRing", 0.21, 0.04, 16, loc=(0, 0.06, 0.285), mat=m_amber))
    parts.append(add_cyl("LidarDome", 0.17, 0.11, 16, loc=(0, 0.06, 0.345), mat=m_body, bevel=0.02))
    parts.append(add_box("LidarWindow", (0.17, 0.08, 0.052), loc=(0, -0.145, 0.345), mat=m_red))

    # Bold curved glowing crimson bumper visor facing Blender -Y (= Unity +Z)
    for i in range(5):
        ang = -0.74 + i * 0.37
        bx = math.sin(ang) * 0.655
        by = -math.cos(ang) * 0.655
        parts.append(add_box(f"Visor_{i}", (0.29, 0.085, 0.095), loc=(bx, by, 0.135), rot=(0, 0, ang), mat=m_red, bevel=0.014))
    # Prominent angry glowing red eyes + bold black slanted brows clearly visible from elevated 3/4 view!
    parts.append(add_box("FaceMask", (0.58, 0.10, 0.12), loc=(0, -0.49, 0.26), mat=m_body, bevel=0.018))
    for sx in (-0.17, 0.17):
        parts.append(add_sphere("Eye", 0.078, 10, 6, loc=(sx, -0.555, 0.285), rot=(-0.38, 0, 0), scale=(1.2, 0.72, 0.88), mat=m_red))
        tilt = -0.34 if sx > 0 else 0.34
        parts.append(add_box("Brow", (0.20, 0.065, 0.036), loc=(sx, -0.575, 0.348), rot=(-0.25, tilt, 0), mat=m_rubber))
    # Rear charge contacts (+Y_B = -Z_U)
    for sx in (-0.16, 0.16):
        parts.append(add_box("ChargePad", (0.10, 0.05, 0.04), loc=(sx, 0.62, 0.12), mat=m_brass))
    # Sweeping 3-arm side brush tucked snugly under front-right bumper
    hub_x, hub_y = -0.44, -0.36
    parts.append(add_cyl("BrushHub", 0.072, 0.055, 8, loc=(hub_x, hub_y, 0.045), mat=m_rubber))
    for k in range(3):
        ang = k * (2 * math.pi / 3) + 0.45
        parts.append(add_box(f"Brush_{k}", (0.046, 0.34, 0.030), loc=(hub_x + math.sin(ang) * 0.15, hub_y - math.cos(ang) * 0.15, 0.032), rot=(0, 0, ang), mat=m_brush))

    obj = join_parts(parts, "SM_Roomba_Bot")
    features = {
        "RoombaFrontVisor": (0.0, -0.698, 0.135),
        "SweeperHub": (hub_x, hub_y, 0.045),
    }
    ground_center_bake(
        [obj], "SM_Roomba_Bot.fbx",
        center_x=False, center_y=False, ground_z=True, features=features,
        notes="Centered strictly on circular chassis (0,0) so patrol rotation never wobbles! Front crimson visor & angry eyes face Blender -Y (= Unity +Z) matching RoombaHazard.cs.",
    )


# ---------------------------------------------------------------------------
# 9. SM_MouseTrap_Snap.fbx (Cheese at -Y_B=+Z_U; SnapBar cocked +Y_B=-Z_U!)
#    So Unity's MouseTrapHazard.cs +165 deg X rotation slams UP & OVER onto cheese!
# ---------------------------------------------------------------------------
def build_mouse_trap():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_wood = make_mat("MAT_Trap_Oak", 0x6E4624, roughness=0.80)
    m_wood_dark = make_mat("MAT_Trap_OakDark", 0x422813, roughness=0.88)
    m_iron = make_mat("MAT_Trap_Iron", 0x2F343C, roughness=0.40, metallic=0.86)
    m_copper = make_mat("MAT_Trap_Copper", 0xC46E36, roughness=0.32, metallic=0.90)
    m_brass = make_mat("MAT_Trap_Brass", 0xD9A638, roughness=0.34, metallic=0.84)
    m_cheese = make_mat("MAT_Trap_Cheese", 0xF5C436, roughness=0.60)
    m_hole = make_mat("MAT_Trap_CheeseHole", 0xC78A18, roughness=0.72)

    base_parts = []
    base_parts.append(add_box("Base", (1.66, 2.36, 0.22), loc=(0, 0, 0.11), mat=m_wood, bevel=0.04, segs=2))
    # Rear bumper trim under cocked SnapBar (+Y_B = -Z_U)
    base_parts.append(add_box("BackTrim", (1.60, 0.18, 0.045), loc=(0, 1.04, 0.235), mat=m_wood_dark, bevel=0.012))
    for sx in (-0.68, 0.68):
        for sy in (-0.98, 0.98):
            base_parts.append(add_cyl("Nail", 0.055, 0.05, 8, loc=(sx, sy, 0.235), mat=m_iron))
    # Axle rod + sleek twin copper coil springs right at y=0, z=0.31
    base_parts.append(add_cyl("AxleRod", 0.032, 1.50, 8, loc=(0, 0.0, 0.31), rot=(0, math.pi / 2, 0), mat=m_iron))
    for sx in (-0.42, 0.42):
        for c_i in range(4):
            off = -0.095 + c_i * 0.063
            base_parts.append(add_torus("SpringCoil", 0.105, 0.030, 12, 6, loc=(sx + off, 0.0, 0.31), rot=(0, math.pi / 2, 0), mat=m_copper))
        base_parts.append(add_box("Staple", (0.32, 0.10, 0.12), loc=(sx, 0.0, 0.255), mat=m_iron, bevel=0.012))
    # Brass bait pedal & chunky triangular Swiss cheese wedge on FRONT (-Y_B = +Z_U), sloped Swiss-hole face facing player!
    base_parts.append(add_box("Pedal", (0.70, 0.60, 0.065), loc=(0, -0.68, 0.25), mat=m_brass, bevel=0.015))
    base_parts.extend(add_wedge_cheese("Cheese", (0.48, 0.38, 0.26), loc=(0, -0.70, 0.41), rot=(0.0, 0.0, 0.22), mat=m_cheese, mat_hole=m_hole))
    # Anchored brass rear hold-down staple + catch latch arm curving cleanly behind cheese
    base_parts.append(add_box("RearStaple", (0.14, 0.08, 0.18), loc=(0, 1.06, 0.31), mat=m_brass, bevel=0.01))
    base_parts.append(add_box("PedalLatch", (0.10, 0.06, 0.14), loc=(0, -0.36, 0.31), mat=m_brass, bevel=0.01))
    base_parts.append(add_cylinder_between("CatchRod", (0, 1.06, 0.38), (0, -0.36, 0.37), 0.025, verts=8, mat=m_iron))

    base_obj = join_parts(base_parts, "MouseTrap_Base")
    shift = compute_shift_to_center_ground([base_obj], center_x=True, center_y=True, ground_z=True)
    shift_verts(base_obj, shift)

    # Hinged Snap U-Bar cocked toward +Y_B (= -Z_U) around local origin (0,0,0) at axle z=0.31!
    bar_parts = []
    for sx in (-0.71, 0.71):
        bar_parts.append(add_cyl("Arm", 0.048, 0.96, 8, loc=(sx, 0.48, 0.0), rot=(math.pi / 2, 0, 0), mat=m_iron))
        bar_parts.append(add_sphere("Corner", 0.056, 8, 6, loc=(sx, 0.96, 0.0), mat=m_iron))
    bar_parts.append(add_cyl("CrossBar", 0.054, 1.44, 8, loc=(0, 0.96, 0.0), rot=(0, math.pi / 2, 0), mat=m_iron))
    bar_obj = join_parts(bar_parts, "MouseTrap_SnapBar")
    axle_pos = Vector((0.0, 0.0, 0.31)) + shift
    bar_obj.location = axle_pos

    features = {
        "SnapBarAxlePivot": axle_pos,
        "SnapBarCrossCenterArmed": axle_pos + Vector((0.0, 0.96, 0.0)),
        "CheeseBaitCenter": Vector((0.0, -0.70, 0.41)) + shift,
    }
    export_fbx(
        [base_obj, bar_obj], "SM_MouseTrap_Snap.fbx", features,
        notes="Cheese bait faces Blender -Y (= Unity +Z); SnapBar cocked toward Blender +Y (= Unity -Z) with axle pivot at Unity (0,0.31,0). In Unity, R_x(+165 deg)*(0,0,-1) = (0,+0.26,+0.97) slams bar UP OVER the springs onto cheese!",
    )


# ---------------------------------------------------------------------------
# 10. SM_Cardboard_Switch_Pin.fbx (STRICTLY centered on pedestal, CableGland z_U=0!)
# ---------------------------------------------------------------------------
def build_switch_lever():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_box = make_mat("MAT_Switch_Box", 0x32363E, roughness=0.50, metallic=0.62)
    m_hazard = make_mat("MAT_Switch_Warn", 0xF5B700, roughness=0.45)
    m_handle = make_mat("MAT_Switch_Amber", 0xF56A00, roughness=0.28, emission_hex=0xFF6A00, emission_strength=1.9)
    m_metal = make_mat("MAT_Switch_Metal", 0x9CA3AD, roughness=0.28, metallic=0.90)
    m_dark = make_mat("MAT_Switch_Dark", 0x1D2025, roughness=0.72)

    parts = []
    parts.append(add_box("Foot", (0.86, 0.66, 0.08), loc=(0, 0, 0.04), mat=m_dark, bevel=0.015))
    parts.append(add_box("Pedestal", (0.76, 0.56, 0.80), loc=(0, 0, 0.48), mat=m_box, bevel=0.04, segs=2))
    parts.append(add_box("WarnStripe", (0.79, 0.59, 0.13), loc=(0, 0, 0.22), mat=m_hazard, bevel=0.015))
    parts.append(add_box("SlotRecess", (0.20, 0.06, 0.34), loc=(0, -0.27, 0.70), mat=m_dark))
    # Status bezel above slot
    parts.append(add_box("TopCap", (0.48, 0.34, 0.06), loc=(0, 0, 0.90), mat=m_dark, bevel=0.01))
    # Side cable gland strictly centered at y=0 (Unity z=0!) pointing Blender -X (= Unity +X toward vent!)
    parts.append(add_cyl("CableGland", 0.10, 0.20, 10, loc=(-0.46, 0.0, 0.16), rot=(0, math.pi / 2, 0), mat=m_dark))
    parts.append(add_torus("GlandCollar", 0.105, 0.02, 10, 6, loc=(-0.54, 0.0, 0.16), rot=(0, math.pi / 2, 0), mat=m_metal))
    # Chunky industrial T-bar breaker lever tilting forward (-Y = Unity +Z)
    parts.append(add_cyl("Pivot", 0.115, 0.36, 10, loc=(0, -0.06, 0.88), rot=(0, math.pi / 2, 0), mat=m_metal))
    parts.append(add_box("Arm", (0.11, 0.11, 0.58), loc=(0, -0.20, 1.13), rot=(-0.44, 0, 0), mat=m_metal, bevel=0.02))
    parts.append(add_cyl("GripBar", 0.095, 0.56, 10, loc=(0, -0.34, 1.38), rot=(0, math.pi / 2, 0), mat=m_handle, bevel=0.018))
    for sx in (-0.28, 0.28):
        parts.append(add_sphere("GripCap", 0.105, 10, 6, loc=(sx, -0.34, 1.38), mat=m_dark))

    obj = join_parts(parts, "SM_Cardboard_Switch_Pin")
    features = {
        "LeverGrip": (0.0, -0.34, 1.38),
        "CableGland": (-0.56, 0.0, 0.16),
    }
    ground_center_bake(
        [obj], "SM_Cardboard_Switch_Pin.fbx",
        center_x=False, center_y=False, ground_z=True, features=features,
        notes="Centered strictly on pedestal (0,0) so CableGland lies exactly on z_U=0 pointing Blender -X (= Unity +X) straight toward SM_Hair_Dryer_Vent!",
    )


# ---------------------------------------------------------------------------
# 11. SM_Bone_Chunk.fbx
# ---------------------------------------------------------------------------
def build_bone_chunk():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_bone = make_mat("MAT_Bone_Ivory", 0xF5EFE0, roughness=0.48)
    parts = [
        add_cyl("Shaft", 0.052, 0.32, 8, loc=(0, 0, 0), rot=(0, math.pi / 2, 0), mat=m_bone),
        add_sphere("FlareL", 0.062, 8, 6, loc=(-0.12, 0, 0), scale=(1.1, 1.0, 0.92), mat=m_bone),
        add_sphere("FlareR", 0.062, 8, 6, loc=(0.12, 0, 0), scale=(1.1, 1.0, 0.92), mat=m_bone),
        add_sphere("KnobL1", 0.072, 8, 6, loc=(-0.18, 0.048, 0), mat=m_bone),
        add_sphere("KnobL2", 0.072, 8, 6, loc=(-0.18, -0.048, 0), mat=m_bone),
        add_sphere("KnobR1", 0.072, 8, 6, loc=(0.18, 0.048, 0), mat=m_bone),
        add_sphere("KnobR2", 0.072, 8, 6, loc=(0.18, -0.048, 0), mat=m_bone),
    ]
    obj = join_parts(parts, "SM_Bone_Chunk", smooth=True)
    ground_center_bake([obj], "SM_Bone_Chunk.fbx", notes="Lightweight stylized cartoon femur bone for fast Android death VFX pooling.")


# ---------------------------------------------------------------------------
# 12. SM_Skull_Cartoon.fbx
# ---------------------------------------------------------------------------
def build_skull_cartoon():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_bone = make_mat("MAT_Skull_Ivory", 0xF6F0E2, roughness=0.46)
    m_dark = make_mat("MAT_Skull_Socket", 0x161214, roughness=0.92)
    parts = [
        add_sphere("Cranium", 0.165, 12, 8, loc=(0, 0.02, 0.22), scale=(1.08, 0.98, 0.94), mat=m_bone),
        add_box("Jaw", (0.19, 0.15, 0.11), loc=(0, -0.04, 0.09), mat=m_bone, bevel=0.025),
        add_sphere("CheekL", 0.068, 8, 6, loc=(-0.12, -0.05, 0.15), mat=m_bone),
        add_sphere("CheekR", 0.068, 8, 6, loc=(0.12, -0.05, 0.15), mat=m_bone),
        add_sphere("EyeL", 0.055, 8, 6, loc=(-0.068, -0.125, 0.21), scale=(0.95, 0.55, 1.05), mat=m_dark),
        add_sphere("EyeR", 0.055, 8, 6, loc=(0.068, -0.125, 0.21), scale=(0.95, 0.55, 1.05), mat=m_dark),
        add_sphere("Nose", 0.024, 6, 5, loc=(0.0, -0.158, 0.145), scale=(1.0, 0.6, 1.25), mat=m_dark),
    ]
    for sx in (-0.05, 0.0, 0.05):
        parts.append(add_box("ToothGap", (0.014, 0.03, 0.055), loc=(sx, -0.115, 0.065), mat=m_dark))
    obj = join_parts(parts, "SM_Skull_Cartoon", smooth=True)
    ground_center_bake(
        [obj], "SM_Skull_Cartoon.fbx",
        notes="Lightweight funny cartoon skull facing Blender -Y (= Unity +Z) for electrocution/heart-attack/boom VFX.",
    )


# ---------------------------------------------------------------------------
# 13. SM_Ceramic_Water_Basin.fbx (True smooth lathe-revolved porcelain bowl!)
# ---------------------------------------------------------------------------
def build_ceramic_water_basin():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_cer = make_mat("MAT_CeramicWhite", 0xF2F3F5, roughness=0.16)
    m_rim_blue = make_mat("MAT_CeramicRim", 0x3C74A6, roughness=0.20)
    m_wat = make_mat(
        "MAT_BasinWater", 0x249AC2, roughness=0.05, metallic=0.04,
        albedo_tex=os.path.join(TEX_DIR, "TEX_Water_Ripple.png"),
        normal_tex=os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png"),
        normal_strength=0.9,
    )

    # Lathe profile (r, z) from inner floor center -> up inner wall -> rim -> down outer wall -> base center
    segs = 28
    profile = [
        (0.00, 0.08), (0.48, 0.08), (0.58, 0.14), (0.64, 0.28), (0.67, 0.37),
        (0.71, 0.39), (0.75, 0.36), (0.73, 0.25), (0.67, 0.11), (0.58, 0.02),
        (0.50, 0.00), (0.00, 0.00),
    ]
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r == 0.0:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            rings.append([
                bm.verts.new((math.cos(i * math.tau / segs) * r, math.sin(i * math.tau / segs) * r, z))
                for i in range(segs)
            ])
    for k in range(len(profile) - 1):
        r0, r1 = rings[k], rings[k + 1]
        if len(r0) == 1:
            for i in range(segs):
                bm.faces.new((r0[0], r1[(i + 1) % segs], r1[i]))
        elif len(r1) == 1:
            for i in range(segs):
                bm.faces.new((r0[i], r0[(i + 1) % segs], r1[0]))
        else:
            for i in range(segs):
                j = (i + 1) % segs
                bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CeramicBowl")
    bm.to_mesh(mesh)
    bm.free()
    bowl = bpy.data.objects.new("CeramicBowl", mesh)
    bpy.context.collection.objects.link(bowl)
    assign_mat(bowl, m_cer)

    # Blue glazed lip band wrapping smoothly around rim
    rim = add_torus("LipRing", 0.705, 0.044, 28, 10, loc=(0, 0, 0.375), mat=m_rim_blue)

    # Glossy circular water disc with clean planar [0,1] UVs inside the bowl cavity
    bm_w = bmesh.new()
    uv_layer = bm_w.loops.layers.uv.new("UVMap")
    wr = 0.642
    wz = 0.27
    vc = bm_w.verts.new((0.0, 0.0, wz))
    wverts = [bm_w.verts.new((math.cos(i * math.tau / segs) * wr, math.sin(i * math.tau / segs) * wr, wz)) for i in range(segs)]
    for i in range(segs):
        j = (i + 1) % segs
        f = bm_w.faces.new((vc, wverts[i], wverts[j]))
        for loop in f.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (0.5 + co.x / (wr * 2.0), 0.5 + co.y / (wr * 2.0))
    bmesh.ops.recalc_face_normals(bm_w, faces=bm_w.faces)
    mw = bpy.data.meshes.new("WaterSurface")
    bm_w.to_mesh(mw)
    bm_w.free()
    water = bpy.data.objects.new("WaterSurface", mw)
    bpy.context.collection.objects.link(water)
    assign_mat(water, m_wat)

    obj = join_parts([bowl, rim, water], "SM_Ceramic_Water_Basin", smooth=True)
    ground_center_bake(
        [obj], "SM_Ceramic_Water_Basin.fbx",
        features={"WaterSurfaceCenter": (0.0, 0.0, 0.27)},
        notes="Smooth lathe-revolved ~1.50m x 1.50m x 0.42m porcelain basin with rolled cobalt-blue rim and planar-UV water disc.",
    )


# ---------------------------------------------------------------------------
# 14. SM_Fluffy_Pastel_Pillow.fbx (True puffy rounded-rectangle cushion!)
# ---------------------------------------------------------------------------
def build_fluffy_pastel_pillow():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_pil = make_mat("MAT_PastelPink", 0xF5AFC4, roughness=0.88)
    m_trim = make_mat("MAT_PastelCream", 0xFAF0DC, roughness=0.72)

    # Sculpt genuine puffy rectangular pillow (2.0m x 1.6m x 0.54m) from subdivided cube!
    nx, ny = 12, 10
    hw, hd, hh = 0.96, 0.76, 0.27
    bm = bmesh.new()
    top_grid = []
    bot_grid = []
    for iy in range(ny + 1):
        v = (iy / ny) * 2.0 - 1.0
        t_row, b_row = [], []
        for ix in range(nx + 1):
            u = (ix / nx) * 2.0 - 1.0
            # Soft rounded pillow corners (squircle pinch inward near edges)
            edge_soft = 1.0 - 0.08 * (u * u * v * v)
            px = u * hw * edge_soft
            py = v * hd * edge_soft
            # Classic pillow puff profile: plump center tapering cleanly to pinched outer seam!
            puff = max(0.0, (1.0 - u * u)) ** 0.58 * max(0.0, (1.0 - v * v)) ** 0.58
            # Cute shallow center button dimple!
            r2 = u * u + v * v
            dimple = 0.075 * math.exp(-r2 * 10.5)
            z_top = 0.26 + max(0.015, hh * (0.14 + 0.94 * puff) - dimple)
            z_bot = 0.26 - max(0.015, hh * (0.14 + 0.92 * puff) - dimple * 0.45)
            t_row.append(bm.verts.new((px, py, z_top)))
            b_row.append(bm.verts.new((px, py, z_bot)))
        top_grid.append(t_row)
        bot_grid.append(b_row)

    for iy in range(ny):
        for ix in range(nx):
            bm.faces.new((top_grid[iy][ix], top_grid[iy][ix + 1], top_grid[iy + 1][ix + 1], top_grid[iy + 1][ix]))
            bm.faces.new((bot_grid[iy][ix], bot_grid[iy + 1][ix], bot_grid[iy + 1][ix + 1], bot_grid[iy][ix + 1]))
    # Stitch pinched outer seam cleanly
    for ix in range(nx):
        bm.faces.new((bot_grid[0][ix], bot_grid[0][ix + 1], top_grid[0][ix + 1], top_grid[0][ix]))
        bm.faces.new((top_grid[ny][ix], top_grid[ny][ix + 1], bot_grid[ny][ix + 1], bot_grid[ny][ix]))
    for iy in range(ny):
        bm.faces.new((top_grid[iy][0], top_grid[iy + 1][0], bot_grid[iy + 1][0], bot_grid[iy][0]))
        bm.faces.new((bot_grid[iy][nx], bot_grid[iy + 1][nx], top_grid[iy + 1][nx], top_grid[iy][nx]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("PillowBody")
    bm.to_mesh(mesh)
    bm.free()
    body = bpy.data.objects.new("PillowBody", mesh)
    bpy.context.collection.objects.link(body)
    assign_mat(body, m_pil)

    parts = [body]
    # Cream piping cord wrapping around the rectangular seam edge!
    seam_pts = []
    for ix in range(nx + 1):
        seam_pts.append((ix / nx * 2 - 1, -1.0))
    for iy in range(1, ny + 1):
        seam_pts.append((1.0, iy / ny * 2 - 1))
    for ix in range(nx - 1, -1, -1):
        seam_pts.append((ix / nx * 2 - 1, 1.0))
    for iy in range(ny - 1, 0, -1):
        seam_pts.append((-1.0, iy / ny * 2 - 1))
    world_pts = []
    for u, v in seam_pts:
        es = 1.0 - 0.08 * (u * u * v * v)
        world_pts.append(Vector((u * hw * es, v * hd * es, 0.26)))
    for i in range(len(world_pts)):
        p1 = world_pts[i]
        p2 = world_pts[(i + 1) % len(world_pts)]
        parts.append(add_cylinder_between(f"Pipe_{i}", p1, p2, 0.032, verts=6, mat=m_trim))

    # Center tuft buttons top & bottom
    parts.append(add_sphere("ButtonTop", 0.088, 10, 6, loc=(0, 0, 0.495), scale=(1, 1, 0.42), mat=m_trim))
    parts.append(add_sphere("ButtonBot", 0.072, 8, 5, loc=(0, 0, 0.045), scale=(1, 1, 0.42), mat=m_trim))
    # 4 cute chunky corner tassels right ON the actual pillow corners!
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            cx = sx * hw * 0.92
            cy = sy * hd * 0.92
            ang = math.atan2(sy, sx)
            parts.append(add_sphere(
                "Tassel", 0.095, 8, 6,
                loc=(cx + sx * 0.075, cy + sy * 0.065, 0.26),
                rot=(0, 0, ang), scale=(1.35, 0.95, 0.72), mat=m_trim,
            ))

    obj = join_parts(parts, "SM_Fluffy_Pastel_Pillow", smooth=True)
    ground_center_bake(
        [obj], "SM_Fluffy_Pastel_Pillow.fbx",
        notes="True puffy rounded-rectangle plush cushion (~2.1m x 1.7m x 0.56m) with pinched seam piping, center dimple tuft, and 4 corner tassels.",
    )


def render_previews():
    files = [
        "SM_Wall_Outlet_Socket.fbx",
        "SM_Power_Plug.fbx",
        "SM_Book_Rope_Retainer.fbx",
        "SM_Bottle_Stand.fbx",
        "SM_Glue_Trap_Board.fbx",
        "SM_Vacuum_Hose.fbx",
        "SM_Hair_Dryer_Vent.fbx",
        "SM_Roomba_Bot.fbx",
        "SM_MouseTrap_Snap.fbx",
        "SM_Cardboard_Switch_Pin.fbx",
        "SM_Bone_Chunk.fbx",
        "SM_Skull_Cartoon.fbx",
        "SM_Ceramic_Water_Basin.fbx",
        "SM_Fluffy_Pastel_Pillow.fbx",
    ]

    def setup_studio(res_x, res_y, cam_loc, cam_rot, lens=36.0):
        scene = bpy.context.scene
        bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0, 0, -0.002))
        bpy.context.active_object.data.materials.append(make_mat("StudioFloor", 0x262930, roughness=0.92))
        bpy.ops.object.light_add(type="SUN", location=(6, -10, 12), rotation=(0.78, 0.12, 0.45))
        bpy.context.active_object.data.energy = 2.8
        bpy.ops.object.light_add(type="AREA", location=(-8, -8, 6), rotation=(1.0, 0, -0.7))
        bpy.context.active_object.data.energy = 280.0
        bpy.context.active_object.data.size = 10.0
        bpy.ops.object.light_add(type="AREA", location=(8, 8, 5), rotation=(-0.9, 0, 2.3))
        bpy.context.active_object.data.energy = 210.0
        bpy.context.active_object.data.size = 8.0
        bpy.ops.object.camera_add(location=cam_loc, rotation=cam_rot)
        cam = bpy.context.active_object
        cam.data.lens = lens
        scene.camera = cam
        scene.render.engine = "BLENDER_EEVEE"
        scene.render.resolution_x = res_x
        scene.render.resolution_y = res_y
        scene.world = bpy.data.worlds.new("StudioWorld")
        bg = scene.world.node_tree.nodes.get("Background")
        if bg:
            bg.inputs["Color"].default_value = (0.14, 0.16, 0.20, 1.0)
            bg.inputs["Strength"].default_value = 0.78
        return scene

    def relink_preview_textures():
        for m in bpy.data.materials:
            if "MAT_Glue_Amber" in m.name:
                nt = m.node_tree
                bsdf = nt.nodes.get("Principled BSDF")
                if bsdf:
                    al = os.path.join(TEX_DIR, "TEX_Glue_Amber.png")
                    nm = os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png")
                    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(al, check_existing=True)
                    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
                    bsdf.inputs["Roughness"].default_value = 0.06
                    ni = nt.nodes.new("ShaderNodeTexImage"); ni.image = bpy.data.images.load(nm, check_existing=True)
                    ni.image.colorspace_settings.name = "Non-Color"
                    nmap = nt.nodes.new("ShaderNodeNormalMap"); nmap.inputs["Strength"].default_value = 1.4
                    nt.links.new(ni.outputs["Color"], nmap.inputs["Color"])
                    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
            elif "MAT_BasinWater" in m.name:
                nt = m.node_tree
                bsdf = nt.nodes.get("Principled BSDF")
                if bsdf:
                    al = os.path.join(TEX_DIR, "TEX_Water_Ripple.png")
                    nm = os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png")
                    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(al, check_existing=True)
                    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
                    bsdf.inputs["Roughness"].default_value = 0.05
                    ni = nt.nodes.new("ShaderNodeTexImage"); ni.image = bpy.data.images.load(nm, check_existing=True)
                    ni.image.colorspace_settings.name = "Non-Color"
                    nmap = nt.nodes.new("ShaderNodeNormalMap"); nmap.inputs["Strength"].default_value = 0.85
                    nt.links.new(ni.outputs["Color"], nmap.inputs["Color"])
                    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    def place_fbx(path, offset, rot_euler=(0, 0, 0), hide_states=True):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path)
        added = [o for o in bpy.data.objects if o not in before]
        for o in added:
            if hide_states and o.name in ("State_50", "State_0"):
                o.hide_render = True
            o.rotation_euler = Euler((o.rotation_euler.x + rot_euler[0], o.rotation_euler.y + rot_euler[1], o.rotation_euler.z + rot_euler[2]))
            o.location += Vector(offset)
        return added

    # 1. Wide contact sheet of all 14 upgraded/new props
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cols, gx, gy = 5, 3.2, 3.6
    for i, fn in enumerate(files):
        place_fbx(os.path.join(OUT_DIR, fn), ((i % cols - 2.0) * gx, (1.0 - i // cols) * gy, 0.0))
    relink_preview_textures()
    scene = setup_studio(1600, 900, (0.0, -16.5, 9.2), (1.06, 0.0, 0.0), lens=36.0)
    scene.render.filepath = os.path.join(PREVIEW_DIR, "wave1_upgraded_sheet.png")
    bpy.ops.render.render(write_still=True)
    print(f"[Wave1A] Rendered {scene.render.filepath}")

    # 2. Hero close-up: flush plug-in, Roomba angry face, Vent louvers, Switch T-bar, Glue wavy amber, Pillow!
    bpy.ops.wm.read_factory_settings(use_empty=True)
    outlet_info = REPORT["SM_Wall_Outlet_Socket.fbx"]["features"]
    plug_info = REPORT["SM_Power_Plug.fbx"]["features"]
    oy_front = outlet_info["OutletFrontFace"]["blender"][1]
    oz_slot = outlet_info["SlotCenter"]["blender"][2]
    py_front = plug_info["FaceCollarFront"]["blender"][1]
    pz_mid = plug_info["CenterGrip"]["blender"][2]
    place_fbx(os.path.join(OUT_DIR, "SM_Wall_Outlet_Socket.fbx"), (-3.0, 0.0, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Power_Plug.fbx"), (-3.0, oy_front + py_front, oz_slot - pz_mid), (0, 0, math.pi))
    place_fbx(os.path.join(OUT_DIR, "SM_Roomba_Bot.fbx"), (-1.1, 0.0, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Glue_Trap_Board.fbx"), (1.2, 0.0, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Cardboard_Switch_Pin.fbx"), (3.2, 0.0, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Fluffy_Pastel_Pillow.fbx"), (-2.3, 2.5, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Ceramic_Water_Basin.fbx"), (0.2, 2.5, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Hair_Dryer_Vent.fbx"), (2.6, 2.5, 0.0))
    relink_preview_textures()
    scene = setup_studio(1500, 820, (0.0, -7.8, 4.3), (1.10, 0.0, 0.0), lens=35.0)
    scene.render.filepath = os.path.join(PREVIEW_DIR, "wave1_hero_closeup.png")
    bpy.ops.render.render(write_still=True)
    print(f"[Wave1A] Rendered {scene.render.filepath}")

    # 3. Real assembly fit check: BottleStand + SM_WaterBottle (-35/+38 deg) & BookRopeRetainer + PP_Book & MouseTrap slam!
    bpy.ops.wm.read_factory_settings(use_empty=True)
    # Left: Bottle stand with actual SM_WaterBottle hanging at pivot (0,0,1.95) offset (0,0,-0.45) tilted -35 deg Y
    place_fbx(os.path.join(OUT_DIR, "SM_Bottle_Stand.fbx"), (-3.0, 0.0, 0.0))
    b_objs = place_fbx(os.path.join(ROOT, "Assets/_Project/Art/Environment/Props/Models/SM_WaterBottle.fbx"), (0, 0, 0))
    piv_b = bpy.data.objects.new("BottlePivot", None)
    bpy.context.collection.objects.link(piv_b)
    piv_b.location = Vector((-3.0, 0.0, 1.95))
    for bo in b_objs:
        bo.parent = piv_b
        bo.location = Vector((0.0, 0.0, -0.45))
    piv_b.rotation_euler = Euler((0.0, math.radians(-35.0), 0.0))

    # Center: Book bridge standing PP_Book + DeckStart proxy + SM_Book_Rope_Retainer State_100 holding it!
    deck = add_box("DeckStart", (1.6, 2.0, 0.44), loc=(-0.2, 0.0, 0.22), mat=make_mat("Deck", 0x9C7549, roughness=0.85))
    book_objs = place_fbx(os.path.join(ROOT, "Assets/Models/PolyPizza/PP_Book.fbx"), (0.55, 0.0, 0.23))
    # Retainer rotated -90 deg Z so book ring (+Y_B) touches PP_Book face (-X_B) on DeckStart (z=0.44)!
    place_fbx(os.path.join(OUT_DIR, "SM_Book_Rope_Retainer.fbx"), (-0.10, 0.0, 0.44), (0, 0, -math.pi / 2))

    # Right: MouseTrap showing front cheese & rear cocked SnapBar + Skull & Bone closeup!
    place_fbx(os.path.join(OUT_DIR, "SM_MouseTrap_Snap.fbx"), (2.8, 0.2, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Skull_Cartoon.fbx"), (2.4, -1.6, 0.0))
    place_fbx(os.path.join(OUT_DIR, "SM_Bone_Chunk.fbx"), (3.2, -1.6, 0.0))

    scene = setup_studio(1500, 820, (0.0, -8.2, 3.8), (1.20, 0.0, 0.0), lens=35.0)
    scene.render.filepath = os.path.join(PREVIEW_DIR, "wave1_assembly_check.png")
    bpy.ops.render.render(write_still=True)
    print(f"[Wave1A] Rendered {scene.render.filepath}")


if __name__ == "__main__":
    build_wall_outlet_socket()
    build_power_plug()
    build_book_rope_retainer()
    build_bottle_stand()
    build_glue_trap_board()
    build_vacuum_hose()
    build_hair_dryer_vent()
    build_roomba_bot()
    build_mouse_trap()
    build_switch_lever()
    build_bone_chunk()
    build_skull_cartoon()
    build_ceramic_water_basin()
    build_fluffy_pastel_pillow()

    with open(REPORT_PATH, "w", encoding="utf-8") as f:
        json.dump(REPORT, f, indent=2)
    print(f"[Wave1A] Wrote coordinate report to {REPORT_PATH}")

    render_previews()
