"""Author swappable humanoid skins against one Auto-Rig Pro rest pose."""
from bisect import bisect_right
import math

import bmesh
import bpy
import numpy as np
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
    neck_width = source.get('neck_width')
    leg_width = source.get('leg_width', 1)
    for vertex in mesh.data.vertices:
        x, y, z = vertex.co
        width = abs(x)
        aligned_height = remap(z, source['height_marks'], target['height_marks'])
        if neck_width is not None:
            # Keep high shoulder plates with the torso when the source has a short neck.
            outside_neck = smooth(neck_width, neck_width + .045, width)
            aligned_height -= outside_neck * max(0, aligned_height - target['height_marks'][5] + .02)
        shoulder_height = source['height_marks'][4]
        # Leave the head and torso width intact while aligning the joint centers.
        arm = smooth(shoulder_height - .15, shoulder_height - .075, z)
        arm *= 1 - smooth(shoulder_height + .055, shoulder_height + .105, z)
        arm *= smooth(source['arm_marks'][1] * .52, source['arm_marks'][1] * .88, width)
        # Wide heads may overhang tall pauldrons. Lower the lateral arm span below
        # the cut, then blend back to the original height before reaching the ears.
        if 'shoulder_profile' in source:
            neck, shoulder, top, ear = source['shoulder_profile']
            lateral = smooth(neck, shoulder, width) * (1 - smooth(top, ear, z))
            lateral *= smooth(shoulder_height - .17, shoulder_height - .08, z)
            shoulder_z = remap(z, [shoulder_height - .12, shoulder_height, top], [.53, .636, .696])
            aligned_height += (shoulder_z - aligned_height) * lateral
            arm = max(arm, lateral)
        leg = 1 - smooth(source['height_marks'][3] - .065, source['height_marks'][3] + .02, z)
        original_leg = remap(z, source['height_marks'][:4], source['leg_centers'])
        aligned_leg = remap(z, source['height_marks'][:4], target['leg_centers'])
        aligned_arm = remap(width, source['arm_marks'], target['arm_marks'])
        depth = remap(z, source['height_marks'], source['depth_offsets'])
        leg_shift = aligned_leg - original_leg + (width - original_leg) * (leg_width - 1)
        vertex.co = (math.copysign(width + arm * (aligned_arm - width) + leg * leg_shift, x),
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


def keep_masks(seams, rear_hip_slope=0):
    arm, hip, neck, overlap = (seams[key] for key in ('arm', 'hip', 'neck', 'overlap'))
    def height(value, above):
        return ((0, 0, value), (0, 0, 1), above)

    def shoulder(side, outside):
        # The armhole widens towards the waist so the coat's tails stay on the torso.
        limit = arm - overlap if outside else arm + overlap
        return ((side * limit, 0, .655), (side, 0, .63), outside)

    def pelvis(value, above):
        return ((0, .04, value), (0, rear_hip_slope, 1), above)

    return {
        'Head': [height(neck - overlap, True)],
        'Torso': [height(neck + overlap, False), pelvis(hip - overlap, True),
                  shoulder(1, False), shoulder(-1, False)],
        'LeftArm': [shoulder(1, True), height(hip, True), height(neck, False)],
        'RightArm': [shoulder(-1, True), height(hip, True), height(neck, False)],
        'LeftLeg': [pelvis(hip + overlap, False), ((0, 0, 0), (1, 0, 0), True)],
        'RightLeg': [pelvis(hip + overlap, False), ((0, 0, 0), (1, 0, 0), False)],
    }


def anatomical_influence(slot, bone):
    name, _, side = bone.rpartition('.')
    if slot == 'Head':
        return side == 'x' and (name.startswith('c_skull_') or name in ('head', 'neck'))
    if slot == 'Torso':
        return (side == 'x' and (name == 'root' or name.startswith(('spine_', 'neck')))) or name == 'shoulder'
    expected = 'l' if slot.startswith('Left') else 'r'
    if side != expected:
        return False
    if slot.endswith('Leg'):
        return name.startswith(('thigh', 'leg_', 'foot', 'toes', 'c_toes'))
    return name == 'shoulder' or name.startswith((
        'arm_', 'forearm_', 'c_arm_twist_', 'hand', 'thumb', 'c_thumb',
        'index', 'middle', 'ring', 'pinky', 'c_index', 'c_middle', 'c_ring', 'c_pinky'))


def nearest_segment(point, bone):
    edge = bone.tail_local - bone.head_local
    t = min(1, max(0, (point - bone.head_local).dot(edge) / max(edge.length_squared, 1e-9)))
    return (point - bone.head_local - edge * t).length_squared


def checked_weights(part, rig, slot, seams):
    deform_bones = {bone.name: bone for bone in rig.data.bones if bone.use_deform}
    groups = {group.index: group.name for group in part.vertex_groups}
    allowed = {index for index, name in groups.items() if name in deform_bones and anatomical_influence(slot, name)}
    if not allowed:
        raise ValueError(f'{part.name} has no expected deform groups for {slot}')
    hip_root = part.vertex_groups.get('root.x')
    rejected = 0
    for vertex in part.data.vertices:
        # Preserve the pelvis influence in the overlap at the crown of either thigh.
        seam = hip_root.index if (hip_root and slot.endswith('Leg') and vertex.co.z >= seams['hip'] - .075) else None
        rejected += sum(item.weight > .0001 and item.group not in allowed and item.group != seam for item in vertex.groups)
        weights = sorted(((item.group, item.weight) for item in vertex.groups
                          if (item.group in allowed or item.group == seam) and item.weight > .0001),
                         key=lambda item: item[1], reverse=True)[:4]
        if sum(weight for _, weight in weights) < .20:
            # ARP can assign a vertex entirely to a remote limb. Rebind that vertex to
            # its nearest segments inside the correct anatomical chain.
            candidates = sorted((nearest_segment(vertex.co, deform_bones[groups[index]]), index)
                                for index in allowed)[:2]
            weights = [(index, 1 / max(.000025, distance)) for distance, index in candidates]
        total = sum(weight for _, weight in weights)
        for group in [item.group for item in vertex.groups]:
            part.vertex_groups[group].remove([vertex.index])
        for group, weight in weights:
            part.vertex_groups[group].add([vertex.index], weight / total, 'REPLACE')
    print(f'[Creature] {part.name}: removed {rejected} out-of-chain influences', flush=True)


def extract_parts(mesh, rig, masks, seams):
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
        checked_weights(part, rig, slot, seams)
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
    scene.view_settings.exposure = .75
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.studiolight_rotate_z = .5
    scene.display.shading.color_type = 'TEXTURE'
    scene.display.shading.show_shadows = False
    scene.display.shading.show_object_outline = True
    scene.display.shading.object_outline_color = (.06, .035, .09)
    for part in parts:
        for candidate in parts:
            candidate.hide_render = candidate != part
        corners = [part.matrix_world @ Vector(point) for point in part.bound_box]
        axes = list(zip(*corners))
        center = Vector([(min(axis) + max(axis)) * .5 for axis in axes])
        camera.location = center + Vector((.39, -1, .24)).normalized() * 3
        camera.rotation_euler = (center - camera.location).to_track_quat('-Z', 'Y').to_euler()
        # Fit the projected silhouette, so each icon fills the same square regardless of its orientation.
        right = camera.rotation_euler.to_matrix().col[0]
        up = camera.rotation_euler.to_matrix().col[1]
        points = [part.matrix_world @ vertex.co - center for vertex in part.data.vertices]
        bounds = [(min(point.dot(axis) for point in points), max(point.dot(axis) for point in points))
                  for axis in (right, up)]
        camera.location += sum((axis * ((low + high) * .5) for axis, (low, high) in zip((right, up), bounds)), Vector())
        data.ortho_scale = max(high - low for low, high in bounds) * 1.12
        scene.render.filepath = str(icon_folder / (part.name + '.png'))
        bpy.ops.render.render(write_still=True)
        clean_icon(scene.render.filepath)


def clean_icon(path):
    """Discard isolated cut fragments from the illustration and center the visible anatomy."""
    image = bpy.data.images.load(path, check_existing=False)
    width, height = image.size
    pixels = np.empty((height, width, 4), dtype=np.float32)
    image.pixels.foreach_get(pixels.ravel())
    visited = pixels[..., 3] < .25
    components = []
    for row, column in np.argwhere(~visited):
        if visited[row, column]:
            continue
        visited[row, column] = True
        component = [(row, column)]
        for y, x in component:
            for py, px in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
                if 0 <= py < height and 0 <= px < width and not visited[py, px]:
                    visited[py, px] = True
                    component.append((py, px))
        components.append(component)
    if not components:
        raise RuntimeError(f'Empty icon render: {path}')
    cutoff = max(map(len, components)) * .13
    mask = np.zeros((height, width), dtype=bool)
    for component in components:
        if len(component) >= cutoff:
            y, x = np.array(component).T
            mask[y, x] = True
    # Preserve the antialiased fringe of the retained contour.
    padded = np.pad(mask, 1)
    near = np.logical_or.reduce([padded[y:y + height, x:x + width] for y in range(3) for x in range(3)])
    pixels[~near] = 0
    y, x = np.where(near)
    source = pixels[y.min():y.max() + 1, x.min():x.max() + 1]
    size_y, size_x = source.shape[:2]
    scale = 222 / max(size_y, size_x)
    out_y, out_x = round(size_y * scale), round(size_x * scale)
    ys = np.linspace(0, size_y - 1, out_y)
    xs = np.linspace(0, size_x - 1, out_x)
    ix, iy = xs.astype(int), ys.astype(int)
    fx, fy = (xs - ix)[None, :, None], (ys - iy)[:, None, None]
    jx, jy = np.minimum(ix + 1, size_x - 1), np.minimum(iy + 1, size_y - 1)
    top = source[iy[:, None], ix] * (1 - fx) + source[iy[:, None], jx] * fx
    bottom = source[jy[:, None], ix] * (1 - fx) + source[jy[:, None], jx] * fx
    result = np.zeros_like(pixels)
    start_y, start_x = (height - out_y) // 2, (width - out_x) // 2
    result[start_y:start_y + out_y, start_x:start_x + out_x] = top * (1 - fy) + bottom * fy
    image.pixels.foreach_set(result.ravel())
    image.save()
    bpy.data.images.remove(image)


def author_modular(config, folder, stage):
    if stage == 'export':
        bpy.ops.wm.open_mainfile(filepath=str(folder / 'character-rigged.blend'))
        rig = bpy.data.objects[config['asset'] + 'Rig']
        families = {family['asset'] for family in config['families']}
        parts = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH' and
                 obj.name.partition('_')[0] in families and obj.find_armature() == rig]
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
    for mesh, family in zip(meshes, config['families']):
        # A rearward slope keeps the werewolf's tail attached to its torso.
        masks = keep_masks(config['seams'], family.get('rear_hip_slope', 0))
        bind(mesh, rig)
        parts.extend(extract_parts(mesh, rig, masks, config['seams']))
        bpy.data.objects.remove(mesh, do_unlink=True)
    export(rig, parts, folder, config)
    render_icons(parts, folder)
