"""Blender asset authoring used by build_creature.py. Saved sources are not runtime tests."""
import bpy
import bmesh
import addon_utils
import hashlib
import json
import math
import sys
from contextlib import contextmanager
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]


def write(path, data):
    path.write_text(json.dumps(data, indent=2) + '\n')


def activate(obj):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    obj.hide_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


@contextmanager
def view_context():
    window = bpy.context.window or bpy.context.window_manager.windows[0]
    area = next(area for area in window.screen.areas if area.type == 'VIEW_3D')
    region = next(region for region in area.regions if region.type == 'WINDOW')
    with bpy.context.temp_override(window=window, area=area, region=region):
        yield


def bounds(obj):
    points = [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]
    return (Vector(tuple(min(p[axis] for p in points) for axis in range(3))),
            Vector(tuple(max(p[axis] for p in points) for axis in range(3))))


def prepare_mesh(config, clear_scene=True):
    if clear_scene:
        for obj in list(bpy.data.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
    existing = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(ROOT / config['source']))
    meshes = [obj for obj in bpy.context.scene.objects if obj not in existing and obj.type == 'MESH']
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
    mesh.name = config['asset'] + 'Mesh'
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    low, high = bounds(mesh)
    scale = config['height'] / (high.z - low.z)
    center = Vector(((low.x + high.x) * .5, (low.y + high.y) * .5, low.z))
    for vertex in mesh.data.vertices:
        vertex.co = (vertex.co - center) * scale + Vector((0, 0, config['hover']))
    # glTF duplicates geometric vertices at UV/normal seams. Keep per-loop UVs while
    # restoring connected surfaces for skinning, rather than binding each triangle island.
    editable = bmesh.new()
    editable.from_mesh(mesh.data)
    bmesh.ops.remove_doubles(editable, verts=list(editable.verts), dist=0.00001)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(mesh.data)
    editable.free()
    for face in mesh.data.polygons:
        face.use_smooth = True
    mesh.data.update()
    for obj in list(bpy.context.scene.objects):
        if obj != mesh and obj not in existing:
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene.unit_settings.scale_length = 1
    return mesh


def render_references(mesh, folder, config):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = scene.render.resolution_y = 640
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new('ReferenceWorld')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.18, .16, .22, 1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = .7
    scene.view_settings.view_transform = 'Standard'
    aim = Vector((0, 0, config['hover'] + config['height'] * .5))
    camera = bpy.data.objects.new('ReferenceCamera', bpy.data.cameras.new('ReferenceCamera'))
    scene.collection.objects.link(camera)
    camera.data.type = 'ORTHO'
    low, high = bounds(mesh)
    camera.data.ortho_scale = max(high - low) * 1.2
    scene.camera = camera
    additions = [camera]
    for point, power in [((3, -4, 5), 450), ((-3, -2, 2), 250), ((0, 3, 3), 350)]:
        light = bpy.data.objects.new('ReferenceLight', bpy.data.lights.new('ReferenceLight', 'AREA'))
        scene.collection.objects.link(light)
        light.data.energy = power
        light.data.size = 4
        light.location = point
        light.rotation_euler = (aim - light.location).to_track_quat('-Z', 'Y').to_euler()
        additions.append(light)
    for name, position in [('front', (0, -4, aim.z)), ('side', (4, 0, aim.z)), ('top', (0, 0, 5))]:
        camera.location = position
        camera.rotation_euler = (aim - camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(folder / (name + '.png'))
        bpy.ops.render.render(write_still=True)
    for obj in additions:
        bpy.data.objects.remove(obj, do_unlink=True)
    scene.camera = None


def create_reference_armature(config):
    with view_context():
        bpy.ops.arp.append_arp(rig_preset='free')
        rig = bpy.context.object
        rig.name = config['asset'] + 'Rig'
        for limb in config['limbs']:
            bpy.ops.arp.add_limb(limbs_presets=limb)
    return rig


def reference_rig(mesh, config, folder):
    rig = create_reference_armature(config)
    activate(rig)
    bones = {bone.name: {'head':list(bone.head_local), 'tail':list(bone.tail_local),
                         'parent':bone.parent.name if bone.parent else None}
             for bone in rig.data.bones if '_ref' in bone.name}
    low, high = bounds(mesh)
    write(folder / 'reference-layout.json', {'mesh_bounds':{'min':list(low),'max':list(high)},
          'vertices':len(mesh.data.vertices), 'triangles':sum(len(face.vertices)-2 for face in mesh.data.polygons),
          'bones':bones})
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'references.blend'))
    rig.hide_render = True
    render_references(mesh, folder, config)
    print('[Creature] Reference rig and front/side/top authoring images saved.', flush=True)


