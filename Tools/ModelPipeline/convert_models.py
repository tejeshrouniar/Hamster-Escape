"""Clean + convert the user-supplied Hamster Escape models to game-ready FBX.

What this does for every model:
  * imports the raw OBJ/FBX from Assets/ThirdParty/Incoming/HamsterModels
  * fixes materials (opaque alpha, consistent palette, embedded/copied texture for Pip)
  * orients the model for the side-view play plane (+X = right, +Z up in Blender),
    applies a target game scale, bakes transforms and puts the pivot at feet/ground centre
  * clears custom normals and shades flat for the low-poly look
  * exports FBX (Y-up, -Z forward, texture embedded + copied next to the FBX) to Assets/_Project/Art/...
  * re-imports the FBX to verify bounds/materials and renders preview images

Run from the repo root:
  blender -b --factory-startup --python Tools/ModelPipeline/convert_models.py
"""
import json
import math
import os
import shutil
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
RAW_DIR = os.path.join(ROOT, "Assets", "ThirdParty", "Incoming", "HamsterModels")
ART_OUT = os.path.join(ROOT, "Assets", "_Project", "Art")
PREVIEW_DIR = r"C:\Users\Justy\AppData\Local\Temp\opencode\model_previews"
REPORT_PATH = os.path.join(HERE, "model_report.json")

os.makedirs(PREVIEW_DIR, exist_ok=True)

# Shared palette (linear RGB, matches the source MTL/FBX materials)
C_CARDBOARD = (0.411, 0.201, 0.081)
C_CARDBOARD_INSIDE = (0.330, 0.160, 0.065)
C_TAPE = (0.411, 0.373, 0.273)
C_HAY = (0.538, 0.391, 0.119)

C_BOX_MATS = {
    "Cardboard": {"name": "MAT_Cardboard", "color": C_CARDBOARD},
    "Tape": {"name": "MAT_Cardboard_Tape", "color": C_TAPE},
}

