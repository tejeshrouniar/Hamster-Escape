"""Inspect the raw Hamster Escape model deliveries and render previews.

Run with:
  blender -b --factory-startup --python Tools/ModelPipeline/inspect_models.py -- <raw_dir> <preview_dir>
"""
import math
import os
import sys

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
RAW_DIR = argv[0] if len(argv) > 0 else os.path.join("Assets", "ThirdParty", "Incoming", "HamsterModels")
PREVIEW_DIR = argv[1] if len(argv) > 1 else r"C:\Users\Justy\AppData\Local\Temp\opencode\model_previews"
os.makedirs(PREVIEW_DIR, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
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


def fix_preview_materials(source_path):
    """Force alpha opaque and repair image paths so previews reflect the real shapes."""
    folder = os.path.dirname(os.path.abspath(source_path))
    for mat in bpy.data.materials:
        if not (mat.use_nodes and mat.node_tree):
            continue
        for node in mat.node_tree.nodes:
            if node.type == "BSDF_PRINCIPLED":
                if "Alpha" in node.inputs:
                    node.inputs["Alpha"].default_value = 1.0
            elif node.type == "TEX_IMAGE" and node.image:
                fname = os.path.basename(bpy.path.abspath(node.image.filepath))
                candidate = os.path.join(folder, fname)
                if os.path.exists(candidate):
                    fixed = bpy.data.images.load(candidate, check_existing=True)
                    fixed.reload()
                    node.image = fixed


def import_file(path):
    ext = os.path.splitext(path)[1].lower()
    if ext == ".obj":
        bpy.ops.wm.obj_import(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    else:
        raise ValueError("Unsupported: " + path)
    fix_preview_materials(path)


def describe(label):
    print("\n===== MODEL:", label)
    for img in bpy.data.images:
        if img.name in ("Render Result", "Viewer Node"):
            continue
        try:
            size = tuple(img.size)
        except Exception:
            size = "?"
        print("  IMAGE:", img.name, "size=", size, "filepath=", repr(img.filepath), "packed=", bool(img.packed_file))
    for mat in bpy.data.materials:
        line = ["  MATERIAL:", mat.name, "diffuse=" + str(tuple(round(c, 3) for c in mat.diffuse_color))]
        if mat.use_nodes and mat.node_tree:
            for node in mat.node_tree.nodes:
                if node.type == "BSDF_PRINCIPLED":
                    bc = node.inputs["Base Color"]
                    alpha = node.inputs["Alpha"].default_value if "Alpha" in node.inputs else None
                    line.append("base=" + str(tuple(round(c, 3) for c in bc.default_value)))
                    if bc.is_linked:
                        src = bc.links[0].from_node
                        line.append("base_link=" + src.type + "/" + src.name)
                        if src.type == "TEX_IMAGE" and src.image:
                            line.append("img=" + src.image.name)
                    if alpha is not None:
                        line.append("alpha=" + str(round(alpha, 3)))
                elif node.type == "TEX_IMAGE":
                    line.append("teximg=" + (node.image.name if node.image else "None"))
        print(" ".join(line))
    for obj in bpy.context.scene.objects:
        if obj.type == "MESH":
            world_corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
            mn = Vector((min(c.x for c in world_corners), min(c.y for c in world_corners), min(c.z for c in world_corners)))
            mx = Vector((max(c.x for c in world_corners), max(c.y for c in world_corners), max(c.z for c in world_corners)))
            dims = mx - mn
            mats = [ms.material.name if ms.material else None for ms in obj.material_slots]
            print(
                "  MESH:", obj.name,
                "verts=", len(obj.data.vertices), "polys=", len(obj.data.polygons),
                "dims=", tuple(round(d, 3) for d in dims),
                "min=", tuple(round(d, 3) for d in mn), "max=", tuple(round(d, 3) for d in mx),
                "loc=", tuple(round(d, 3) for d in obj.location),
                "rot=", tuple(round(math.degrees(a), 1) for a in obj.rotation_euler),
                "scale=", tuple(round(s, 3) for s in obj.scale),
                "mats=", mats,
            )
        else:
            print("  OBJ:", obj.type, obj.name)


def add_lights_and_camera(scene, center, radius):
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = radius * 2.35
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    def look_at(obj, target):
        direction = target - obj.location
        obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()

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
    return cam_obj, cam_data, look_at


def render_views(label, scene):
    meshes = [o for o in scene.objects if o.type == "MESH"]
    if not meshes:
        print("  (no meshes to render)")
        return
    corners = []
    for obj in meshes:
        corners += [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    mn = Vector((min(c.x for c in corners), min(c.y for c in corners), min(c.z for c in corners)))
    mx = Vector((max(c.x for c in corners), max(c.y for c in corners), max(c.z for c in corners)))
    center = (mn + mx) * 0.5
    radius = max((mx - mn).length * 0.5, 1e-4)
    cam_obj, cam_data, look_at = add_lights_and_camera(scene, center, radius)
    views = {
        "front": Vector((0, -1, 0)),      # Blender front: -Y looking +Y
        "side": Vector((1, 0, 0)),        # right side: +X looking -X
        "top": Vector((0, 0, 1)),         # top
        "iso": Vector((1, -1.25, 0.85)),  # 3/4
    }
    for name, direction in views.items():
        cam_obj.location = center + direction.normalized() * radius * 4.0
        look_at(cam_obj, center)
        cam_data.ortho_scale = radius * 2.35
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"{label}_{name}.png")
        bpy.ops.render.render(write_still=True)
        print("  RENDERED:", scene.render.filepath)


def main():
    files = []
    for root, _dirs, names in os.walk(RAW_DIR):
        for n in sorted(names):
            if n.lower().endswith((".obj", ".fbx")):
                files.append(os.path.join(root, n))
    for path in sorted(files):
        reset()
        label = os.path.splitext(os.path.basename(path))[0].replace(" ", "_")
        try:
            import_file(path)
            describe(label + "  [" + os.path.relpath(path, RAW_DIR) + "]")
            render_views(label, bpy.context.scene)
        except Exception as exc:  # noqa: BLE001
            print("  ERROR:", label, repr(exc))


main()
