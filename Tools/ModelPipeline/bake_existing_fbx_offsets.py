"""Deterministically bake unapplied location/rotation/scale offsets into mesh vertices
for all remaining affected FBXs in Assets/Models/Generated/, and audit ALL FBXs afterwards.

Preserves:
  - Materials, UVs, normals/shading.
  - Multi-state chew triplet relative alignment (shared shift computed from State_100).
  - Intentional hinge pivots (loc=(0,0,0), rot=(0,0,0), scale=(1,1,1) baked relative to hinge):
      * SM_Hinged_Switch_Flap.fbx  (top hinge edge z=0)
      * SM_Marker_Pen_Ramp.fbx     (base hinge edge y=0)
      * SM_Wooden_Spoon_Bridge.fbx (handle base hinge y=0)
      * SM_Seesaw_Base.fbx         (center tilt hinge 0,0,0)
      * SM_MouseTrap_Snap.fbx      (handled by upgrade_showcase_props.py; SnapBar axle at (0,0,0.31))
"""
import glob
import json
import os
import sys
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
GEN_DIR = os.path.join(ROOT, "Assets", "Models", "Generated")
AUDIT_PATH = os.path.join(HERE, "wave1_fbx_audit.json")

STANDARD_GROUNDED = [
    "SM_Bath_Sponge_Pad.fbx",
    "SM_Foil_Chip_Bag_Strip.fbx",
    "SM_Pushable_Cork.fbx",
    "SM_Pushable_Foam_Sponge.fbx",
    "SM_Pushable_Glass_Marble.fbx",
    "SM_Pushable_Jam_Jar_Lid.fbx",
    "SM_Pushable_Rubber_Eraser.fbx",
    "SM_Pushable_Soda_Cap.fbx",
    "SM_Pushable_Sugar_Cube.fbx",
    "SM_Pushable_Sunflower_Seed.fbx",
    "SM_Saucer_Dish.fbx",
    "SM_Smoothie_Cup.fbx",
    "SM_Spice_Box_Shield.fbx",
    "SM_Sunlit_Window_Frame.fbx",
    "SM_Wooden_Toy_Block.fbx",
]

MULTI_STATE_CHEW = [
    "SM_Brittle_Flap_OneBite.fbx",
    "SM_Cardboard_Strut_Small.fbx",
    "SM_Dangling_Cotton_String.fbx",
    "SM_Rubber_Band_Coil.fbx",
    "SM_Twine_Tie.fbx",
    "SM_YellowMarked_Bypass.fbx",
]

HINGE_PRESERVED = [
    "SM_Hinged_Switch_Flap.fbx",
    "SM_Marker_Pen_Ramp.fbx",
    "SM_Wooden_Spoon_Bridge.fbx",
    "SM_Seesaw_Base.fbx",
]


def bake_obj_world_into_verts(obj):
    mat = obj.matrix_world.copy()
    obj.parent = None
    obj.data.transform(mat)
    obj.data.update()
    obj.matrix_world = Matrix.Identity(4)


def shift_verts(obj, delta):
    dv = Vector(delta)
    for v in obj.data.vertices:
        v.co += dv
    obj.data.update()