MODELS = [
    {
        "id": "Hamster_Pip",
        "src": "Hamster/Mesh_Hamster.obj",
        "dst": "Characters/Hamster/Models/SM_Hamster_Pip.fbx",
        "rot_z": 90.0,
        "fit": {"type": "dims", "value": (0.92, 0.50, 0.58)},
        "texture_src": "Hamster/Tex_Hamster.png",
        "texture_dst": "Characters/Hamster/Textures/TEX_Hamster_Pip.png",
        "materials": {
            "lambert2SG": {"name": "MAT_Hamster_Pip", "texture": "TEX_Hamster_Pip.png"},
        },
    },
    {
        "id": "Carrot",
        "src": "Carrot/carrot.obj",
        "dst": "Environment/Props/Models/SM_Carrot.fbx",
        "rot_z": 0.0,
        "fit": {"type": "height", "value": 0.36},
        "materials": {
            "lambert2SG": {"name": "MAT_Carrot_Leaf", "color": (0.06, 0.35, 0.01)},
            "lambert3SG": {"name": "MAT_Carrot_Root", "color": (0.88, 0.14, 0.02)},
        },
    },
    {
        "id": "Cucumber",
        "src": "Cucumber/Cucumber_01.obj",
        "dst": "Environment/Props/Models/SM_Cucumber.fbx",
        "rot_z": 90.0,
        "fit": {"type": "max_dim_x", "value": 0.50},
        "materials": {
            "387E4F": {"name": "MAT_Cucumber_Skin", "color": (0.0395, 0.2086, 0.0782)},
            "8BC34A": {"name": "MAT_Cucumber_Flesh", "color": (0.545, 0.765, 0.29)},
            "FFFFFF": {"name": "MAT_Cucumber_Seeds", "color": (1.0, 1.0, 1.0)},
        },
    },
    {
        "id": "Grapes",
        "src": "Grapes/Grapes_01.obj",
        "dst": "Environment/Props/Models/SM_Grapes.fbx",
        "rot_z": -90.0,
        "fit": {"type": "max_dim_x", "value": 0.46},
        "materials": {
            "blinn12SG": {"name": "MAT_Grapes_Skin", "color": (0.33, 0.02, 0.43)},
            "blinn10SG": {"name": "MAT_Grapes_Stem", "color": (0.19, 0.09, 0.06)},
        },
    },
    {
        "id": "Hay_Sheaf",
        "src": "Hay/Hay.fbx",
        "dst": "Environment/Props/Models/SM_Hay_Sheaf.fbx",
        "rot_z": 0.0,
        "fit": {"type": "uniform", "value": 4.2},
        "materials": {
            "Hay": {"name": "MAT_Hay", "color": C_HAY},
        },
    },
    {
        "id": "CardboardBox_SingleRectangle",
        "src": "CardboardBox_SingleRectangle/CardboardBoxes_1.fbx",
        "dst": "Environment/Cardboard/Models/SM_CardboardBox_SingleRectangle.fbx",
        "rot_z": 0.0,
        "fit": {"type": "max_dim_x", "value": 0.90},
        "materials": C_BOX_MATS,
    },
    {
        "id": "CardboardBox_Single",
        "src": "CardboardBox_Single/CardboardBoxes_2.fbx",
        "dst": "Environment/Cardboard/Models/SM_CardboardBox_Single.fbx",
        "rot_z": 0.0,
        "fit": {"type": "max_dim_x", "value": 0.90},
        "materials": C_BOX_MATS,
    },
    {
        "id": "CardboardBox_Stack_A",
        "src": "CardboardBoxes_Multiple_Variant2/CardboardBoxes_3.fbx",
        "dst": "Environment/Cardboard/Models/SM_CardboardBox_Stack_A.fbx",
        "rot_z": 0.0,
        "fit": {"type": "uniform", "value": 1.0},
        "materials": C_BOX_MATS,
    },
    {
        "id": "CardboardBox_Stack_B",
        "src": "CardboardBoxes_Multiple/CardboardBoxes_4.fbx",
        "dst": "Environment/Cardboard/Models/SM_CardboardBox_Stack_B.fbx",
        "rot_z": 0.0,
        "fit": {"type": "uniform", "value": 1.0},
        "materials": C_BOX_MATS,
    },
    {
        "id": "CardboardBox_Open",
        "src": "CardboardBox_Open/cardboardBoxOpen.obj",
        "dst": "Environment/Cardboard/Models/SM_CardboardBox_Open.fbx",
        "rot_z": 0.0,
        "fit": {"type": "uniform", "value": 1.8},
        "materials": {
            "wood": {"name": "MAT_Cardboard", "color": C_CARDBOARD},
            "woodDark": {"name": "MAT_Cardboard_Inside", "color": C_CARDBOARD_INSIDE},
        },
    },
]


# --------------------------------------------------------------------------- utils
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def bbox_world(obj):
    corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    mx = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    return mn, mx


def import_source(path):
    ext = os.path.splitext(path)[1].lower()
    if ext == ".obj":
        bpy.ops.wm.obj_import(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    else:
        raise ValueError("Unsupported source: " + path)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError("No mesh objects imported from " + path)
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active or meshes[0]
    # Bake any parent transform, then drop the parent.
    if obj.parent is not None:
        mw = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = mw
    for o in list(bpy.context.scene.objects):
        if o is not obj:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    return obj


def configure_material(mat, spec, texture_abs=None):
    original = mat.name
    mat.name = spec["name"]
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (300, 0)
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Metallic"].default_value = 0.0
    bsdf.inputs["Roughness"].default_value = 0.85
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.25
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = 1.0
    if texture_abs:
        img = bpy.data.images.load(texture_abs, check_existing=False)
        img.name = os.path.splitext(os.path.basename(texture_abs))[0]
        img.colorspace_settings.name = "sRGB"
        img.alpha_mode = "NONE"
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.location = (-320, 60)
        tex.image = img
        tex.interpolation = "Closest"
        tex.extension = "EXTEND"
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        mat.diffuse_color = (1.0, 1.0, 1.0, 1.0)
    else:
        r, g, b = spec["color"]
        bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)
        mat.diffuse_color = (r, g, b, 1.0)
    # Ensure opaque rendering in Blender 4.2+/5.x
    if hasattr(mat, "surface_render_method"):
        mat.surface_render_method = "DITHERED"
    print(f"    material {original!r} -> {spec['name']!r}")


