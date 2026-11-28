"""Author the three arena morphologies using an ARP spine and custom limb chains.

Landmarks, skinning envelopes and limb roles belong to each rig.json. Custom bones
are tagged for ARP Universal export; no humanoid retargeting is applied to animals.
"""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

from blender_creature import activate, export_character, smooth, view_context, write


def fit_rig(rig, config):
    activate(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    for name, placement in config['bones'].items():
        bone = rig.data.edit_bones[name]
        bone.head, bone.tail = Vector(placement['head']), Vector(placement['tail'])
    bpy.ops.object.mode_set(mode='OBJECT')
    with view_context():
        bpy.ops.arp.match_to_rig()
    bpy.ops.object.mode_set(mode='EDIT')
    for placement in config['chains']:
        bone = rig.data.edit_bones.new(placement['name'])
        bone.head, bone.tail = Vector(placement['head']), Vector(placement['tail'])
        bone.parent = rig.data.edit_bones[placement['parent']]
        bone.use_deform = True
        bone['cc'] = 1
        bone.align_roll(Vector((0, 0, 1)))
    bpy.ops.object.mode_set(mode='OBJECT')
    for placement in config['chains']:
        rig.pose.bones[placement['name']]['cc'] = 1
    print('[Creature] Fitted ARP spine and '+str(len(config['chains']))+' custom articulated bones.', flush=True)


def segment_distance(point, head, tail, radius):
    """Elliptical envelopes separate close heads, limbs, wings and the torso."""
    point = Vector(tuple(point[i] / radius[i] for i in range(3)))
    head = Vector(tuple(head[i] / radius[i] for i in range(3)))
    tail = Vector(tuple(tail[i] / radius[i] for i in range(3)))
    line = tail-head
    t = max(0, min(1, (point-head).dot(line) / max(line.length_squared, 1e-8)))
    return (point-head-t*line).length_squared


def skin_mesh(mesh, rig, config):
    # ARP supplies the armature modifier and binding. The fitted envelopes then avoid
    # heat weights leaking between adjacent heads or into a wing membrane.
    envelopes = config['envelopes']
    zones = config.get('rigid_zones', [])
    assignments = []
    for vertex in mesh.data.vertices:
        point = vertex.co
        forced = None
        for zone in zones:
            if all(zone['min'][i] <= point[i] <= zone['max'][i] for i in range(3)):
                forced = zone['bone']
                break
        if forced:
            assignments.append([(forced, 1.0)])
            continue
        candidates = []
        for item in envelopes:
            if 'min' in item and any(point[i] < item['min'][i] or point[i] > item['max'][i] for i in range(3)):
                continue
            bone = rig.data.bones[item['bone']]
            distance = segment_distance(point, bone.head_local, bone.tail_local, item['radius'])
            candidates.append((item['bone'], distance))
        if not candidates:
            raise RuntimeError('A vertex is outside every configured skinning envelope.')
        candidates.sort(key=lambda item: item[1])
        nearest = candidates[0][1]
        weights = [(name, math.exp(-min(80, 3*(distance-nearest))))
                   for name, distance in candidates[:4]]
        total = sum(value for _, value in weights)
        assignments.append([(name, value/total) for name, value in weights if value/total >= .001])
    mesh.vertex_groups.clear()
    for name in sorted({name for weights in assignments for name, _ in weights}):
        mesh.vertex_groups.new(name=name)
    for vertex, weights in zip(mesh.data.vertices, assignments):
        total = sum(value for _, value in weights)
        for name, value in weights:
            mesh.vertex_groups[name].add([vertex.index], value/total, 'REPLACE')
    for modifier in mesh.modifiers:
        if modifier.type == 'ARMATURE':
            modifier.use_deform_preserve_volume = False
    print('[Creature] Applied fitted skinning envelopes; maximum four influences per vertex.', flush=True)


def amber_eyes(mesh, config):
    material = mesh.data.materials[0]
    texture = next(node.image for node in material.node_tree.nodes if node.type == 'TEX_IMAGE')
    pixels = list(texture.pixels)
    width, height = texture.size
    uv = mesh.data.uv_layers.active.data
    eyes = material.copy()
    eyes.name = config['asset']+'Eyes'
    mesh.data.materials.append(eyes)
    eye_slot = len(mesh.data.materials)-1
    count = 0
    for face in mesh.data.polygons:
        if face.center.z < config['eye_region']['min_z'] or face.center.y > config['eye_region']['max_y']:
            continue
        center = sum((uv[i].uv.copy() for i in face.loop_indices), Vector((0, 0))) / len(face.loop_indices)
        index = ((int(center.y*height)%height)*width+int(center.x*width)%width)*4
        r, g, b = pixels[index:index+3]
        if r > .55 and g > .18 and r > g*1.2 and g > b*1.5:
            face.material_index = eye_slot
            count += 1
    print('[Creature] Assigned amber eye material to '+str(count)+' faces.', flush=True)


def add_hammer(mesh, rig, config):
    settings = config.get('hammer')
    if not settings:
        return
    hand = rig.data.bones[settings['bone']]
    center = Vector(settings['grip'])
    shaft = Vector(settings['direction']).normalized()
    parts = []
    for name, color in [('HammerWood', (.14, .065, .035, 1)), ('HammerMetal', (.17, .17, .21, 1))]:
        material = bpy.data.materials.new(name)
        material.diffuse_color = color
        material.use_nodes = True
        shader = material.node_tree.nodes.get('Principled BSDF')
        shader.inputs['Base Color'].default_value = color
        shader.inputs['Metallic'].default_value = .3 if name == 'HammerMetal' else 0
        shader.inputs['Roughness'].default_value = .55
        if name == 'HammerWood':
            bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=.026, depth=.46, location=center)
        else:
            bpy.ops.mesh.primitive_cube_add(size=1, location=center-shaft*.24)
            bpy.context.object.dimensions = (.25, .14, .16)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            bevel = bpy.context.object.modifiers.new('Broad edge bevel', 'BEVEL')
            bevel.width, bevel.segments = .018, 1
            bpy.ops.object.modifier_apply(modifier=bevel.name)
        part = bpy.context.object
        part.name = name
        part.rotation_mode = 'QUATERNION'
        part.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(shaft)
        part.data.materials.append(material)
        part.vertex_groups.new(name=hand.name).add(list(range(len(part.data.vertices))), 1.0, 'REPLACE')
        parts.append(part)
    activate(mesh)
    for part in parts:
        part.select_set(True)
    bpy.ops.object.join()
    print('[Creature] Added a separate-material blunt hammer, rigidly weighted to the right hand.', flush=True)


