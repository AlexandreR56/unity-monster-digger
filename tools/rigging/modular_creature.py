"""Author swappable humanoid skins against one Auto-Rig Pro rest pose."""
from bisect import bisect_right
import math

import bmesh
import bpy
from mathutils import Vector

from blender_creature import activate, create_reference_armature, prepare_mesh, view_context, write
from humanoid_creature import fit


def remap(value, source, target):
    right = min(max(bisect_right(source, value), 1), len(source) - 1)
    left = right - 1
    t = (value - source[left]) / (source[right] - source[left])
    return target[left] + (target[right] - target[left]) * t


def smooth(minimum, maximum, value):
    t = min(max((value - minimum) / (maximum - minimum), 0), 1)
    return t * t * (3 - 2 * t)


def align_mesh(mesh, source, target):
    for vertex in mesh.data.vertices:
        x, y, z = vertex.co
        width = abs(x)
        aligned_height = remap(z, source['height_marks'], target['height_marks'])
        shoulder_height = source['height_marks'][4]
        # Leave the head and torso width intact while aligning the joint centers.
        arm = smooth(shoulder_height - .15, shoulder_height - .075, z)
        arm *= 1 - smooth(shoulder_height + .055, shoulder_height + .105, z)
        arm *= smooth(source['arm_marks'][1] * .52, source['arm_marks'][1] * .88, width)
        leg = 1 - smooth(source['height_marks'][3] - .065, source['height_marks'][3] + .02, z)
        original_leg = remap(z, source['height_marks'][:4], source['leg_centers'])
        aligned_leg = remap(z, source['height_marks'][:4], target['leg_centers'])
        aligned_arm = remap(width, source['arm_marks'], target['arm_marks'])
        depth = remap(z, source['height_marks'], source['depth_offsets'])
        vertex.co = (math.copysign(width + arm * (aligned_arm - width) + leg * (aligned_leg - original_leg), x),
                     y + depth, aligned_height)
    if mesh.data.has_custom_normals:
        activate(mesh)
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    mesh.data.update()


def bind(mesh, rig):
    activate(mesh)
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    with view_context():
        bpy.ops.arp.bind_to_rig()
    if not any(mod.type == 'ARMATURE' and mod.object == rig for mod in mesh.modifiers):
        raise RuntimeError(f'Auto-Rig Pro did not bind {mesh.name}')


def plane(editable, origin, normal, keep_positive):
    cut = bmesh.ops.bisect_plane(editable,
                                geom=[*editable.verts, *editable.edges, *editable.faces],
                                dist=.000002, plane_co=Vector(origin), plane_no=Vector(normal).normalized(),
                                clear_inner=keep_positive, clear_outer=not keep_positive)
    border = [edge for edge in cut['geom_cut'] if isinstance(edge, bmesh.types.BMEdge) and edge.is_boundary]
    if not border:
        return
    uv_map = editable.loops.layers.uv.active
    boundary_uvs = {}
    if uv_map:
        for edge in border:
            for loop in edge.link_loops:
                for corner in (loop, loop.link_loop_next):
                    boundary_uvs.setdefault(corner.vert, corner[uv_map].uv.copy())
    for face in bmesh.ops.holes_fill(editable, edges=border)['faces']:
        if uv_map:
            for loop in face.loops:
                loop[uv_map].uv = boundary_uvs[loop.vert]
        face.smooth = False


def keep_masks(seams):
    arm, hip, neck, overlap = (seams[key] for key in ('arm', 'hip', 'neck', 'overlap'))
    def height(value, above):
        return ((0, 0, value), (0, 0, 1), above)

    def shoulder(side, outside):
        # The armhole widens towards the waist so the coat's tails stay on the torso.
        limit = arm - overlap if outside else arm + overlap
        return ((side * limit, 0, .655), (side, 0, .63), outside)

    return {
        'Head': [height(neck - overlap, True)],
        'Torso': [height(neck + overlap, False), height(hip - overlap, True),
                  shoulder(1, False), shoulder(-1, False)],
        'LeftArm': [shoulder(1, True), height(hip, True), height(neck, False)],
        'RightArm': [shoulder(-1, True), height(hip, True), height(neck, False)],
        'LeftLeg': [height(hip + overlap, False), ((0, 0, 0), (1, 0, 0), True)],
        'RightLeg': [height(hip + overlap, False), ((0, 0, 0), (1, 0, 0), False)],
    }


