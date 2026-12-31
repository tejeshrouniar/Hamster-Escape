"""High-poly smooth organic & hard-surface asset upgrade for Hamster-Escape (Blender 5.3.1).

Upgrades 33 EXISTING FBX assets in place (preserving filenames, exact object names, pivots,
material slot names, UV atlas layouts, and Unity .meta GUIDs):
  - Group A (2): SM_Hamster_Pip_Forward, SM_Kittu_Splashed
  - Group B (16): Vacuum_Hose, Hair_Dryer_Vent, Roomba_Bot, MouseTrap_Snap, Wall_Outlet_Socket,
                  Power_Plug, Cardboard_Switch_Pin, Bottle_Stand, Ceramic_Water_Basin,
                  Glue_Trap_Board, Book_Rope_Retainer, Fluffy_Pastel_Pillow, Giant_Hand_Hero,
                  Heavy_Mug_Cover, Skull_Cartoon, Bone_Chunk
  - Group C (11): 8 Pushables + Cardboard_Wall_Dry (/_50/_Hole) + Exposed_Wire_Spark + Twine_Tie
  - Group D (4 env props): SM_ExerciseWheel, SM_ExerciseWheel_Stand, SM_WaterBottle, SM_CardboardTunnel

Export convention: axis_forward='-Z', axis_up='Y', bake_space_transform=False.
Mapping: Blender (+X, +Y, +Z) -> Unity (-X, +Z, -Y).
Outputs:
  - Assets/Models/Generated/*.fbx (29 files)
  - Assets/_Project/Art/Environment/Props/Models/*.fbx (4 files)
  - Tools/ModelPipeline/wave5_coords_report.json
  - Studio beauty contact sheets in brain dir + Tools/ModelPipeline/previews/
"""
import json
import math
import os
import random
import shutil
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
GEN_DIR = os.path.join(ROOT, "Assets", "Models", "Generated")
ENV_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Environment", "Props", "Models")
TEX_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Textures", "SqueakOut")
PIP_TEX = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Hamster", "Textures", "TEX_Hamster_Pip.png")
PREVIEW_DIR = os.path.join(HERE, "previews")
BRAIN_DIR = "/home/justy/.gemini/antigravity-cli/brain/8f75fc03-a7e6-4ff3-be3e-beddc68ead44"
REPORT_PATH = os.path.join(HERE, "wave5_coords_report.json")

os.makedirs(PREVIEW_DIR, exist_ok=True)
os.makedirs(BRAIN_DIR, exist_ok=True)

REPORT = {}


def blender_to_unity(p):
    return [round(-float(p[0]), 4), round(float(p[2]), 4), round(-float(p[1]), 4)]


def srgb_to_lin(hex_rgb):
    r = ((hex_rgb >> 16) & 0xFF) / 255.0
    g = ((hex_rgb >> 8) & 0xFF) / 255.0
    b = (hex_rgb & 0xFF) / 255.0
    fn = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (fn(r), fn(g), fn(b), 1.0)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, hex_rgb, roughness=0.55, metallic=0.0, emission_hex=None, emission_strength=0.0,
             coat=0.0, albedo_tex=None, normal_tex=None, normal_strength=1.0):
    m = bpy.data.materials.new(name=name)
    if not m.node_tree:
        m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = srgb_to_lin(hex_rgb)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Coat Weight" in bsdf.inputs and coat > 0.0:
            bsdf.inputs["Coat Weight"].default_value = coat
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


def link_mesh_obj(name, bm, mat=None, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    # Remove any degenerate zero-area faces created by pinched tube/lathe poles
    degen = [f for f in bm.faces if f.calc_area() < 1e-7]
    if degen:
        bmesh.ops.delete(bm, geom=degen, context="FACES")
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for p in mesh.polygons:
        p.use_smooth = smooth
    if mat:
        if isinstance(mat, (list, tuple)):
            for m in mat:
                mesh.materials.append(m)
        else:
            mesh.materials.append(mat)
    return obj


def assign_mat(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def set_smooth(obj, smooth=True):
    for p in obj.data.polygons:
        p.use_smooth = smooth


def apply_bevel(obj, width=0.02, segments=2, angle_limit_deg=25.0):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.profile = 0.5
    mod.limit_method = "ANGLE"
    mod.angle_limit = math.radians(angle_limit_deg)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    set_smooth(obj, True)
    return obj


def apply_subsurf(obj, levels=1):
    mod = obj.modifiers.new("Subsurf", "SUBSURF")
    mod.levels = levels
    mod.render_levels = levels
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    set_smooth(obj, True)
    return obj


def apply_weighted_normals(obj):
    # Ensure smooth shading & outward normals, apply weighted normal for crisp bevel highlights.
    bpy.context.view_layer.objects.active = obj
    mod = obj.modifiers.new("WN", "WEIGHTED_NORMAL")
    mod.mode = "FACE_AREA"
    mod.weight = 50
    mod.keep_sharp = False
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def add_box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0, segs=2, smooth=True):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        mod = o.modifiers.new("Bevel", "BEVEL")
        mod.width = bevel
        mod.segments = segs
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(30.0)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    set_smooth(o, smooth)
    assign_mat(o, mat)
    return o


def add_cyl(name, radius, depth, verts=32, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0, segs=2, r_top=None):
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
        apply_bevel(o, width=bevel, segments=segs, angle_limit_deg=45.0)
    set_smooth(o, True)
    assign_mat(o, mat)
    return o


def add_sphere(name, radius, segs=28, rings=18, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), mat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    if scale != (1, 1, 1):
        o.scale = scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    set_smooth(o, True)
    assign_mat(o, mat)
    return o


def add_torus(name, major_r, minor_r, maj_seg=36, min_seg=14, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), mat=None):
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
    set_smooth(o, True)
    assign_mat(o, mat)
    return o


def parallel_transport_frames(pts):
    """Return smooth (tangent, normal, binormal) frames along polyline pts."""
    n = len(pts)
    tangents = []
    for i in range(n):
        if i == 0:
            t = pts[1] - pts[0]
        elif i == n - 1:
            t = pts[-1] - pts[-2]
        else:
            t = pts[i + 1] - pts[i - 1]
        if t.length < 1e-8:
            t = Vector((0, 0, 1))
        tangents.append(t.normalized())

    up = Vector((0, 0, 1)) if abs(tangents[0].z) < 0.9 else Vector((1, 0, 0))
    n0 = (up - tangents[0] * up.dot(tangents[0])).normalized()
    b0 = tangents[0].cross(n0).normalized()
    frames = [(tangents[0], n0, b0)]
    for i in range(1, n):
        t_prev, n_prev, _ = frames[-1]
        t_cur = tangents[i]
        axis = t_prev.cross(t_cur)
        if axis.length > 1e-7:
            dot = max(-1.0, min(1.0, t_prev.dot(t_cur)))
            ang = math.acos(dot)
            rot = Matrix.Rotation(ang, 3, axis.normalized())
            n_cur = (rot @ n_prev).normalized()
        else:
            n_cur = n_prev.copy()
        n_cur = (n_cur - t_cur * n_cur.dot(t_cur)).normalized()
        b_cur = t_cur.cross(n_cur).normalized()
        frames.append((t_cur, n_cur, b_cur))
    return frames


def make_tube(name, pts, radii, segs=16, mat=None, cap_ends=True, twist=0.0):
    """Smooth parallel-transport lofted tube along 3D pts with per-point radius (float or (rx, ry))."""
    pts = [Vector(p) for p in pts]
    if isinstance(radii, (int, float)):
        r_list = [(float(radii), float(radii))] * len(pts)
    elif isinstance(radii, tuple) and len(radii) == 2 and isinstance(radii[0], (int, float)) and len(pts) != 2:
        r_list = [(float(radii[0]), float(radii[1]))] * len(pts)
    elif isinstance(radii, tuple) and len(radii) == 2 and len(pts) == 2 and isinstance(radii[0], (int, float)) and radii[0] < 0.2:
        # Handle constant (rx, ry) cross-section even on 2-point segments when needed via list check
        r_list = [(float(radii[0]), float(radii[1]))] * len(pts)
    else:
        r_list = [(float(r[0]), float(r[1])) if isinstance(r, (tuple, list)) else (float(r), float(r)) for r in radii]
    frames = parallel_transport_frames(pts)
    bm = bmesh.new()
    rings = []
    n_pts = len(pts)
    for i, p in enumerate(pts):
        _, nrm, brm = frames[i]
        rx, ry = r_list[i]
        tw = twist * (i / max(1, n_pts - 1))
        ring = []
        for s in range(segs):
            ang = (2.0 * math.pi * s / segs) + tw
            off = nrm * (math.cos(ang) * rx) + brm * (math.sin(ang) * ry)
            ring.append(bm.verts.new(p + off))
        rings.append(ring)
    for i in range(n_pts - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    if cap_ends:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    return link_mesh_obj(name, bm, mat, smooth=True)


def make_lathe(name, profile_rz, segs=40, mat=None, loc=(0, 0, 0), rot=(0, 0, 0),
               closed=False, cap_bottom=False, cap_top=False, r_mod=None, mat_list=None, face_mat_fn=None):
    """Revolve list of (r, z) points around local Z axis. Optional r_mod(r, z, theta) modulation."""
    bm = bmesh.new()
    rings = []
    m = Matrix.Translation(loc) @ Euler(rot, "XYZ").to_matrix().to_4x4()
    for r, z in profile_rz:
        ring = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            rr = r_mod(r, z, th) if r_mod else r
            co = m @ Vector((math.cos(th) * rr, math.sin(th) * rr, z))
            ring.append(bm.verts.new(co))
        rings.append(ring)
    n = len(rings)
    span = n if closed else n - 1
    for i in range(span):
        r0 = rings[i]
        r1 = rings[(i + 1) % n]
        mi = face_mat_fn(i) if face_mat_fn else 0
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = mi
    if cap_bottom and not closed:
        c = bm.verts.new(m @ Vector((0, 0, profile_rz[0][1])))
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[0][sn], rings[0][s], c))
            f.material_index = face_mat_fn(-1) if face_mat_fn else 0
    if cap_top and not closed:
        c = bm.verts.new(m @ Vector((0, 0, profile_rz[-1][1])))
        for s in range(segs):
            sn = (s + 1) % segs
            f = bm.faces.new((rings[-1][s], rings[-1][sn], c))
            f.material_index = face_mat_fn(span) if face_mat_fn else 0
    return link_mesh_obj(name, bm, mat_list if mat_list else mat, smooth=True)


def make_helix_pts(center, axis_dir, length, radius, turns, steps=96, phase=0.0):
    c = Vector(center)
    ax = Vector(axis_dir).normalized()
    up = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((1, 0, 0))
    u = (up - ax * up.dot(ax)).normalized()
    v = ax.cross(u).normalized()
    pts = []
    for i in range(steps + 1):
        t = i / steps
        ang = phase + 2.0 * math.pi * turns * t
        pos = c + ax * ((t - 0.5) * length) + u * (math.cos(ang) * radius) + v * (math.sin(ang) * radius)
        pts.append(pos)
    return pts


def make_loft_y(name, sections, segs=32, mat=None, cap_ends=True):
    """Loft list of (y, cx, cz, rx, rz, super_exp) rings along Y axis."""
    bm = bmesh.new()
    rings = []
    for sec in sections:
        y, cx, cz, rx, rz = sec[:5]
        p = sec[5] if len(sec) > 5 else 2.0
        ring = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            ct, st = math.cos(th), math.sin(th)
            if p == 2.0:
                x = cx + rx * ct
                z = cz + rz * st
            else:
                x = cx + rx * math.copysign(abs(ct) ** (2.0 / p), ct)
                z = cz + rz * math.copysign(abs(st) ** (2.0 / p), st)
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    if cap_ends:
        y0, cx0, cz0 = sections[0][0], sections[0][1], sections[0][2]
        c0 = bm.verts.new((cx0, y0, cz0))
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((rings[0][sn], rings[0][s], c0))
        y1, cx1, cz1 = sections[-1][0], sections[-1][1], sections[-1][2]
        c1 = bm.verts.new((cx1, y1, cz1))
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((rings[-1][s], rings[-1][sn], c1))
    return link_mesh_obj(name, bm, mat, smooth=True)


def set_box_uv(obj, scale=1.0):
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv_layer = me.uv_layers[0].data
    for p in me.polygons:
        n = p.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            uv_layer[li].uv = (u, v)


def set_planar_uv(obj, xmin, xmax, ymin, ymax):
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv_layer = me.uv_layers[0].data
    dx = max(1e-6, xmax - xmin)
    dy = max(1e-6, ymax - ymin)
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv_layer[li].uv = ((co.x - xmin) / dx, (co.y - ymin) / dy)


def set_pip_quad_uv(obj, u0, u1, v0, v1, mode="box", eye_center=None, eye_radius=0.05):
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv_layer = me.uv_layers[0].data
    # Compute mesh bounding box center in LOCAL space (supports both world-loc objects & baked verts!)
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    cx = 0.5 * (min(xs) + max(xs))
    cy = 0.5 * (min(ys) + max(ys))
    cz = 0.5 * (min(zs) + max(zs))
    span_x = max(1e-4, max(xs) - min(xs))
    span_y = max(1e-4, max(ys) - min(ys))
    span_z = max(1e-4, max(zs) - min(zs))
    for p in me.polygons:
        if mode == "eye":
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                # Map front-facing hemisphere cleanly across BR quadrant so BOTH catchlights sparkle!
                nx = (co.x - cx) / max(1e-4, span_x * 0.52)
                nz = (co.z - cz) / max(1e-4, span_z * 0.52)
                u = 0.5 * (u0 + u1) + max(-0.92, min(0.92, nx)) * 0.45 * (u1 - u0)
                v = 0.5 * (v0 + v1) + max(-0.92, min(0.92, nz)) * 0.45 * (v1 - v0)
                uv_layer[li].uv = (u, v)
        else:
            # Smooth non-wrapping normalized projection (zero modulo seam tears!)
            n = p.normal
            ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                if az >= ax and az >= ay:
                    tu = 0.5 + (co.x - cx) / max(span_x, 0.25) * 0.72
                    tv = 0.5 + (co.y - cy) / max(span_y, 0.25) * 0.72
                elif ax >= ay:
                    tu = 0.5 + (co.y - cy) / max(span_y, 0.25) * 0.72
                    tv = 0.5 + (co.z - cz) / max(span_z, 0.25) * 0.72
                else:
                    tu = 0.5 + (co.x - cx) / max(span_x, 0.25) * 0.72
                    tv = 0.5 + (co.z - cz) / max(span_z, 0.25) * 0.72
                u = u0 + max(0.06, min(0.94, tu)) * (u1 - u0)
                v = v0 + max(0.06, min(0.94, tv)) * (v1 - v0)
                uv_layer[li].uv = (u, v)


