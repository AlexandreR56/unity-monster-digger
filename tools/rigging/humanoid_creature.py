"""Prepare an ARP humanoid from a preserved Meshy source and explicit landmarks.

No final animation is generated here: the game reuses its existing Humanoid clips.
Reference and bound .blend files retain the editable Auto-Rig Pro rig.
"""
import hashlib
import bpy
from mathutils import Vector

from blender_creature import ROOT, activate, bounds, prepare_mesh, reference_rig, smooth, view_context, write


def bake_base_color(mesh, source, config, folder):
    """Reproject the source colors after collapse instead of stretching dense UV islands."""
    activate(mesh)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.15192, island_margin=.015)
    bpy.ops.object.mode_set(mode='OBJECT')
    image = bpy.data.images.new(config['asset'] + 'MobileColor', width=2048, height=2048, alpha=False)
    image.colorspace_settings.name = 'sRGB'
    material = bpy.data.materials.new(config['asset'] + 'MobileMaterial')
    material.use_nodes = True
    shader = material.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Roughness'].default_value = .55
    texture = material.node_tree.nodes.new('ShaderNodeTexImage')
    texture.image = image
    material.node_tree.nodes.active = texture
    material.node_tree.links.new(texture.outputs['Color'], shader.inputs['Base Color'])
    mesh.data.materials.clear()
    mesh.data.materials.append(material)
    for polygon in mesh.data.polygons:
        polygon.material_index = 0
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 1
    scene.cycles.device = 'CPU'
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 8
    activate(mesh)
    source.hide_set(False)
    source.hide_render = False
    source.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, use_selected_to_active=True,
                        cage_extrusion=config['height'] * .015, max_ray_distance=config['height'] * .04,
                        margin=16, use_clear=True)
    image.filepath_raw = str(folder / 'BaseColor.png')
    image.file_format = 'PNG'
    image.save()
    image.pack()
    bpy.data.objects.remove(source, do_unlink=True)
    activate(mesh)
    print('[Creature] Reprojected original base colors to a clean mobile UV atlas.', flush=True)


def prepare_mobile(config, folder):
    mesh = prepare_mesh(config)
    input_triangles = sum(len(face.vertices) - 2 for face in mesh.data.polygons)
    if config.get('symmetry_source') == '+X':
        # Meshy left the spider's opposite arm facing forward. Its approved design
        # is bilateral: retain the correctly posed half and rebuild the other side.
        mirror = mesh.modifiers.new('BilateralPose', 'MIRROR')
        mirror.use_axis = (True, False, False)
        mirror.use_bisect_axis = (True, False, False)
        mirror.use_bisect_flip_axis = (False, False, False)
        mirror.use_clip = True
        mirror.merge_threshold = .0001
        bpy.ops.object.modifier_apply(modifier=mirror.name)
    source = None
    if config.get('bake_base_color'):
        source = mesh.copy()
        source.data = mesh.data.copy()
        source.name = config['asset'] + 'DetailedSource'
        bpy.context.scene.collection.objects.link(source)
    source_triangles = sum(len(face.vertices) - 2 for face in mesh.data.polygons)
    target = config['target_triangles']
    if source_triangles > target:
        modifier = mesh.modifiers.new('MobileGeometry', 'DECIMATE')
        modifier.ratio = target / source_triangles
        modifier.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    # Dense imported split normals no longer describe the reduced topology and
    # create visible triangular patches after collapse. Recompute smooth normals.
    if mesh.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    for polygon in mesh.data.polygons:
        polygon.use_smooth = True
    mesh.data.update()
    if source is not None:
        bake_base_color(mesh, source, config, folder)
    activate(mesh)
    bpy.ops.export_scene.gltf(filepath=str(folder / 'mobile-source.glb'), export_format='GLB',
                              use_selection=True, export_animations=False)
    write(folder / 'geometry.json', {
        'source_triangles': input_triangles,
        'prepared_source_triangles': source_triangles,
        'symmetry_source': config.get('symmetry_source'),
        'mobile_triangles': sum(len(face.vertices) - 2 for face in mesh.data.polygons),
        'source_preserved': True,
        'source_sha256': hashlib.sha256((ROOT / config['source']).read_bytes()).hexdigest(),
        'base_color_reprojected': bool(config.get('bake_base_color')),
        'visual_approved_by_user': False,
    })
    return mesh


