"""Local studio rig production: ARP spine plus anatomy-specific deform chains.

This is an initial automatic fit, not a claim of anatomically validated placement.
The source mesh is never overwritten. A saved config and .blend allow corrections.
"""
import bmesh
import bpy
import hashlib
import json
import math
from mathutils import Vector
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_creature import activate, view_context
from arena_creature import segment_distance


def write(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def prepare(config):
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.ops.import_scene.gltf(filepath=config["source"])
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    if not meshes:
        raise RuntimeError("Le fichier source ne contient aucun maillage.")
    for obj in meshes:
        matrix = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = matrix
    activate(meshes[0])
    for obj in meshes:
        obj.select_set(True)
    if len(meshes) > 1:
        bpy.ops.object.join()
    mesh = bpy.context.object
    mesh.name = "CreatureMesh"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if config.get("front_axis") == "+Y":
        mesh.rotation_euler.z = math.pi
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    low = Vector(tuple(min(v.co[i] for v in mesh.data.vertices) for i in range(3)))
    high = Vector(tuple(max(v.co[i] for v in mesh.data.vertices) for i in range(3)))
    height = max(high.z - low.z, .0001)
    center = Vector(((low.x + high.x) * .5, (low.y + high.y) * .5, low.z))
    for vertex in mesh.data.vertices:
        vertex.co = (vertex.co - center) / height
    editable = bmesh.new()
    editable.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(editable, verts=list(editable.verts), dist=.00001)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(mesh.data)
    editable.free()
    for polygon in mesh.data.polygons:
        polygon.use_smooth = True
    half_width = max((high.x - low.x) / height * .5, .01)
    half_depth = max((high.y - low.y) / height * .5, .01)
    return mesh, half_width, half_depth


def anatomy(profile, width, depth):
    def p(x, y, z):
        return (x * width, y * depth, z)

    animal = profile in ("quadruped", "arachnid")
    spine = [(p(0, .4, .40), p(0, .1, .45)), (p(0, .1, .45), p(0, -.2, .5)), (p(0, -.2, .5), p(0, -.5, .58))] if animal else \
        [(p(0, 0, .36), p(0, 0, .48)), (p(0, 0, .48), p(0, 0, .60)), (p(0, 0, .60), p(0, 0, .72))]
    chains = []

    def chain(name, joints, parent, role):
        for index in range(len(joints) - 1):
            bone = name + "_" + str(index)
            chains.append({"name": bone, "head": p(*joints[index]), "tail": p(*joints[index + 1]), "parent": parent, "role": role})
            parent = bone

    if animal:
        chain("head", [(0, -.5, .58), (0, -.65, .73), (0, -.8, .95)], "spine_02.x", "head")
    else:
        chain("head", [(0, 0, .72), (0, -.1, .82), (0, -.1, .99)], "spine_02.x", "head")
    for side, sign in (("l", 1), ("r", -1)):
        if profile in ("biped", "arachnid-biped", "floating"):
            arm_height = .69 if profile == "floating" else .65
            elbow_height = .69 if profile == "floating" else .67
            chain("arm_" + side, [(.28 * sign, 0, .69), (.62 * sign, 0, elbow_height), (.88 * sign, -.05, arm_height), (.99 * sign, -.05, arm_height)], "spine_02.x", "arm")
            if profile == "biped":
                chain("leg_" + side, [(.22 * sign, 0, .40), (.30 * sign, -.06, .22), (.32 * sign, .02, .08), (.32 * sign, -.4, .025)], "root.x", "leg")
            elif profile == "arachnid-biped":
                for index in range(4):
                    y = -.65 + index * 1.3 / 3
                    chain("leg_" + str(index) + "_" + side,
                          [(.22 * sign, y * .8, .30), (.70 * sign, y, .20), (.95 * sign, y, .04)],
                          "root.x", "leg")
        elif profile == "winged":
            chain("wing_" + side, [(.15 * sign, 0, .61), (.5 * sign, 0, .70), (.82 * sign, 0, .61), (.99 * sign, .05, .48)], "spine_02.x", "wing")
            chain("leg_" + side, [(.20 * sign, 0, .40), (.30 * sign, -.08, .18), (.32 * sign, -.3, .03)], "root.x", "leg")
        elif animal:
            count = 4 if profile == "arachnid" else 2
            for index in range(count):
                y = -.65 + index * 1.3 / max(count - 1, 1)
                chain("leg_" + str(index) + "_" + side,
                      [(.22 * sign, y * .8, .46), (.70 * sign, y, .32), (.95 * sign, y, .04)],
                      "spine_01.x" if index < count / 2 else "root.x", "leg")
    return spine, chains


def rig_and_bind(mesh, spine, chains, weight_vertices=None):
    with view_context():
        bpy.ops.arp.append_arp(rig_preset="free")
        rig = bpy.context.object
        rig.name = "CreatureRig"
        bpy.ops.arp.add_limb(limbs_presets="spine")
    activate(rig)
    bpy.ops.object.mode_set(mode="EDIT")
    for name, points in zip(("root_ref.x", "spine_01_ref.x", "spine_02_ref.x"), spine):
        rig.data.edit_bones[name].head, rig.data.edit_bones[name].tail = points
    bpy.ops.object.mode_set(mode="OBJECT")
    with view_context():
        bpy.ops.arp.match_to_rig()
    bpy.ops.object.mode_set(mode="EDIT")
    for item in chains:
        bone = rig.data.edit_bones.new(item["name"])
        bone.head, bone.tail = item["head"], item["tail"]
        bone.parent = rig.data.edit_bones[item["parent"]]
        bone.use_deform = True
        bone["cc"] = 1
        bone.align_roll(Vector((0, 0, 1)))
    bpy.ops.object.mode_set(mode="OBJECT")
    for item in chains:
        rig.pose.bones[item["name"]]["cc"] = 1
    activate(mesh)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    with view_context():
        bpy.ops.arp.bind_to_rig()
    if weight_vertices is not None:
        weight_vertices(mesh, rig, chains)
        return rig
    # Keep this initial fitting explicit and deterministic, with four influences.
    names = ["root.x", "spine_01.x", "spine_02.x"] + [item["name"] for item in chains]
    mesh.vertex_groups.clear()
    for name in names:
        mesh.vertex_groups.new(name=name)
    for vertex in mesh.data.vertices:
        distances = sorted((segment_distance(vertex.co, rig.data.bones[name].head_local,
                                              rig.data.bones[name].tail_local, (1, 1, 1)), name) for name in names)
        nearest = distances[0][0]
        weights = [(name, math.exp(-min(80, (distance - nearest) * 160))) for distance, name in distances[:4]]
        total = sum(weight for _, weight in weights)
        for name, weight in weights:
            mesh.vertex_groups[name].add([vertex.index], weight / total, "REPLACE")
    return rig


def animate(rig, chains):
    rig.animation_data_create()
    action = bpy.data.actions.new("SkinningPreview")
    rig.animation_data.action = action
    for frame in range(1, 74):
        phase = (frame - 1) / 72 * math.tau
        for index, item in enumerate(chains):
            bone = rig.pose.bones[item["name"]]
            bone.rotation_mode = "XYZ"
            magnitude = .08 if item["role"] == "head" else .22
            offset = math.pi if "_r_" in item["name"] else 0
            bone.rotation_euler = (magnitude * math.sin(phase + offset), 0, magnitude * .5 * math.sin(phase + offset))
            bone.keyframe_insert("rotation_euler", frame=frame)
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, 72
    scene.render.fps = 24
    scene.frame_set(1)


def render_animation(mesh, output):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = scene.render.resolution_y = 384
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = -.5
    scene.world = bpy.data.worlds.new("StudioWorld")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.78, .80, .85, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .6
    low = Vector(tuple(min(vertex.co[axis] for vertex in mesh.data.vertices) for axis in range(3)))
    high = Vector(tuple(max(vertex.co[axis] for vertex in mesh.data.vertices) for axis in range(3)))
    aim = (low + high) * .5
    radius = max((high - low).length * .5, .1)
    camera = bpy.data.objects.new("StudioCamera", bpy.data.cameras.new("StudioCamera"))
    scene.collection.objects.link(camera)
    camera.location = aim + Vector((3, -5, 2)) * radius
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = radius * 2.5
    scene.camera = camera
    for position, energy in (((3, -4, 5), 450), ((-3, -2, 2), 250), ((0, 3, 3), 350)):
        light = bpy.data.objects.new("StudioLight", bpy.data.lights.new("StudioLight", "AREA"))
        scene.collection.objects.link(light)
        light.location = aim + Vector(position) * radius
        light.data.energy, light.data.size = energy * radius * radius, 3 * radius
        light.rotation_euler = (aim - light.location).to_track_quat("-Z", "Y").to_euler()
    folder = output / "animation"
    folder.mkdir()
    for index, frame in enumerate(range(1, 73, 2), 1):
        scene.frame_set(frame)
        scene.render.filepath = str(folder / f"{index:03}.png")
        bpy.ops.render.render(write_still=True)
    scene.frame_set(1)


def main():
    config = json.loads(Path(sys.argv[sys.argv.index("--") + 1]).read_text(encoding="utf-8"))
    output = Path(config["output"])
    mesh, width, depth = prepare(config)
    spine, chains = anatomy(config["profile"], width, depth)
    write(output / "landmarks.json", {"spine": spine, "chains": chains, "profile": config["profile"], "fit": "automatic_initial"})
    rig = rig_and_bind(mesh, spine, chains)
    animate(rig, chains)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "rigged.blend"))
    activate(rig)
    mesh.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(output / "rigged.glb"), export_format="GLB", use_selection=True,
                              export_animations=True, export_skins=True, export_def_bones=True)
    write(output / "production.json", {"rig_tool": "Auto-Rig Pro", "profile": config["profile"], "fit": "automatic_initial",
                                      "source_sha256": hashlib.sha256(Path(config["source"]).read_bytes()).hexdigest(),
                                      "max_influences": 4, "animation": "SkinningPreview", "approved_by_user": False})
    render_animation(mesh, output)


if __name__ == "__main__":
    main()