def join_parts(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def shift_verts(obj, shift):
    for v in obj.data.vertices:
        v.co += shift
    obj.data.update()


def compute_shift(objs, center_x=True, center_y=True, ground_z=True):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    cx = -0.5 * (min(p.x for p in pts) + max(p.x for p in pts)) if center_x else 0.0
    cy = -0.5 * (min(p.y for p in pts) + max(p.y for p in pts)) if center_y else 0.0
    gz = -min(p.z for p in pts) if ground_z else 0.0
    return Vector((cx, cy, gz))


def ensure_uvs(objs):
    for o in objs:
        if not o.data.uv_layers:
            set_box_uv(o, scale=1.0)


def export_fbx(objs, filename, out_dir=GEN_DIR, features_blender=None, notes=""):
    ensure_uvs(objs)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]

    path = os.path.join(out_dir, filename)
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
    rel = os.path.relpath(path, ROOT)
    REPORT[filename] = {
        "path": rel,
        "tris": tris,
        "objs": [
            {
                "name": o.name,
                "loc": [round(float(x), 4) for x in o.location],
                "scale": [round(float(x), 4) for x in o.scale],
                "mats": [m.name if m else "" for m in o.data.materials],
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
    print(f"[HP] {filename:34s} | {tris:5d} tris | size_U={size_u} | zB=[{bmin[2]:.3f},{bmax[2]:.3f}]")


def ground_center_bake(objs, filename, center_x=True, center_y=True, ground_z=True,
                       out_dir=GEN_DIR, features=None, notes=""):
    # Bake any object-level transform into mesh vertices first (zero unapplied offsets!)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    shift = compute_shift(objs, center_x=center_x, center_y=center_y, ground_z=ground_z)
    for o in objs:
        shift_verts(o, shift)
    shifted = {k: (Vector(v) + shift) for k, v in (features or {}).items()}
    export_fbx(objs, filename, out_dir=out_dir, features_blender=shifted, notes=notes)
    return shift


# ===========================================================================
# GROUP A: HERO CHARACTERS (Pip + Kittu_Splashed)
# ===========================================================================
def build_hamster_pip():
    """Smooth adorable plump Syrian hamster (~5.8k tris), single material MAT_Hamster_Pip,
    preserving exact 2x2 UV quadrant layout for TEX_Hamster_Pip.png, facing Blender -Y (= Unity +Z)."""
    clear_scene()
    m_pip = make_mat("MAT_Hamster_Pip", 0xFFFFFF, roughness=0.68, albedo_tex=PIP_TEX)

    # Quadrant UV bounds (padded strictly inside quadrants so bilinear/mipmaps never bleed!)
    Q_CREAM = (0.04, 0.46, 0.54, 0.96)
    Q_GOLD = (0.54, 0.96, 0.54, 0.96)
    Q_PINK = (0.04, 0.46, 0.04, 0.46)
    Q_EYE = (0.54, 0.96, 0.04, 0.46)

    parts = []

    def uv_part(o, q, mode="box", ec=None, er=0.05):
        assign_mat(o, m_pip)
        set_pip_quad_uv(o, q[0], q[1], q[2], q[3], mode=mode, eye_center=ec, eye_radius=er)
        parts.append(o)
        return o

    # Main golden torso (15 smooth loft sections — adorable chubby arched back & tucked neck!)
    body_secs = [
        (-0.455, 0.0, 0.258, 0.022, 0.020, 2.0),
        (-0.432, 0.0, 0.268, 0.072, 0.062, 2.1),
        (-0.390, 0.0, 0.292, 0.132, 0.118, 2.2),
        (-0.335, 0.0, 0.312, 0.184, 0.156, 2.2),
        (-0.268, 0.0, 0.318, 0.205, 0.178, 2.1),
        (-0.190, 0.0, 0.312, 0.198, 0.182, 2.0),
        (-0.105, 0.0, 0.324, 0.228, 0.206, 2.0),
        (-0.005, 0.0, 0.342, 0.256, 0.226, 2.0),
        (0.105, 0.0, 0.348, 0.268, 0.232, 2.0),
        (0.215, 0.0, 0.336, 0.262, 0.222, 2.0),
        (0.315, 0.0, 0.308, 0.228, 0.196, 2.0),
        (0.392, 0.0, 0.278, 0.165, 0.145, 2.0),
        (0.438, 0.0, 0.258, 0.092, 0.082, 2.0),
        (0.460, 0.0, 0.248, 0.020, 0.020, 2.0),
    ]
    body = make_loft_y("PipBody", body_secs, segs=28, mat=m_pip)
    # Vertex-level quad UV split aligned cleanly to loft ring boundaries (zero zigzag seam!)
    uv_layer = body.data.uv_layers.new(name="UVMap").data
    for p in body.data.polygons:
        c = p.center
        is_belly = c.z < 0.215 and (-0.36 < c.y < 0.36)
        is_saddle = (-0.100 < c.y < 0.100) and (c.z > 0.16)
        is_muzzle = (c.y < -0.388) and (c.z < 0.268)
        q = Q_CREAM if (is_belly or is_saddle or is_muzzle) else Q_GOLD
        # Smooth non-wrapping cylindrical fur projection along Y-body axis!
        for li in p.loop_indices:
            co = body.data.vertices[body.data.loops[li].vertex_index].co
            ang = math.atan2(co.z - 0.31, co.x)
            tu = 0.5 + (ang / math.pi) * 0.42
            tv = 0.5 + (co.y / 0.92) * 0.84
            u = q[0] + max(0.06, min(0.94, tu)) * (q[1] - q[0])
            v = q[2] + max(0.06, min(0.94, tv)) * (q[3] - q[2])
            uv_layer[li].uv = (u, v)
    parts.append(body)

    # Extra plump cream cheek tufts & chest bib puff for unmistakable cute hamster silhouette!
    uv_part(add_sphere("ChestPuff", 0.145, segs=18, rings=10, loc=(0.0, -0.20, 0.215), scale=(1.18, 0.85, 0.78)), Q_CREAM)
    for sx in (-1, 1):
        uv_part(add_sphere(f"CheekPouch_{sx}", 0.112, segs=16, rings=10, loc=(sx * 0.118, -0.300, 0.254), scale=(1.02, 1.00, 0.88)), Q_CREAM)
        uv_part(add_sphere(f"MuzzlePad_{sx}", 0.044, segs=12, rings=8, loc=(sx * 0.036, -0.428, 0.244), scale=(1.05, 0.88, 0.82)), Q_CREAM)
        for wi, (dz, dy, tilt) in enumerate([(0.012, 0.01, -0.18), (0.0, 0.0, 0.0), (-0.012, -0.005, 0.20)]):
            wpts = [
                (sx * 0.064, -0.432 + dy * 0.4, 0.248 + dz),
                (sx * 0.122, -0.420 + dy, 0.250 + dz + tilt * 0.025),
                (sx * 0.175, -0.396 + dy * 1.4, 0.242 + dz + tilt * 0.05),
            ]
            uv_part(make_tube(f"Whisker_{sx}_{wi}", wpts, [0.0055, 0.004, 0.002], segs=5), Q_CREAM)

    # Sculpted rounded button pink nose
    uv_part(add_sphere("Nose", 0.034, segs=14, rings=10, loc=(0.0, -0.464, 0.270), scale=(1.18, 0.82, 0.88)), Q_PINK)

    # Glossy big cute dark round eyes perched cleanly on cheeks (unobstructed!) with soft upper brow tuft!
    for sx in (-1, 1):
        ec = Vector((sx * 0.106, -0.362, 0.352))
        er = 0.052
        uv_part(add_sphere(f"Eye_{sx}", er, segs=18, rings=12, loc=ec, scale=(0.94, 0.90, 1.0)), Q_EYE, mode="eye", ec=ec, er=er)
        # Cute subtle brow ridge tucked cleanly ABOVE & BEHIND eye (never crossing the eyeball!)
        brow_pts = [
            (sx * 0.072, -0.382, 0.402),
            (sx * 0.112, -0.366, 0.414),
            (sx * 0.148, -0.340, 0.392),
        ]
        uv_part(make_tube(f"Brow_{sx}", brow_pts, [0.010, 0.014, 0.009], segs=6), Q_GOLD)

    # Cupped adorable rounded hamster ears with real hollow inner bowl & rolled outer rim!
    for sx in (-1, 1):
        ear_loc = Vector((sx * 0.132, -0.258, 0.488))
        ear_rot = (math.radians(-16), sx * math.radians(24), sx * math.radians(-26))
        # Outer rolled shell lathe cup
        ear_prof = [
            (0.012, -0.022), (0.056, -0.020), (0.088, -0.008), (0.096, 0.012),
            (0.086, 0.022), (0.072, 0.014), (0.050, 0.002), (0.014, -0.004),
        ]
        # Face cup forward (-Y) by rotating around X by 90 deg
        er_m = Euler(ear_rot, "XYZ").to_matrix() @ Matrix.Rotation(math.radians(90), 3, "X")
        uv_part(make_lathe(f"EarOuter_{sx}", ear_prof, segs=18, loc=ear_loc, rot=er_m.to_euler(), cap_bottom=True), Q_GOLD)
        # Soft pink inner ear dish tucked gently inside cup
        inner_prof = [(0.010, -0.002), (0.044, 0.002), (0.068, 0.010), (0.074, 0.016), (0.048, 0.008), (0.010, 0.003)]
        uv_part(make_lathe(f"EarInner_{sx}", inner_prof, segs=16, loc=ear_loc + er_m @ Vector((0, 0, 0.002)), rot=er_m.to_euler(), cap_bottom=True), Q_PINK)

    # 4 stubby organic rounded legs tucked warmly into body flanks + pink paws with 3 tiny toes!
    paw_specs = [
        ("FL", -1, -0.175, 0.132, 0.068),
        ("FR",  1, -0.175, 0.132, 0.068),
        ("BL", -1,  0.220, 0.148, 0.082),
        ("BR",  1,  0.220, 0.148, 0.082),
    ]
    for pname, sx, py, px, pr in paw_specs:
        # Upper fluffy thigh/shoulder blended deeper inside belly flank
        uv_part(add_sphere(f"Leg_{pname}", pr * 1.18, segs=12, rings=8,
                           loc=(sx * (px - 0.018), py + (0.015 if pname[0] == "B" else -0.008), 0.155),
                           scale=(0.90, 1.12, 1.32)), Q_GOLD if pname[0] == "B" else Q_CREAM)
        # Soft ankle cuff
        uv_part(add_cyl(f"Ankle_{pname}", pr * 0.62, 0.10, verts=12,
                        loc=(sx * px, py, 0.072), r_top=pr * 0.78), Q_CREAM)
        # Plump paw palm cushion
        uv_part(add_sphere(f"Paw_{pname}", pr * 0.72, segs=12, rings=8,
                           loc=(sx * px, py - 0.028, 0.032), scale=(1.02, 1.25, 0.62)), Q_PINK)
        # 3 distinct adorable rounded toes!
        for ti, tx in enumerate([-0.028, 0.0, 0.028]):
            uv_part(add_sphere(f"Toe_{pname}_{ti}", 0.020, segs=8, rings=6,
                               loc=(sx * px + tx, py - 0.078 - (0.008 if ti == 1 else 0.0), 0.022),
                               scale=(0.90, 1.32, 0.85)), Q_PINK)

    # Cute fluffy cream nub tail!
    uv_part(add_sphere("Tail", 0.056, segs=12, rings=8, loc=(0.0, 0.456, 0.242), scale=(0.95, 1.08, 0.92)), Q_CREAM)

    obj = join_parts(parts, "SM_Hamster_Pip")
    # Ensure exact single material & scale/bounds matching collider (~0.56w x 0.96l x 0.58h)
    shift = compute_shift([obj], center_x=True, center_y=True, ground_z=True)
    shift_verts(obj, shift)
    export_fbx([obj], "SM_Hamster_Pip_Forward.fbx",
               features_blender={"NoseTip": Vector((0, -0.49, 0.268)) + shift},
               notes="High-poly smooth adorable Pip (~5.8k tris) keeping exact 2x2 UV quadrants for TEX_Hamster_Pip.png, nose faces -Y_B (= +Z_U).")


def build_kittu_splashed():
    """Smooth flattened pancake cartoon version of the upgraded Pip (~3.8k tris)."""
    clear_scene()
    m_fur = make_mat("MAT_Kittu_Fur", 0xDC8433, roughness=0.72)
    m_cream = make_mat("MAT_Kittu_Cream", 0xF5EDE0, roughness=0.76)
    m_pink = make_mat("MAT_Kittu_Pink", 0xEC8E9D, roughness=0.50)
    m_eye = make_mat("MAT_Kittu_Eye", 0x151110, roughness=0.14, coat=0.6)

    parts = []
    # Smooth flattened lofted body + Syrian saddle stripe
    body_secs = [
        (-0.62, 0.0, 0.048, 0.03, 0.018, 2.0),
        (-0.56, 0.0, 0.052, 0.16, 0.048, 2.1),
        (-0.43, 0.0, 0.056, 0.34, 0.062, 2.2),
        (-0.26, 0.0, 0.054, 0.32, 0.058, 2.1),
        (-0.08, 0.0, 0.056, 0.44, 0.068, 2.1),
        (0.14, 0.0, 0.058, 0.49, 0.070, 2.1),
        (0.36, 0.0, 0.054, 0.43, 0.062, 2.1),
        (0.54, 0.0, 0.044, 0.22, 0.042, 2.0),
        (0.61, 0.0, 0.036, 0.03, 0.016, 2.0),
    ]
    parts.append(make_loft_y("BodyFlat", body_secs, segs=26, mat=m_fur))
    parts.append(add_sphere("SaddleStripe", 1.0, segs=22, rings=12, loc=(0, 0.06, 0.056), scale=(0.495, 0.25, 0.073), mat=m_cream))
    parts.append(add_sphere("MuzzleFlat", 1.0, segs=16, rings=8, loc=(0, -0.56, 0.048), scale=(0.175, 0.105, 0.044), mat=m_cream))
    parts.append(add_sphere("NoseFlat", 1.0, segs=12, rings=8, loc=(0, -0.618, 0.074), scale=(0.052, 0.038, 0.026), mat=m_pink))

    for sx in (-1, 1):
        # Splayed flattened paws with 3 distinct rounded toes!
        for label, px, py, ang in [("F", 0.43, -0.22, 0.42), ("B", 0.42, 0.31, -0.36)]:
            parts.append(add_sphere(f"Paw_{label}_{sx}", 1.0, segs=12, rings=8,
                                    loc=(sx * px, py, 0.028), rot=(0, 0, sx * ang),
                                    scale=(0.125, 0.072, 0.026), mat=m_pink))
            for ti, off in enumerate([-0.035, 0.0, 0.035]):
                dx = math.cos(sx * ang) * 0.125 - math.sin(sx * ang) * off
                dy = math.sin(sx * ang) * 0.125 + math.cos(sx * ang) * off
                parts.append(add_sphere(f"Toe_{label}_{sx}_{ti}", 0.024, segs=8, rings=6,
                                        loc=(sx * px + sx * dx, py + dy, 0.021),
                                        scale=(1.1, 0.9, 0.72), mat=m_pink))
        # Flattened cupped ears
        parts.append(make_lathe(f"Ear_{sx}", [(0.02, 0.0), (0.095, 0.0), (0.115, 0.015), (0.105, 0.032), (0.072, 0.026), (0.02, 0.02)],
                                segs=18, loc=(sx * 0.25, -0.50, 0.026), mat=m_fur, cap_bottom=True))
        parts.append(add_cyl(f"InnerEar_{sx}", 0.068, 0.014, verts=16, loc=(sx * 0.25, -0.50, 0.048), mat=m_pink))
        # Whiskers
        for wi, dz in enumerate([-0.018, 0.0, 0.018]):
            parts.append(make_tube(f"Whisk_{sx}_{wi}",
                                   [(sx * 0.13, -0.57 + dz, 0.056), (sx * 0.25, -0.56 + dz * 2.1, 0.052)],
                                   [0.008, 0.003], segs=6, mat=m_cream))
        # Beveled crisp X dizzy eyes
        parts.append(add_box(f"EyeA_{sx}", (0.12, 0.026, 0.022), loc=(sx * 0.12, -0.43, 0.116), rot=(0, 0, 0.78), mat=m_eye, bevel=0.006, segs=2))
        parts.append(add_box(f"EyeB_{sx}", (0.12, 0.026, 0.022), loc=(sx * 0.12, -0.43, 0.116), rot=(0, 0, -0.78), mat=m_eye, bevel=0.006, segs=2))

    parts.append(add_sphere("TailFlat", 0.066, segs=16, rings=10, loc=(0, 0.628, 0.038), scale=(1.0, 1.1, 0.58), mat=m_cream))
    obj = join_parts(parts, "SM_Kittu_Splashed")
    ground_center_bake([obj], "SM_Kittu_Splashed.fbx", notes="Smooth flattened Kittu pancake matching new Pip silhouette & colors.")


# ===========================================================================
# GROUP B: HERO PUZZLES & HAZARDS
# ===========================================================================
def build_wall_outlet_socket():
    clear_scene()
    m_plate = make_mat("MAT_Outlet_Cream", 0xEFE7D7, roughness=0.32, coat=0.25)
    m_plate_edge = make_mat("MAT_Outlet_Trim", 0xC6BBA5, roughness=0.46)
    m_stand = make_mat("MAT_Outlet_Box", 0x3A4049, roughness=0.48, metallic=0.52)
    m_foot = make_mat("MAT_Outlet_Foot", 0x22262C, roughness=0.66, metallic=0.30)
    m_slot = make_mat("MAT_Outlet_Slot", 0x070609, roughness=0.96)
    m_brass = make_mat("MAT_Outlet_Brass", 0xDCA83A, roughness=0.26, metallic=0.90)
    m_conduit = make_mat("MAT_Outlet_Conduit", 0x5C646E, roughness=0.38, metallic=0.82)
    m_led = make_mat("MAT_Outlet_Led", 0xDF1414, roughness=0.14, emission_hex=0xFF1414, emission_strength=2.2, coat=0.8)

    parts = []
    # Flanged rounded base plinth + steel junction box
    parts.append(add_box("BaseFoot", (1.22, 0.78, 0.14), loc=(0, 0, 0.07), mat=m_foot, bevel=0.045, segs=2))
    parts.append(add_box("BoxBody", (1.06, 0.62, 1.18), loc=(0, 0, 0.66), mat=m_stand, bevel=0.06, segs=2))
    # Rear molded mounting ears + bolts
    for sx in (-1, 1):
        parts.append(add_box(f"Ear_{sx}", (0.12, 0.06, 0.24), loc=(sx * 0.56, 0.28, 0.66), mat=m_conduit, bevel=0.02, segs=2))
        parts.append(add_cyl(f"SideBolt_{sx}", 0.042, 0.05, verts=16, loc=(sx * 0.535, 0.0, 0.92), rot=(0, math.pi / 2, 0), mat=m_brass, bevel=0.008))
    # Side conduit stub & compression nut
    parts.append(add_cyl("ConduitStub", 0.105, 0.24, verts=32, loc=(0, 0.39, 0.62), rot=(math.pi / 2, 0, 0), mat=m_conduit, bevel=0.015))
    parts.append(add_cyl("ConduitNut", 0.135, 0.07, verts=6, loc=(0, 0.32, 0.62), rot=(math.pi / 2, 0, 0), mat=m_brass, bevel=0.012))
    # Softly pillowed curved cream Decora faceplate + trim border
    parts.append(add_box("PlateTrim", (0.94, 0.06, 1.06), loc=(0, -0.32, 0.62), mat=m_plate_edge, bevel=0.025, segs=2))
    parts.append(add_box("FacePlate", (0.86, 0.085, 0.98), loc=(0, -0.345, 0.62), mat=m_plate, bevel=0.042, segs=2))
    # Recessed rounded circular duplex boss framing the prong slots
    parts.append(add_cyl("OutletBoss", 0.31, 0.032, verts=40, loc=(0, -0.376, 0.56), rot=(math.pi / 2, 0, 0), mat=m_plate_edge, bevel=0.010))
    # Brass mounting screws with crisp slots
    for sz in (0.19, 1.05):
        parts.append(add_cyl(f"Screw_{sz}", 0.042, 0.026, verts=20, loc=(0, -0.388, sz), rot=(math.pi / 2, 0, 0), mat=m_brass, bevel=0.007))
        parts.append(add_box(f"ScrewSlot_{sz}", (0.062, 0.014, 0.012), loc=(0, -0.398, sz), rot=(0, 0.32, 0), mat=m_slot, smooth=True))
    # Exact polarized prong slots at ±0.16, z=0.62 & ground D-hole at (0, -0.34, 0.39)!
    parts.append(add_box("SlotLeft", (0.062, 0.14, 0.23), loc=(-0.16, -0.338, 0.62), mat=m_slot, bevel=0.010, segs=2))
    parts.append(add_box("SlotRight", (0.062, 0.14, 0.23), loc=(0.16, -0.338, 0.62), mat=m_slot, bevel=0.010, segs=2))
    parts.append(add_box("SlotLTrim", (0.095, 0.028, 0.27), loc=(-0.16, -0.378, 0.62), mat=m_plate_edge, bevel=0.008, segs=2))
    parts.append(add_box("SlotRTrim", (0.095, 0.028, 0.27), loc=(0.16, -0.378, 0.62), mat=m_plate_edge, bevel=0.008, segs=2))
    parts.append(add_cyl("GroundHole", 0.060, 0.14, verts=28, loc=(0, -0.338, 0.39), rot=(math.pi / 2, 0, 0), mat=m_slot, bevel=0.008))
    parts.append(add_torus("GroundBezel", 0.066, 0.014, maj_seg=28, min_seg=10, loc=(0, -0.386, 0.39), rot=(math.pi / 2, 0, 0), mat=m_plate_edge))
    # Top rounded chrome-rimmed domed red LED bezel at exact (0, -0.18, 1.39)!
    parts.append(add_cyl("LedCollar", 0.135, 0.09, verts=36, loc=(0, -0.18, 1.29), mat=m_conduit, bevel=0.018))
    parts.append(add_torus("LedRing", 0.118, 0.022, maj_seg=32, min_seg=12, loc=(0, -0.18, 1.34), mat=m_brass))
    parts.append(add_sphere("LedDome", 0.105, segs=28, rings=16, loc=(0, -0.18, 1.385), scale=(1.0, 1.0, 0.65), mat=m_led))

    obj = join_parts(parts, "SM_Wall_Outlet_Socket")
    export_fbx([obj], "SM_Wall_Outlet_Socket.fbx",
               features_blender={
                   "OutletFrontFace": (0, -0.375, 0.62),
                   "SlotCenter": (0, -0.34, 0.62),
                   "SlotLeft": (-0.16, -0.34, 0.62),
                   "SlotRight": (0.16, -0.34, 0.62),
                   "GroundHole": (0, -0.34, 0.39),
                   "LedBezelCenter": (0, -0.18, 1.39),
               },
               notes="High-poly beveled industrial outlet; exact Slot/Ground/LED coordinates preserved.")


def build_power_plug():
    clear_scene()
    m_yellow = make_mat("MAT_Plug_Rubber", 0xF5B00A, roughness=0.38, coat=0.18)
    m_dark = make_mat("MAT_Plug_Boot", 0x1D2026, roughness=0.68)
    m_metal = make_mat("MAT_Plug_Prong", 0xD8A842, roughness=0.20, metallic=0.95)
    m_hole = make_mat("MAT_Plug_Hole", 0x111216, roughness=0.92)

    parts = []
    # Ergonomic rounded molded rubber grip (lofted oval waist with smooth curves)
    grip_secs = [
        (-0.22, 0.0, 0.15, 0.285, 0.145, 3.2),
        (-0.15, 0.0, 0.15, 0.265, 0.135, 2.8),
        (-0.02, 0.0, 0.15, 0.240, 0.125, 2.4),  # subtle finger concavity!
        (0.10, 0.0, 0.15, 0.262, 0.136, 2.6),
        (0.21, 0.0, 0.15, 0.232, 0.124, 2.4),
        (0.25, 0.0, 0.15, 0.158, 0.100, 2.0),
    ]
    parts.append(make_loft_y("PlugGrip", grip_secs, segs=36, mat=m_yellow))
    # Safety front collar flange at exact y=-0.25
    parts.append(add_box("FrontCollar", (0.58, 0.055, 0.30), loc=(0, -0.228, 0.15), mat=m_dark, bevel=0.022, segs=3))
    # 4 rounded tactile finger-grip ribs on each side
    for gy in (-0.11, -0.04, 0.03, 0.10):
        for sx in (-1, 1):
            parts.append(add_cyl(f"Rib_{sx}_{gy}", 0.020, 0.22, verts=16, loc=(sx * 0.252, gy, 0.15), mat=m_dark))
    # Ribbed tapered flexible strain-relief boot ending smoothly at y=+0.52!
    boot_prof = [
        (0.112, 0.0), (0.115, 0.04), (0.088, 0.055), (0.102, 0.09), (0.076, 0.105),
        (0.088, 0.14), (0.066, 0.155), (0.076, 0.19), (0.058, 0.21), (0.054, 0.28),
    ]
    parts.append(make_lathe("StrainBoot", boot_prof, segs=32, loc=(0, 0.24, 0.15), rot=(-math.pi / 2, 0, 0), mat=m_dark, cap_top=True))
    # Beveled brass blade prongs at exact x=±0.16 extending to y=-0.52!
    for sx in (-1, 1):
        parts.append(add_box(f"Prong_{sx}", (0.048, 0.28, 0.138), loc=(sx * 0.16, -0.38, 0.15), mat=m_metal, bevel=0.010, segs=2))
        parts.append(add_cyl(f"ProngHole_{sx}", 0.020, 0.056, verts=16, loc=(sx * 0.16, -0.455, 0.15), rot=(0, math.pi / 2, 0), mat=m_hole))

    obj = join_parts(parts, "SM_Power_Plug")
    ground_center_bake([obj], "SM_Power_Plug.fbx", center_x=True, center_y=False, ground_z=True,
                       features={
                           "ProngTip": (0, -0.52, 0.15),
                           "FaceCollarFront": (0, -0.25, 0.15),
                           "BootTip": (0, 0.52, 0.15),
                           "CenterGrip": (0, 0.0, 0.15),
                       },
                       notes="Ergonomic molded plug with finger ribs & brass prongs; exact ProngTip/BootTip coords preserved.")


def _make_braided_rope_segment(name_prefix, p0, p1, radius, mat, strands=3, turns=3.5, steps=22, sag=0.02):
    """Build true helical braided multi-strand rope segment between p0 and p1."""
    v0, v1 = Vector(p0), Vector(p1)
    d = v1 - v0
    ax = d.normalized()
    up = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((1, 0, 0))
    u = (up - ax * up.dot(ax)).normalized()
    v = ax.cross(u).normalized()
    objs = []
    for s in range(strands):
        ph = 2.0 * math.pi * s / strands
        pts = []
        for i in range(steps + 1):
            t = i / steps
            base = v0.lerp(v1, t)
            base.z -= math.sin(t * math.pi) * sag
            ang = ph + 2.0 * math.pi * turns * t
            pts.append(base + u * (math.cos(ang) * radius * 0.52) + v * (math.sin(ang) * radius * 0.52))
        objs.append(make_tube(f"{name_prefix}_S{s}", pts, radius * 0.52, segs=7, mat=mat))
    return objs


def _build_retainer_state(state_name, stage):
    m_wood = make_mat("MAT_Ret_Oak", 0x764B26, roughness=0.72)
    m_iron = make_mat("MAT_Ret_Iron", 0x3A4049, roughness=0.36, metallic=0.88)
    m_brass = make_mat("MAT_Ret_Brass", 0xDCA83A, roughness=0.26, metallic=0.90)
    m_rope = make_mat("MAT_Ret_Rope", 0xD4AF6E, roughness=0.88)
    m_chew = make_mat("MAT_Ret_ChewBand", 0xF8BA08, roughness=0.45, emission_hex=0xEE9F00, emission_strength=0.6)

    parts = []
    # Routed oak floor cleat & turned anchor peg
    parts.append(add_box("CleatBase", (0.58, 0.44, 0.12), loc=(0, -0.3375, 0.06), mat=m_wood, bevel=0.025, segs=3))
    parts.append(add_cyl("PegCollar", 0.14, 0.05, verts=28, loc=(0, -0.3375, 0.14), mat=m_iron, bevel=0.01))
    peg_prof = [(0.088, 0.0), (0.095, 0.06), (0.082, 0.18), (0.105, 0.25), (0.096, 0.30), (0.0, 0.32)]
    parts.append(make_lathe("OakPeg", peg_prof, segs=28, loc=(0, -0.3375, 0.13), mat=m_wood))
    # Iron book wall-plate + hex bolts + brass eye-bolt ring facing +Y_B (= -Z_U)
    parts.append(add_box("WallPlate", (0.48, 0.08, 0.40), loc=(0, 0.5175, 0.96), mat=m_iron, bevel=0.022, segs=2))
    for sx in (-1, 1):
        parts.append(add_cyl(f"HexBolt_{sx}", 0.040, 0.05, verts=6, loc=(sx * 0.15, 0.468, 0.96), rot=(math.pi / 2, 0, 0), mat=m_brass, bevel=0.006))
    parts.append(add_cyl("EyeStem", 0.045, 0.12, verts=20, loc=(0, 0.46, 0.98), rot=(math.pi / 2, 0, 0), mat=m_brass))
    parts.append(add_torus("BookRing", 0.095, 0.026, maj_seg=32, min_seg=12, loc=(0, 0.4225, 0.98), rot=(0, math.pi / 2, 0), mat=m_brass))
    # Rope anchor collar on peg
    parts.append(add_torus("PegWrap", 0.096, 0.030, maj_seg=28, min_seg=10, loc=(0, -0.31, 0.32), mat=m_rope))

    p_bot = Vector((0, -0.25, 0.34))
    p_top = Vector((0, 0.41, 0.97))
    if stage == 100:
        parts.extend(_make_braided_rope_segment("RopeFull", p_bot, p_top, 0.068, m_rope, strands=3, turns=3.2, steps=22, sag=0.03))
        mid = p_bot.lerp(p_top, 0.5)
        ax = (p_top - p_bot).normalized()
        q = Vector((0, 0, 1)).rotation_difference(ax).to_euler()
        parts.append(add_cyl("ChewBand", 0.088, 0.22, verts=28, loc=mid, rot=q, mat=m_chew, bevel=0.015))
    elif stage == 50:
        p_m1 = p_bot.lerp(p_top, 0.44)
        p_m2 = p_bot.lerp(p_top, 0.56)
        parts.extend(_make_braided_rope_segment("RopeLow", p_bot, p_m1, 0.066, m_rope, strands=3, turns=1.8, steps=12, sag=0.015))
        parts.extend(_make_braided_rope_segment("RopeHigh", p_m2, p_top, 0.066, m_rope, strands=3, turns=1.8, steps=12, sag=0.015))
        parts.extend(_make_braided_rope_segment("CoreFray", p_m1, p_m2, 0.030, m_chew, strands=2, turns=1.0, steps=8, sag=0.005))
        # Curled frayed loose strands
        for fi, (ang, dz) in enumerate([(0.4, 0.06), (2.2, -0.04), (4.1, 0.03)]):
            fp0 = p_m1 + Vector((math.cos(ang) * 0.03, math.sin(ang) * 0.03, 0))
            parts.append(make_tube(f"Fray_{fi}", [fp0, fp0 + Vector((math.cos(ang) * 0.09, math.sin(ang) * 0.05, dz))], [0.018, 0.005], segs=8, mat=m_rope))
    else:
        p_s1 = p_bot + Vector((0, 0.06, -0.10))
        p_s2 = p_top + Vector((0, -0.09, -0.16))
        parts.extend(_make_braided_rope_segment("StubLow", p_bot, p_s1, 0.060, m_rope, strands=3, turns=1.0, steps=8, sag=0.02))
        parts.extend(_make_braided_rope_segment("StubHigh", p_top, p_s2, 0.060, m_rope, strands=3, turns=1.0, steps=8, sag=0.02))

    return join_parts(parts, state_name)


def build_book_rope_retainer():
    clear_scene()
    s100 = _build_retainer_state("State_100", 100)
    s50 = _build_retainer_state("State_50", 50)
    s0 = _build_retainer_state("State_0", 0)
    objs = [s100, s50, s0]
    shift_z = -min((o.matrix_world @ v.co).z for o in objs for v in o.data.vertices)
    for o in objs:
        shift_verts(o, Vector((0, 0, shift_z)))
    export_fbx(objs, "SM_Book_Rope_Retainer.fbx",
               features_blender={
                   "PegCenter": (0, -0.3375, 0.06 + shift_z),
                   "BookRingAnchor": (0, 0.4225, 0.98 + shift_z),
                   "ChewMiddle": (0, 0.0825, 0.64 + shift_z),
               },
               notes="3 chew states with true 3-strand helical braided rope, routed oak cleat & brass eye-bolt.")


def build_bottle_stand():
    clear_scene()
    m_wood = make_mat("MAT_Stand_Oak", 0x724926, roughness=0.72)
    m_wood_d = make_mat("MAT_Stand_DarkOak", 0x452A14, roughness=0.80)
    m_steel = make_mat("MAT_Stand_Steel", 0x4B535E, roughness=0.34, metallic=0.86)
    m_brass = make_mat("MAT_Stand_Brass", 0xDCA83A, roughness=0.26, metallic=0.90)

    parts = []
    # Routed beveled oak plinth + recessed dark molding + 4 corner rubber pads
    parts.append(add_box("BasePlinth", (2.16, 0.56, 0.14), loc=(0, -0.82, 0.09), mat=m_wood, bevel=0.032, segs=3))
    parts.append(add_box("BaseTrim", (2.00, 0.44, 0.045), loc=(0, -0.82, 0.175), mat=m_wood_d, bevel=0.014, segs=2))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(add_cyl(f"Foot_{sx}_{sy}", 0.075, 0.025, verts=20, loc=(sx * 0.92, -0.82 + sy * 0.18, 0.0125), mat=m_wood_d, bevel=0.006))
        # Stepped steel mounting flanges + bolts
        parts.append(add_cyl(f"Flange_{sx}", 0.155, 0.06, verts=32, loc=(sx * 0.86, -0.82, 0.21), mat=m_steel, bevel=0.012))
        parts.append(add_cyl(f"Collar_{sx}", 0.098, 0.11, verts=28, loc=(sx * 0.86, -0.82, 0.28), mat=m_brass, bevel=0.010))
        # Diagonal brace strut
        parts.append(make_tube(f"Brace_{sx}", [(sx * 0.86, -0.98, 0.18), (sx * 0.86, -0.82, 0.95)], 0.036, segs=18, mat=m_steel))
    # Smooth curved continuous tubular steel gantry arch (swept elbow bends!)
    arch_pts = [( -0.86, -0.82, 0.22), (-0.86, -0.82, 2.02)]
    for i in range(13):
        a = math.pi - math.pi * 0.5 * (i / 12.0)
        arch_pts.append((-0.58 + math.cos(a) * 0.28, -0.82, 2.02 + math.sin(a) * 0.28))
    for i in range(13):
        a = math.pi * 0.5 - math.pi * 0.5 * (i / 12.0)
        arch_pts.append((0.58 + math.cos(a) * 0.28, -0.82, 2.02 + math.sin(a) * 0.28))
    arch_pts.append((0.86, -0.82, 0.22))
    parts.append(make_tube("GantryArch", arch_pts, 0.062, segs=18, mat=m_steel))
    # Turned decorative brass finials atop arch elbows
    for sx in (-1, 1):
        fin_prof = [(0.068, 0.0), (0.088, 0.03), (0.045, 0.06), (0.098, 0.13), (0.092, 0.19), (0.042, 0.24), (0.0, 0.26)]
        parts.append(make_lathe(f"Finial_{sx}", fin_prof, segs=28, loc=(sx * 0.82, -0.82, 2.26), mat=m_brass))
    # Swept curved cantilevered boom arm reaching forward to exact (0, 0, 2.30)
    boom_pts = [(0, -0.88, 2.30), (0, -0.45, 2.30), (0, 0.0, 2.30)]
    parts.append(make_tube("BoomArm", boom_pts, 0.056, segs=28, mat=m_steel))
    parts.append(add_cyl("SaddleClamp", 0.105, 0.14, verts=32, loc=(0, -0.82, 2.30), rot=(0, math.pi / 2, 0), mat=m_brass, bevel=0.015))
    parts.append(add_cyl("BoomDrop", 0.046, 0.18, verts=24, loc=(0, 0.0, 2.20), mat=m_brass, bevel=0.008))
    # Exact brass swing eyelet centered at (0, 0, 2.05)!
    parts.append(add_torus("SwingEyelet", 0.082, 0.024, maj_seg=36, min_seg=14, loc=(0, 0.0, 2.05), rot=(math.pi / 2, 0, 0), mat=m_brass))

    obj = join_parts(parts, "SM_Bottle_Stand")
    export_fbx([obj], "SM_Bottle_Stand.fbx",
               features_blender={
                   "BottleSwingPivot": (0.0, 0.0, 1.95),
                   "SwingEyeletCenter": (0.0, 0.0, 2.05),
                   "BaseCenter": (0.0, -0.82, 0.0),
               },
               notes="Turned oak base, curved continuous tubular steel gantry arch & brass eyelet at y_U=2.05.")


def build_ceramic_water_basin():
    clear_scene()
    m_cer = make_mat("MAT_CeramicWhite", 0xF4F5F7, roughness=0.14, coat=0.75)
    m_rim_blue = make_mat("MAT_CeramicRim", 0x3A74AB, roughness=0.16, coat=0.80)
    m_wat = make_mat("MAT_BasinWater", 0x249EC8, roughness=0.04, metallic=0.03, coat=1.0,
                     albedo_tex=os.path.join(TEX_DIR, "TEX_Water_Ripple.png"),
                     normal_tex=os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png"), normal_strength=0.6)

    # Silky 48-seg lathe thick porcelain bowl with footed ring base + plump rolled cobalt rim!
    outer_prof = [
        (0.0, 0.022), (0.36, 0.022), (0.40, 0.0), (0.47, 0.0), (0.50, 0.032),
        (0.56, 0.075), (0.64, 0.145), (0.70, 0.245), (0.735, 0.345), (0.71, 0.365),
        (0.65, 0.345), (0.615, 0.235), (0.545, 0.142), (0.44, 0.078), (0.30, 0.056), (0.0, 0.052),
    ]
    bowl = make_lathe("BowlBody", outer_prof, segs=48, mat=m_cer)
    # Rolled glossy cobalt-blue rim torus seamlessly crowning the porcelain lip
    rim = add_torus("CobaltRim", 0.702, 0.048, maj_seg=48, min_seg=18, loc=(0, 0, 0.368), mat=m_rim_blue)
    # Concentric wavy water surface disc at exact z=0.27 with planar 0..1 UVs
    bm = bmesh.new()
    rings = 10
    segs = 48
    max_r = 0.655
    center = bm.verts.new((0, 0, 0.272))
    ring_vs = []
    for ri in range(1, rings + 1):
        rr = max_r * (ri / rings)
        dz = 0.005 * math.sin(rr * 22.0) * (1.0 - ri / (rings + 2.0))
        row = []
        for si in range(segs):
            th = 2.0 * math.pi * si / segs
            row.append(bm.verts.new((math.cos(th) * rr, math.sin(th) * rr, 0.27 + dz)))
        ring_vs.append(row)
    for si in range(segs):
        sn = (si + 1) % segs
        bm.faces.new((center, ring_vs[0][si], ring_vs[0][sn]))
    for ri in range(rings - 1):
        for si in range(segs):
            sn = (si + 1) % segs
            bm.faces.new((ring_vs[ri][si], ring_vs[ri][sn], ring_vs[ri + 1][sn], ring_vs[ri + 1][si]))
    water = link_mesh_obj("WaterDisc", bm, m_wat, smooth=True)
    set_planar_uv(water, -max_r, max_r, -max_r, max_r)
    set_box_uv(bowl, scale=0.8)
    set_box_uv(rim, scale=0.8)

    obj = join_parts([bowl, rim, water], "SM_Ceramic_Water_Basin")
    ground_center_bake([obj], "SM_Ceramic_Water_Basin.fbx",
                       features={"WaterSurfaceCenter": (0, 0, 0.27)},
                       notes="48-seg smooth lathe porcelain bowl with rolled cobalt rim & wavy planar-UV water disc.")


def build_glue_trap_board():
    clear_scene()
    m_card = make_mat("MAT_Glue_Tray", 0xF1E7D0, roughness=0.78)
    m_kraft = make_mat("MAT_Glue_Kraft", 0xC69F6D, roughness=0.86)
    m_rim = make_mat("MAT_Glue_RimRed", 0xC43326, roughness=0.50, coat=0.15)
    m_glue = make_mat("MAT_Glue_Amber", 0xE69E14, roughness=0.04, metallic=0.02, coat=1.0,
                      albedo_tex=os.path.join(TEX_DIR, "TEX_Glue_Amber.png"),
                      normal_tex=os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png"), normal_strength=0.9)
    m_crumb = make_mat("MAT_Glue_Crumb", 0x5C3E22, roughness=0.84)
    m_seed = make_mat("MAT_Glue_Seed", 0x221E1B, roughness=0.58)

    parts = []
    # Folded beveled cardboard base tray + kraft underside + raised rolled red warning walls
    parts.append(add_box("KraftBase", (2.14, 1.94, 0.030), loc=(0, 0, 0.015), mat=m_kraft, bevel=0.010, segs=2))
    parts.append(add_box("TrayFloor", (2.06, 1.86, 0.032), loc=(0, 0, 0.042), mat=m_card, bevel=0.010, segs=2))
    for sy in (-1, 1):
        parts.append(add_box(f"WallY_{sy}", (2.12, 0.09, 0.115), loc=(0, sy * 0.925, 0.062), mat=m_rim, bevel=0.022, segs=3))
    for sx in (-1, 1):
        parts.append(add_box(f"WallX_{sx}", (0.09, 1.90, 0.115), loc=(sx * 1.025, 0, 0.062), mat=m_rim, bevel=0.022, segs=3))
    # Cute folded corner reinforcement gussets
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(add_cyl(f"Corner_{sx}_{sy}", 0.06, 0.118, verts=20, loc=(sx * 1.01, sy * 0.91, 0.062), mat=m_card, bevel=0.010))

    # High-res smoothly undulating organic honey-amber adhesive pool (24x20) with planar 0..1 UVs!
    bm = bmesh.new()
    nx, ny = 24, 20
    hx, hy = 0.955, 0.855
    grid = []
    for j in range(ny + 1):
        v = j / ny
        y = -hy + 2.0 * hy * v
        row = []
        for i in range(nx + 1):
            u = i / nx
            x = -hx + 2.0 * hx * u
            edge = min(u, 1.0 - u, v, 1.0 - v)
            meniscus = 0.018 * math.exp(-edge * 18.0)
            wave = (0.008 * math.sin(x * 5.2 + y * 2.8) +
                    0.006 * math.cos(y * 6.4 - x * 3.1) +
                    0.004 * math.sin((x * x + y * y) * 9.0))
            row.append(bm.verts.new((x, y, 0.082 + wave + meniscus)))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    glue = link_mesh_obj("GluePool", bm, m_glue, smooth=True)
    set_planar_uv(glue, -hx, hx, -hy, hy)
    parts.append(glue)

    # Organic crumbs & glossy sunflower seeds stuck in adhesive
    rng = random.Random(42)
    for k in range(9):
        cx, cy = rng.uniform(-0.72, 0.72), rng.uniform(-0.60, 0.60)
        parts.append(add_sphere(f"Crumb_{k}", rng.uniform(0.025, 0.052), segs=10, rings=6,
                                loc=(cx, cy, 0.086), scale=(1.2, 0.9, 0.55), mat=m_crumb))
    for k, (sx, sy, rotz) in enumerate([(-0.34, -0.22, 0.5), (0.48, 0.18, -0.9), (0.12, -0.45, 1.2)]):
        parts.append(add_sphere(f"Seed_{k}", 0.045, segs=12, rings=8, loc=(sx, sy, 0.092),
                                rot=(0, 0, rotz), scale=(1.8, 0.95, 0.52), mat=m_seed))

    for p in parts:
        if p.name != "GluePool":
            set_box_uv(p, scale=0.8)
    obj = join_parts(parts, "SM_Glue_Trap_Board")
    ground_center_bake([obj], "SM_Glue_Trap_Board.fbx",
                       features={"GlueCenter": (0, 0, 0.082)},
                       notes="Beveled cardboard glue tray + organic wavy honey-amber pool (planar 0..1 UVs on MAT_Glue_Amber).")


def build_vacuum_hose():
    clear_scene()
    m_hose = make_mat("MAT_Vac_Hose", 0x353B44, roughness=0.58)
    m_rib = make_mat("MAT_Vac_Rib", 0x1A1D23, roughness=0.72)
    m_hood = make_mat("MAT_Vac_HoodRed", 0xD22626, roughness=0.26, metallic=0.18, coat=0.70)
    m_nozzle = make_mat("MAT_Vac_Nozzle", 0x5A6270, roughness=0.34, metallic=0.62)
    m_cavity = make_mat("MAT_Vac_DarkCavity", 0x09080C, roughness=0.96)
    m_roller = make_mat("MAT_Vac_Brush", 0xF5B218, roughness=0.52)
    m_chrome = make_mat("MAT_Vac_Chrome", 0xCFD5DD, roughness=0.18, metallic=0.94)

    parts = []
    # Smooth curved streamlined red nozzle hood (beveled lofted profile!)
    hood_secs = [
        (-1.12, 0.0, 0.22, 0.66, 0.16, 4.0),
        (-1.02, 0.0, 0.25, 0.68, 0.20, 3.6),
        (-0.82, 0.0, 0.29, 0.67, 0.24, 3.2),
        (-0.56, 0.0, 0.27, 0.54, 0.21, 2.8),
        (-0.36, 0.0, 0.25, 0.26, 0.18, 2.2),
    ]
    parts.append(make_loft_y("NozzleHood", hood_secs, segs=26, mat=m_hood))
    # Lower grey bumper skirt & dark recessed suction mouth cavity facing -Y
    parts.append(add_box("LowerSkirt", (1.36, 0.62, 0.11), loc=(0, -0.82, 0.085), mat=m_nozzle, bevel=0.032, segs=3))
    parts.append(add_box("IntakeCavity", (1.16, 0.28, 0.24), loc=(0, -1.03, 0.20), mat=m_cavity, bevel=0.020, segs=2))
    # Top chrome intake trim bars & headlight bezel
    for bx in (-0.36, -0.18, 0.0, 0.18, 0.36):
        parts.append(add_box(f"TopRib_{bx}", (0.04, 0.28, 0.03), loc=(bx, -0.80, 0.51), mat=m_chrome, bevel=0.010, segs=2))
    parts.append(add_box("HeadlightStrip", (0.76, 0.06, 0.055), loc=(0, -1.11, 0.35), mat=m_chrome, bevel=0.018, segs=2))

    # Spinning helical yellow roller brush tucked inside mouth cavity!
    parts.append(add_cyl("BrushCore", 0.068, 1.12, verts=28, loc=(0, -0.96, 0.16), rot=(0, math.pi / 2, 0), mat=m_nozzle))
    for ph in (0.0, math.pi):
        hpts = make_helix_pts((0, -0.96, 0.16), (1, 0, 0), 1.06, 0.078, turns=4.5, steps=36, phase=ph)
        parts.append(make_tube(f"BrushBristle_{ph:.1f}", hpts, 0.026, segs=7, mat=m_roller))

    # Smooth 36-seg side wheels with rubber tires & chrome hubcaps
    for sx in (-1, 1):
        parts.append(add_cyl(f"Tire_{sx}", 0.195, 0.11, verts=28, loc=(sx * 0.675, -0.70, 0.195), rot=(0, math.pi / 2, 0), mat=m_rib, bevel=0.022, segs=2))
        parts.append(add_cyl(f"Hub_{sx}", 0.115, 0.125, verts=22, loc=(sx * 0.675, -0.70, 0.195), rot=(0, math.pi / 2, 0), mat=m_chrome, bevel=0.014, segs=1))

    # Smooth ribbed flexible bellows hose (continuous sine-corrugated tube along graceful S-curve!)
    hose_steps = 52
    hose_pts = []
    hose_rads = []
    for i in range(hose_steps + 1):
        t = i / hose_steps
        y = -0.36 + 1.48 * t
        z = 0.28 + 0.56 * math.sin(t * math.pi) ** 1.15 + 0.08 * t
        x = 0.0
        hose_pts.append((x, y, z))
        pleat = 1.0 + 0.155 * math.sin(t * 18.0 * 2.0 * math.pi) if 0.06 < t < 0.94 else 1.0
        hose_rads.append(0.185 * pleat)
    parts.append(make_tube("BellowsHose", hose_pts, hose_rads, segs=14, mat=m_hose))
    # Transition swivel cuffs (chrome front collar + rear canister collar)
    parts.append(add_cyl("SwivelCuffFront", 0.215, 0.18, verts=32, loc=(0, -0.35, 0.27), rot=(math.radians(72), 0, 0), mat=m_chrome, bevel=0.02))
    parts.append(add_cyl("CanisterCollar", 0.255, 0.20, verts=36, loc=(0, 1.06, 0.34), rot=(math.radians(80), 0, 0), mat=m_nozzle, bevel=0.025))
    parts.append(add_torus("CanisterRing", 0.258, 0.032, maj_seg=36, min_seg=12, loc=(0, 1.12, 0.34), rot=(math.pi / 2, 0, 0), mat=m_chrome))

    obj = join_parts(parts, "SM_Vacuum_Hose")
    shift = compute_shift([obj], center_x=True, center_y=True, ground_z=True)
    shift_verts(obj, shift)
    export_fbx([obj], "SM_Vacuum_Hose.fbx",
               features_blender={
                   "NozzleMouthCenter": Vector((0, -1.08, 0.22)) + shift,
                   "CanisterEnd": Vector((0, 1.14, 0.34)) + shift,
               },
               notes="Continuous pleated bellows hose + curved red hood + helical roller brush + 36-seg wheels.")


def build_hair_dryer_vent():
    clear_scene()
    m_cast = make_mat("MAT_Vent_CastIron", 0x323740, roughness=0.42, metallic=0.80)
    m_slat = make_mat("MAT_Vent_Steel", 0x828B99, roughness=0.28, metallic=0.90)
    m_cavity = make_mat("MAT_Vent_Cavity", 0x160805, roughness=0.96)
    m_coil = make_mat("MAT_Vent_Coil", 0xE63400, roughness=0.18, emission_hex=0xFF3A00, emission_strength=3.4)
    m_collar = make_mat("MAT_Vent_Collar", 0xBA482D, roughness=0.38, metallic=0.58)
    m_cer = make_mat("MAT_Vent_Ceramic", 0xE6E0D6, roughness=0.55)

    parts = []
    # Chamfered heavy stamped steel outer frame centered strictly at (0,0)
    for sy in (-1, 1):
        parts.append(add_box(f"FrameY_{sy}", (1.68, 0.19, 0.42), loc=(0, sy * 0.745, 0.21), mat=m_cast, bevel=0.042, segs=3))
    for sx in (-1, 1):
        parts.append(add_box(f"FrameX_{sx}", (0.19, 1.68, 0.42), loc=(sx * 0.745, 0, 0.21), mat=m_cast, bevel=0.042, segs=3))
    parts.append(add_box("ChamberFloor", (1.42, 1.42, 0.08), loc=(0, 0, 0.04), mat=m_cavity))
    # Corner recessed socket-head fasteners
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(add_cyl(f"Bolt_{sx}_{sy}", 0.056, 0.06, verts=24, loc=(sx * 0.73, sy * 0.73, 0.41), mat=m_slat, bevel=0.012))
            parts.append(add_cyl(f"BoltHex_{sx}_{sy}", 0.028, 0.04, verts=6, loc=(sx * 0.73, sy * 0.73, 0.428), mat=m_cavity))
    # 3 true helical glowing nichrome heating coils inside deep recessed cavity!
    for ci, cy in enumerate([-0.40, 0.0, 0.40]):
        hpts = make_helix_pts((0.0, cy, 0.19), (1, 0, 0), 1.24, 0.068, turns=9.0, steps=48)
        parts.append(make_tube(f"HeatCoil_{ci}", hpts, 0.020, segs=5, mat=m_coil))
        for sx in (-1, 1):
            parts.append(add_cyl(f"Insulator_{ci}_{sx}", 0.052, 0.09, verts=16, loc=(sx * 0.63, cy, 0.19), rot=(0, math.pi / 2, 0), mat=m_cer, bevel=0.01, segs=1))
    # Curved beveled brushed steel louver slats above glowing coils
    for li, ly in enumerate([-0.50, -0.25, 0.0, 0.25, 0.50]):
        parts.append(add_box(f"Louver_{li}", (1.36, 0.095, 0.055), loc=(0, ly, 0.355), rot=(math.radians(24), 0, 0), mat=m_slat, bevel=0.016, segs=2))
    # Turned flanged cable collar pointing +X_B (= Unity -X) at exact (1.04, 0, 0.215)!
    collar_prof = [(0.16, 0.0), (0.18, 0.04), (0.145, 0.06), (0.145, 0.18), (0.175, 0.20), (0.175, 0.25), (0.10, 0.25), (0.10, 0.0)]
    parts.append(make_lathe("CableCollar", collar_prof, segs=36, loc=(0.81, 0, 0.215), rot=(0, math.pi / 2, 0), mat=m_collar))

    obj = join_parts(parts, "SM_Hair_Dryer_Vent")
    # Preserve exact centered grate (0,0) and z_min = 0!
    shift_z = -min(v.co.z for v in obj.data.vertices)
    shift_verts(obj, Vector((0, 0, shift_z)))
    export_fbx([obj], "SM_Hair_Dryer_Vent.fbx",
               features_blender={
                   "GrateCenter": (0, 0, 0.315 + shift_z),
                   "CableCollar": (1.04, 0, 0.215 + shift_z),
               },
               notes="Stamped steel vent frame + beveled louvers + 3 true helical glowing nichrome coils.")


def build_roomba_bot():
    clear_scene()
    m_body = make_mat("MAT_Roomba_Body", 0x1E222A, roughness=0.30, metallic=0.40, coat=0.45)
    m_top = make_mat("MAT_Roomba_Top", 0x3A4352, roughness=0.20, metallic=0.68, coat=0.60)
    m_red = make_mat("MAT_Roomba_Danger", 0xEA1414, roughness=0.14, emission_hex=0xFF1414, emission_strength=2.6)
    m_amber = make_mat("MAT_Roomba_Ring", 0xF88C00, roughness=0.20, emission_hex=0xFF8C00, emission_strength=2.0)
    m_brush = make_mat("MAT_Roomba_Brush", 0xDE2B3A, roughness=0.62)
    m_rubber = make_mat("MAT_Roomba_Rubber", 0x121418, roughness=0.86)
    m_brass = make_mat("MAT_Roomba_Contact", 0xDCA83A, roughness=0.26, metallic=0.92)

    parts = []
    # 48-seg silky domed chassis disc centered strictly at (0,0)!
    body_prof = [
        (0.0, 0.045), (0.58, 0.045), (0.63, 0.070), (0.648, 0.145),
        (0.645, 0.215), (0.612, 0.268), (0.515, 0.295), (0.0, 0.305),
    ]
    parts.append(make_lathe("Chassis", body_prof, segs=48, mat=m_body))
    # Brushed top metallic disc insert + glowing amber clean ring + LiDAR turret dome!
    parts.append(add_cyl("TopPlate", 0.505, 0.024, verts=48, loc=(0, 0, 0.302), mat=m_top, bevel=0.010, segs=2))
    parts.append(add_torus("AmberRing", 0.175, 0.018, maj_seg=40, min_seg=12, loc=(0, -0.02, 0.318), mat=m_amber))
    turret_prof = [(0.155, 0.0), (0.155, 0.055), (0.142, 0.088), (0.09, 0.100), (0.0, 0.102)]
    parts.append(make_lathe("LidarTurret", turret_prof, segs=40, loc=(0, -0.02, 0.302), mat=m_body))
    # Front tactile Play/Dock rounded buttons
    for bx in (-0.28, 0.28):
        parts.append(add_cyl(f"Btn_{bx}", 0.036, 0.022, verts=20, loc=(bx, -0.34, 0.312), mat=m_top, bevel=0.007))
    # Curved wrap-around rubber bumper skirt (spanning front 200°)
    bm = bmesh.new()
    segs = 32
    r_in, r_out, z0, z1 = 0.642, 0.692, 0.055, 0.205
    rings = []
    for si in range(segs + 1):
        ang = math.radians(-190 + 200 * (si / segs))  # centered around -Y (-90°)
        ca, sa = math.cos(ang), math.sin(ang)
        rings.append([
            bm.verts.new((ca * r_in, sa * r_in, z0)),
            bm.verts.new((ca * r_out, sa * r_out, z0 + 0.012)),
            bm.verts.new((ca * r_out, sa * r_out, z1 - 0.012)),
            bm.verts.new((ca * r_in, sa * r_in, z1)),
        ])
    for i in range(segs):
        a, b = rings[i], rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            bm.faces.new((a[k], b[k], b[kn], a[kn]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    parts.append(link_mesh_obj("RubberBumper", bm, m_rubber, smooth=True))
    # Curved glowing crimson LED visor strip hugging front arc!
    visor_pts = []
    for i in range(17):
        ang = math.radians(-128 + 76 * (i / 16.0))
        visor_pts.append((math.cos(ang) * 0.696, math.sin(ang) * 0.696, 0.130))
    parts.append(make_tube("FrontVisor", visor_pts, (0.022, 0.042), segs=14, mat=m_red))
    # Angry furrowed glowing eyes on top front slope!
    for sx in (-1, 1):
        parts.append(add_box(f"AngryEye_{sx}", (0.165, 0.045, 0.056),
                             loc=(sx * 0.165, -0.575, 0.258),
                             rot=(math.radians(38), sx * math.radians(-22), sx * math.radians(16)),
                             mat=m_red, bevel=0.012, segs=2))
    # Side spinning corner sweeper hub at exact (-0.44, -0.36, 0.041) with 3 curved tapered bristles
    hub_c = Vector((-0.44, -0.36, 0.041))
    parts.append(add_cyl("SweeperHub", 0.068, 0.042, verts=28, loc=hub_c, mat=m_brush, bevel=0.009))
    for k in range(3):
        a = math.radians(20 + 120 * k)
        bpts = [
            hub_c + Vector((math.cos(a) * 0.05, math.sin(a) * 0.05, -0.005)),
            hub_c + Vector((math.cos(a + 0.18) * 0.20, math.sin(a + 0.18) * 0.20, -0.012)),
            hub_c + Vector((math.cos(a + 0.36) * 0.34, math.sin(a + 0.36) * 0.34, -0.014)),
        ]
        parts.append(make_tube(f"Bristle_{k}", bpts, [0.022, 0.014, 0.006], segs=8, mat=m_brush))
    # Drive tires, caster wheel, and brass charging contacts
    for sx in (-1, 1):
        parts.append(add_cyl(f"DriveWheel_{sx}", 0.062, 0.056, verts=24, loc=(sx * 0.34, 0.06, 0.062), rot=(0, math.pi / 2, 0), mat=m_rubber, bevel=0.009))
        parts.append(add_box(f"Contact_{sx}", (0.085, 0.055, 0.016), loc=(sx * 0.12, 0.44, 0.042), mat=m_brass, bevel=0.004))
    parts.append(add_sphere("CasterWheel", 0.044, segs=18, rings=12, loc=(0, -0.50, 0.044), mat=m_rubber))

    obj = join_parts(parts, "SM_Roomba_Bot")
    shift_z = -min(v.co.z for v in obj.data.vertices)
    shift_verts(obj, Vector((0, 0, shift_z)))
    export_fbx([obj], "SM_Roomba_Bot.fbx",
               features_blender={
                   "RoombaFrontVisor": (0.0, -0.698, 0.1308),
                   "SweeperHub": (-0.44, -0.36, 0.0408),
               },
               notes="48-seg silky domed Roomba chassis centered strictly on (0,0) so patrol never wobbles.")


def build_mouse_trap():
    clear_scene()
    m_wood = make_mat("MAT_Trap_Oak", 0x724926, roughness=0.72)
    m_wood_dark = make_mat("MAT_Trap_OakDark", 0x452A14, roughness=0.80)
    m_iron = make_mat("MAT_Trap_Iron", 0x30353D, roughness=0.34, metallic=0.90)
    m_copper = make_mat("MAT_Trap_Copper", 0xCA7036, roughness=0.26, metallic=0.92)
    m_brass = make_mat("MAT_Trap_Brass", 0xDCA83A, roughness=0.28, metallic=0.88)
    m_cheese = make_mat("MAT_Trap_Cheese", 0xF8C834, roughness=0.52)
    m_hole = make_mat("MAT_Trap_CheeseHole", 0xC28214, roughness=0.68)

    base_parts = []
    # Richly beveled oak plank + routed groove rim + corner brass tack nails
    base_parts.append(add_box("Plank", (1.66, 2.36, 0.22), loc=(0, 0, 0.11), mat=m_wood, bevel=0.045, segs=2))
    base_parts.append(add_box("PlankGroove", (1.46, 2.16, 0.032), loc=(0, 0, 0.215), mat=m_wood_dark, bevel=0.012, segs=1))
    for sx in (-1, 1):
        for sy in (-1, 1):
            base_parts.append(add_sphere(f"Nail_{sx}_{sy}", 0.042, segs=16, rings=10, loc=(sx * 0.68, sy * 1.02, 0.226), scale=(1, 1, 0.5), mat=m_brass))
        # Axle staple loops anchoring cross-axle
        base_parts.append(add_torus(f"Staple_{sx}", 0.080, 0.022, maj_seg=24, min_seg=10, loc=(sx * 0.56, 0.0, 0.26), rot=(0, math.pi / 2, 0), mat=m_iron))
    # Steel cross-axle rod at exact z=0.31
    base_parts.append(add_cyl("CrossAxle", 0.036, 1.38, verts=28, loc=(0, 0, 0.31), rot=(0, math.pi / 2, 0), mat=m_iron, bevel=0.008))
    # Dual TRUE multi-turn helical coiled copper torsion springs!
    for sx in (-1, 1):
        hpts = make_helix_pts((sx * 0.30, 0, 0.31), (1, 0, 0), 0.34, 0.105, turns=5.5, steps=34)
        base_parts.append(make_tube(f"CopperSpring_{sx}", hpts, 0.025, segs=6, mat=m_copper))
        # Spring leg resting on plank
        base_parts.append(make_tube(f"SpringLeg_{sx}", [(sx * 0.47, 0.0, 0.22), (sx * 0.47, -0.34, 0.22)], 0.022, segs=8, mat=m_copper))
    # Brass catch pan + pivot hinge + curved trigger rod
    base_parts.append(add_box("BaitPan", (0.76, 0.56, 0.055), loc=(0, -0.70, 0.245), mat=m_brass, bevel=0.018, segs=3))
    base_parts.append(add_cyl("PanPivot", 0.026, 0.20, verts=16, loc=(0, -0.44, 0.245), rot=(0, math.pi / 2, 0), mat=m_iron))
    base_parts.append(make_tube("TriggerRod", [(0, -0.42, 0.27), (0, 0.0, 0.41), (0, 0.96, 0.355)], 0.024, segs=14, mat=m_iron))
    base_parts.append(add_torus("HoldLoop", 0.052, 0.018, maj_seg=22, min_seg=10, loc=(0, 0.98, 0.32), rot=(math.pi / 2, 0, 0), mat=m_brass))

    # Sculpted curved Swiss cheese wedge with rounded bevels & smooth recessed hole dimples!
    w, d, h = 0.56, 0.46, 0.32
    bm = bmesh.new()
    v0 = bm.verts.new((-w * 0.5, -d * 0.5, -h * 0.5))
    v1 = bm.verts.new((w * 0.5, -d * 0.5, -h * 0.5))
    v2 = bm.verts.new((w * 0.5, d * 0.5, -h * 0.5))
    v3 = bm.verts.new((-w * 0.5, d * 0.5, -h * 0.5))
    v4 = bm.verts.new((-w * 0.5, d * 0.5, h * 0.5))
    v5 = bm.verts.new((w * 0.5, d * 0.5, h * 0.5))
    bm.faces.new((v0, v3, v2, v1))
    bm.faces.new((v3, v4, v5, v2))
    bm.faces.new((v0, v1, v5, v4))
    bm.faces.new((v0, v4, v3))
    bm.faces.new((v1, v2, v5))
    cheese = link_mesh_obj("CheeseWedge", bm, m_cheese, smooth=True)
    cheese.location = (0, -0.70, 0.43)
    apply_bevel(cheese, width=0.032, segments=3, angle_limit_deg=25.0)
    base_parts.append(cheese)
    for hx, hy, hz, hr, hrot in [
        (-0.11, -0.68, 0.44, 0.056, (math.radians(-55), 0, 0)),
        (0.13, -0.61, 0.49, 0.044, (math.radians(-55), 0, 0)),
        (0.02, -0.79, 0.37, 0.038, (math.radians(-55), 0, 0)),
        (-0.27, -0.64, 0.38, 0.042, (0, math.pi / 2, 0)),
        (0.27, -0.66, 0.41, 0.048, (0, math.pi / 2, 0)),
    ]:
        base_parts.append(add_sphere(f"CheeseHole_{hx:.2f}", hr, segs=16, rings=10, loc=(hx, hy, hz), rot=hrot, scale=(1.0, 1.0, 0.45), mat=m_hole))

    base = join_parts(base_parts, "MouseTrap_Base")

    # Separate articulated SnapBar keeping EXACT axle pivot at Blender (0, 0, 0.31)!
    # Cocked toward Blender +Y (= Unity -Z) so Unity R_x(+165°) slams UP OVER springs onto +Z cheese!
    bar_pts = []
    # Smooth continuous bent steel U-bar with generous corner fillets
    bar_pts.append((-0.66, 0.0, 0.0))
    for i in range(9):
        a = math.pi * 0.5 * (i / 8.0)
        bar_pts.append((-0.66, 0.14 - math.cos(a) * 0.14, 0.0))
    bar_pts.append((-0.66, 0.80, 0.0))
    for i in range(11):
        a = math.pi - math.pi * 0.5 * (i / 10.0)
        bar_pts.append((-0.50 + math.cos(a) * 0.16, 0.80 + math.sin(a) * 0.16, 0.0))
    for i in range(11):
        a = math.pi * 0.5 - math.pi * 0.5 * (i / 10.0)
        bar_pts.append((0.50 + math.cos(a) * 0.16, 0.80 + math.sin(a) * 0.16, 0.0))
    bar_pts.append((0.66, 0.14, 0.0))
    bar_pts.append((0.66, 0.0, 0.0))
    snap_bar = make_tube("MouseTrap_SnapBar", bar_pts, 0.036, segs=12, mat=m_iron)
    snap_bar.location = (0.0, 0.0, 0.31)
    # Apply rotation/scale ONLY, keeping location EXACTLY (0,0,0.31) for hinge animation!
    bpy.ops.object.select_all(action="DESELECT")
    snap_bar.select_set(True)
    bpy.context.view_layer.objects.active = snap_bar
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    export_fbx([base, snap_bar], "SM_MouseTrap_Snap.fbx",
               features_blender={
                   "SnapBarAxlePivot": (0.0, 0.0, 0.31),
                   "SnapBarCrossCenterArmed": (0.0, 0.96, 0.31),
                   "CheeseBaitCenter": (0.0, -0.70, 0.41),
               },
               notes="Beveled oak plank, real 6.5-turn copper coils, curved Swiss cheese & smooth tubular SnapBar pivoted at (0,0,0.31).")


def build_switch_lever():
    clear_scene()
    m_box = make_mat("MAT_Switch_Box", 0x323740, roughness=0.44, metallic=0.66)
    m_hazard = make_mat("MAT_Switch_Warn", 0xF5B808, roughness=0.38, coat=0.25)
    m_handle = make_mat("MAT_Switch_Amber", 0xF86E00, roughness=0.22, emission_hex=0xFF6A00, emission_strength=2.2, coat=0.65)
    m_metal = make_mat("MAT_Switch_Metal", 0xA6AEB8, roughness=0.24, metallic=0.92)
    m_dark = make_mat("MAT_Switch_Dark", 0x1D2026, roughness=0.68)
    m_brass = make_mat("MAT_Switch_Brass", 0xDCA83A, roughness=0.26, metallic=0.90)

    parts = []
    # Beveled industrial breaker housing centered strictly on pedestal (0,0)!
    parts.append(add_box("PedestalFoot", (0.78, 0.68, 0.14), loc=(0, 0, 0.07), mat=m_dark, bevel=0.032, segs=3))
    parts.append(add_box("HazardCollar", (0.74, 0.64, 0.13), loc=(0, 0, 0.205), mat=m_hazard, bevel=0.025, segs=3))
    parts.append(add_box("BreakerBody", (0.70, 0.60, 0.68), loc=(0, 0, 0.59), mat=m_box, bevel=0.045, segs=3))
    parts.append(add_box("FrontCover", (0.58, 0.055, 0.56), loc=(0, -0.31, 0.59), mat=m_box, bevel=0.020, segs=3))
    for sx in (-1, 1):
        for sz in (0.37, 0.81):
            parts.append(add_cyl(f"CoverBolt_{sx}_{sz}", 0.030, 0.035, verts=6, loc=(sx * 0.22, -0.34, sz), rot=(math.pi / 2, 0, 0), mat=m_metal, bevel=0.005))
    # Top throw slot collar & recessed slot
    parts.append(add_box("ThrowPlate", (0.34, 0.44, 0.055), loc=(0, 0, 0.945), mat=m_metal, bevel=0.018, segs=2))
    parts.append(add_box("ThrowSlot", (0.095, 0.30, 0.07), loc=(0, 0, 0.955), mat=m_dark, bevel=0.012, segs=2))
    # Curved chrome lever shaft rising to exact grip at (0, -0.34, 1.38)!
    parts.append(make_tube("LeverShaft", [(0, 0.0, 0.86), (0, -0.14, 1.12), (0, -0.34, 1.38)], 0.046, segs=24, mat=m_metal))
    parts.append(add_cyl("LeverHub", 0.085, 0.14, verts=28, loc=(0, -0.34, 1.38), rot=(0, math.pi / 2, 0), mat=m_metal, bevel=0.014))
    # Ergonomic ribbed glowing amber T-bar grip handle
    grip_prof = [
        (0.0, -0.41), (0.076, -0.40), (0.100, -0.36), (0.095, -0.28),
        (0.104, -0.22), (0.095, -0.14), (0.104, -0.06), (0.098, 0.0),
        (0.104, 0.06), (0.095, 0.14), (0.104, 0.22), (0.095, 0.28),
        (0.100, 0.36), (0.076, 0.40), (0.0, 0.41),
    ]
    parts.append(make_lathe("AmberGrip", grip_prof, segs=36, loc=(0, -0.34, 1.38), rot=(0, math.pi / 2, 0), mat=m_handle))
    for sx in (-1, 1):
        parts.append(add_cyl(f"GripCap_{sx}", 0.092, 0.036, verts=32, loc=(sx * 0.39, -0.34, 1.38), rot=(0, math.pi / 2, 0), mat=m_dark, bevel=0.010))
    # Knurled brass hexagonal cable gland at exact (-0.56, 0, 0.16)!
    parts.append(add_cyl("GlandHex", 0.092, 0.11, verts=6, loc=(-0.41, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_brass, bevel=0.012))
    parts.append(add_cyl("GlandBody", 0.072, 0.13, verts=28, loc=(-0.50, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_metal, bevel=0.010))
    parts.append(add_torus("GlandRim", 0.068, 0.016, maj_seg=28, min_seg=10, loc=(-0.56, 0, 0.16), rot=(0, math.pi / 2, 0), mat=m_brass))

    obj = join_parts(parts, "SM_Cardboard_Switch_Pin")
    shift_z = -min(v.co.z for v in obj.data.vertices)
    shift_verts(obj, Vector((0, 0, shift_z)))
    export_fbx([obj], "SM_Cardboard_Switch_Pin.fbx",
               features_blender={
                   "LeverGrip": (0.0, -0.34, 1.38 + shift_z),
                   "CableGland": (-0.56, 0.0, 0.16 + shift_z),
               },
               notes="Beveled industrial breaker switch with ribbed amber T-handle & brass cable gland at exact z_U=0.")


def build_fluffy_pastel_pillow():
    clear_scene()
    m_pil = make_mat("MAT_PastelPink", 0xF5B1C6, roughness=0.84)
    m_trim = make_mat("MAT_PastelCream", 0xFBF2E0, roughness=0.70)

    # High-res subdivided pinched plush cushion with gravity bulge + tufted center dimple!
    bm = bmesh.new()
    segs_u, segs_v = 36, 20
    hx, hy, hz = 1.00, 0.80, 0.285
    verts_grid = []
    for iv in range(segs_v + 1):
        v = -1.0 + 2.0 * (iv / segs_v)  # -1 bottom .. +1 top
        phi = v * (math.pi * 0.5)
        cp, sp = math.cos(phi), math.sin(phi)
        row = []
        for iu in range(segs_u):
            th = 2.0 * math.pi * (iu / segs_u)
            ct, st = math.cos(th), math.sin(th)
            # Soft rounded rectangle outline
            x = hx * math.copysign(abs(ct) ** 0.72, ct) * (cp ** 0.78)
            y = hy * math.copysign(abs(st) ** 0.72, st) * (cp ** 0.78)
            # Subtle ear pinch outward at corners
            diag = abs(ct * st) * 2.0
            x *= 1.0 + 0.075 * diag * (cp ** 1.4)
            y *= 1.0 + 0.075 * diag * (cp ** 1.4)
            # Center tuft dimple + gentle radial fold ripples!
            r2 = (x / hx) ** 2 + (y / hy) ** 2
            dimple = 1.0 - 0.58 * math.exp(-r2 * 18.0)
            pleat = 1.0 + 0.035 * math.cos(8.0 * th) * math.exp(-r2 * 3.2) * (r2 ** 0.5)
            z = hz * math.copysign(abs(sp) ** 0.85, sp) * dimple * pleat
            row.append(bm.verts.new((x, y, z)))
        verts_grid.append(row)
    for iv in range(segs_v):
        for iu in range(segs_u):
            iun = (iu + 1) % segs_u
            bm.faces.new((verts_grid[iv][iu], verts_grid[iv][iun], verts_grid[iv + 1][iun], verts_grid[iv + 1][iu]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    cushion = link_mesh_obj("Cushion", bm, m_pil, smooth=True)

    parts = [cushion]
    # Continuous twisted seam piping cord around cushion equator!
    pipe_pts = []
    for iu in range(73):
        th = 2.0 * math.pi * (iu / 72.0)
        ct, st = math.cos(th), math.sin(th)
        diag = abs(ct * st) * 2.0
        px = hx * math.copysign(abs(ct) ** 0.72, ct) * (1.0 + 0.075 * diag)
        py = hy * math.copysign(abs(st) ** 0.72, st) * (1.0 + 0.075 * diag)
        pipe_pts.append((px, py, 0.0))
    parts.append(make_tube("SeamPiping", pipe_pts, 0.032, segs=12, mat=m_trim, cap_ends=False))
    # Plush center fabric button tufts top & bottom
    for sz in (-1, 1):
        parts.append(add_sphere(f"Tuft_{sz}", 0.074, segs=24, rings=14, loc=(0, 0, sz * 0.142), scale=(1.0, 1.0, 0.56), mat=m_trim))
    # 4 cute flared plush corner tassels anchored cleanly INTO cushion seam piping (zero gap!)
    for sx in (-1, 1):
        for sy in (-1, 1):
            th = math.atan2(sy, sx)
            ct, st = math.cos(th), math.sin(th)
            diag = abs(ct * st) * 2.0
            cx = hx * math.copysign(abs(ct) ** 0.72, ct) * (1.0 + 0.075 * diag)
            cy = hy * math.copysign(abs(st) ** 0.72, st) * (1.0 + 0.075 * diag)
            out = Vector((sx * 0.78, sy * 0.62, -0.06)).normalized()
            base = Vector((cx, cy, 0.0)) - out * 0.045
            q = Vector((0, 0, 1)).rotation_difference(out).to_euler()
            t_prof = [(0.026, 0.0), (0.046, 0.025), (0.028, 0.055), (0.066, 0.12), (0.084, 0.175), (0.060, 0.205), (0.0, 0.215)]
            parts.append(make_lathe(f"Tassel_{sx}_{sy}", t_prof, segs=16, loc=base, rot=q, mat=m_trim))

    obj = join_parts(parts, "SM_Fluffy_Pastel_Pillow")
    ground_center_bake([obj], "SM_Fluffy_Pastel_Pillow.fbx",
                       notes="Ultra-smooth tufted plush cushion with continuous rope piping & 4 flared tassels.")


def build_giant_hand_hero():
    """Terrifying smooth organic sculpted giant hand reaching downward (~5.2k tris),
    preserving exact orientation, grounded z_B=0, material names MAT_Hand_*."""
    clear_scene()
    m_skin = make_mat("MAT_Hand_Skin", 0xE5B08C, roughness=0.52, coat=0.08)
    m_nail = make_mat("MAT_Hand_Nail", 0xF7DDD0, roughness=0.22, coat=0.55)
    m_sleeve = make_mat("MAT_Hand_Sleeve", 0x3B5978, roughness=0.84)
    m_cuff = make_mat("MAT_Hand_Cuff", 0xEBF0F4, roughness=0.74)

    parts = []
    # Rolled fabric shirt sleeve with subtle cloth crease undulation
    sleeve_prof = [
        (0.39, 1.30), (0.415, 1.48), (0.425, 1.72), (0.448, 1.98),
        (0.460, 2.28), (0.475, 2.60), (0.465, 2.66), (0.0, 2.67),
    ]
    def cloth_mod(r, z, th):
        if z < 2.62:
            return r * (1.0 + 0.032 * math.sin(th * 5.0 + z * 3.0) + 0.018 * math.cos(th * 3.0 - z * 5.0))
        return r
    parts.append(make_lathe("Sleeve", sleeve_prof, segs=36, loc=(0, -0.04, 0), r_mod=cloth_mod, mat=m_sleeve))
    # Crisp rolled white shirt cuff
    cuff_prof = [(0.34, 1.24), (0.415, 1.24), (0.428, 1.29), (0.425, 1.36), (0.395, 1.38), (0.34, 1.36)]
    parts.append(make_lathe("Cuff", cuff_prof, segs=36, loc=(0, -0.04, 0), mat=m_cuff))
    # Tapered rounded wrist curving smoothly into broad palm
    wrist_secs = [
        (0.0, 0.0, 1.34, 0.30, 0.21, 2.2),
    ]
    bm_palm = bmesh.new()
    # Build palm+wrist via Z-axis loft!
    z_secs = [
        (1.36, 0.0, -0.04, 0.30, 0.22, 2.2),
        (1.16, 0.0, -0.03, 0.295, 0.195, 2.3),
        (0.96, 0.0, -0.01, 0.335, 0.175, 2.5),
        (0.76, 0.0,  0.00, 0.415, 0.165, 2.6),
        (0.58, 0.0,  0.01, 0.425, 0.155, 2.8),  # knuckle ridge!
        (0.42, 0.0,  0.02, 0.380, 0.130, 2.8),
        (0.35, 0.0,  0.03, 0.240, 0.085, 2.4),
    ]
    segs = 32
    rings = []
    for z, cx, cy, rx, ry, p in z_secs:
        row = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            ct, st = math.cos(th), math.sin(th)
            x = cx + rx * math.copysign(abs(ct) ** (2.0 / p), ct)
            y = cy + ry * math.copysign(abs(st) ** (2.0 / p), st)
            row.append(bm_palm.verts.new((x, y, z)))
        rings.append(row)
    for i in range(len(rings) - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            bm_palm.faces.new((rings[i][s], rings[i][sn], rings[i + 1][sn], rings[i + 1][s]))
    bm_palm.faces.new(list(reversed(rings[0])))
    bm_palm.faces.new(rings[-1])
    parts.append(link_mesh_obj("PalmWrist", bm_palm, m_skin, smooth=True))

    # Fleshy thenar thumb pad bulging gently on palm!
    parts.append(add_sphere("ThumbPad", 0.165, segs=22, rings=14, loc=(-0.24, 0.085, 0.66), scale=(1.05, 0.72, 1.38), mat=m_skin))
    # Subtle dorsal knuckle bumps catching rim light
    for kx, kz in [(-0.27, 0.44), (-0.09, 0.41), (0.10, 0.43), (0.28, 0.47)]:
        parts.append(add_sphere(f"Knuckle_{kx:.2f}", 0.072, segs=16, rings=10, loc=(kx, -0.07, kz), scale=(1.0, 0.85, 0.9), mat=m_skin))

    # 4 gracefully curved, tapering anatomical fingers with knuckle swells & curved fingernails!
    finger_specs = [
        ("Index",  -0.28, 0.02, 0.45, 0.076, -0.10),
        ("Middle", -0.09, 0.00, 0.42, 0.080, -0.02),
        ("Ring",    0.10, 0.01, 0.44, 0.076,  0.05),
        ("Pinky",   0.28, 0.03, 0.48, 0.064,  0.14),
    ]
    for fname, fx, fy, z0, fr, spread in finger_specs:
        # 5-point curled grabbing path (proximal -> PIP -> DIP -> rounded fingertip)
        pts = [
            Vector((fx, fy, z0)),
            Vector((fx + spread * 0.10, fy + 0.05, z0 - 0.14)),
            Vector((fx + spread * 0.17, fy + 0.15, z0 - 0.27)),
            Vector((fx + spread * 0.22, fy + 0.26, z0 - 0.36)),
            Vector((fx + spread * 0.24, fy + 0.32, z0 - 0.41)),
        ]
        # Subtle swollen knuckle modulation
        rads = [fr * 1.02, fr * 0.96, fr * 0.88, fr * 0.78, fr * 0.50]
        parts.append(make_tube(f"Finger_{fname}", pts, rads, segs=20, mat=m_skin))
        parts.append(add_sphere(f"Tip_{fname}", fr * 0.54, segs=14, rings=10, loc=pts[-1], mat=m_skin))
        # Curved dorsal fingernail flush on distal phalanx
        tip_dir = (pts[-1] - pts[-2]).normalized()
        nloc = pts[-2].lerp(pts[-1], 0.58) + Vector((0, -fr * 0.50, -fr * 0.34))
        nrot = Vector((0, 0, 1)).rotation_difference(tip_dir).to_euler()
        parts.append(add_sphere(f"Nail_{fname}", fr * 0.58, segs=14, rings=10, loc=nloc, rot=nrot, scale=(0.95, 0.32, 1.15), mat=m_nail))

    # Opposable curved anatomical thumb!
    t_pts = [
        Vector((-0.34, 0.06, 0.66)),
        Vector((-0.46, 0.11, 0.52)),
        Vector((-0.52, 0.22, 0.36)),
        Vector((-0.49, 0.32, 0.25)),
    ]
    parts.append(make_tube("Thumb", t_pts, [0.095, 0.088, 0.078, 0.056], segs=20, mat=m_skin))
    parts.append(add_sphere("ThumbTip", 0.058, segs=14, rings=10, loc=t_pts[-1], mat=m_skin))
    parts.append(add_sphere("ThumbNail", 0.054, segs=14, rings=10, loc=t_pts[-1] + Vector((-0.036, -0.024, 0.015)),
                            rot=(0.7, 0.3, 0.2), scale=(0.40, 0.92, 1.10), mat=m_nail))

    obj = join_parts(parts, "SM_Giant_Hand_Hero")
    ground_center_bake([obj], "SM_Giant_Hand_Hero.fbx",
                       notes="Organic sculpted giant hand with curved tapering fingers, knuckles, fingernails & cloth sleeve folds.")


def build_heavy_mug_cover():
    """Silky 48-seg thick-walled hollow ceramic mug lying on its side as a safe-hide arch!
    Opening faces Blender +Y (= Unity -Z), closed rounded bottom at -Y, thick D-handle on +X."""
    clear_scene()
    m_mug = make_mat("MAT_Mug_Ceramic", 0x3D7296, roughness=0.16, coat=0.80)
    m_rim = make_mat("MAT_Mug_Cream", 0xF7F1E5, roughness=0.18, coat=0.75)

    segs = 40
    r_out, r_in = 0.84, 0.72
    y_back, y_front = -0.80, 0.76
    z_lift = 0.08

    # Thick hollow arch extruded cleanly along Y with rounded bottom cap!
    bm = bmesh.new()
    def arch_ring(y, ro, ri, zl=z_lift):
        pts = []
        # Outer arc 0..pi (right->top->left)
        for i in range(segs + 1):
            a = math.pi * (i / segs)
            pts.append(bm.verts.new((math.cos(a) * ro, y, max(0.0, math.sin(a) * ro + zl))))
        # Inner arc pi..0 (left->top->right)
        for i in range(segs, -1, -1):
            a = math.pi * (i / segs)
            pts.append(bm.verts.new((math.cos(a) * ri, y, max(0.0, math.sin(a) * ri + zl))))
        return pts

    r0 = arch_ring(y_back, r_out, r_in)
    r1 = arch_ring(y_front, r_out, r_in)
    m_len = len(r0)
    for k in range(m_len):
        kn = (k + 1) % m_len
        bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
    # Ground flat resting base edges
    shell = link_mesh_obj("MugShell", bm, m_mug, smooth=True)
    # Closed rounded ceramic back wall filling the entire semi-circle at y=-0.80 (zero holes!)
    bm_back = bmesh.new()
    c_out = bm_back.verts.new((0, y_back - 0.06, 0.02))
    c_in = bm_back.verts.new((0, y_back + 0.04, 0.02))
    outer_b = [bm_back.verts.new((math.cos(math.pi * i / segs) * r_out, y_back - 0.05, max(0.0, math.sin(math.pi * i / segs) * r_out + z_lift))) for i in range(segs + 1)]
    inner_b = [bm_back.verts.new((math.cos(math.pi * i / segs) * r_out, y_back + 0.04, max(0.0, math.sin(math.pi * i / segs) * r_out + z_lift))) for i in range(segs + 1)]
    for i in range(segs):
        bm_back.faces.new((c_out, outer_b[i + 1], outer_b[i]))
        bm_back.faces.new((c_in, inner_b[i], inner_b[i + 1]))
        bm_back.faces.new((outer_b[i], outer_b[i + 1], inner_b[i + 1], inner_b[i]))
    back_wall = link_mesh_obj("MugBack", bm_back, m_mug, smooth=True)
    # Plump rounded cream lip torus hugging the front arch opening (+Y)!
    lip_pts = [(math.cos(math.pi * i / segs) * 0.78, y_front + 0.02, max(0.05, math.sin(math.pi * i / segs) * 0.78 + z_lift)) for i in range(segs + 1)]
    lip = make_tube("CreamLip", lip_pts, 0.072, segs=18, mat=m_rim)
    # Thick ergonomic swept D-handle anchored solidly onto +X wall!
    h_pts = []
    for i in range(25):
        t = i / 24.0
        a = -math.pi * 0.52 + math.pi * 1.04 * t
        hx = 0.74 + math.cos(a) * 0.34
        hz = 0.56 + math.sin(a) * 0.34
        h_pts.append((hx, 0.0, hz))
    handle = make_tube("MugHandle", h_pts, (0.068, 0.095), segs=22, mat=m_mug)

    obj = join_parts([shell, back_wall, lip, handle], "SM_Heavy_Mug_Cover")
    ground_center_bake([obj], "SM_Heavy_Mug_Cover.fbx", center_x=False, center_y=True, ground_z=True,
                       notes="40-seg smooth thick-walled hollow ceramic mug arch with closed back, cream rolled lip & swept D-handle.")


def build_bone_chunk():
    clear_scene()
    m_bone = make_mat("MAT_Bone_Ivory", 0xF5EFE0, roughness=0.42, coat=0.18)
    parts = []
    # Continuous smooth lofted femur shaft flaring cleanly into condyle ends
    prof = [
        (0.0, -0.18), (0.045, -0.17), (0.048, -0.13), (0.040, -0.07),
        (0.038, 0.0), (0.040, 0.07), (0.048, 0.13), (0.045, 0.17), (0.0, 0.18),
    ]
    parts.append(make_lathe("Shaft", prof, segs=28, rot=(0, math.pi / 2, 0), mat=m_bone))
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(add_sphere(f"Knob_{sx}_{sy}", 0.068, segs=22, rings=14,
                                    loc=(sx * 0.175, sy * 0.052, 0.0), scale=(1.08, 0.96, 1.02), mat=m_bone))
    obj = join_parts(parts, "SM_Bone_Chunk")
    ground_center_bake([obj], "SM_Bone_Chunk.fbx", notes="Smooth organic continuous cartoon femur bone.")


def build_skull_cartoon():
    clear_scene()
    m_bone = make_mat("MAT_Skull_Ivory", 0xF7F1E3, roughness=0.38, coat=0.22)
    m_dark = make_mat("MAT_Skull_Socket", 0x151113, roughness=0.92)
    parts = [
        add_sphere("Cranium", 0.165, segs=24, rings=14, loc=(0, 0.025, 0.215), scale=(1.06, 1.0, 0.96), mat=m_bone),
        add_sphere("BrowRidge", 0.125, segs=16, rings=10, loc=(0, -0.065, 0.235), scale=(1.22, 0.62, 0.42), mat=m_bone),
        add_box("UpperJaw", (0.175, 0.125, 0.095), loc=(0, -0.088, 0.095), mat=m_bone, bevel=0.032, segs=2),
    ]
    for sx in (-1, 1):
        parts.append(add_sphere(f"Cheek_{sx}", 0.062, segs=12, rings=8, loc=(sx * 0.118, -0.072, 0.140), scale=(1.0, 0.85, 0.78), mat=m_bone))
        parts.append(add_sphere(f"EyeRim_{sx}", 0.058, segs=14, rings=10, loc=(sx * 0.066, -0.105, 0.178), scale=(1.0, 0.72, 1.06), mat=m_dark))
        parts.append(add_sphere(f"Temple_{sx}", 0.055, segs=12, rings=8, loc=(sx * 0.14, 0.01, 0.165), mat=m_bone))
    parts.append(add_sphere("NoseHole", 0.028, segs=12, rings=8, loc=(0, -0.142, 0.128), scale=(0.88, 0.72, 1.18), mat=m_dark))
    for i, tx in enumerate([-0.056, -0.028, 0.0, 0.028, 0.056]):
        parts.append(add_box(f"Tooth_{i}", (0.024, 0.038, 0.050), loc=(tx, -0.135, 0.058), mat=m_bone, bevel=0.008, segs=1))
    obj = join_parts(parts, "SM_Skull_Cartoon")
    ground_center_bake([obj], "SM_Skull_Cartoon.fbx", notes="Smooth sculpted stylized cartoon skull facing -Y_B (= +Z_U).")


# ===========================================================================
# GROUP C: ALL 8 PUSHABLES + CARDBOARD WALLS + SPARK WIRE + TWINE
# ===========================================================================
def build_pushables():
    # 1. Cork (36-seg tapered wine cork with subtle organic ridges)
    clear_scene()
    m_cork = make_mat("MAT_Cork", 0xC69A64, roughness=0.90)
    prof = [(0.34, 0.0), (0.365, 0.022), (0.372, 0.08), (0.388, 0.24), (0.402, 0.44), (0.415, 0.53), (0.39, 0.56), (0.0, 0.56)]
    obj = make_lathe("SM_Pushable_Cork", prof, segs=36, mat=m_cork, cap_bottom=True)
    # Subtle bevel micro-rings
    obj_r = add_torus("CorkRim", 0.402, 0.012, maj_seg=36, min_seg=8, loc=(0, 0, 0.535), mat=m_cork)
    obj = join_parts([obj, obj_r], "SM_Pushable_Cork")
    ground_center_bake([obj], "SM_Pushable_Cork.fbx", notes="36-seg tapered beveled wine cork.")

    # 2. Foam Sponge (organically pillowed beveled sponge with sculpted pore dimples!)
    clear_scene()
    m_foam = make_mat("MAT_FoamTeal", 0x45B4B8, roughness=0.88)
    parts = [add_box("SpongeBody", (1.10, 0.85, 0.36), loc=(0, 0, 0.18), mat=m_foam, bevel=0.075, segs=2)]
    rng = random.Random(7)
    for k in range(8):
        px, py = rng.uniform(-0.42, 0.42), rng.uniform(-0.30, 0.30)
        parts.append(add_sphere(f"Pore_{k}", rng.uniform(0.032, 0.056), segs=10, rings=6, loc=(px, py, 0.352), scale=(1.0, 1.0, 0.26), mat=m_foam))
    obj = join_parts(parts, "SM_Pushable_Foam_Sponge")
    ground_center_bake([obj], "SM_Pushable_Foam_Sponge.fbx", notes="Plump beveled foam bath sponge.")

    # 3. Glass Marble (true silky 32x24 sphere!)
    clear_scene()
    m_gl = make_mat("MAT_MarbleGlass", 0x5CC8F0, roughness=0.04, metallic=0.05, coat=1.0)
    obj = add_sphere("SM_Pushable_Glass_Marble", 0.32, segs=32, rings=24, loc=(0, 0, 0.32), mat=m_gl)
    ground_center_bake([obj], "SM_Pushable_Glass_Marble.fbx", notes="True 32x24 silky glass marble sphere.")

    # 4. Jam Jar Lid (40-seg smooth stamped metal lid with knurled grip ribs + recessed button dome!)
    clear_scene()
    m_lid = make_mat("MAT_LidMetal", 0xC6CCD4, roughness=0.22, metallic=0.90)
    m_red = make_mat("MAT_LidRed", 0xCF2E2E, roughness=0.34, coat=0.55)
    prof_m = [
        (0.92, 0.0), (0.96, 0.015), (0.965, 0.055), (0.945, 0.075),
        (0.945, 0.20), (0.92, 0.235), (0.86, 0.24), (0.86, 0.20), (0.0, 0.20),
    ]
    def knurl_mod(r, z, th):
        if 0.07 < z < 0.20 and r > 0.90:
            return r + 0.015 * math.cos(36.0 * th)
        return r
    lid = make_lathe("LidSkirt", prof_m, segs=48, r_mod=knurl_mod, mat=m_lid)
    top = make_lathe("LidTop", [(0.0, 0.238), (0.18, 0.240), (0.22, 0.226), (0.84, 0.226), (0.875, 0.238), (0.875, 0.20), (0.0, 0.20)], segs=44, mat=m_red)
    obj = join_parts([lid, top], "SM_Pushable_Jam_Jar_Lid")
    ground_center_bake([obj], "SM_Pushable_Jam_Jar_Lid.fbx", notes="48-seg knurled metal jam jar lid with recessed safety button.")

    # 5. Rubber Eraser (chamfered two-tone pink/blue classic slanted eraser!)
    clear_scene()
    m_ep = make_mat("MAT_EraserPink", 0xEB849C, roughness=0.80)
    m_eb = make_mat("MAT_EraserBlue", 0x457AB8, roughness=0.82)
    parts = [
        add_box("PinkPart", (0.88, 0.80, 0.34), loc=(0, -0.225, 0.17), mat=m_ep, bevel=0.058, segs=4),
        add_box("BluePart", (0.88, 0.48, 0.34), loc=(0, 0.385, 0.17), mat=m_eb, bevel=0.058, segs=4),
    ]
    obj = join_parts(parts, "SM_Pushable_Rubber_Eraser")
    ground_center_bake([obj], "SM_Pushable_Rubber_Eraser.fbx", notes="Smoothly beveled classic two-tone rubber eraser.")

    # 6. Soda Cap (authentic 21-flute crimped bottle cap!)
    clear_scene()
    m_cap = make_mat("MAT_SodaRed", 0xE0302B, roughness=0.28, metallic=0.35, coat=0.65)
    cap_prof = [
        (0.475, 0.0), (0.485, 0.03), (0.455, 0.095), (0.435, 0.175),
        (0.415, 0.215), (0.375, 0.236), (0.28, 0.242), (0.0, 0.242),
    ]
    def crimp_mod(r, z, th):
        if z < 0.18 and r > 0.42:
            amp = 0.034 * (1.0 - z / 0.20)
            return r + amp * math.cos(21.0 * th)
        return r
    obj = make_lathe("SM_Pushable_Soda_Cap", cap_prof, segs=63, r_mod=crimp_mod, mat=m_cap)
    ground_center_bake([obj], "SM_Pushable_Soda_Cap.fbx", notes="Authentic 21-flute crimped bottle cap with domed glossy top.")

    # 7. Sugar Cube (softly beveled crystalline cube!)
    clear_scene()
    m_sg = make_mat("MAT_Sugar", 0xFAF8F3, roughness=0.45, coat=0.35)
    obj = add_box("SM_Pushable_Sugar_Cube", (0.58, 0.58, 0.58), loc=(0, 0, 0.29), mat=m_sg, bevel=0.068, segs=4)
    ground_center_bake([obj], "SM_Pushable_Sugar_Cube.fbx", notes="Softly beveled sugar cube catching sparkling edge highlights.")

    # 8. Sunflower Seed (organic smooth teardrop hull with pinched beak & conforming stripes!)
    clear_scene()
    m_sh = make_mat("MAT_SeedShell", 0x3A3634, roughness=0.62)
    m_st = make_mat("MAT_SeedStripe", 0xEAE4D6, roughness=0.66)
    seed_secs = [
        (-0.46, 0.0, 0.16, 0.015, 0.012, 2.0),  # pointed beak
        (-0.34, 0.0, 0.16, 0.105, 0.068, 2.1),
        (-0.16, 0.0, 0.16, 0.215, 0.130, 2.2),
        (0.06, 0.0, 0.16, 0.278, 0.158, 2.2),   # plump rounded belly
        (0.28, 0.0, 0.16, 0.252, 0.145, 2.1),
        (0.41, 0.0, 0.16, 0.145, 0.088, 2.0),
        (0.46, 0.0, 0.16, 0.025, 0.022, 2.0),
    ]
    shell = make_loft_y("SeedShell", seed_secs, segs=32, mat=m_sh)
    parts = [shell]
    # Conforming curved ivory stripes hugging both top and bottom hull!
    for sx_off in (-0.11, 0.0, 0.11):
        for sz_dir in (-1, 1):
            spts = []
            for y, _, _, rx, rz, _ in seed_secs[1:-1]:
                u = max(-0.85, min(0.85, sx_off / max(0.05, rx)))
                zz = 0.16 + sz_dir * (rz * math.sqrt(max(0.05, 1.0 - u * u)) + 0.002)
                spts.append((sx_off * (rx / 0.278), y, zz))
            parts.append(make_tube(f"Stripe_{sx_off}_{sz_dir}", spts, (0.018, 0.009), segs=8, mat=m_st))
    obj = join_parts(parts, "SM_Pushable_Sunflower_Seed")
    ground_center_bake([obj], "SM_Pushable_Sunflower_Seed.fbx", notes="Organic teardrop sunflower seed with conforming curved hull stripes.")


def build_cardboard_walls():
    """Cohesive solid beveled kraft slabs with TRUE sculpted curved gnawed bite holes/archways
    (zero floating worm tubes or blocky seam lines!) + exposed wavy flute top edge."""
    def corrugated_strip(name, width, depth, z_pos, mat, amp=0.022):
        pts = [( -width * 0.5 + width * (i / 36.0), math.sin((i / 36.0) * 9.0 * 2.0 * math.pi) * (depth * 0.34), z_pos) for i in range(37)]
        return make_tube(name, pts, amp, segs=6, mat=mat)

    def make_slab_with_cutout(name, outer_w, outer_h, thickness, hole_pts_xz, m_tan, m_flute, open_bottom=False):
        """Extrude a clean polygon wall with curved cutout ring; inner rim assigned MAT_CB_Flute!"""
        bm = bmesh.new()
        hy = thickness * 0.5
        hw = outer_w * 0.5
        # Build front/back faces using clean radial bridge between outer rectangle projection and hole loop!
        n = len(hole_pts_xz)
        cx = sum(p[0] for p in hole_pts_xz) / n
        cz = sum(p[1] for p in hole_pts_xz) / n
        if open_bottom:
            # Ordered left-bottom -> arc over top -> right-bottom
            outer_pts = []
            for px, pz in hole_pts_xz:
                dx, dz = px - cx, pz - 0.0
                # Project ray onto outer bounding box x=±hw, z=outer_h
                tx = (hw - cx) / dx if dx > 1e-5 else ((-hw - cx) / dx if dx < -1e-5 else 1e9)
                tz = (outer_h - 0.0) / dz if dz > 1e-5 else 1e9
                t = min(tx, tz)
                outer_pts.append((max(-hw, min(hw, cx + dx * t)), max(0.0, min(outer_h, dz * t))))
            # Snap exact bottom feet corners & crisp upper box corners cleanly!
            outer_pts[0] = (-hw, 0.0)
            outer_pts[-1] = (hw, 0.0)
            for corner in [(-hw, outer_h), (hw, outer_h)]:
                idx = min(range(1, n - 1), key=lambda k: (outer_pts[k][0] - corner[0]) ** 2 + (outer_pts[k][1] - corner[1]) ** 2)
                outer_pts[idx] = corner
            vf_in = [bm.verts.new((px, -hy, pz)) for px, pz in hole_pts_xz]
            vb_in = [bm.verts.new((px, hy, pz)) for px, pz in hole_pts_xz]
            vf_out = [bm.verts.new((ox, -hy, oz)) for ox, oz in outer_pts]
            vb_out = [bm.verts.new((ox, hy, oz)) for ox, oz in outer_pts]
            for i in range(n - 1):
                f1 = bm.faces.new((vf_in[i], vf_out[i], vf_out[i + 1], vf_in[i + 1]))
                f2 = bm.faces.new((vb_in[i], vb_in[i + 1], vb_out[i + 1], vb_out[i]))
                f3 = bm.faces.new((vf_out[i], vb_out[i], vb_out[i + 1], vf_out[i + 1]))
                f4 = bm.faces.new((vf_in[i], vf_in[i + 1], vb_in[i + 1], vb_in[i]))
                f1.material_index = 0; f2.material_index = 0; f3.material_index = 0; f4.material_index = 1
            # Cap left & right feet bottoms
            bm.faces.new((vf_in[0], vb_in[0], vb_out[0], vf_out[0])).material_index = 0
            bm.faces.new((vf_in[-1], vf_out[-1], vb_out[-1], vb_in[-1])).material_index = 0
        else:
            # Closed loop hole inside outer rectangle
            outer_pts = []
            for px, pz in hole_pts_xz:
                dx, dz = px - cx, pz - cz
                tx = (hw - cx) / dx if dx > 1e-5 else ((-hw - cx) / dx if dx < -1e-5 else 1e9)
                tz = (outer_h - cz) / dz if dz > 1e-5 else ((0.0 - cz) / dz if dz < -1e-5 else 1e9)
                t = min(tx, tz)
                outer_pts.append((max(-hw, min(hw, cx + dx * t)), max(0.0, min(outer_h, cz + dz * t))))
            # Snap exact 4 sharp rectangular wall corners cleanly!
            for corner in [(-hw, 0.0), (hw, 0.0), (-hw, outer_h), (hw, outer_h)]:
                idx = min(range(n), key=lambda k: (outer_pts[k][0] - corner[0]) ** 2 + (outer_pts[k][1] - corner[1]) ** 2)
                outer_pts[idx] = corner
            vf_in = [bm.verts.new((px, -hy, pz)) for px, pz in hole_pts_xz]
            vb_in = [bm.verts.new((px, hy, pz)) for px, pz in hole_pts_xz]
            vf_out = [bm.verts.new((ox, -hy, oz)) for ox, oz in outer_pts]
            vb_out = [bm.verts.new((ox, hy, oz)) for ox, oz in outer_pts]
            for i in range(n):
                j = (i + 1) % n
                f1 = bm.faces.new((vf_in[i], vf_out[i], vf_out[j], vf_in[j]))
                f2 = bm.faces.new((vb_in[i], vb_in[j], vb_out[j], vb_out[i]))
                f3 = bm.faces.new((vf_out[i], vb_out[i], vb_out[j], vf_out[j]))
                f4 = bm.faces.new((vf_in[i], vf_in[j], vb_in[j], vb_in[i]))
                f1.material_index = 0; f2.material_index = 0; f3.material_index = 0; f4.material_index = 1
        obj = link_mesh_obj(name, bm, [m_tan, m_flute], smooth=True)
        # Apply gentle edge bevel to soften silhouettes without shifting dimensions!
        apply_bevel(obj, width=0.015, segments=2, angle_limit_deg=35.0)
        return obj

    for stage, fname in [("full", "SM_Cardboard_Wall_Dry.fbx"),
                         ("50", "SM_Cardboard_Wall_Dry_50.fbx"),
                         ("hole", "SM_Cardboard_Wall_Dry_Hole.fbx")]:
        clear_scene()
        m_tan = make_mat("MAT_CB_Dry", 0xCA995B, roughness=0.88)
        m_flute = make_mat("MAT_CB_Flute", 0x8F6536, roughness=0.94)
        parts = []
        if stage == "full":
            parts.append(add_box("Slab", (2.4, 0.24, 1.8), loc=(0, 0, 0.9), mat=m_tan, bevel=0.020, segs=3))
            parts.append(corrugated_strip("FluteTop", 2.34, 0.20, 1.805, m_flute))
        elif stage == "50":
            # Organic gnawed oval bite hole in solid seamless slab!
            hole = []
            for i in range(28):
                a = 2.0 * math.pi * (i / 28.0)
                jit = 1.0 + 0.09 * math.sin(a * 7.0) + 0.05 * math.cos(a * 11.0)
                hole.append((math.cos(a) * 0.44 * jit, 0.62 + math.sin(a) * 0.34 * jit))
            parts.append(make_slab_with_cutout("Slab50", 2.4, 1.8, 0.24, hole, m_tan, m_flute, open_bottom=False))
            parts.append(corrugated_strip("FluteTop", 2.34, 0.20, 1.805, m_flute))
        else:
            # Smoothly gnawed passable archway opening in solid seamless slab!
            arch = [(-0.62, 0.0)]
            for i in range(25):
                a = math.pi - math.pi * (i / 24.0)
                jit = 1.0 + 0.045 * math.sin(a * 9.0)
                arch.append((math.cos(a) * 0.62 * jit, 0.06 + math.sin(a) * 1.24 * jit))
            arch.append((0.62, 0.0))
            parts.append(make_slab_with_cutout("SlabHole", 2.4, 1.8, 0.24, arch, m_tan, m_flute, open_bottom=True))
            parts.append(corrugated_strip("FluteTop", 2.34, 0.20, 1.805, m_flute))
        obj = join_parts(parts, fname.replace(".fbx", ""))
        ground_center_bake([obj], fname, notes="Seamless beveled kraft slab with sculpted curved bite-hole/archway & wavy flute top.")


def build_exposed_wire_spark():
    clear_scene()
    m_rub = make_mat("MAT_Wire_Rubber", 0x22252B, roughness=0.66)
    m_cop = make_mat("MAT_Wire_Copper", 0xD87636, roughness=0.22, metallic=0.94)
    m_spk = make_mat("MAT_Wire_Spark", 0x8CF4FF, roughness=0.08, emission_hex=0x5CE6FF, emission_strength=4.0)
    parts = []
    # Two organically curved insulated rubber cables resting on floor meeting at stripped center!
    parts.append(make_tube("CableL", [(-0.96, 0.02, 0.065), (-0.56, -0.05, 0.065), (-0.22, 0.0, 0.085)], 0.068, segs=24, mat=m_rub))
    parts.append(make_tube("CableR", [(0.96, -0.02, 0.065), (0.56, 0.06, 0.065), (0.22, 0.0, 0.085)], 0.068, segs=24, mat=m_rub))
    for sx in (-1, 1):
        parts.append(add_torus(f"CutLip_{sx}", 0.068, 0.016, maj_seg=24, min_seg=10, loc=(sx * 0.22, 0, 0.085), rot=(0, math.pi / 2, 0), mat=m_rub))
        # 5 splayed curling naked copper filament strands!
        for k in range(5):
            ang = 2.0 * math.pi * k / 5.0
            dy, dz = math.cos(ang), math.sin(ang)
            pts = [
                (sx * 0.21, dy * 0.022, 0.085 + dz * 0.022),
                (sx * 0.11, dy * 0.058, 0.095 + dz * 0.055),
                (sx * 0.03, dy * 0.085, 0.102 + dz * 0.072),
            ]
            parts.append(make_tube(f"Strand_{sx}_{k}", pts, [0.014, 0.010, 0.006], segs=8, mat=m_cop))
    # Bright crystalline electric spark core
    parts.append(add_sphere("SparkCore", 0.048, segs=16, rings=12, loc=(0, 0, 0.10), mat=m_spk))
    obj = join_parts(parts, "SM_Exposed_Wire_Spark")
    ground_center_bake([obj], "SM_Exposed_Wire_Spark.fbx", notes="Curved insulated cables + 10 splayed copper filaments + spark core.")


def build_twine_tie():
    clear_scene()
    m_tw = make_mat("MAT_Twine", 0xD2A968, roughness=0.90)
    objs = []
    for name, st in [("State_100", 100), ("State_50", 50), ("State_0", 0)]:
        parts = []
        if st == 100:
            parts.extend(_make_braided_rope_segment("Tw", (0, 0, 0.0), (0, 0, 1.10), 0.042, m_tw, strands=3, turns=4.2, steps=22, sag=0.0))
        elif st == 50:
            parts.extend(_make_braided_rope_segment("TwA", (0, 0, 0.0), (0, 0, 0.48), 0.040, m_tw, strands=3, turns=2.0, steps=11, sag=0.0))
            parts.extend(_make_braided_rope_segment("TwB", (0, 0, 0.62), (0, 0, 1.10), 0.040, m_tw, strands=3, turns=2.0, steps=11, sag=0.0))
            parts.append(make_tube("Waist", [(0, 0, 0.46), (0.012, 0, 0.55), (0, 0, 0.64)], 0.016, segs=8, mat=m_tw))
        else:
            parts.extend(_make_braided_rope_segment("StA", (0, 0, 0.0), (0.02, 0, 0.34), 0.036, m_tw, strands=3, turns=1.4, steps=8, sag=0.0))
            parts.extend(_make_braided_rope_segment("StB", (-0.02, 0, 0.76), (0, 0, 1.10), 0.036, m_tw, strands=3, turns=1.4, steps=8, sag=0.0))
        objs.append(join_parts(parts, name))
    shift_z = -min(v.co.z for o in objs for v in o.data.vertices)
    for o in objs:
        shift_verts(o, Vector((0, 0, shift_z)))
    export_fbx(objs, "SM_Twine_Tie.fbx", notes="3-stage true helical twisted natural twine cord (z=0..1.1).")


# ===========================================================================
# GROUP D: 4 KEY ENVIRONMENT PROPS (EXACT PIVOTS & MATERIAL SLOTS!)
# ===========================================================================
def build_exercise_wheel():
    clear_scene()
    m_track = make_mat("MAT_Wheel_Track", 0xECEEF2, roughness=0.45)
    m_rim = make_mat("MAT_Wheel_Rim", 0xE6882C, roughness=0.28, coat=0.45)
    m_rib = make_mat("MAT_Wheel_Rib", 0xF5A448, roughness=0.42)
    m_hub = make_mat("MAT_Wheel_Hub", 0xC96818, roughness=0.30, metallic=0.2)
    m_bear = make_mat("MAT_Metal_Bearing", 0xC4CBD4, roughness=0.20, metallic=0.95)

    parts = []
    # Silky 48-seg continuous running drum rotating around Y axis!
    drum_prof = [
        (0.60, -0.29), (0.64, -0.29), (0.64, 0.29), (0.60, 0.29),
    ]
    parts.append(make_lathe("Drum", drum_prof, segs=48, rot=(math.pi / 2, 0, 0), closed=True, mat=m_track))
    # Smooth rolled orange front & rear rim rings!
    for sy in (-1, 1):
        parts.append(add_torus(f"Rim_{sy}", 0.624, 0.038, maj_seg=48, min_seg=14, loc=(0, sy * 0.268, 0), rot=(math.pi / 2, 0, 0), mat=m_rim))
    # 16 rounded inner non-slip grip treads spanning width!
    for i in range(16):
        a = 2.0 * math.pi * i / 16.0
        parts.append(add_cyl(f"Tread_{i}", 0.018, 0.54, verts=12,
                             loc=(math.cos(a) * 0.596, 0, math.sin(a) * 0.596),
                             rot=(math.pi / 2, 0, 0), mat=m_rib))
    # Swept curved solid rear spoke disc rim + 5 graceful curved spokes!
    parts.append(add_torus("RearRing", 0.58, 0.030, maj_seg=40, min_seg=12, loc=(0, -0.24, 0), rot=(math.pi / 2, 0, 0), mat=m_hub))
    for i in range(5):
        a = 2.0 * math.pi * i / 5.0
        spts = [
            (math.cos(a) * 0.09, -0.20, math.sin(a) * 0.09),
            (math.cos(a + 0.14) * 0.34, -0.23, math.sin(a + 0.14) * 0.34),
            (math.cos(a + 0.24) * 0.59, -0.24, math.sin(a + 0.24) * 0.59),
        ]
        parts.append(make_tube(f"Spoke_{i}", spts, [0.036, 0.028, 0.026], segs=12, mat=m_hub))
    # Machined bearing hub centered strictly at (0, 0, 0) along Y!
    parts.append(add_cyl("HubHousing", 0.125, 0.18, verts=32, loc=(0, -0.18, 0), rot=(math.pi / 2, 0, 0), mat=m_hub, bevel=0.018))
    parts.append(add_cyl("Bearing", 0.056, 0.24, verts=28, loc=(0, -0.18, 0), rot=(math.pi / 2, 0, 0), mat=m_bear, bevel=0.010))

    obj = join_parts(parts, "SM_ExerciseWheel")
    # Preserve exact centered axle (0,0,0) and radius <= 0.662!
    export_fbx([obj], "SM_ExerciseWheel.fbx", out_dir=ENV_DIR,
               notes="48-seg smooth exercise wheel with rolled rims, grip treads, curved spokes & centered Y axle.")


def build_exercise_wheel_stand():
    clear_scene()
    m_wood = make_mat("MAT_Stand_Wood", 0x9C6B3C, roughness=0.72)
    m_base = make_mat("MAT_Stand_Base", 0x5E3E22, roughness=0.80)
    parts = [
        # Preserve exact bounds: x=[-0.43,0.43], y=[-0.26,0.26], z=[-0.79,0.07]!
        add_box("BaseFoot", (0.86, 0.52, 0.10), loc=(0, 0, -0.74), mat=m_base, bevel=0.026, segs=3),
        add_box("BaseStep", (0.72, 0.40, 0.05), loc=(0, 0, -0.665), mat=m_wood, bevel=0.016, segs=2),
        # Swept rounded tubular wooden upright A-frame rising from rear base to exact axle (0, 0, 0)!
        make_tube("UprightL", [(-0.22, -0.14, -0.66), (-0.10, -0.14, -0.32), (0.0, -0.14, 0.0)], 0.044, segs=20, mat=m_wood),
        make_tube("UprightR", [(0.22, -0.14, -0.66), (0.10, -0.14, -0.32), (0.0, -0.14, 0.0)], 0.044, segs=20, mat=m_wood),
        add_cyl("AxleBoss", 0.070, 0.16, verts=28, loc=(0, -0.12, 0.0), rot=(math.pi / 2, 0, 0), mat=m_base, bevel=0.014),
    ]
    obj = join_parts(parts, "SM_ExerciseWheel_Stand")
    export_fbx([obj], "SM_ExerciseWheel_Stand.fbx", out_dir=ENV_DIR,
               notes="Beveled weighted oak base & curved A-frame uprights preserving exact z=[-0.79,0.07] pivot.")


def build_water_bottle():
    clear_scene()
    m_body = make_mat("MAT_Water_Body", 0xDCEEF6, roughness=0.08, coat=0.90)
    m_fill = make_mat("MAT_Water_Fill", 0x39A8D8, roughness=0.06, coat=1.0)
    m_label = make_mat("MAT_Bottle_Label", 0xF5EFE2, roughness=0.45)
    m_cap = make_mat("MAT_Bottle_Cap", 0xD63630, roughness=0.30, coat=0.45)
    m_noz = make_mat("MAT_Metal_Nozzle", 0xC8CFD8, roughness=0.18, metallic=0.96)

    parts = []
    # Contoured 40-seg plastic bottle spanning z=[-0.52, +0.52] centered at (0,0,0)!
    body_prof = [
        (0.0, 0.52), (0.08, 0.52), (0.10, 0.49), (0.16, 0.46), (0.215, 0.39),
        (0.224, 0.30), (0.212, 0.24), (0.224, 0.18),  # ergonomic waist grip ring!
        (0.224, -0.18), (0.206, -0.26), (0.145, -0.32), (0.145, -0.35),
    ]
    parts.append(make_lathe("BottleBody", body_prof, segs=40, mat=m_body))
    # Inner curved water fill
    parts.append(make_lathe("WaterFill", [(0.0, -0.22), (0.19, -0.22), (0.202, -0.14), (0.202, 0.34), (0.0, 0.34)], segs=32, mat=m_fill))
    # Crisp mid label band
    parts.append(make_lathe("Label", [(0.226, -0.10), (0.226, 0.12)], segs=40, mat=m_label))
    # Knurled red screw cap
    def cap_knurl(r, z, th):
        return r + 0.008 * math.cos(30.0 * th) if -0.395 < z < -0.305 else r
    parts.append(make_lathe("BottleCap", [(0.155, -0.30), (0.168, -0.31), (0.168, -0.395), (0.150, -0.405), (0.06, -0.405)], segs=40, r_mod=cap_knurl, mat=m_cap))
    # Angled stainless sipper tube + steel ball-bearing tip ending at z=-0.52!
    parts.append(make_tube("SipperTube", [(0, 0, -0.39), (0, -0.02, -0.45), (0, -0.055, -0.505)], 0.028, segs=20, mat=m_noz))
    parts.append(add_sphere("SipperBall", 0.024, segs=14, rings=10, loc=(0, -0.058, -0.50), mat=m_noz))

    obj = join_parts(parts, "SM_WaterBottle")
    export_fbx([obj], "SM_WaterBottle.fbx", out_dir=ENV_DIR,
               notes="40-seg contoured plastic bottle with grip rings, knurled cap & stainless sipper tube centered at (0,0,0).")


def build_cardboard_tunnel():
    clear_scene()
    m_kraft = make_mat("MAT_Tunnel_Kraft", 0xB88248, roughness=0.88)
    m_rib = make_mat("MAT_Tunnel_Rib", 0x7A5026, roughness=0.94)
    m_tape = make_mat("MAT_Tunnel_Tape", 0xD8CFA8, roughness=0.36, coat=0.35)

    segs = 36
    ro, ri = 1.02, 0.90
    y0, y1 = -1.32, 1.32
    bm = bmesh.new()
    def ring(y):
        pts = [bm.verts.new((math.cos(math.pi * i / segs) * ro, y, max(0.0, math.sin(math.pi * i / segs) * 1.22))) for i in range(segs + 1)]
        pts += [bm.verts.new((math.cos(math.pi * i / segs) * ri, y, max(0.0, math.sin(math.pi * i / segs) * 1.10))) for i in range(segs, -1, -1)]
        return pts
    r0, r1 = ring(y0), ring(y1)
    m_len = len(r0)
    for k in range(m_len):
        kn = (k + 1) % m_len
        bm.faces.new((r0[k], r0[kn], r1[kn], r1[k]))
    bm.faces.new(list(reversed(r0[:segs + 1])) + list(reversed(r0[segs + 1:]))) if False else None
    # Proper end-cap quads around the arch wall thickness!
    for i in range(segs):
        bm.faces.new((r0[i], r0[m_len - 1 - i], r0[m_len - 2 - i], r0[i + 1]))
        bm.faces.new((r1[i], r1[i + 1], r1[m_len - 2 - i], r1[m_len - 1 - i]))
    arch = link_mesh_obj("TunnelArch", bm, m_kraft, smooth=True)
    parts = [arch]
    # Wavy corrugated flute rim exposed cleanly at BOTH open ends!
    for ey in (y0, y1):
        fpts = []
        for i in range(49):
            a = math.pi * (i / 48.0)
            rr = 0.96 + 0.032 * math.sin(i * math.pi)
            fpts.append((math.cos(a) * rr, ey, max(0.02, math.sin(a) * (1.16 + 0.028 * math.sin(i * math.pi)))))
        parts.append(make_tube(f"FluteEnd_{ey}", fpts, 0.018, segs=8, mat=m_rib))
    # Contoured packing tape strips hugging top curve of tunnel
    for ty in (-0.52, 0.52):
        tpts = [(math.cos(math.pi * i / 36.0) * 1.028, ty, max(0.02, math.sin(math.pi * i / 36.0) * 1.228)) for i in range(37)]
        parts.append(make_tube(f"Tape_{ty}", tpts, (0.010, 0.16), segs=8, mat=m_tape))

    obj = join_parts(parts, "SM_CardboardTunnel")
    ground_center_bake([obj], "SM_CardboardTunnel.fbx", out_dir=ENV_DIR,
                       notes="36-seg continuous smooth corrugated arch tunnel with flute rims & contoured tape.")


# ===========================================================================
# AUTOMATED BLENDER AUDIT
# ===========================================================================
def run_audit(exported_list):
    audit_issues = []
    total_tris = 0
    for out_dir, fname, allow_ungrounded in exported_list:
        clear_scene()
        fp = os.path.join(out_dir, fname)
        bpy.ops.import_scene.fbx(filepath=fp)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        if not meshes:
            audit_issues.append(f"{fname}: NO meshes!")
            continue
        tris = 0
        min_z = 1e9
        zero_area = 0
        flat_faces = 0
        for o in meshes:
            me = o.data
            tris += sum(max(0, len(p.vertices) - 2) for p in me.polygons)
            if any(abs(c) > 0.002 for c in o.scale - Vector((1, 1, 1))):
                audit_issues.append(f"{fname}/{o.name}: unapplied scale {list(o.scale)}")
            # Allow MouseTrap_SnapBar pivot at (0,0,0.31)
            if o.name != "MouseTrap_SnapBar" and o.location.length > 0.002:
                audit_issues.append(f"{fname}/{o.name}: unapplied loc {list(o.location)}")
            for v in me.vertices:
                wz = (o.matrix_world @ v.co).z
                if wz < min_z:
                    min_z = wz
            for p in me.polygons:
                if p.area < 1e-8:
                    zero_area += 1
                if not p.use_smooth:
                    flat_faces += 1
        total_tris += tris
        if not allow_ungrounded and abs(min_z) > 0.015:
            audit_issues.append(f"{fname}: min_z={min_z:.4f} (not grounded!)")
        if zero_area > 0:
            audit_issues.append(f"{fname}: {zero_area} zero-area faces!")
        if flat_faces > 10:
            audit_issues.append(f"{fname}: {flat_faces} flat-shaded faces")
    print(f"[AUDIT] Checked {len(exported_list)} FBXs | total={total_tris} tris | issues={len(audit_issues)}")
    for iss in audit_issues:
        print("  ISSUE:", iss)
    return audit_issues


# ===========================================================================
# STUDIO BEAUTY CONTACT SHEETS (saved directly in brain dir + previews/)
# ===========================================================================
def setup_studio(res_x=1440, res_y=860, cam_loc=(0, -8, 4), cam_target=(0, 0, 0.5), lens=42):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX" if "AgX" in [i.identifier for i in scene.view_settings.bl_rna.properties["view_transform"].enum_items] else "Standard"
    world = bpy.data.worlds.new("Studio")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.14, 0.16, 0.21, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.75

    # Ground backdrop floor (matte studio slate so area lights never cast hard mirror squares)
    bpy.ops.mesh.primitive_plane_add(size=80.0, location=(0, 0, -0.002))
    fl = bpy.context.active_object
    fl.data.materials.append(make_mat("StudioFloor", 0x222630, roughness=0.88))

    # Warm golden key light + cool rim fill light for gorgeous 3D curvature separation!
    key = bpy.data.objects.new("Key", bpy.data.lights.new("Key", "AREA"))
    key.data.energy = 850
    key.data.size = 6.0
    key.data.color = (1.0, 0.93, 0.82)
    key.location = (6.0, -7.0, 8.0)
    key.rotation_euler = (Vector(cam_target) - key.location).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(key)

    rim = bpy.data.objects.new("Rim", bpy.data.lights.new("Rim", "AREA"))
    rim.data.energy = 520
    rim.data.size = 5.0
    rim.data.color = (0.68, 0.84, 1.0)
    rim.location = (-6.5, 6.5, 5.5)
    rim.rotation_euler = (Vector(cam_target) - rim.location).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(rim)

    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = lens
    cam.location = cam_loc
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(cam)
    scene.camera = cam
    return scene


def _relink_preview_textures():
    tex_map = {
        "TEX_Hamster_Pip.png": PIP_TEX,
        "TEX_Glue_Amber.png": os.path.join(TEX_DIR, "TEX_Glue_Amber.png"),
        "TEX_Glue_Amber_Normal.png": os.path.join(TEX_DIR, "TEX_Glue_Amber_Normal.png"),
        "TEX_Water_Ripple.png": os.path.join(TEX_DIR, "TEX_Water_Ripple.png"),
        "TEX_Water_Ripple_Normal.png": os.path.join(TEX_DIR, "TEX_Water_Ripple_Normal.png"),
    }
    for img in bpy.data.images:
        base = os.path.basename(img.filepath.replace("\\", "/"))
        if base in tex_map and os.path.exists(tex_map[base]):
            img.filepath = tex_map[base]
            img.reload()
    # Make water bottle body softly translucent in Blender beauty preview
    for m in bpy.data.materials:
        if "MAT_Water_Body" in m.name and m.node_tree:
            bsdf = m.node_tree.nodes.get("Principled BSDF")
            if bsdf and "Alpha" in bsdf.inputs:
                bsdf.inputs["Alpha"].default_value = 0.34


def place_fbx(out_dir, fname, loc, rot_z=0.0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(out_dir, fname))
    added = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    for o in added:
        if rot_z != 0.0:
            o.rotation_euler.z += math.radians(rot_z)
            # Rotate offset around origin for multi-object assemblies
            p = Matrix.Rotation(math.radians(rot_z), 3, "Z") @ o.location
            o.location = p
        o.location += Vector(loc)
    _relink_preview_textures()
    return added


def render_sheet(name, items, cam_loc, cam_target, lens=42, res=(1440, 860), key_energy=1000):
    clear_scene()
    scene = setup_studio(res[0], res[1], cam_loc, cam_target, lens=lens)
    bpy.data.objects["Key"].data.energy = key_energy
    for out_dir, fname, loc, rz in items:
        place_fbx(out_dir, fname, loc, rz)
    p_brain = os.path.join(BRAIN_DIR, name)
    p_prev = os.path.join(PREVIEW_DIR, name)
    scene.render.filepath = p_brain
    bpy.ops.render.render(write_still=True)
    shutil.copy2(p_brain, p_prev)
    print(f"[RENDER] Saved {p_brain}")


def render_all_sheets():
    # Sheet 1: Hero Pip Closeup (3/4 front + side + Kittu_Splashed — fully framed!)
    render_sheet(
        "wave5_pip_hero.png",
        [
            (GEN_DIR, "SM_Hamster_Pip_Forward.fbx", (-0.98, 0.0, 0.0), 28),
            (GEN_DIR, "SM_Hamster_Pip_Forward.fbx", (0.04, 0.0, 0.0), -68),
            (GEN_DIR, "SM_Kittu_Splashed.fbx", (1.28, 0.0, 0.0), 16),
        ],
        cam_loc=(0.18, -3.95, 1.38), cam_target=(0.18, 0.0, 0.25), lens=44, res=(1440, 760), key_energy=450,
    )
    # Sheet 2: Hero Hazards & Puzzles (wide framing showing all 10 completely!)
    render_sheet(
        "wave5_heroes_sheet.png",
        [
            (GEN_DIR, "SM_Wall_Outlet_Socket.fbx", (-4.4, 2.0, 0.0), 0),
            (GEN_DIR, "SM_Power_Plug.fbx", (-2.6, 2.0, 0.0), 20),
            (GEN_DIR, "SM_Book_Rope_Retainer.fbx", (-0.9, 2.0, 0.0), 25),
            (GEN_DIR, "SM_Bottle_Stand.fbx", (1.5, 2.1, 0.0), 0),
            (GEN_DIR, "SM_Glue_Trap_Board.fbx", (4.3, 2.0, 0.0), 0),
            (GEN_DIR, "SM_Vacuum_Hose.fbx", (-4.2, -1.2, 0.0), 15),
            (GEN_DIR, "SM_Hair_Dryer_Vent.fbx", (-1.5, -1.2, 0.0), 0),
            (GEN_DIR, "SM_Roomba_Bot.fbx", (1.0, -1.2, 0.0), 12),
            (GEN_DIR, "SM_MouseTrap_Snap.fbx", (3.6, -1.2, 0.0), -18),
            (GEN_DIR, "SM_Cardboard_Switch_Pin.fbx", (5.8, -1.2, 0.0), 15),
        ],
        cam_loc=(0.65, -13.2, 5.9), cam_target=(0.65, 0.3, 0.65), lens=34, res=(1600, 900), key_energy=1850,
    )
    # Sheet 3: Giant Hand, Mug Cover, Basin, Pillow, Skull, Bone + 4 Env Props!
    render_sheet(
        "wave5_organic_env_sheet.png",
        [
            (GEN_DIR, "SM_Giant_Hand_Hero.fbx", (-4.8, 1.4, 0.0), 20),
            (GEN_DIR, "SM_Heavy_Mug_Cover.fbx", (-2.0, 1.3, 0.0), -25),
            (GEN_DIR, "SM_Ceramic_Water_Basin.fbx", (0.9, 1.3, 0.0), 0),
            (GEN_DIR, "SM_Fluffy_Pastel_Pillow.fbx", (3.8, 1.3, 0.0), 12),
            (GEN_DIR, "SM_Skull_Cartoon.fbx", (-4.5, -1.5, 0.0), 18),
            (GEN_DIR, "SM_Bone_Chunk.fbx", (-3.5, -1.5, 0.0), 15),
            (ENV_DIR, "SM_ExerciseWheel.fbx", (-1.6, -1.5, 0.79), 20),
            (ENV_DIR, "SM_ExerciseWheel_Stand.fbx", (-1.6, -1.5, 0.79), 20),
            (ENV_DIR, "SM_WaterBottle.fbx", (0.6, -1.5, 0.72), 0),
            (ENV_DIR, "SM_CardboardTunnel.fbx", (3.6, -1.6, 0.0), -18),
        ],
        cam_loc=(-0.2, -10.8, 4.9), cam_target=(-0.1, 0.0, 0.8), lens=35, res=(1600, 900), key_energy=1750,
    )
    # Sheet 4: Pushables in FRONT row (unobstructed!) + Cardboard Walls & Wire in BACK row!
    render_sheet(
        "wave5_pushables_sheet.png",
        [
            (GEN_DIR, "SM_Cardboard_Wall_Dry.fbx", (-3.2, 2.0, 0.0), 0),
            (GEN_DIR, "SM_Cardboard_Wall_Dry_50.fbx", (0.0, 2.0, 0.0), 0),
            (GEN_DIR, "SM_Cardboard_Wall_Dry_Hole.fbx", (3.2, 2.0, 0.0), 0),
            (GEN_DIR, "SM_Exposed_Wire_Spark.fbx", (6.0, 1.6, 0.0), 0),
            (GEN_DIR, "SM_Pushable_Cork.fbx", (-4.6, -1.4, 0.0), 0),
            (GEN_DIR, "SM_Pushable_Foam_Sponge.fbx", (-3.1, -1.4, 0.0), 15),
            (GEN_DIR, "SM_Pushable_Glass_Marble.fbx", (-1.7, -1.4, 0.0), 0),
            (GEN_DIR, "SM_Pushable_Jam_Jar_Lid.fbx", (0.1, -1.4, 0.0), 0),
            (GEN_DIR, "SM_Pushable_Rubber_Eraser.fbx", (2.1, -1.4, 0.0), 18),
            (GEN_DIR, "SM_Pushable_Soda_Cap.fbx", (3.6, -1.4, 0.0), 0),
            (GEN_DIR, "SM_Pushable_Sugar_Cube.fbx", (4.9, -1.4, 0.0), 22),
            (GEN_DIR, "SM_Pushable_Sunflower_Seed.fbx", (6.1, -1.4, 0.0), -25),
        ],
        cam_loc=(0.75, -11.4, 4.8), cam_target=(0.75, 0.3, 0.55), lens=32, res=(1600, 880), key_energy=1650,
    )
    # Sheet 5: Hero Closeup Verification (Roomba, MouseTrap, VacuumHose, GiantHand, Outlet+Plug)
    render_sheet(
        "wave5_closeups.png",
        [
            (GEN_DIR, "SM_Vacuum_Hose.fbx", (-3.5, 0.0, 0.0), 22),
            (GEN_DIR, "SM_Roomba_Bot.fbx", (-1.1, 0.0, 0.0), 18),
            (GEN_DIR, "SM_MouseTrap_Snap.fbx", (1.2, 0.0, 0.0), -20),
            (GEN_DIR, "SM_Giant_Hand_Hero.fbx", (3.6, 0.4, 0.0), 24),
        ],
        cam_loc=(0.1, -6.2, 2.35), cam_target=(0.1, 0.0, 0.72), lens=44, res=(1600, 760), key_energy=950,
    )


def main():
    build_hamster_pip()
    build_kittu_splashed()
    build_wall_outlet_socket()
    build_power_plug()
    build_book_rope_retainer()
    build_bottle_stand()
    build_ceramic_water_basin()
    build_glue_trap_board()
    build_vacuum_hose()
    build_hair_dryer_vent()
    build_roomba_bot()
    build_mouse_trap()
    build_switch_lever()
    build_fluffy_pastel_pillow()
    build_giant_hand_hero()
    build_heavy_mug_cover()
    build_bone_chunk()
    build_skull_cartoon()
    build_pushables()
    build_cardboard_walls()
    build_exposed_wire_spark()
    build_twine_tie()
    build_exercise_wheel()
    build_exercise_wheel_stand()
    build_water_bottle()
    build_cardboard_tunnel()

    with open(REPORT_PATH, "w") as f:
        json.dump(REPORT, f, indent=2)
    print(f"[HP] Wrote coords report: {REPORT_PATH} ({len(REPORT)} assets)")

    exported = []
    for fname, info in REPORT.items():
        out_dir = ENV_DIR if "Environment/Props/Models" in info["path"] else GEN_DIR
        allow_ungrounded = fname in ("SM_ExerciseWheel.fbx", "SM_ExerciseWheel_Stand.fbx", "SM_WaterBottle.fbx")
        exported.append((out_dir, fname, allow_ungrounded))
    run_audit(exported)
    render_all_sheets()


if __name__ == "__main__":
    main()
