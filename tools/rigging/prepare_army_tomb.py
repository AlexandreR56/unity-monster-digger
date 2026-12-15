"""Build the opening sarcophagus from the original stone prop."""
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_creature import ROOT, activate, bounds


def stone_uv(coordinate, normal):
    """Project cut faces onto a purple stone patch in the original atlas."""
    x, y, z = coordinate
    along = x if abs(normal.x) < abs(normal.y) else y
    if abs(normal.z) > .75:
        return (.708 + x * .027, .446 + y * .034)
    return (.704 + along * .034, .426 + z * .063)


def carve_interior(base):
    profile = [(-.29, -.43), (.29, -.43), (.35, -.35), (.34, .48),
               (.27, .57), (-.28, .57), (-.35, .49), (-.35, -.35)]
    floor = .13
    count = len(profile)
    vertices = [(x * .80, y * .86, floor) for x, y in profile]
    vertices += [(x * 1.08, y * 1.05, .60) for x, y in profile]
    faces = [tuple(reversed(range(count))), tuple(range(count, 2 * count))]
    for i in range(count):
        j = (i + 1) % count
        faces.append((i, j, j + count, i + count))
    shape = bpy.data.meshes.new("Tapered stone cavity")
    shape.from_pydata(vertices, [], faces)
    shape.update()
    uv = shape.uv_layers.new(name=base.data.uv_layers.active.name)
    for face in shape.polygons:
        for loop_index in face.loop_indices:
            vertex = shape.vertices[shape.loops[loop_index].vertex_index]
            uv.data[loop_index].uv = stone_uv(vertex.co, face.normal)
    cutter = bpy.data.objects.new(shape.name, shape)
    bpy.context.collection.objects.link(cutter)
    activate(base)
    modifier = base.modifiers.new("Carve the stone interior", 'BOOLEAN')
    modifier.operation = 'DIFFERENCE'
    modifier.solver = 'EXACT'
    modifier.use_hole_tolerant = True
    modifier.object = cutter
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    bpy.data.objects.remove(cutter, do_unlink=True)

    mesh = bmesh.new()
    mesh.from_mesh(base.data)
    bmesh.ops.dissolve_degenerate(mesh, edges=list(mesh.edges), dist=.00001)
    bmesh.ops.triangulate(mesh, faces=list(mesh.faces))
    mesh.to_mesh(base.data)
    mesh.free()

    surface = BVHTree.FromObject(base, bpy.context.evaluated_depsgraph_get())
    for x, y in ((0, 0), (-.18, -.23), (.18, .24), (0, .36)):
        hit, normal, _, _ = surface.ray_cast((x, y, 1), (0, 0, -1))
        if hit is None or abs(hit.z - floor) > .001 or normal.z < .95:
            raise RuntimeError(f"The sarcophagus floor is obstructed at ({x}, {y}).")
    print(f"[Army tomb] Interior floor at {floor:.2f}; coping at {coping:.2f}.")

props = ROOT / 'Assets/MonsterDigger/Art/Cemetery/Props'
source = props / 'cemetery-sarcophagus/cemetery-sarcophagus.fbx'
target = props / 'cemetery-sarcophagus/army-tomb.fbx'

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=str(source))
(mesh,) = (obj for obj in bpy.context.scene.objects if obj.type == 'MESH')
activate(mesh)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
low, high = bounds(mesh)
coping = low.z + (high.z - low.z) * .44

halves = []
for name, lid in (('Base', False), ('Lid', True)):
    half = mesh.copy()
    half.data = mesh.data.copy()
    half.name = name
    bpy.context.collection.objects.link(half)
    editable = bmesh.new()
    editable.from_mesh(half.data)
    result = bmesh.ops.bisect_plane(
        editable, geom=[*editable.verts, *editable.edges, *editable.faces],
        dist=.00001, plane_co=Vector((0, 0, coping)), plane_no=Vector((0, 0, 1)),
        clear_inner=lid, clear_outer=not lid)
    rim = [edge for edge in result['geom_cut'] if isinstance(edge, bmesh.types.BMEdge) and edge.is_boundary]
    cap = bmesh.ops.holes_fill(editable, edges=rim).get('faces', [])
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    uv = editable.loops.layers.uv.active
    if uv:
        for face in cap:
            for loop in face.loops:
                loop[uv].uv = stone_uv(loop.vert.co, face.normal)
    editable.to_mesh(half.data)
    editable.free()
    halves.append(half)

bpy.data.objects.remove(mesh, do_unlink=True)
carve_interior(halves[0])
bpy.ops.object.select_all(action='DESELECT')
for half in halves:
    half.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(target), use_selection=True, bake_anim=False,
                         add_leaf_bones=False, axis_forward='-Z', axis_up='Y')
print(f'[Army tomb] {target.name} exported at coping height {coping:.3f}.')
