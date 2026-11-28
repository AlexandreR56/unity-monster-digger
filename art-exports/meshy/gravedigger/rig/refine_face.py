"""Move the Meshy mouth and fang ink onto the skinned geometry.

Landmarks use the 640 px orthographic front render emitted by build_creature.py.
Run this once from the unrefined rig before exporting to Unity.
"""
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

FOLDER = Path(__file__).resolve().parent
ROOT = FOLDER.parents[3]
sys.path.insert(0, str(ROOT / "tools/rigging"))
from blender_creature import activate
from humanoid_creature import export

SMILE = [(290, 289), (297, 291), (307, 293), (319, 294),
         (330, 293), (339, 291), (348, 289)]
FANGS = [[(291, 290), (299, 304), (307, 293)],
         [(332, 293), (341, 303), (348, 289)]]


def front_ray(x, y, height):
    scale = height * 1.2 / 640
    return Vector(((x - 320) * scale, -2, height * .5 + (320 - y) * scale))


def paint_mouth(mesh, image, tree, height):
    data = mesh.data
    uvs = data.uv_layers.active.data
    width, rows = image.size
    pixels = np.empty(width * rows * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape(rows, width, 4)
    original = pixels.copy()

    def sample(x, y):
        point, _, index, _ = tree.ray_cast(front_ray(x, y, height), Vector((0, 1, 0)))
        polygon = data.polygons[index]
        xyz = [data.vertices[index].co for index in polygon.vertices]
        uv = [uvs[index].uv.to_3d() for index in polygon.loop_indices]
        mapped = barycentric_transform(point, *xyz, *uv)
        return original[min(rows - 1, int(mapped.y * rows)), min(width - 1, int(mapped.x * width)), :3]

    sample_x = np.arange(284, 355)
    top = np.array([sample(x, 284) for x in sample_x])
    bottom = np.array([sample(x, 309) for x in sample_x])
    ivory = (sample(299, 297) + sample(341, 296)) * .5
    changed = 0
    scale = 640 / (height * 1.2)
    for face in data.polygons:
        xyz = np.array([data.vertices[index].co[:] for index in face.vertices])
        if len(xyz) != 3 or xyz[:, 1].min() > -.09:
            continue
        front_x = xyz[:, 0] * scale + 320
        front_y = (height * .5 - xyz[:, 2]) * scale + 320
        if front_x.max() < 284 or front_x.min() > 354 or front_y.max() < 283 or front_y.min() > 310:
            continue
        uv = np.array([uvs[index].uv[:] for index in face.loop_indices]) * (width, rows)
        left, lower = np.maximum(np.floor(uv.min(axis=0)).astype(int), 0)
        right, upper = np.minimum(np.ceil(uv.max(axis=0)).astype(int), (width - 1, rows - 1))
        xx, yy = np.meshgrid(np.arange(left, right + 1), np.arange(lower, upper + 1))
        a, b = uv[1] - uv[0], uv[2] - uv[0]
        divisor = a[0] * b[1] - a[1] * b[0]
        if abs(divisor) < 1e-8:
            continue
        dx, dy = xx + .5 - uv[0, 0], yy + .5 - uv[0, 1]
        wb = (dx * b[1] - dy * b[0]) / divisor
        wc = (a[0] * dy - a[1] * dx) / divisor
        wa = 1 - wb - wc
        px = wa * front_x[0] + wb * front_x[1] + wc * front_x[2]
        py = wa * front_y[0] + wb * front_y[1] + wc * front_y[2]
        depth = wa * xyz[0, 1] + wb * xyz[1, 1] + wc * xyz[2, 1]
        alpha = np.clip(np.minimum.reduce((px - 284, 354 - px, py - 283, 310 - py)) / 3, 0, 1)
        mask = (wa >= 0) & (wb >= 0) & (wc >= 0) & (depth < -.09) & (alpha > 0)
        px, py, alpha = px[mask], py[mask], alpha[mask, None]
        if not px.size:
            continue
        fraction = np.clip((py - 284) / 25, 0, 1)[:, None]
        color = np.array([np.interp(px, sample_x, top[:, i]) for i in range(3)]).T * (1 - fraction)
        color += np.array([np.interp(px, sample_x, bottom[:, i]) for i in range(3)]).T * fraction
        for fang in FANGS:
            side = [(v[0] - u[0]) * (py - u[1]) - (v[1] - u[1]) * (px - u[0])
                    for u, v in zip(fang, fang[1:] + fang[:1])]
            inside = np.all(np.array(side) >= 0, axis=0) | np.all(np.array(side) <= 0, axis=0)
            color[inside] = ivory
        pixels[yy[mask], xx[mask], :3] = color * alpha + pixels[yy[mask], xx[mask], :3] * (1 - alpha)
        changed += px.size
    if not changed:
        raise RuntimeError("No mouth texels were located.")
    image.pixels.foreach_set(pixels.ravel())
    image.update()
    image.filepath_raw = str(FOLDER / "BaseColor.png")
    image.save()
    image.pack()
    print(f"[Gravedigger] Repainted {changed} mouth texels without ink.", flush=True)


def add_ink(mesh, tree, height):
    vertices, faces = [], []
    for line in [SMILE, *FANGS]:
        positions = []
        for start, end in zip(line, line[1:]):
            for step in range(5):
                t = step / 5
                xy = tuple(u + (v - u) * t for u, v in zip(start, end))
                positions.append(xy)
        positions.append(line[-1])
        first = len(vertices)
        for index, (x, y) in enumerate(positions):
            point, normal, _, _ = tree.ray_cast(front_ray(x, y, height), Vector((0, 1, 0)))
            if point is None:
                raise RuntimeError(f"No face found under ink point {x}, {y}.")
            a, b = positions[max(0, index - 1)], positions[min(len(positions) - 1, index + 1)]
            across = Vector((b[1] - a[1], 0, b[0] - a[0])).normalized()
            point += normal * .0011
            radius = .0018
            vertices.extend([point + across * radius, point + normal * radius,
                             point - across * radius, point - normal * radius])
            if index == 0:
                continue
            current = first + index * 4
            for i in range(4):
                j = (i + 1) % 4
                faces.append((current - 4 + i, current - 4 + j, current + j, current + i))
        faces.append(tuple(reversed(range(first, first + 4))))
        faces.append(tuple(range(len(vertices) - 4, len(vertices))))

    ink_mesh = bpy.data.meshes.new("GravediggerInkGeometry")
    ink_mesh.from_pydata(vertices, [], faces)
    ink_mesh.update()
    ink = bpy.data.objects.new("GravediggerInk", ink_mesh)
    bpy.context.collection.objects.link(ink)
    ink.matrix_world = mesh.matrix_world
    material = bpy.data.materials.new("GravediggerInk")
    material.diffuse_color = (.012, .006, .015, 1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = material.diffuse_color
    shader.inputs["Roughness"].default_value = 1
    ink_mesh.materials.append(material)
    bpy.ops.object.select_all(action="DESELECT")
    ink.select_set(True)
    bpy.context.view_layer.objects.active = ink
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    ink.vertex_groups.new(name="head.x").add(list(range(len(vertices))), 1, "REPLACE")
    activate(mesh)
    ink.select_set(True)
    bpy.ops.object.join()
    print(f"[Gravedigger] Added {len(faces)} head-weighted ink faces.", flush=True)


def main():
    config = json.loads((FOLDER / "rig.json").read_text())
    bpy.ops.wm.open_mainfile(filepath=str(FOLDER / "character-rigged.blend"))
    mesh = bpy.data.objects["GravediggerMesh"]
    rig = bpy.data.objects["GravediggerRig"]
    if any(material.name == "GravediggerInk" for material in mesh.data.materials):
        raise RuntimeError("This rig already has the ink geometry. Rebuild it from the reference rig first.")
    tree = BVHTree.FromPolygons([vertex.co for vertex in mesh.data.vertices],
                                [list(face.vertices) for face in mesh.data.polygons],
                                all_triangles=True)
    image = next(node.image for node in mesh.data.materials[0].node_tree.nodes if node.type == "TEX_IMAGE")
    paint_mouth(mesh, image, tree, config["height"])
    add_ink(mesh, tree, config["height"])
    export(rig, mesh, config, FOLDER)


if __name__ == "__main__":
    main()