def build(config, folder):
    if config['profile'] == 'arena-articulated':
        # The arena models use ARP's spine and explicit custom exportable chains.
        from arena_creature import build_arena
        return build_arena(config, folder)
    bpy.ops.wm.open_mainfile(filepath=str(folder / 'references.blend'))
    rig = bpy.data.objects[config['asset'] + 'Rig']
    mesh = bpy.data.objects[config['asset'] + 'Mesh']
    activate(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    bones = rig.data.edit_bones
    # Move finger guides with their palm before fitting the major reference bones.
    for side in ['.l', '.r']:
        old = bones['hand_ref' + side]
        old_head, old_tail = old.head.copy(), old.tail.copy()
        placement = config['bones']['hand_ref' + side]
        new_head, new_tail = Vector(placement['head']), Vector(placement['tail'])
        rotation = (old_tail - old_head).rotation_difference(new_tail - new_head)
        ratio = (new_tail - new_head).length / (old_tail - old_head).length
        for bone in bones:
            if '_ref' in bone.name and bone.name.endswith(side) and any(
                    part in bone.name for part in ['thumb', 'index', 'middle', 'ring', 'pinky']):
                bone.head = new_head + rotation @ ((bone.head - old_head) * ratio)
                bone.tail = new_head + rotation @ ((bone.tail - old_head) * ratio)
    for name, placement in config['bones'].items():
        bone = bones[name]
        bone.head, bone.tail = Vector(placement['head']), Vector(placement['tail'])
        if 'parent' in placement:
            bone.use_connect = False
            bone.parent = bones[placement['parent']]
    for bone in bones:
        if bone.name.startswith('kilt_') and '_ref.' in bone.name and 'master' not in bone.name:
            bone.head = Vector((bone.head.x * 1.4, bone.head.y * 1.1, .82))
            bone.tail = Vector((bone.tail.x * 1.4, bone.tail.y * 1.1, .18))
    bpy.ops.object.mode_set(mode='OBJECT')
    with view_context():
        bpy.ops.arp.match_to_rig()
    activate(mesh)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    with view_context():
        bpy.ops.arp.bind_to_rig()
    refine_weights(mesh, rig, config['skinning'])
    separate_eyes(mesh, config)
    activate(rig)
    write(folder / 'binding-layout.json', {
        'deform_bones':[bone.name for bone in rig.data.bones if bone.use_deform],
        'controls':[bone.name for bone in rig.data.bones if bone.name.startswith('c_')
                    and any(part in bone.name for part in ['root','spine','head','arm','kilt'])],
        'groups':[group.name for group in mesh.vertex_groups],
        'modifiers':[modifier.type for modifier in mesh.modifiers]})
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'character-rigged.blend'))
    print('[Creature] Fitted Auto-Rig Pro skeleton and bound character saved.', flush=True)
    author_actions(rig, config)
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'character-rigged.blend'))
    export_character(rig, mesh, config, folder)


def smooth(low, high, value):
    value = max(0, min(1, (value-low) / (high-low)))
    return value*value*(3-2*value)


def refine_weights(mesh, rig, settings):
    """Keep the featureless hood rigid; fingers share each hand, robe has soft radial weights."""
    allowed = {'root.x','spine_01.x','spine_02.x','neck.x','head.x'}
    for side in ['.l','.r']:
        allowed.update(name+side for name in ['arm_stretch','forearm_stretch','hand'])
    cloth = [bone for bone in rig.data.bones if bone.use_deform and bone.name.startswith('c_kilt_')]
    allowed.update(bone.name for bone in cloth)
    groups = {group.index:group.name for group in mesh.vertex_groups}
    assignments = []
    for vertex in mesh.data.vertices:
        weights = {}
        for element in vertex.groups:
            name = groups[element.group]
            if name not in allowed:
                side = '.l' if name.endswith('.l') else '.r'
                if 'forearm' in name: name = 'forearm_stretch'+side
                elif 'arm' in name: name = 'arm_stretch'+side
                elif any(part in name for part in ['thumb','index','middle','ring','pinky']): name = 'hand'+side
                else: name = 'head.x'
            weights[name] = weights.get(name,0) + element.weight
        head = smooth(*settings['head_blend'], vertex.co.z)
        if head > 0:
            weights = {name:value*(1-head) for name,value in weights.items()}
            weights['head.x'] = weights.get('head.x',0) + head
        robe = 1-smooth(*settings['robe_blend'],vertex.co.z)
        if abs(vertex.co.x) < settings['robe_half_width'] and robe > 0:
            angle = math.atan2(vertex.co.y,vertex.co.x)
            closest = sorted(cloth, key=lambda bone: abs(math.atan2(
                math.sin(angle-math.atan2(bone.head_local.y,bone.head_local.x)),
                math.cos(angle-math.atan2(bone.head_local.y,bone.head_local.x)))))[:2]
            distances = [abs(math.atan2(math.sin(angle-math.atan2(b.head_local.y,b.head_local.x)),
                                       math.cos(angle-math.atan2(b.head_local.y,b.head_local.x)))) for b in closest]
            total = max(.0001,sum(distances))
            weights = {name:value*(1-robe) for name,value in weights.items()}
            for bone,distance in zip(closest,reversed(distances)):
                weights[bone.name] = weights.get(bone.name,0) + robe*distance/total
        weights = sorted(((name,value) for name,value in weights.items() if value>.0001),
                         key=lambda item:item[1], reverse=True)[:4]
        total = sum(value for _,value in weights)
        assignments.append([(name,value/total) for name,value in weights] if total else [('root.x',1)])
    mesh.vertex_groups.clear()
    used = sorted({name for weights in assignments for name,_ in weights})
    for name in used: mesh.vertex_groups.new(name=name)
    for vertex,weights in zip(mesh.data.vertices, assignments):
        for name,value in weights: mesh.vertex_groups[name].add([vertex.index],value,'REPLACE')
    print('[Creature] Mobile skinning: '+str(len(used))+' weighted bones, at most four influences per vertex.', flush=True)