def prepare(config, folder):
    reference_rig(prepare_mobile(config, folder), config, folder)


def fit(rig, config):
    activate(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    bones = rig.data.edit_bones
    # This character has painted facial features, without separate facial meshes.
    # Remove the preset facial system through ARP instead of exporting unused bones.
    if 'jaw_ref.x' in bones:
        for bone in bones:
            bone.select = bone.select_head = bone.select_tail = False
        jaw = bones['jaw_ref.x']
        jaw.select = jaw.select_head = jaw.select_tail = True
        bones.active = jaw
        with view_context():
            bpy.ops.arp.disable_limb()
        bones = rig.data.edit_bones
    for side in ('.l', '.r'):
        hand = bones['hand_ref' + side]
        old_head, direction = hand.head.copy(), hand.tail - hand.head
        placement = config['bones'][hand.name]
        head, tail = Vector(placement['head']), Vector(placement['tail'])
        rotation = direction.rotation_difference(tail - head)
        scale = (tail - head).length / direction.length
        for bone in bones:
            if '_ref' in bone.name and bone.name.endswith(side) and any(
                    finger in bone.name for finger in ('thumb', 'index', 'middle', 'ring', 'pinky')):
                bone.head = head + rotation @ ((bone.head - old_head) * scale)
                bone.tail = head + rotation @ ((bone.tail - old_head) * scale)
    for name, placement in config['bones'].items():
        bone = bones[name]
        bone.head, bone.tail = placement['head'], placement['tail']
        if 'parent' in placement:
            bone.use_connect = False
            bone.parent = bones[placement['parent']]
    bpy.ops.object.mode_set(mode='OBJECT')
    with view_context():
        bpy.ops.arp.match_to_rig()
    if config.get('extra_bones'):
        bpy.ops.object.mode_set(mode='EDIT')
        for placement in config['extra_bones']:
            bone = rig.data.edit_bones.new(placement['name'])
            bone.head, bone.tail = placement['head'], placement['tail']
            bone.parent = rig.data.edit_bones[placement['parent']]
            bone.use_deform = True
            bone['cc'] = 1
        bpy.ops.object.mode_set(mode='OBJECT')
        for placement in config['extra_bones']:
            rig.pose.bones[placement['name']]['cc'] = 1


def attachment_contains(region, point, rig):
    if any(point[axis] < region['min'][axis] or point[axis] > region['max'][axis]
           for axis in range(3)):
        return False
    if 'radius' not in region:
        return True
    # The spider's upper appendages pass close to the head. Their bone envelope
    # excludes nearby hair/face vertices that also fall inside the region box.
    bone = rig.data.bones[region['bone']]
    segment = bone.tail_local - bone.head_local
    t = max(0, min(1, (point - bone.head_local).dot(segment) / segment.length_squared))
    return (point - bone.head_local - segment * t).length <= region['radius']


def spider_weights(point, config, rig):
    """Skin the simple spider's front limbs and rear shell independently."""
    x, y, z = point
    width = abs(x)
    side = '.l' if x >= 0 else '.r'

    # The hips, belly and chest overlap in the front view. Blend them in height.
    belly = smooth(.31, .47, z)
    chest = smooth(.44, .55, z)
    body = [('root.x', 1 - belly), ('spine_01.x', belly * (1 - chest)),
            ('spine_02.x', belly * chest)]

    # The feet and shins face forward. Fade the thighs into the pelvis at the hip.
    leg = (1 - smooth(.18, .30, z)) * smooth(.008, .030, width)
    leg *= 1 - smooth(.060, .105, y)
    foot = 1 - smooth(.055, .106, z)
    thigh = smooth(.105, .175, z)
    legs = [('foot' + side, foot), ('leg_stretch' + side, (1 - foot) * (1 - thigh)),
            ('thigh_stretch' + side, (1 - foot) * thigh)]
    body = blend_weights(body, legs, leg)

    neck = smooth(.573, .635, z)
    head = smooth(*config['head_blend'], z)
    body = blend_weights(body, [('neck.x', 1 - head), ('head.x', head)], neck)

    # Only the front T-pose limbs follow the Mixamo arms. The shoulder caps
    # blend into the clavicles and the closed fists follow a single hand each.
    outer_arm = smooth(.18, .26, width)
    arm_ceiling = .592 + .041 * outer_arm
    arm = smooth(.10, .205, width) * smooth(.43, .51, z) * (1 - smooth(arm_ceiling, arm_ceiling + .022, z))
    arm *= 1 - smooth(.025, .10, y)
    upper_arm = smooth(.15, .213, width)
    forearm = smooth(.218, .289, width)
    hand = smooth(.302, .375, width)
    arms = [('shoulder' + side, 1 - upper_arm),
            ('arm_stretch' + side, upper_arm * (1 - forearm)),
            ('forearm_stretch' + side, forearm * (1 - hand)), ('hand' + side, hand)]
    body = blend_weights(body, arms, arm)

    # The shell follows the chest even above neck height. At the lateral hooks
    # use their measured bone envelopes to keep them separate from the head.
    dorsal = next((region['bone'] for region in config['rigid_regions']
                   if attachment_contains(region, point, rig)),
                  'cc_abdomen')
    head_height = smooth(.59, .78, z)
    shell_edge = .048 + .139 * head_height
    rear = smooth(shell_edge, shell_edge + .07, y)
    rear *= smooth(.14, .185, z) * (1 - smooth(.86, .95, z))
    if dorsal != 'cc_abdomen':
        rear = max(rear, smooth(.045, .105, y) * smooth(.13, .22, width))
    return blend_weights(body, [(dorsal, 1)], rear)


def blend_weights(first, second, amount):
    return ([(name, value * (1 - amount)) for name, value in first]
            + [(name, value * amount) for name, value in second])


def isolate_arms(weights, point, region):
    """Keep the arm chain from pulling accessories and the body of a coat."""
    x, y, z = point
    arm = smooth(*region['width'], abs(x))
    arm *= smooth(*region['bottom'], z) * (1 - smooth(*region['top'], z))
    arm *= 1 - smooth(*region['back'], y)
    if arm >= 1:
        return
    reassigned = 0
    prefixes = ('shoulder', 'arm_stretch', 'forearm_stretch', 'arm_twist', 'forearm_twist', 'hand')
    for name in weights:
        if name.startswith(prefixes) and name.endswith(('.l', '.r')):
            reassigned += weights[name] * (1 - arm)
            weights[name] *= arm
    chest = smooth(*region['waist'], z)
    weights['root.x'] = weights.get('root.x', 0) + reassigned * (1 - chest)
    weights['spine_02.x'] = weights.get('spine_02.x', 0) + reassigned * chest


def finish_weights(mesh, rig, config):
    """Keep the large stylized head and closed fists coherent, then limit skin weights."""
    names = {group.index: group.name for group in mesh.vertex_groups}
    manual_spider_skin = config.get('skin_profile') == 'spider'
    arm_region = config.get('arm_skin_region')
    assignments = []
    for vertex in mesh.data.vertices:
        if manual_spider_skin:
            weights = sorted(spider_weights(vertex.co, config, rig), key=lambda item: item[1], reverse=True)[:4]
            total = sum(value for _, value in weights)
            assignments.append([(name, value / total) for name, value in weights if value > 0])
            continue
        # Shells and wings overlap the head/arms in height. Their explicit rear
        # regions must keep their own attachments when the humanoid clips move.
        attachment = next((region['bone'] for region in config.get('rigid_regions', [])
                           if attachment_contains(region, vertex.co, rig)), None)
        if attachment is not None:
            assignments.append([(attachment, 1)])
            continue
        weights = {}
        for element in vertex.groups:
            name = names[element.group]
            if any(finger in name for finger in ('thumb', 'index', 'middle', 'ring', 'pinky')):
                name = 'hand' + ('.l' if name.endswith('.l') else '.r')
            weights[name] = weights.get(name, 0) + element.weight
        if arm_region is not None:
            isolate_arms(weights, vertex.co, arm_region)
        head = smooth(*config['head_blend'], vertex.co.z)
        if head:
            weights = {name: value * (1 - head) for name, value in weights.items()}
            weights['head.x'] = weights.get('head.x', 0) + head
        weights = sorted(((name, value) for name, value in weights.items()
                          if value > .0001 and name in rig.data.bones), key=lambda item: item[1], reverse=True)[:4]
        total = sum(value for _, value in weights)
        assignments.append([(name, value / total) for name, value in weights] if total else [('root.x', 1)])
    mesh.vertex_groups.clear()
    for name in sorted({name for weights in assignments for name, _ in weights}):
        mesh.vertex_groups.new(name=name)
    for vertex, weights in zip(mesh.data.vertices, assignments):
        for name, value in weights:
            mesh.vertex_groups[name].add([vertex.index], value, 'REPLACE')


def render_icon(mesh, folder):
    """Author the icon in Blender; Unity's -nographics import cannot render it."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.exposure = -.5
    scene.world = bpy.data.worlds.new('IconWorld')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.78, .80, .85, 1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = .6
    low, high = bounds(mesh)
    aim = (low + high) * .5
    height = high.z - low.z
    camera = bpy.data.objects.new('IconCamera', bpy.data.cameras.new('IconCamera'))
    scene.collection.objects.link(camera)
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = max(high - low) * 1.15
    camera.location = aim + Vector((1.8, -5, 1.5)) * height
    camera.rotation_euler = (aim - camera.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = camera
    additions = [camera]
    for offset, power in (((3, -4, 5), 450), ((-3, -2, 2), 250), ((0, 3, 3), 350)):
        light = bpy.data.objects.new('IconLight', bpy.data.lights.new('IconLight', 'AREA'))
        scene.collection.objects.link(light)
        light.location = aim + Vector(offset) * height
        light.data.energy = power * height * height
        light.data.size = 3 * height
        light.rotation_euler = (aim - light.location).to_track_quat('-Z', 'Y').to_euler()
        additions.append(light)
    scene.render.filepath = str(folder / 'icon.png')
    bpy.ops.render.render(write_still=True)
    scene.camera = None
    for obj in additions:
        bpy.data.objects.remove(obj, do_unlink=True)


def export(rig, mesh, config, folder):
    activate(rig)
    mesh.select_set(True)
    scene = bpy.context.scene
    for name, value in {
        'arp_export_rig_type': 'HUMANOID', 'arp_engine_type': 'UNITY',
        'arp_bake_anim': False, 'arp_export_twist': False, 'arp_full_facial': False,
        'arp_ge_sel_only': True, 'arp_ge_sel_bones_only': False, 'arp_ge_master_traj': True,
        'arp_ge_parent_fallback': True, 'arp_export_tex': False,
    }.items():
        setattr(scene, name, value)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'character-rigged.blend'))
    with view_context():
        bpy.ops.arp.arp_export_fbx_panel(filepath=str(folder / (config['asset'] + '.fbx')))
    render_icon(mesh, folder)
    write(folder / 'production.json', {
        'asset': config['asset'], 'rig_tool': 'Auto-Rig Pro 3.79.14',
        'blender': bpy.app.version_string, 'rig_type': 'HUMANOID',
        'triangles': sum(len(face.vertices) - 2 for face in mesh.data.polygons),
        'weighted_bones': len(mesh.vertex_groups), 'max_influences': 4,
        'animations': [], 'source_preserved': True, 'gameplay_tested': False,
        'visual_approved_by_user': False,
    })
    print('[Creature] Authored ARP Humanoid FBX; existing Mixamo clips remain external.', flush=True)


def author_humanoid(config, folder, stage):
    if stage == 'refs':
        return prepare(config, folder)
    if stage == 'export':
        bpy.ops.wm.open_mainfile(filepath=str(folder / 'character-rigged.blend'))
    else:
        if not (folder / 'references.blend').exists():
            prepare(config, folder)
        bpy.ops.wm.open_mainfile(filepath=str(folder / 'references.blend'))
        rig = bpy.data.objects[config['asset'] + 'Rig']
        mesh = bpy.data.objects[config['asset'] + 'Mesh']
        fit(rig, config)
        if config.get('skin_profile') == 'spider':
            mesh.parent = rig
            mesh.modifiers.new('Armature', 'ARMATURE').object = rig
        else:
            activate(mesh)
            rig.select_set(True)
            bpy.context.view_layer.objects.active = rig
            with view_context():
                bpy.ops.arp.bind_to_rig()
        finish_weights(mesh, rig, config)
    export(bpy.data.objects[config['asset'] + 'Rig'],
           bpy.data.objects[config['asset'] + 'Mesh'], config, folder)