def checked_weights(part, rig):
    deform_bones = {bone.name for bone in rig.data.bones if bone.use_deform}
    groups = {group.index: group.name for group in part.vertex_groups}
    for vertex in part.data.vertices:
        weights = sorted(((item.group, item.weight) for item in vertex.groups
                          if groups[item.group] in deform_bones and item.weight > .0001),
                         key=lambda item: item[1], reverse=True)[:4]
        if not weights:
            raise ValueError(f'{part.name} vertex {vertex.index} has no deform weights')
        total = sum(weight for _, weight in weights)
        for group in [item.group for item in vertex.groups]:
            part.vertex_groups[group].remove([vertex.index])
        for group, weight in weights:
            part.vertex_groups[group].add([vertex.index], weight / total, 'REPLACE')


def extract_parts(mesh, rig, masks):
    parts = []
    for slot, cuts in masks.items():
        part = mesh.copy()
        part.data = mesh.data.copy()
        part.name = mesh.name.removesuffix('Mesh') + '_' + slot
        bpy.context.scene.collection.objects.link(part)
        editable = bmesh.new()
        editable.from_mesh(part.data)
        for origin, normal, positive in cuts:
            plane(editable, origin, normal, positive)
        if not editable.faces:
            raise ValueError(f'Empty slot {part.name}')
        bmesh.ops.triangulate(editable, faces=list(editable.faces))
        bmesh.ops.dissolve_degenerate(editable, edges=list(editable.edges), dist=.000002)
        bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
        editable.to_mesh(part.data)
        editable.free()
        part.data.update()
        checked_weights(part, rig)
        parts.append(part)
    return parts


def export(rig, parts, folder, config):
    activate(rig)
    for part in parts:
        part.select_set(True)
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
    counts = {}
    for part in parts:
        counts[part.name] = sum(len(face.vertices) - 2 for face in part.data.polygons)
    write(folder / 'production.json', {'triangles': counts, 'blender': bpy.app.version_string,
                                      'rig': 'Auto-Rig Pro Humanoid', 'part_count': len(parts)})
    print(f'[Creature] Exported {len(parts)} skins with one ARP Humanoid: {counts}', flush=True)


def render_icons(parts, folder):
    icon_folder = folder / 'icons'
    icon_folder.mkdir(exist_ok=True)
    scene = bpy.context.scene
    data = bpy.data.cameras.new('Icon Camera')
    camera = bpy.data.objects.new('Icon Camera', data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    data.type = 'ORTHO'
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'Standard'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.display.shading.show_shadows = False
    for part in parts:
        for candidate in parts:
            candidate.hide_render = candidate != part
        corners = [part.matrix_world @ Vector(point) for point in part.bound_box]
        axes = list(zip(*corners))
        center = Vector([(min(axis) + max(axis)) * .5 for axis in axes])
        data.ortho_scale = max(max(axis) - min(axis) for axis in axes) * 1.28
        # Anatomy reads consistently in the inventory, including the sole of either foot.
        camera.location = center + Vector((.38, -1, .29)).normalized() * 3
        camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str(icon_folder / (part.name + '.png'))
        bpy.ops.render.render(write_still=True)


def author_modular(config, folder, stage):
    if stage == 'export':
        bpy.ops.wm.open_mainfile(filepath=str(folder / 'character-rigged.blend'))
        rig = bpy.data.objects[config['asset'] + 'Rig']
        parts = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH' and '_' in obj.name]
        export(rig, parts, folder, config)
        return render_icons(parts, folder)
    meshes = []
    for family in config['families']:
        mesh = prepare_mesh({**family, 'height': 1, 'hover': 0}, clear_scene=not meshes)
        align_mesh(mesh, family, config['rest_pose'])
        meshes.append(mesh)
    rig = create_reference_armature(config)
    fit(rig, config)
    if stage == 'refs':
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.file.pack_all()
        bpy.ops.wm.save_as_mainfile(filepath=str(folder / 'references.blend'))
        return
    parts = []
    masks = keep_masks(config['seams'])
    for mesh in meshes:
        bind(mesh, rig)
        parts.extend(extract_parts(mesh, rig, masks))
        bpy.data.objects.remove(mesh, do_unlink=True)
    export(rig, parts, folder, config)
    render_icons(parts, folder)