def apply_materials(obj, spec, texture_abs_by_name):
    materials = spec["materials"]
    for slot in obj.material_slots:
        mat = slot.material
        if mat is None:
            continue
        base = mat.name.split(".")[0]
        ms = materials.get(mat.name) or materials.get(base)
        if ms is None:
            raise RuntimeError(f"Unmapped material {mat.name!r} in {spec['id']} (known: {list(materials)})")
        texture_abs = None
        if "texture" in ms:
            texture_abs = texture_abs_by_name[ms["texture"]]
        configure_material(mat, ms, texture_abs)
    # Remove unused materials/images inherited from the import.
    used = {slot.material for slot in obj.material_slots if slot.material}
    for mat in list(bpy.data.materials):
        if mat not in used:
            bpy.data.materials.remove(mat)
    used_images = set()
    for mat in used:
        if mat.use_nodes and mat.node_tree:
            for node in mat.node_tree.nodes:
                if node.type == "TEX_IMAGE" and node.image:
                    used_images.add(node.image)
    for img in list(bpy.data.images):
        if img not in used_images and img.name not in ("Render Result", "Viewer Node"):
            bpy.data.images.remove(img)


def compute_scale(dims, fit):
    dx, dy, dz = dims
    kind = fit["type"]
    if kind == "dims":
        tx, ty, tz = fit["value"]
        return (tx / dx, ty / dy, tz / dz)
    if kind == "height":
        s = fit["value"] / dz
        return (s, s, s)
    if kind == "max_dim_x":
        s = fit["value"] / dx
        return (s, s, s)
    if kind == "uniform":
        s = fit["value"]
        return (s, s, s)
    raise ValueError("Unknown fit type: " + kind)


