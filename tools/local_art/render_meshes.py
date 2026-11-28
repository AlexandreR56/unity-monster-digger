"""Author consistent preview images from actual GLBs using Blender in background."""
import bpy
from datetime import datetime, timezone
import json
from mathutils import Vector
from pathlib import Path
import sys


def write(path, value):
    temp = path.with_suffix(".tmp")
    temp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temp.replace(path)


def render(item):
    target = Path(item["output"])
    target.mkdir(parents=True, exist_ok=True)
    info = {"status": "rendering", "source_sha256": item["sha256"], "renderer": 2,
            "view_transform": "Standard", "exposure": -.5, "front_axis": item.get("front_axis", "+Y"), "views": {}}
    path = target / "preview.json"
    write(path, info)
    try:
        for obj in list(bpy.data.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        for collection in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.cameras, bpy.data.lights):
            for block in list(collection):
                if not block.users:
                    collection.remove(block)
        bpy.ops.import_scene.gltf(filepath=item["mesh"])
        points = [obj.matrix_world @ Vector(corner) for obj in bpy.context.scene.objects
                  if obj.type == "MESH" for corner in obj.bound_box]
        if not points:
            raise RuntimeError("Le GLB ne contient aucun maillage visible.")
        low = Vector(tuple(min(point[axis] for point in points) for axis in range(3)))
        high = Vector(tuple(max(point[axis] for point in points) for axis in range(3)))
        aim = (low + high) * .5
        radius = max((high - low).length * .5, .01)
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_EEVEE"
        scene.render.resolution_x = scene.render.resolution_y = 640
        scene.render.resolution_percentage = 100
        scene.render.image_settings.file_format = "PNG"
        scene.render.film_transparent = False
        scene.view_settings.view_transform = "Standard"
        scene.view_settings.exposure = -.5
        scene.world = bpy.data.worlds.new("PreviewStudio")
        scene.world.use_nodes = True
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.78, .80, .85, 1)
        scene.world.node_tree.nodes["Background"].inputs[1].default_value = .6
        for offset, power in [((3, -4, 5), 450), ((-3, -2, 2), 250), ((0, 3, 3), 350)]:
            light = bpy.data.objects.new("StudioLight", bpy.data.lights.new("StudioLight", "AREA"))
            scene.collection.objects.link(light)
            light.data.energy = power * radius * radius
            light.data.size = 3 * radius
            light.location = aim + Vector(offset) * radius
            light.rotation_euler = (aim - light.location).to_track_quat("-Z", "Y").to_euler()
        camera = bpy.data.objects.new("PreviewCamera", bpy.data.cameras.new("PreviewCamera"))
        scene.collection.objects.link(camera)
        camera.data.type = "ORTHO"
        camera.data.ortho_scale = 2.2 * radius
        scene.camera = camera
        sign = 1 if item.get("front_axis", "+Y") == "+Y" else -1
        for name, offset in [("quarter", (3, 4 * sign, 2)), ("front", (0, 5 * sign, .1)),
                             ("side", (5, 0, .1)), ("back", (0, -5 * sign, .1))]:
            camera.location = aim + Vector(offset) * radius
            camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = str(target / (name + ".png"))
            bpy.ops.render.render(write_still=True)
            info["views"][name] = name + ".png"
            write(path, info)
        info["status"] = "done"
        info["finished_utc"] = datetime.now(timezone.utc).isoformat()
    except Exception as error:
        info["status"] = "failed"
        info["error"] = type(error).__name__ + ": " + str(error)
    finally:
        write(path, info)


plan = json.loads(Path(sys.argv[sys.argv.index("--") + 1]).read_text(encoding="utf-8"))
for item in plan["items"]:
    render(item)