def separate_eyes(mesh, config):
    material = mesh.data.materials[0]
    image_node = next(node for node in material.node_tree.nodes if node.type=='TEX_IMAGE')
    image = image_node.image
    pixels = list(image.pixels)
    width,height = image.size
    uv = mesh.data.uv_layers.active.data
    eye = material.copy()
    eye.name = config['asset']+'Eyes'
    mesh.data.materials.append(eye)
    slot = len(mesh.data.materials)-1
    count = 0
    for face in mesh.data.polygons:
        if face.center.z < config['skinning']['head_blend'][0] or face.center.y > 0: continue
        center = sum((uv[index].uv.copy() for index in face.loop_indices),Vector((0,0))) / len(face.loop_indices)
        index = (int(center.y*height)%height*width + int(center.x*width)%width)*4
        r,g,b = pixels[index:index+3]
        if g>.28 and b>.4 and g-r>.07 and b-r>.09:
            face.material_index=slot
            count+=1
    print('[Creature] Eye glow material assigned to '+str(count)+' textured faces.', flush=True)


def author_actions(rig,config):
    scene=bpy.context.scene
    scene.render.fps=config['fps']
    controls=['c_root_master.x','c_spine_01.x','c_spine_02.x','c_head.x']
    controls += [name+side for side in ['.l','.r'] for name in ['c_arm_fk','c_forearm_fk','c_hand_fk']]
    controls += [bone.name for bone in rig.pose.bones if bone.name.startswith('c_kilt_') and '_01.' in bone.name]
    for side in ['.l','.r']: rig.pose.bones['c_hand_ik'+side]['ik_fk_switch']=1.0
    rig.animation_data_create()
    for clip in config['animations']:
        name=clip['name'];frames=clip['frames']
        action=bpy.data.actions.new(config['asset']+'_'+name)
        action.use_fake_user=True
        action.use_frame_range=True
        action.frame_start,action.frame_end=1,frames+1
        rig.animation_data.action=action
        for frame in range(1,frames+2):
            t=(frame-1)/frames
            cycle=math.tau*t
            for bone in rig.pose.bones:
                bone.location=(0,0,0);bone.rotation_mode='XYZ';bone.rotation_euler=(0,0,0);bone.scale=(1,1,1)
            bob=.025*math.sin(cycle)
            sway=.018*math.sin(cycle)
            pitch=0
            reach=0
            collapse=1
            if name=='Float': pitch=.12;bob=.015*math.sin(cycle)
            elif name=='Attack':
                strike=math.sin(math.pi*smooth(.18,.82,t))**2
                pitch=.32*strike;reach=strike;bob=.02*math.sin(cycle)
            elif name=='Hit':
                recoil=math.sin(math.pi*t)*math.exp(-2*t)
                pitch=-.40*recoil;bob=.03*recoil;sway=.10*recoil
            elif name=='Defeat':
                fall=smooth(.12,1,t);collapse=1-.98*fall;bob=-.10*fall
                pitch=.22*fall;sway=.25*fall
            root=rig.pose.bones['c_root_master.x']
            root.location=root.bone.matrix_local.to_quaternion().inverted() @ Vector((sway*.5,0,bob))
            root.scale=(collapse,collapse,collapse)
            rig.pose.bones['c_spine_02.x'].rotation_euler=(pitch,0,sway)
            rig.pose.bones['c_head.x'].rotation_euler=(.025*math.sin(cycle+.5),.025*math.sin(cycle),-sway*.5)
            for side,sign in [('.l',1),('.r',-1)]:
                rig.pose.bones['c_arm_fk'+side].rotation_euler=(.025*math.sin(cycle+sign*.7)-.18*reach,0,sign*(.025*math.sin(cycle)-.20*reach))
                rig.pose.bones['c_forearm_fk'+side].rotation_euler=(.035*math.sin(cycle+sign)-.28*reach,0,0)
                rig.pose.bones['c_hand_fk'+side].rotation_euler=(.035*math.sin(cycle+sign*1.2),0,0)
            for index,bone_name in enumerate(name for name in controls if 'kilt' in name):
                phase=cycle+index*.43
                rig.pose.bones[bone_name].rotation_euler=(.045*math.sin(phase),.025*math.sin(phase),.025*math.cos(phase))
            for bone_name in controls:
                bone=rig.pose.bones[bone_name]
                for prop in ['location','rotation_euler','scale']: bone.keyframe_insert(prop,frame=frame,group=bone_name)
        print('[Creature] Authored '+action.name+' ('+str(frames/config['fps'])+' s).',flush=True)
    rig.animation_data.action=bpy.data.actions[config['asset']+'_Idle']
    scene.frame_start,scene.frame_end=1,config['animations'][0]['frames']+1


