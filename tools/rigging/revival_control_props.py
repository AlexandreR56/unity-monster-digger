"""Remove unwanted geometry from the two approved revival control source shapes."""
import bmesh
import bpy
import numpy as np


def remove_coil_arc(mesh):
    geometry = bmesh.new()
    geometry.from_mesh(mesh.data)
    # The remesher welded the arc into the insides of both spheres.
    arc = [vertex for vertex in geometry.verts if abs(vertex.co.x) < .191 and vertex.co.z > .84]
    if len(arc) < 8:
        geometry.free()
        raise RuntimeError('The coil mesh does not match the source used for arc removal')
    bmesh.ops.delete(geometry, geom=arc, context='VERTS')
    cuts = [edge for edge in geometry.edges if edge.is_boundary and all(
        .19 < abs(vertex.co.x) < .28 and vertex.co.z > .82 for vertex in edge.verts)]
    patches = bmesh.ops.holes_fill(geometry, edges=cuts, sides=0)['faces']
    uv = geometry.loops.layers.uv.active
    for face in patches:
        face.smooth = True
        if uv is None:
            continue
        # The cut spans UV islands. Sample the painted sphere away from the arc
        # rather than interpolating across unrelated parts of the texture atlas.
        side = face.calc_center_median().x > 0
        crown = max((vertex for vertex in geometry.verts if (vertex.co.x > 0) == side),
                    key=lambda vertex: vertex.co.z)
        paint = crown.link_loops[0][uv].uv
        for loop in face.loops:
            loop[uv].uv = paint
    bmesh.ops.recalc_face_normals(geometry, faces=list(geometry.faces))
    geometry.to_mesh(mesh.data)
    geometry.free()
    mesh.data.update()


def rebuild_button_symbol(mesh, source_color, target_color):
    for vertex in mesh.data.vertices:
        if vertex.co.x ** 2 + vertex.co.y ** 2 < 6.25:
            vertex.co.z = min(vertex.co.z, .807)
    mesh.data.update()

    # The surface retains its original UVs. Remove the yellow of the old relief
    # and keep the red material's variation under the new, physically raised silhouette.
    atlas = bpy.data.images.load(str(source_color), check_existing=False)
    pixels = np.empty(len(atlas.pixels), dtype=np.float32)
    atlas.pixels.foreach_get(pixels)
    colors = pixels.reshape(-1, 4)
    painted = (colors[:, 0] > .45) & (colors[:, 1] > colors[:, 0] * .30)
    red_variation = np.clip(colors[painted, 0], .65, .90)
    colors[painted, 0] = red_variation
    colors[painted, 1] = red_variation * .075
    colors[painted, 2] = red_variation * .10
    atlas.pixels.foreach_set(pixels)
    atlas.filepath_raw = str(target_color)
    atlas.file_format = 'PNG'
    atlas.save()

    points = [(1.00, 2.20), (-1.53, -.16), (-.37, -.16), (-.95, -2.20),
              (1.53, .22), (.36, .22)]
    vertices = [(x, y, height) for height in (.802, .936) for x, y in points]
    sides = len(points)
    faces = [tuple(reversed(range(sides))), tuple(range(sides, 2 * sides))]
    faces.extend((index, (index + 1) % sides, (index + 1) % sides + sides, index + sides)
                 for index in range(sides))
    glyph_mesh = bpy.data.meshes.new('Lightning Bolt')
    glyph_mesh.from_pydata(vertices, [], faces)
    glyph_mesh.update()
    bolt = bpy.data.objects.new('Lightning Bolt', glyph_mesh)
    bpy.context.collection.objects.link(bolt)
    yellow = bpy.data.materials.new('Lightning Gold')
    yellow.diffuse_color = (1, .64, .025, 1)
    glyph_mesh.materials.append(yellow)
    bolt.select_set(True)