def rotate_local(bone, angles):
    from mathutils import Euler
    bone.rotation_quaternion = Euler(angles, 'XYZ').to_quaternion()


def place_bone(bone, start, end):
    rest = bone.bone
    rotation = (rest.tail_local-rest.head_local).rotation_difference(end-start) @ rest.matrix_local.to_quaternion()
    bone.matrix = Matrix.Translation(start) @ rotation.to_matrix().to_4x4()


def pose_legs(rig, config, t, moving, fall):
    """Analytic two-segment IK, baked as ordinary custom bone transforms for Unity."""
    for limb in config['legs']:
        upper, lower, foot = [rig.pose.bones[name] for name in limb['bones']]
        rest = [bone.bone for bone in (upper, lower, foot)]
        parent = upper.parent
        hip = parent.matrix @ parent.bone.matrix_local.inverted() @ rest[0].head_local
        target = rest[2].head_local.copy()
        phase = math.tau*t+limb['phase']
        if moving:
            target.y += config['stride']*math.cos(phase)
            target.z += config['step_height']*max(0, math.sin(phase))**2
        if fall:
            target.y += .08*fall
        first = (rest[0].tail_local-rest[0].head_local).length
        second = (rest[1].tail_local-rest[1].head_local).length
        delta = target-hip
        distance = min(first+second-.0001, max(abs(first-second)+.0001, delta.length))
        direction = delta.normalized()
        target = hip+direction*distance
        bend = rest[0].tail_local-rest[0].head_local
        bend -= direction*bend.dot(direction)
        if bend.length < 1e-5:
            bend = Vector((0, -1, 0))
            bend -= direction*bend.dot(direction)
        along = (first*first-second*second+distance*distance)/(2*distance)
        knee = hip+direction*along+bend.normalized()*math.sqrt(max(0, first*first-along*along))
        place_bone(upper, hip, knee)
        bpy.context.view_layer.update()
        place_bone(lower, knee, target)
        bpy.context.view_layer.update()
        foot.matrix = Matrix.Translation(target) @ rest[2].matrix_local.to_quaternion().to_matrix().to_4x4()
    bpy.context.view_layer.update()