def export_character(rig,mesh,config,folder):
    activate(rig)
    mesh.select_set(True)
    scene=bpy.context.scene
    settings={'arp_export_rig_type':'UNIVERSAL','arp_engine_type':'UNITY','arp_bake_anim':True,
              'arp_bake_type':'ACTIONS','arp_bake_only_active':False,'arp_bake_only_active_slot':False,
              'arp_export_name_string':config['asset']+'_','arp_simplify_fac':0.0,
              'arp_export_twist':False,'arp_full_facial':False,'arp_ge_sel_only':True,
              'arp_ge_sel_bones_only':False,'arp_ge_master_traj':True,'arp_ge_parent_fallback':True,
              'arp_export_separate_fbx':False,'arp_export_tex':False}
    for name,value in settings.items(): setattr(scene,name,value)
    weighted={group.name for group in mesh.vertex_groups}
    # Export the necessary hierarchy as well as weighted bones: pruning by selection
    # would orphan the root, shoulders and the robe's master controller.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'character-rigged.blend'))
    with view_context():
        bpy.ops.arp.arp_export_fbx_panel(filepath=str(folder/(config['asset']+'.fbx')))
    receipt={'asset':config['asset'],'blender':bpy.app.version_string,'rig_tool':'Auto-Rig Pro 3.79.14',
             'rig_type':'UNIVERSAL','unity_animation_type':'Generic','weighted_bones':len(weighted),
             'max_influences':4,'triangles':sum(len(face.vertices)-2 for face in mesh.data.polygons),
             'animations':config['animations'],'gameplay_tested':False,
             'source_sha256':hashlib.sha256((ROOT/config['source']).read_bytes()).hexdigest()}
    write(folder/'production.json',receipt)
    print('[Creature] Exported skinned FBX with authored actions for Unity Generic.',flush=True)


def main():
    sys.path.insert(0, str(Path(__file__).parent))
    # Share helpers with morphology-specific authoring without executing main twice.
    sys.modules['blender_creature'] = sys.modules[__name__]
    arguments = sys.argv[sys.argv.index('--') + 1:]
    config_path = Path(arguments[0]).resolve()
    config = json.loads(config_path.read_text())
    folder = config_path.parent
    if not folder.is_relative_to(ROOT):
        raise RuntimeError('Creature config must belong to this project.')
    bpy.context.preferences.edit.use_global_undo = False
    if 'append_arp' not in dir(bpy.ops.arp):
        extension = next((module for module in addon_utils.modules()
                          if 'auto_rig_pro' in module.__name__.split('.')), None)
        if extension is None or addon_utils.enable(extension.__name__, default_set=False) is None:
            raise RuntimeError('Auto-Rig Pro must be installed in Blender to author this creature.')
    if config['profile'] == 'humanoid':
        from humanoid_creature import author_humanoid
        return author_humanoid(config, folder, arguments[1])
    if config['profile'] == 'modular-humanoid':
        from modular_creature import author_modular
        return author_modular(config, folder, arguments[1])
    if config['profile'] == 'arachnid':
        from arachnid_creature import author_arachnid
        return author_arachnid(config, folder, arguments[1])
    if arguments[1] == 'refs':
        mesh = prepare_mesh(config)
        reference_rig(mesh, config, folder)
    elif arguments[1] == 'export':
        bpy.ops.wm.open_mainfile(filepath=str(folder/'character-rigged.blend'))
        export_character(bpy.data.objects[config['asset']+'Rig'],
                         bpy.data.objects[config['asset']+'Mesh'],config,folder)
    else:
        if not (folder/'references.blend').exists():
            mesh = prepare_mesh(config)
            reference_rig(mesh,config,folder)
        build(config, folder)


if __name__ == '__main__':
    main()