def process_model(spec, report):
    src = os.path.join(RAW_DIR, spec["src"])
    dst = os.path.join(ART_OUT, spec["dst"])
    os.makedirs(os.path.dirname(dst), exist_ok=True)

    # Copy textures first so materials can point at the final curated texture files.
    texture_abs_by_name = {}
    texture_copies = []
    if spec.get("texture_src"):
        tex_src = os.path.join(RAW_DIR, spec["texture_src"])
        tex_dst = os.path.join(ART_OUT, spec["texture_dst"])
        os.makedirs(os.path.dirname(tex_dst), exist_ok=True)
        shutil.copyfile(tex_src, tex_dst)
        texture_abs_by_name[os.path.basename(tex_dst)] = tex_dst
        texture_copies.append((tex_src, tex_dst))

    print(f"\n=== {spec['id']}: {spec['src']} -> {os.path.relpath(dst, ROOT)}")
    reset_scene()
    obj = import_source(src)
    print("  imported:", obj.name, "dims=", tuple(round(d, 3) for d in obj.dimensions),
          "rot=", tuple(round(math.degrees(a), 1) for a in obj.rotation_euler),
          "scale=", tuple(round(s, 3) for s in obj.scale),
          "mats=", [m.name for m in obj.data.materials if m])

    # Flatten shading / drop imported custom normals for faceted low-poly look.
    try:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except Exception as exc:  # noqa: BLE001
        print("  (custom normals clear skipped:", exc, ")")
    for poly in obj.data.polygons:
        poly.use_smooth = False

    # Bake object transform into mesh data, then apply orientation / scale / pivot.
    mesh = obj.data
    mesh.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)

    if abs(spec.get("rot_z", 0.0)) > 1e-6:
        mesh.transform(Matrix.Rotation(math.radians(spec["rot_z"]), 4, "Z"))

    xs = [v.co.x for v in mesh.vertices]
    ys = [v.co.y for v in mesh.vertices]
    zs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(xs), min(ys), min(zs)))
    mx = Vector((max(xs), max(ys), max(zs)))
    dims = mx - mn
    sx, sy, sz = compute_scale(dims, spec["fit"])
    cx = (mn.x + mx.x) * 0.5
    cy = (mn.y + mx.y) * 0.5
    m = Matrix.Diagonal((sx, sy, sz, 1.0)) @ Matrix.Translation((-cx, -cy, -mn.z))
    mesh.transform(m)
    mesh.update()
    mesh.validate(verbose=False)

    fxs = [v.co.x for v in mesh.vertices]
    fys = [v.co.y for v in mesh.vertices]
    fzs = [v.co.z for v in mesh.vertices]
    mn = Vector((min(fxs), min(fys), min(fzs)))
    mx = Vector((max(fxs), max(fys), max(fzs)))
    final_dims = mx - mn
    print("  final dims=", tuple(round(d, 4) for d in final_dims),
          "scale=", tuple(round(s, 5) for s in (sx, sy, sz)),
          "min=", tuple(round(d, 4) for d in mn), "max=", tuple(round(d, 4) for d in mx))

    apply_materials(obj, spec, texture_abs_by_name)

    name = os.path.splitext(os.path.basename(dst))[0]
    obj.name = name
    obj.data.name = name

    # Sanity: no transforms left on the exported object.
    assert all(abs(s - 1.0) < 1e-6 for s in obj.scale)
    assert all(abs(r) < 1e-6 for r in obj.rotation_euler)
    assert max(abs(c) for c in obj.location) < 1e-6

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    bpy.ops.export_scene.fbx(
        filepath=dst,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        apply_unit_scale=True,
        global_scale=1.0,
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=False,
        use_custom_props=False,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="COPY",
        embed_textures=True,
    )
    print("  exported:", os.path.relpath(dst, ROOT), f"({os.path.getsize(dst)} bytes)")

    report.append({
        "id": spec["id"],
        "source": spec["src"],
        "output": os.path.relpath(dst, ROOT),
        "bytes": os.path.getsize(dst),
        "final_dims_blender_xyz": [round(float(v), 4) for v in final_dims],
        "bbox_min": [round(float(v), 4) for v in mn],
        "bbox_max": [round(float(v), 4) for v in mx],
        "materials": [ms["name"] for ms in spec["materials"].values()],
        "textures_copied": [os.path.relpath(t, ROOT) for _s, t in texture_copies],
    })


# --------------------------------------------------------------- verification pass
def setup_preview_scene():
    reset_scene()
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 400
    scene.render.resolution_y = 400
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("PreviewWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.22, 0.24, 0.28, 1.0)
        bg.inputs["Strength"].default_value = 1.0
    scene.world = world
    return scene


def render_object_previews(label, scene):
    meshes = [o for o in scene.objects if o.type == "MESH"]
    corners = []
    for obj in meshes:
        corners += [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    mx = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    center = (mn + mx) * 0.5
    radius = max((mx - mn).length * 0.5, 1e-4)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.type = "ORTHO"
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    def look_at(obj, target):
        obj.rotation_euler = (target - obj.location).to_track_quat("-Z", "Y").to_euler()

    sun_data = bpy.data.lights.new("Sun", type="SUN")
    sun_data.energy = 3.0
    sun = bpy.data.objects.new("Sun", sun_data)
    scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), math.radians(15), math.radians(35))

    fill_data = bpy.data.lights.new("Fill", type="AREA")
    fill_data.energy = radius * radius * 90 + 30
    fill_data.size = radius * 3
    fill = bpy.data.objects.new("Fill", fill_data)
    scene.collection.objects.link(fill)
    fill.location = center + Vector((-radius * 2.2, -radius * 2.4, radius * 1.6))
    look_at(fill, center)

    views = {
        "side": Vector((1, 0, 0)),        # looks along -X: sees the YZ plane; use front for XZ profile
        "front": Vector((0, -1, 0)),      # looks along +Y: XZ plane = gameplay side view
        "iso": Vector((1, -1.25, 0.85)),
        "top": Vector((0, 0, 1)),
    }
    for name, direction in views.items():
        cam_obj.location = center + direction.normalized() * radius * 4.0
        look_at(cam_obj, center)
        cam_data.ortho_scale = radius * 2.35
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"final_{label}_{name}.png")
        bpy.ops.render.render(write_still=True)


