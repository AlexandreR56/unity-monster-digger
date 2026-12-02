"""Prepare finished Meshy props for Unity's cemetery and laboratory."""
from pathlib import Path
import json
import shutil
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_creature import ROOT, activate, prepare_mesh
from revival_control_props import remove_coil_arc, rebuild_button_symbol

names = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
plans = {
    'world-polish': 'Cemetery/Props',
    'world-polish-followup': 'Laboratory/RevivalControl',
    'army-v1': 'Cemetery/Props',
}
items = [
    (item, destination)
    for plan, destination in plans.items()
    for item in json.loads((ROOT / 'tools/meshy' / (plan + '.json')).read_text())['assets']
]
for item, destination in items:
    name = item['id']
    if item['t_pose'] or (names and name not in names):
        continue
    folder = ROOT / 'art-exports/meshy' / name
    source = folder / 'character-source.glb'
    if not source.is_file():
        print(f'[Prop] Awaiting {name}', flush=True)
        continue
    atlas, = folder.glob('texture-*-base_color.png')
    target = ROOT / 'Assets/MonsterDigger/Art' / destination / name
    target.mkdir(parents=True, exist_ok=True)
    mesh = prepare_mesh(dict(source=str(source.relative_to(ROOT)), asset=name, height=1.0, hover=0))
    while len(mesh.data.materials) > 1:
        mesh.data.materials.pop()
    if name == 'laboratory-revival-pedestal':
        remove_coil_arc(mesh)
    activate(mesh)
    mesh.data.calc_loop_triangles()
    limit = item['target_triangles']
    count = len(mesh.data.loop_triangles)
    if count > limit:
        modifier = mesh.modifiers.new('Mobile Triangle Budget', 'DECIMATE')
        modifier.ratio = (limit - 4) / count
        modifier.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    mesh.data.calc_loop_triangles()
    if len(mesh.data.loop_triangles) > limit:
        raise RuntimeError(f'{name} exceeds {limit} triangles')
    if mesh.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    color_path = target / 'BaseColor.png'
    if name == 'laboratory-revival-button-cap':
        rebuild_button_symbol(mesh, atlas, color_path)
    else:
        shutil.copyfile(atlas, color_path)
    bpy.ops.export_scene.fbx(filepath=str(target / (name + '.fbx')), use_selection=True,
                             add_leaf_bones=False, bake_anim=False, axis_forward='-Z', axis_up='Y')
    print(f'[Prop] {name}: {len(mesh.data.loop_triangles)} triangles', flush=True)