def author_arena_actions(rig, config):
    scene = bpy.context.scene
    scene.render.fps = config['fps']
    controls = ['c_root_master.x', 'c_spine_01.x', 'c_spine_02.x']
    controls += [item['name'] for item in config['chains']]
    rig.animation_data_create()
    for clip in config['animations']:
        name, frames = clip['name'], clip['frames']
        action = bpy.data.actions.new(config['asset']+'_'+name)
        action.use_fake_user = True
        action.use_frame_range = True
        action.frame_start, action.frame_end = 1, frames+1
        rig.animation_data.action = action
        for frame in range(1, frames+2):
            t = (frame-1)/frames
            wave = math.tau*t
            for bone in rig.pose.bones:
                bone.location = (0, 0, 0)
                bone.rotation_mode = 'QUATERNION'
                bone.rotation_quaternion = Quaternion()
                bone.scale = (1, 1, 1)
            strike = math.sin(math.pi*smooth(.18, .80, t))**2 if name == 'Attack' else 0
            windup = math.sin(math.pi*smooth(0, .30, t))**2 if name == 'Attack' else 0
            recoil = math.sin(math.pi*t)*math.exp(-2*t) if name == 'Hit' else 0
            fall = smooth(.1, .9, t) if name == 'Defeat' else 0
            root = rig.pose.bones['c_root_master.x']
            bob = (.012*math.sin(2*wave) if name == 'Walk' else 0)-config['height']*.25*fall
            root.location = root.bone.matrix_local.to_quaternion().inverted() @ Vector((0, 0, bob))
            # Breathing stays in the upper body while the feet remain planted.
            rotate_local(rig.pose.bones['c_spine_01.x'], (.015*math.sin(wave)+.09*strike-.12*recoil, 0, .15*fall))
            rotate_local(rig.pose.bones['c_spine_02.x'], (.015*math.sin(wave+.5)+.10*strike, 0, .18*fall))
            for index, item in enumerate(config['chains']):
                bone = rig.pose.bones[item['name']]
                role = item['role']
                phase = wave+item.get('phase', index*.3)
                if role == 'head':
                    rotate_local(bone, (.025*math.sin(phase)-.18*windup+.24*strike-.25*recoil, .025*math.sin(phase), .08*fall))
                elif role == 'neck':
                    rotate_local(bone, (.02*math.sin(phase)+.18*strike, .02*math.sin(phase), 0))
                elif role == 'tail':
                    rotate_local(bone, (.035*math.sin(phase), .08*math.sin(phase), .035*math.sin(phase)))
                elif role == 'wing':
                    sign = item.get('sign', 1)
                    rotate_local(bone, (.035*math.sin(phase), sign*(.035*math.sin(wave)+.20*strike-.30*fall), .025*math.sin(phase)))
                elif role == 'arm':
                    swing = .22*math.sin(wave+item.get('phase', 0)) if name == 'Walk' else .015*math.sin(phase)
                    hammer = item.get('weapon', False)
                    rotate_local(bone, (swing+(-.85*windup+.95*strike if hammer else -.16*strike), 0, item.get('sign', 1)*.06*strike))
                elif role == 'forearm':
                    rotate_local(bone, (.02*math.sin(phase)-.35*windup+.30*strike, 0, 0))
                elif role == 'hand':
                    rotate_local(bone, (.015*math.sin(phase), 0, .04*strike))
            bpy.context.view_layer.update()
            pose_legs(rig, config, t, name == 'Walk', fall)
            for bone_name in controls:
                bone = rig.pose.bones[bone_name]
                for prop in ['location', 'rotation_quaternion', 'scale']:
                    bone.keyframe_insert(prop, frame=frame, group=bone_name)
        print('[Creature] Authored '+action.name+' ('+str(frames/config['fps'])+' s).', flush=True)
    rig.animation_data.action = bpy.data.actions[config['asset']+'_Idle']
    scene.frame_start, scene.frame_end = 1, config['animations'][0]['frames']+1
    scene.frame_set(1)


def build_arena(config, folder):
    bpy.ops.wm.open_mainfile(filepath=str(folder/'references.blend'))
    rig = bpy.data.objects[config['asset']+'Rig']
    mesh = bpy.data.objects[config['asset']+'Mesh']
    fit_rig(rig, config)
    activate(mesh)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    with view_context():
        bpy.ops.arp.bind_to_rig()
    skin_mesh(mesh, rig, config)
    amber_eyes(mesh, config)
    add_hammer(mesh, rig, config)
    write(folder/'binding-layout.json', {
        'deform_bones': [bone.name for bone in rig.data.bones if bone.use_deform],
        'custom_chains': config['chains'],
        'groups': [group.name for group in mesh.vertex_groups],
        'materials': [material.name for material in mesh.data.materials]})
    author_arena_actions(rig, config)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    export_character(rig, mesh, config, folder)