def verify_models():
    results = []
    for spec in MODELS:
        dst = os.path.join(ART_OUT, spec["dst"])
        label = spec["id"]
        scene = setup_preview_scene()
        bpy.ops.import_scene.fbx(filepath=dst)
        bpy.context.view_layer.update()
        meshes = [o for o in scene.objects if o.type == "MESH"]
        all_mn = Vector((1e9, 1e9, 1e9))
        all_mx = Vector((-1e9, -1e9, -1e9))
        matinfo = []
        for o in meshes:
            mn, mx = bbox_world(o)
            all_mn = Vector((min(all_mn.x, mn.x), min(all_mn.y, mn.y), min(all_mn.z, mn.z)))
            all_mx = Vector((max(all_mx.x, mx.x), max(all_mx.y, mx.y), max(all_mx.z, mx.z)))
            for slot in o.material_slots:
                mat = slot.material
                if mat and mat.name not in [m["name"] for m in matinfo]:
                    alpha = None
                    base = None
                    img = None
                    if mat.use_nodes and mat.node_tree:
                        for node in mat.node_tree.nodes:
                            if node.type == "BSDF_PRINCIPLED":
                                if "Alpha" in node.inputs:
                                    alpha = round(float(node.inputs["Alpha"].default_value), 3)
                                    if alpha < 1.0:
                                        node.inputs["Alpha"].default_value = 1.0
                                bc = node.inputs["Base Color"]
                                base = [round(float(v), 3) for v in bc.default_value]
                                if bc.is_linked and bc.links[0].from_node.type == "TEX_IMAGE":
                                    src_img = bc.links[0].from_node.image
                                    img = src_img.name if src_img else "missing"
                            elif node.type == "TEX_IMAGE" and node.image and not img:
                                img = node.image.name
                    matinfo.append({"name": mat.name, "alpha_imported": alpha, "base": base, "image": img})
            mat_objs = [o.name for o in meshes]
        dims = all_mx - all_mn
        print("  VERIFY", label, "objs=", mat_objs, "dims=", tuple(round(d, 4) for d in dims),
              "min=", tuple(round(d, 4) for d in all_mn), "max=", tuple(round(d, 4) for d in all_mx))
        for mi in matinfo:
            print("     mat:", mi)
        render_object_previews(label, scene)
        results.append({
            "id": label,
            "reimport_dims_blender_xyz": [round(float(v), 4) for v in dims],
            "reimport_min": [round(float(v), 4) for v in all_mn],
            "reimport_max": [round(float(v), 4) for v in all_mx],
            "reimport_materials": matinfo,
        })
    return results


def main():
    report = []
    for spec in MODELS:
        process_model(spec, report)
    print("\n=== VERIFY EXPORTED FBX ===")
    verify = verify_models()
    by_id = {v["id"]: v for v in verify}
    for r in report:
        v = by_id.get(r["id"], {})
        r["reimport"] = v
    payload = {"models": report}
    with open(REPORT_PATH, "w", encoding="utf-8") as f:
        json.dump(payload, f, indent=2)
    print("\nWROTE REPORT:", REPORT_PATH)
    print("DONE")


main()
