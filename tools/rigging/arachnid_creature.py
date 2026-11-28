"""Author mesh-specific arachnid rigs and Generic animation clips for an arachnid character."""
import hashlib
import math

import bpy
from mathutils import Vector

from arena_creature import segment_distance
from blender_creature import ROOT, activate, bounds, render_references, write
from humanoid_creature import prepare_mobile, render_icon
from studio_creature import rig_and_bind


def prepare(config, folder):
    mesh = prepare_mobile(config, folder)
    low, high = bounds(mesh)
    write(folder / 'reference-layout.json', {'mesh_bounds': {'min': list(low), 'max': list(high)}})
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'references.blend'))
    render_references(mesh, folder, config)


def assign_weights(mesh, rig, chains):
    torso = ('root.x', 'spine_01.x', 'spine_02.x')
    entries = {chain['name']: chain for chain in chains}
    names = (*torso, *entries)
    bones = {name: (rig.data.bones[name].head_local.copy(), rig.data.bones[name].tail_local.copy()) for name in names}
    mesh.vertex_groups.clear()
    groups = {name: mesh.vertex_groups.new(name=name) for name in names}
    counts = dict.fromkeys(names, 0)
    for vertex in mesh.data.vertices:
        point = vertex.co
        side = 'l' if point.x >= 0 else 'r'
        distances = {
            name: segment_distance(point, *bones[name], (1, 1, 1))
            for name in names if name in torso or entries[name].get('side', side) == side
        }
        nearest = min(distances, key=distances.get)
        owner = entries.get(nearest, {}).get('chain')
        if owner:
            # Keep the leg or appendage on a single chain. Its joints blend along
            # that chain, with a gradual body blend at the first attachment only.
            candidates = [name for name in distances if entries.get(name, {}).get('chain') == owner]
            chain = entries[nearest]
            root_name = owner + '_0'
            root_head, root_tail = bones[root_name]
            direction = root_tail - root_head
            along = (point - root_head).dot(direction) / max(.0001, direction.length_squared)
            if chain['index'] == 0 and along < .4:
                candidates.append(entries[root_name]['parent'])
        else:
            candidates = torso
        ranked = sorted(candidates, key=distances.get)[:4]
        nearest_distance = distances[ranked[0]]
        weights = [math.exp(-min(50.0, (distances[name] - nearest_distance) * 95))
                   for name in ranked]
        total = sum(weights)
        for name, weight in zip(ranked, weights):
            normalized = weight / total
            if normalized > .01:
                counts[name] += 1
            groups[name].add([vertex.index], normalized, 'REPLACE')
    unweighted = [chain['name'] for chain in chains if chain['role'] == 'leg' and counts[chain['name']] == 0]
    if unweighted:
        raise RuntimeError('Leg joints without skin weights: ' + ', '.join(unweighted))


def clip_pose(entry, phase, kind):
    role = entry['role']
    offset = (entry['pair'] + (entry.get('side') == 'r')) * math.pi
    travel = math.sin(phase + offset)
    if kind == 'Walk' and role == 'leg':
        return (.13 * travel, 0, .22 * travel) if entry['index'] == 0 else (.20 * travel, 0, .11 * travel)
    if kind == 'Attack':
        strike = math.sin(phase / 2) ** 2
        if role == 'leg':
            return (.09 * strike if entry['pair'] == 0 else -.04 * strike, 0, .05 * strike)
        return (.23 * strike if role in ('head', 'arm') else .08 * strike, 0, 0)
    if role == 'leg':
        return (0, 0, 0)
    return (.05 * math.sin(phase), 0, .04 * travel if role == 'wing' else 0)


def animate(rig, chains):
    scene = bpy.context.scene
    scene.render.fps = 24
    animation = rig.animation_data_create()
    for kind, frame_count in (('Standing', 48), ('Walk', 24), ('Attack', 18)):
        action = bpy.data.actions.new(kind)
        animation.action = action
        for index in range(frame_count + 1):
            phase = index * math.tau / frame_count
            for entry in chains:
                bone = rig.pose.bones[entry['name']]
                bone.rotation_mode = 'XYZ'
                bone.rotation_euler = clip_pose(entry, phase, kind)
                bone.keyframe_insert('rotation_euler', frame=index + 1)
        animation.action = None
        track = animation.nla_tracks.new()
        track.name = kind
        track.strips.new(kind, 1, action)
        track.mute = True
    scene.frame_set(1)


def export(mesh, rig, config, folder):
    activate(rig)
    mesh.select_set(True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'character-rigged.blend'))
    tracks = list(rig.animation_data.nla_tracks)
    for track in tracks:
        track.mute = False
    try:
        bpy.ops.export_scene.fbx(filepath=str(folder / (config['asset'] + '.fbx')),
                                 use_selection=True, object_types={'ARMATURE', 'MESH'},
                                 use_armature_deform_only=True, add_leaf_bones=False,
                                 bake_anim=True, bake_anim_use_nla_strips=True,
                                 bake_anim_use_all_actions=False, bake_anim_simplify_factor=.15)
    finally:
        for track in tracks:
            track.mute = True
    bpy.context.scene.frame_set(1)
    render_icon(mesh, folder)
    write(folder / 'production.json', {
        'asset': config['asset'], 'rig_tool': 'Auto-Rig Pro', 'blender': bpy.app.version_string,
        'rig_type': 'Generic', 'walking_legs': config['walking_legs'],
        'triangles': sum(len(face.vertices) - 2 for face in mesh.data.polygons),
        'weighted_bones': len(mesh.vertex_groups), 'max_influences': 4,
        'animations': ['Standing', 'Walk', 'Attack'], 'gameplay_tested': False,
        'source_sha256': hashlib.sha256((ROOT / config['source']).read_bytes()).hexdigest(),
    })
    print('[Creature] Authored arachnid FBX with isolated leg weights and Generic animation clips.', flush=True)


def author_arachnid(config, folder, stage):
    if stage == 'refs':
        return prepare(config, folder)
    if stage == 'export':
        bpy.ops.wm.open_mainfile(filepath=str(folder / 'character-rigged.blend'))
        export(bpy.data.objects[config['asset'] + 'Mesh'], bpy.data.objects[config['asset'] + 'Rig'], config, folder)
        return
    if not (folder / 'references.blend').is_file():
        prepare(config, folder)
    bpy.ops.wm.open_mainfile(filepath=str(folder / 'references.blend'))
    mesh = bpy.data.objects[config['asset'] + 'Mesh']
    rig = rig_and_bind(mesh, config['spine'], config['chains'], assign_weights)
    rig.name = config['asset'] + 'Rig'
    animate(rig, config['chains'])
    export(mesh, rig, config, folder)
