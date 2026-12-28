"""
Generates 28 Android-optimized, craft-diorama 3D story-puzzle props for Kittu: The Escapee / Squeak Out.
Runs isolated via:
  /snap/blender/8106/blender --background --factory-startup --python Tools/ModelPipeline/generate_story_props.py

Strict Rules:
- Hero/trap props < 3,000 tris; modular props < 800 tris.
- Chewable props export 3 named children inside one FBX: State_100, State_50, State_0.
- Hinged props place object origin EXACTLY at the physical hinge line (for clean Unity rotation!).
- Pushable props sit cleanly with min.z = 0 (grounded!).
- Outputs all FBXs to Assets/Models/Generated/ + prints exact tri-counts & pivot summary.
- Renders Tools/ModelPipeline/previews/story_props_sheet.png for visual verification.
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

REPO = "/home/justy/Documents/GitHub/Hamster-Escape"
OUT_DIR = os.path.join(REPO, "Assets/Models/Generated")
PREV_DIR = os.path.join(REPO, "Tools/ModelPipeline/previews")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREV_DIR, exist_ok=True)

STATS = []


def clear_all():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat in list(bpy.data.materials):
        bpy.data.materials.remove(mat)


def make_mat(name, rgba, rough=0.65, metal=0.0, emit=None, emit_strength=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = emit
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return mat


def add_box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), mat=None, bevel=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    bpy.context.collection.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def add_cyl(name, r1, r2, h, segs=16, loc=(0, 0, 0), rot=(0, 0, 0), mat=None):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=h)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    bpy.context.collection.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def add_sphere(name, r, segs=14, rings=10, loc=(0, 0, 0), scale=(1, 1, 1), mat=None):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings, radius=r)
    for v in bm.verts:
        v.co.x *= scale[0]
        v.co.y *= scale[1]
        v.co.z *= scale[2]
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    bpy.context.collection.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def count_tris(objs):
    return sum(sum(max(0, len(p.vertices) - 2) for p in o.data.polygons) for o in objs if o.type == 'MESH')


def export_objs(filename, objs, pivot_note="Bottom-center (min.z=0)"):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False, mesh_smooth_type='FACE'
    )
    tris = count_tris(objs)
    STATS.append((filename, tris, pivot_note))
    print(f"EXPORTED {filename}: {tris} tris | pivot={pivot_note}")


def make_chew_triplet(filename, builder_fn, pivot_note="Bottom-center, 3 states (State_100/50/0)"):
    """Exports one FBX containing 3 named mesh objects: State_100, State_50, State_0."""
    clear_all()
    s100 = builder_fn(0)
    s100.name = "State_100"
    s50 = builder_fn(1)
    s50.name = "State_50"
    s0 = builder_fn(2)
    s0.name = "State_0"
    export_objs(filename, [s100, s50, s0], pivot_note)


def join_into(name, parts):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return obj


# --- SHARED PALETTE ---
def build_all():
    # 1. SM_Wooden_Toy_Block
    clear_all()
    m_wood = make_mat("MAT_ToyWood", (0.86, 0.72, 0.48, 1), 0.72)
    m_red = make_mat("MAT_ToyRed", (0.82, 0.16, 0.16, 1), 0.45)
    m_blue = make_mat("MAT_ToyBlue", (0.18, 0.42, 0.80, 1), 0.45)
    parts = [
        add_box("Blk", (0.88, 0.88, 0.88), (0, 0, 0.44), mat=m_wood, bevel=0.05),
        add_box("BandX", (0.91, 0.62, 0.62), (0, 0, 0.44), mat=m_red),
        add_box("BandY", (0.62, 0.91, 0.62), (0, 0, 0.44), mat=m_blue),
        add_box("BandZ", (0.62, 0.62, 0.91), (0, 0, 0.44), mat=m_red),
    ]
    export_objs("SM_Wooden_Toy_Block.fbx", [join_into("SM_Wooden_Toy_Block", parts)], "Bottom-center")

    # 2. SM_Pushable_Cork
    clear_all()
    m_cork = make_mat("MAT_Cork", (0.66, 0.48, 0.28, 1), 0.90)
    obj = add_cyl("SM_Pushable_Cork", 0.36, 0.42, 0.56, segs=18, loc=(0, 0, 0.28), mat=m_cork)
    export_objs("SM_Pushable_Cork.fbx", [obj], "Bottom-center (pushable)")

    # 3. SM_Marker_Pen_Ramp (hinge at base end y=0, z=0!)
    clear_all()
    m_body = make_mat("MAT_MarkerWhite", (0.92, 0.92, 0.90, 1), 0.30)
    m_cap = make_mat("MAT_MarkerRed", (0.86, 0.14, 0.20, 1), 0.28)
    parts = [
        add_box("PenBody", (0.68, 2.20, 0.16), (0, 1.10, 0.08), mat=m_body, bevel=0.03),
        add_box("PenCap", (0.72, 0.55, 0.18), (0, 2.15, 0.09), mat=m_cap, bevel=0.03),
    ]
    o = join_into("SM_Marker_Pen_Ramp", parts)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    export_objs("SM_Marker_Pen_Ramp.fbx", [o], "Hinge at Y=0 base edge")

    # 4. SM_Twine_Tie (3 chew states)
    def twine(st):
        m_tw = make_mat("MAT_Twine", (0.78, 0.66, 0.42, 1), 0.92)
        if st == 0:
            return join_into("T", [add_cyl("a", 0.06, 0.06, 1.1, 10, (0, 0, 0.55), mat=m_tw)])
        if st == 1:
            return join_into("T", [
                add_cyl("a", 0.05, 0.03, 0.48, 10, (0, 0, 0.24), mat=m_tw),
                add_cyl("b", 0.03, 0.05, 0.42, 10, (0, 0, 0.89), mat=m_tw),
            ])
        return join_into("T", [
            add_cyl("a", 0.04, 0.02, 0.18, 8, (0, 0, 0.09), mat=m_tw),
            add_cyl("b", 0.02, 0.04, 0.18, 8, (0, 0, 1.01), mat=m_tw),
        ])
    make_chew_triplet("SM_Twine_Tie.fbx", twine)

    # 5. SM_Cardboard_Strut_Small (3 chew states)
    def strut(st):
        m_cb = make_mat("MAT_CB_Light", (0.78, 0.60, 0.36, 1), 0.82)
        if st == 0:
            return add_box("S", (0.48, 0.18, 1.45), (0, 0, 0.725), mat=m_cb, bevel=0.015)
        if st == 1:
            return join_into("S", [
                add_box("a", (0.48, 0.18, 0.52), (0, 0, 0.26), mat=m_cb),
                add_box("b", (0.28, 0.16, 0.45), (0.09, 0, 0.72), mat=m_cb),
                add_box("c", (0.48, 0.18, 0.46), (0, 0, 1.22), mat=m_cb),
            ])
        return join_into("S", [
            add_box("a", (0.48, 0.18, 0.18), (0, 0, 0.09), mat=m_cb),
            add_box("b", (0.48, 0.18, 0.18), (0, 0, 1.36), mat=m_cb),
        ])
    make_chew_triplet("SM_Cardboard_Strut_Small.fbx", strut)

    # 6. SM_Bath_Sponge_Pad
    clear_all()
    m_sp = make_mat("MAT_BathSponge", (0.98, 0.84, 0.18, 1), 0.96)
    m_gr = make_mat("MAT_ScrubGreen", (0.24, 0.62, 0.28, 1), 0.98)
    parts = [
        add_box("SpongeTop", (2.1, 1.5, 0.36), (0, 0, 0.24), mat=m_sp, bevel=0.09),
        add_box("ScrubBot", (2.12, 1.52, 0.09), (0, 0, 0.045), mat=m_gr, bevel=0.02),
    ]
    export_objs("SM_Bath_Sponge_Pad.fbx", [join_into("SM_Bath_Sponge_Pad", parts)], "Bottom-center")

    # 7. SM_Pushable_Glass_Marble
    clear_all()
    m_gl = make_mat("MAT_MarbleGlass", (0.16, 0.76, 0.88, 1), 0.08, 0.15, (0.12, 0.55, 0.68, 1), 0.5)
    o = add_sphere("SM_Pushable_Glass_Marble", 0.32, segs=18, rings=12, loc=(0, 0, 0.32), mat=m_gl)
    export_objs("SM_Pushable_Glass_Marble.fbx", [o], "Bottom-center (pushable)")

    # 8. SM_Seesaw_Base (origin at hinge center!)
    clear_all()
    m_wd = make_mat("MAT_SeesawWood", (0.58, 0.40, 0.22, 1), 0.75)
    m_fl = make_mat("MAT_CounterFlap", (0.86, 0.64, 0.28, 1), 0.65)
    parts = [
        add_box("Plank", (1.2, 2.6, 0.14), (0, 0, 0.0), mat=m_wd, bevel=0.02),
        add_box("BackFlap", (1.1, 0.85, 0.18), (0, -0.95, 0.12), mat=m_fl, bevel=0.02),
        add_box("RailL", (0.10, 2.6, 0.20), (-0.55, 0, 0.12), mat=m_wd),
        add_box("RailR", (0.10, 2.6, 0.20), (0.55, 0, 0.12), mat=m_wd),
    ]
    o = join_into("SM_Seesaw_Base", parts)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    export_objs("SM_Seesaw_Base.fbx", [o], "Center tilt hinge (0,0,0)")

    # 9. SM_Pushable_Soda_Cap
    clear_all()
    m_cap = make_mat("MAT_SodaRed", (0.90, 0.14, 0.14, 1), 0.28)
    parts = [add_cyl("Cap", 0.46, 0.44, 0.24, segs=20, loc=(0, 0, 0.12), mat=m_cap)]
    for i in range(10):
        a = i * math.tau / 10
        parts.append(add_box(f"Rib{i}", (0.06, 0.06, 0.22), (math.cos(a)*0.45, math.sin(a)*0.45, 0.11), (0, 0, a), mat=m_cap))
    export_objs("SM_Pushable_Soda_Cap.fbx", [join_into("SM_Pushable_Soda_Cap", parts)], "Bottom-center (pushable)")

    # 10. SM_Ceramic_Water_Basin
    clear_all()
    m_cer = make_mat("MAT_CeramicWhite", (0.90, 0.91, 0.93, 1), 0.22)
    m_wat = make_mat("MAT_BasinWater", (0.12, 0.52, 0.72, 1), 0.08)
    parts = [add_cyl("Floor", 1.8, 1.5, 0.14, 24, (0, 0, 0.07), mat=m_cer)]
    for i in range(12):
        a = i * math.tau / 12
        parts.append(add_box(f"Rim{i}", (0.95, 0.18, 0.65), (math.cos(a)*1.65, math.sin(a)*1.65, 0.35), (0, 0, a + math.pi/2), mat=m_cer))
    parts.append(add_cyl("Water", 1.58, 1.58, 0.06, 20, (0, 0, 0.36), mat=m_wat))
    export_objs("SM_Ceramic_Water_Basin.fbx", [join_into("SM_Ceramic_Water_Basin", parts)], "Bottom-center")

    # 11. SM_Pushable_Rubber_Eraser
    clear_all()
    m_pk = make_mat("MAT_EraserPink", (0.94, 0.44, 0.52, 1), 0.85)
    m_bl = make_mat("MAT_EraserBlue", (0.24, 0.44, 0.76, 1), 0.85)
    parts = [
        add_box("Pink", (0.88, 0.85, 0.34), (0, 0.25, 0.17), mat=m_pk, bevel=0.04),
        add_box("Blue", (0.88, 0.45, 0.34), (0, -0.35, 0.17), mat=m_bl, bevel=0.04),
    ]
    export_objs("SM_Pushable_Rubber_Eraser.fbx", [join_into("SM_Pushable_Rubber_Eraser", parts)], "Bottom-center (pushable)")

    # 12. SM_YellowMarked_Bypass (3 chew states)
    def bypass(st):
        m_cb = make_mat("MAT_CB_Dry", (0.76, 0.58, 0.34, 1), 0.82)
        m_yl = make_mat("MAT_SafeYellow", (0.98, 0.84, 0.16, 1), 0.45, 0.0, (0.98, 0.84, 0.16, 1), 0.4)
        if st == 0:
            return join_into("B", [
                add_box("Panel", (2.2, 0.24, 1.8), (0, 0, 0.9), mat=m_cb),
                add_box("Stripe1", (1.6, 0.28, 0.22), (0, 0, 1.15), mat=m_yl),
                add_box("Stripe2", (1.6, 0.28, 0.22), (0, 0, 0.65), mat=m_yl),
            ])
        if st == 1:
            return join_into("B", [
                add_box("L", (0.65, 0.24, 1.8), (-0.78, 0, 0.9), mat=m_cb),
                add_box("R", (0.65, 0.24, 1.8), (0.78, 0, 0.9), mat=m_cb),
                add_box("T", (1.2, 0.24, 0.55), (0, 0, 1.52), mat=m_cb),
                add_box("Sy", (0.9, 0.28, 0.20), (0, 0, 1.52), mat=m_yl),
            ])
        return join_into("B", [
            add_box("L", (0.28, 0.24, 1.8), (-0.96, 0, 0.9), mat=m_cb),
            add_box("R", (0.28, 0.24, 1.8), (0.96, 0, 0.9), mat=m_cb),
            add_box("T", (2.2, 0.24, 0.22), (0, 0, 1.69), mat=m_cb),
        ])
    make_chew_triplet("SM_YellowMarked_Bypass.fbx", bypass)

    # 13. SM_Saucer_Dish
    clear_all()
    m_sc = make_mat("MAT_Saucer", (0.92, 0.89, 0.84, 1), 0.25)
    parts = [
        add_cyl("Base", 0.72, 1.18, 0.14, 22, (0, 0, 0.07), mat=m_sc),
        add_cyl("Rim", 1.18, 1.24, 0.12, 22, (0, 0, 0.16), mat=m_sc),
    ]
    export_objs("SM_Saucer_Dish.fbx", [join_into("SM_Saucer_Dish", parts)], "Bottom-center")

    # 14. SM_Pushable_Sunflower_Seed
    clear_all()
    m_sd = make_mat("MAT_SeedShell", (0.22, 0.20, 0.18, 1), 0.55)
    m_st = make_mat("MAT_SeedStripe", (0.92, 0.88, 0.78, 1), 0.60)
    parts = [
        add_sphere("Seed", 0.34, 14, 10, (0, 0, 0.16), (0.85, 1.35, 0.45), mat=m_sd),
        add_box("Stripe", (0.14, 0.72, 0.32), (0, 0, 0.16), mat=m_st),
    ]
    export_objs("SM_Pushable_Sunflower_Seed.fbx", [join_into("SM_Pushable_Sunflower_Seed", parts)], "Bottom-center (pushable)")

    # 15. SM_Cardboard_Switch_Pin (3 chew states)
    def pin(st):
        m_pin = make_mat("MAT_PinOrange", (0.92, 0.56, 0.20, 1), 0.65)
        if st == 0:
            return add_box("P", (0.24, 0.62, 0.88), (0, 0, 0.44), mat=m_pin, bevel=0.02)
        if st == 1:
            return add_box("P", (0.22, 0.42, 0.46), (0, 0, 0.23), mat=m_pin, bevel=0.02)
        return add_box("P", (0.20, 0.26, 0.14), (0, 0, 0.07), mat=m_pin)
    make_chew_triplet("SM_Cardboard_Switch_Pin.fbx", pin)

    # 16. SM_Pushable_Jam_Jar_Lid
    clear_all()
    m_met = make_mat("MAT_LidMetal", (0.76, 0.78, 0.80, 1), 0.28, 0.85)
    m_top = make_mat("MAT_LidRed", (0.82, 0.18, 0.22, 1), 0.35, 0.20)
    parts = [
        add_cyl("Rim", 0.96, 0.96, 0.22, 24, (0, 0, 0.11), mat=m_met),
        add_cyl("Top", 0.88, 0.88, 0.06, 24, (0, 0, 0.21), mat=m_top),
    ]
    export_objs("SM_Pushable_Jam_Jar_Lid.fbx", [join_into("SM_Pushable_Jam_Jar_Lid", parts)], "Bottom-center (pushable)")

    # 17. SM_Rubber_Band_Coil (3 chew states)
    def rband(st):
        m_rb = make_mat("MAT_RubberTan", (0.86, 0.68, 0.36, 1), 0.72)
        if st == 0:
            return join_into("R", [
                add_box("L", (0.08, 0.12, 1.05), (-0.28, 0, 0.525), mat=m_rb),
                add_box("R", (0.08, 0.12, 1.05), (0.28, 0, 0.525), mat=m_rb),
                add_box("T", (0.64, 0.12, 0.08), (0, 0, 1.05), mat=m_rb),
                add_box("B", (0.64, 0.12, 0.08), (0, 0, 0.04), mat=m_rb),
            ])
        if st == 1:
            return join_into("R", [
                add_box("L", (0.07, 0.10, 0.48), (-0.28, 0, 0.24), mat=m_rb),
                add_box("R", (0.07, 0.10, 0.65), (0.28, 0, 0.72), mat=m_rb),
            ])
        return add_box("R", (0.64, 0.10, 0.06), (0, 0, 0.03), mat=m_rb)
    make_chew_triplet("SM_Rubber_Band_Coil.fbx", rband)

    # 18. SM_Wooden_Spoon_Bridge (hinge at handle base 0,0,0!)
    clear_all()
    m_spn = make_mat("MAT_SpoonWood", (0.72, 0.52, 0.30, 1), 0.76)
    parts = [
        add_box("Handle", (0.72, 3.0, 0.14), (0, 1.50, 0.07), mat=m_spn, bevel=0.03),
        add_sphere("Bowl", 0.68, 16, 10, (0, 3.35, 0.09), (1.0, 1.25, 0.22), mat=m_spn),
    ]
    o = join_into("SM_Wooden_Spoon_Bridge", parts)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    export_objs("SM_Wooden_Spoon_Bridge.fbx", [o], "Hinge at handle base (0,0,0)")

    # 19. SM_Spice_Box_Shield
    clear_all()
    m_bx = make_mat("MAT_SpiceBox", (0.58, 0.20, 0.14, 1), 0.45)
    m_lb = make_mat("MAT_SpiceLabel", (0.94, 0.86, 0.68, 1), 0.50)
    parts = [
        add_box("Box", (1.8, 0.62, 2.5), (0, 0, 1.25), mat=m_bx, bevel=0.03),
        add_box("Label", (1.4, 0.66, 1.05), (0, 0, 1.35), mat=m_lb),
    ]
    export_objs("SM_Spice_Box_Shield.fbx", [join_into("SM_Spice_Box_Shield", parts)], "Bottom-center")

    # 20. SM_Foil_Chip_Bag_Strip
    clear_all()
    m_fl = make_mat("MAT_FoilCrinkle", (0.82, 0.84, 0.88, 1), 0.18, 0.94)
    parts = []
    for ix in range(6):
        h = 0.035 + 0.025 * ((ix % 2) * 2 - 1)
        parts.append(add_box(f"F{ix}", (0.82, 1.9, max(0.02, h + 0.04)), (-2.05 + ix * 0.82, 0, 0.03), (0.04 * (ix % 2), 0.06 * ((ix % 3) - 1), 0), mat=m_fl))
    export_objs("SM_Foil_Chip_Bag_Strip.fbx", [join_into("SM_Foil_Chip_Bag_Strip", parts)], "Bottom-center")

    # 21. SM_Dangling_Cotton_String (3 chew states)
    def cstr(st):
        m_cs = make_mat("MAT_Cotton", (0.95, 0.93, 0.88, 1), 0.92)
        if st == 0:
            return add_cyl("C", 0.055, 0.055, 1.65, 10, (0, 0, 0.825), mat=m_cs)
        if st == 1:
            return add_cyl("C", 0.055, 0.03, 0.85, 10, (0, 0, 1.22), mat=m_cs)
        return add_cyl("C", 0.05, 0.02, 0.28, 8, (0, 0, 1.50), mat=m_cs)
    make_chew_triplet("SM_Dangling_Cotton_String.fbx", cstr)

    # 22. SM_Hinged_Switch_Flap (hinge at top edge 0,0,0!)
    clear_all()
    m_flp = make_mat("MAT_CB_Flap", (0.74, 0.54, 0.32, 1), 0.82)
    o = add_box("SM_Hinged_Switch_Flap", (1.65, 0.14, 1.35), (0, 0, -0.675), mat=m_flp, bevel=0.02)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    export_objs("SM_Hinged_Switch_Flap.fbx", [o], "Top hinge edge (0,0,0)")

    # 23. SM_Pushable_Foam_Sponge
    clear_all()
    m_fm = make_mat("MAT_FoamTeal", (0.34, 0.82, 0.78, 1), 0.95)
    o = add_box("SM_Pushable_Foam_Sponge", (1.1, 0.85, 0.36), (0, 0, 0.18), mat=m_fm, bevel=0.06)
    export_objs("SM_Pushable_Foam_Sponge.fbx", [o], "Bottom-center (pushable)")

    # 24. SM_Pushable_Sugar_Cube
    clear_all()
    m_sg = make_mat("MAT_Sugar", (0.97, 0.96, 0.94, 1), 0.62)
    o = add_box("SM_Pushable_Sugar_Cube", (0.58, 0.58, 0.58), (0, 0, 0.29), mat=m_sg, bevel=0.04)
    export_objs("SM_Pushable_Sugar_Cube.fbx", [o], "Bottom-center (pushable)")

    # 25. SM_MouseTrap_Snap (separate MouseTrap_Bar child pivoted at center axle!)
    clear_all()
    m_mw = make_mat("MAT_TrapWood", (0.70, 0.52, 0.30, 1), 0.78)
    m_br = make_mat("MAT_Brass", (0.86, 0.68, 0.24, 1), 0.25, 0.92)
    m_ch = make_mat("MAT_Cheese", (0.98, 0.80, 0.18, 1), 0.55)
    base = join_into("MouseTrap_Base", [
        add_box("Board", (1.75, 2.5, 0.16), (0, 0, 0.08), mat=m_mw, bevel=0.02),
        add_box("Cheese", (0.68, 0.58, 0.32), (0, 0.75, 0.32), (0, 0, 0.22), mat=m_ch, bevel=0.03),
        add_cyl("Spring", 0.12, 0.12, 1.1, 12, (0, -0.05, 0.22), (0, math.pi/2, 0), mat=m_br),
    ])
    bar = join_into("MouseTrap_Bar", [
        add_box("ArmL", (0.08, 1.25, 0.08), (-0.72, 0.62, 0.0), mat=m_br),
        add_box("ArmR", (0.08, 1.25, 0.08), (0.72, 0.62, 0.0), mat=m_br),
        add_box("Cross", (1.52, 0.10, 0.10), (0, 1.25, 0.0), mat=m_br),
    ])
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bar.location = (0, -0.05, 0.24)
    bar.rotation_euler = (-2.35, 0, 0)  # Cocked upright ready to snap!
    bar.parent = base
    export_objs("SM_MouseTrap_Snap.fbx", [base, bar], "Base bottom-center; MouseTrap_Bar hinged at axle")

    # 26. SM_Brittle_Flap_OneBite (3 chew states)
    def brit(st):
        m_brt = make_mat("MAT_CB_Brittle", (0.86, 0.72, 0.48, 1), 0.88)
        if st == 0:
            return join_into("F", [
                add_box("Main", (2.4, 0.12, 1.8), (0, 0, 0.9), mat=m_brt),
                add_box("Crack", (1.6, 0.15, 0.07), (0, 0, 0.95), (0, 0.22, 0), mat=make_mat("MAT_Crack", (0.22, 0.14, 0.08, 1), 0.95)),
            ])
        if st == 1:
            return add_box("F", (1.1, 0.12, 1.8), (-0.65, 0, 0.9), mat=m_brt)
        return add_box("F", (0.24, 0.12, 1.8), (-1.08, 0, 0.9), mat=m_brt)
    make_chew_triplet("SM_Brittle_Flap_OneBite.fbx", brit)

    # 27. SM_Fluffy_Pastel_Pillow
    clear_all()
    m_pil = make_mat("MAT_PastelPink", (0.98, 0.72, 0.80, 1), 0.92)
    m_btn = make_mat("MAT_PastelCream", (0.98, 0.94, 0.86, 1), 0.70)
    parts = [
        add_sphere("Body", 1.8, 20, 12, (0, 0, 0.48), (1.35, 1.05, 0.34), mat=m_pil),
        add_sphere("Tuft", 0.18, 10, 8, (0, 0, 0.96), (1, 1, 0.5), mat=m_btn),
    ]
    export_objs("SM_Fluffy_Pastel_Pillow.fbx", [join_into("SM_Fluffy_Pastel_Pillow", parts)], "Bottom-center")

    # 28. SM_Sunlit_Window_Frame
    clear_all()
    m_wf = make_mat("MAT_WinWhite", (0.96, 0.96, 0.94, 1), 0.38)
    parts = [
        add_box("Sill", (4.8, 0.85, 0.24), (0, 0, 0.12), mat=m_wf, bevel=0.03),
        add_box("Left", (0.34, 0.42, 4.4), (-2.2, 0, 2.3), mat=m_wf),
        add_box("Right", (0.34, 0.42, 4.4), (2.2, 0, 2.3), mat=m_wf),
        add_box("Top", (4.8, 0.42, 0.34), (0, 0, 4.35), mat=m_wf),
        add_box("MullionH", (4.2, 0.18, 0.16), (0, 0, 2.4), mat=m_wf),
    ]
    export_objs("SM_Sunlit_Window_Frame.fbx", [join_into("SM_Sunlit_Window_Frame", parts)], "Bottom-center sill")


def render_contact_sheet():
    """Imports exported FBXs into a clean grid and renders a single quick Workbench/EEVEE preview PNG."""
    clear_all()
    files = [s[0] for s in STATS]
    cols = 7
    gap = 3.6
    for i, f in enumerate(files):
        bpy.ops.import_scene.fbx(filepath=os.path.join(OUT_DIR, f))
        r = i // cols
        c = i % cols
        for o in bpy.context.selected_objects:
            if o.parent is None:
                o.location += Vector((c * gap - (cols - 1) * gap * 0.5, -r * gap + 5.4, 0))
    # Camera + Sun
    cam_d = bpy.data.cameras.new("Cam")
    cam_d.ortho_scale = 27.5
    cam_d.type = 'ORTHO'
    cam = bpy.data.objects.new("Cam", cam_d)
    cam.location = (0, -24, 18)
    cam.rotation_euler = (math.radians(52), 0, 0)
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera = cam

    sun_d = bpy.data.lights.new("Sun", 'SUN')
    sun_d.energy = 3.2
    sun = bpy.data.objects.new("Sun", sun_d)
    sun.rotation_euler = (math.radians(48), math.radians(20), math.radians(-30))
    bpy.context.collection.objects.link(sun)

    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 1400
    scene.render.resolution_y = 900
    scene.render.filepath = os.path.join(PREV_DIR, "story_props_sheet.png")
    scene.world = bpy.data.worlds.new("W")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.20, 0.21, 0.25, 1)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_all()
    render_contact_sheet()
    print("=== SUMMARY ===")
    for fn, tr, pv in STATS:
        print(f"  {fn:36s} | {tr:4d} tris | {pv}")
