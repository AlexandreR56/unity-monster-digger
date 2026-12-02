"""Split the existing sarcophagus lid along the stone coping for the Army V1 encounter."""
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_creature import ROOT, activate, bounds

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
    # Use a constant inset color for the fresh interior. The exterior keeps the original UVs.
    uv = editable.loops.layers.uv.active
    if uv:
        for face in cap:
            for loop in face.loops:
                loop[uv].uv = (.51, .49)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(half.data)
    editable.free()
    halves.append(half)

bpy.data.objects.remove(mesh, do_unlink=True)
bpy.ops.object.select_all(action='DESELECT')
for half in halves:
    half.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(target), use_selection=True, bake_anim=False,
                         add_leaf_bones=False, axis_forward='-Z', axis_up='Y')
print(f'[Army tomb] {target.name} exported at coping height {coping:.3f}.')