def export_selected(objs, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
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


def bake_file(filename, mode):
    path = os.path.join(GEN_DIR, filename)
    if not os.path.exists(path):
        print(f"[Bake] SKIP missing {filename}")
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    objs = [o for o in bpy.data.objects if o.type == "MESH"]
    if not objs:
        print(f"[Bake] SKIP no mesh in {filename}")
        return

    # Snapshot world matrices before unparenting so hierarchy offsets are baked accurately
    mats = {o: o.matrix_world.copy() for o in objs}
    for o in objs:
        o.parent = None
        o.data.transform(mats[o])
        o.data.update()
        o.matrix_world = Matrix.Identity(4)

    if mode == "ground":
        pts = [v.co for o in objs for v in o.data.vertices]
        shift = Vector((
            -0.5 * (min(p.x for p in pts) + max(p.x for p in pts)),
            -0.5 * (min(p.y for p in pts) + max(p.y for p in pts)),
            -min(p.z for p in pts),
        ))
        for o in objs:
            shift_verts(o, shift)
    elif mode == "chew":
        ref = next((o for o in objs if o.name == "State_100"), objs[0])
        pts = [v.co for v in ref.data.vertices]
        shift = Vector((
            -0.5 * (min(p.x for p in pts) + max(p.x for p in pts)),
            -0.5 * (min(p.y for p in pts) + max(p.y for p in pts)),
            -min(p.z for p in pts),
        ))
        for o in objs:
            shift_verts(o, shift)
    elif mode == "hinge":
        # Keep exact hinge origin at (0, 0, 0), already baked above!
        pass

    export_selected(objs, path)
    print(f"[Bake] {mode:6s} | {filename:34s} | objs={len(objs)}")


def audit_all():
    results = []
    failures = []
    allowed_hinges = {
        "SM_Hinged_Switch_Flap.fbx",
        "SM_Marker_Pen_Ramp.fbx",
        "SM_Wooden_Spoon_Bridge.fbx",
        "SM_Seesaw_Base.fbx",
    }
    for path in sorted(glob.glob(os.path.join(GEN_DIR, "*.fbx"))):
        fn = os.path.basename(path)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=path)
        objs = [o for o in bpy.data.objects if o.type == "MESH"]
        mesh_entries = []
        file_issues = []
        for o in objs:
            pts = [o.matrix_world @ v.co for v in o.data.vertices]
            if not pts:
                continue
            xs = [p.x for p in pts]
            ys = [p.y for p in pts]
            zs = [p.z for p in pts]
            loc = [round(float(x), 4) for x in o.location]
            rot = [round(float(x), 4) for x in o.rotation_euler]
            scl = [round(float(x), 4) for x in o.scale]
            minz = round(min(zs), 4)
            maxz = round(max(zs), 4)
            cx = round(0.5 * (min(xs) + max(xs)), 4)
            cy = round(0.5 * (min(ys) + max(ys)), 4)
            sz = [round(max(xs) - min(xs), 3), round(max(ys) - min(ys), 3), round(max(zs) - min(zs), 3)]
            tris = sum(max(0, len(p.vertices) - 2) for p in o.data.polygons)

            is_snapbar = (fn == "SM_MouseTrap_Snap.fbx" and o.name == "MouseTrap_SnapBar")
            is_chew_sub = o.name in ("State_50", "State_0")
            is_hinge = fn in allowed_hinges
            is_bottle_stand = (fn == "SM_Bottle_Stand.fbx")

            if any(abs(v) > 0.002 for v in loc) and not is_snapbar:
                file_issues.append(f"{o.name}: non-zero loc {loc}")
            if any(abs(v - 1.0) > 0.002 for v in scl):
                file_issues.append(f"{o.name}: non-unit scale {scl}")
            if not is_snapbar and not is_chew_sub and not is_hinge and abs(minz) > 0.005:
                file_issues.append(f"{o.name}: minZ={minz}")
            if not is_snapbar and not is_chew_sub and not is_hinge and not is_bottle_stand:
                if abs(cx) > 0.025 or abs(cy) > 0.025:
                    # Asymmetric functional attachments deliberately keep the primary body at (0,0)
                    # (Roomba chassis, Vent grate, Switch pedestal, Outlet housing).
                    if fn not in (
                        "SM_Roomba_Bot.fbx",
                        "SM_Hair_Dryer_Vent.fbx",
                        "SM_Wall_Outlet_Socket.fbx",
                        "SM_Cardboard_Switch_Pin.fbx",
                    ):
                        file_issues.append(f"{o.name}: off-center XY ({cx}, {cy})")
            mesh_entries.append({
                "name": o.name,
                "tris": tris,
                "loc": loc,
                "rot": rot,
                "scale": scl,
                "size_blender": sz,
                "center_xy": [cx, cy],
                "z_range": [minz, maxz],
            })
        if file_issues:
            failures.append({"file": fn, "issues": file_issues})
        results.append({"file": fn, "meshes": mesh_entries, "issues": file_issues})

    with open(AUDIT_PATH, "w", encoding="utf-8") as f:
        json.dump(results, f, indent=2)
    print(f"\n[Audit] Scanned {len(results)} FBXs. Failures: {len(failures)}")
    for fail in failures:
        print(f"  FAIL {fail['file']}: {fail['issues']}")
    return len(failures)


if __name__ == "__main__":
    for fn in STANDARD_GROUNDED:
        bake_file(fn, "ground")
    for fn in MULTI_STATE_CHEW:
        bake_file(fn, "chew")
    for fn in HINGE_PRESERVED:
        bake_file(fn, "hinge")
    n_fail = audit_all()
    if n_fail > 0:
        sys.exit(1)
