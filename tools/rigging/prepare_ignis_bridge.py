"""Cut the approved Meshy arch into two abutments and five animated sections in Blender."""
from pathlib import Path
import sys
from math import sin
import bpy
import bmesh

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
from blender_creature import prepare_mesh
from modular_creature import plane

bridge = prepare_mesh(dict(asset="Arch", source="art-exports/meshy/ignis-stone-bridge/character-source.glb",
                           height=.8, hover=0))
for vertex in bridge.data.vertices:
    x, y, z = vertex.co
    # The upper row of paving stones sits at 0.594 in the normalized source.
    h = z - .594
    if abs(y) < .31 and abs(h) < .045:
        h = 0
    vertex.co = (y * 6.8, -x * 4.49, h * 4.4)
cuts = [-5, -2.6, -1.55, -.5, .5, 1.55, 2.6, 5]
for i, (start, end) in enumerate(zip(cuts, cuts[1:])):
    mesh = bridge.data.copy()
    mesh.name = f"Stone{i}"
    edit = bmesh.new()
    edit.from_mesh(mesh)
    plane(edit, (0,start,0), (0,1,0), True)
    plane(edit, (0,end,0), (0,1,0), False)
    bmesh.ops.triangulate(edit, faces=list(edit.faces))
    # The boundary crosses unrelated UV islands. Map each cut to a single
    # stone in the source atlas so the exposed end has no stretched stripes.
    uv = edit.loops.layers.uv.active
    for face in edit.faces:
        if any(all(abs(v.co.y - edge) < .00001 for v in face.verts) for edge in (start, end)):
            for loop in face.loops:
                x, _, z = loop.vert.co
                loop[uv].uv = (.51 + .012*x, .17 + .026*z)
    # Identical displacement on both sides keeps the rebuilt sections watertight.
    for vertex in edit.verts:
        x, y, z = vertex.co
        if abs(abs(y) - 2.6) < .00001:
            vertex.co.y += .105*sin(x*3.1 + z*2) + .074*sin(x*7.7 - z*4)
    edit.to_mesh(mesh)
    edit.free()
    mesh.materials.clear()
    bpy.context.collection.objects.link(bpy.data.objects.new(mesh.name, mesh))
bpy.data.objects.remove(bridge, do_unlink=True)
bpy.ops.export_scene.fbx(filepath=str(root / 'Assets/MonsterDigger/Art/Ignis/Arch.fbx'),
                         object_types={'MESH'}, bake_anim=False, bake_space_transform=True, axis_forward='-Z', axis_up='Y')
