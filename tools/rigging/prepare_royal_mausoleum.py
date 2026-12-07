"""Prepare the archived textured Meshy OBJ for the royal arena prefab."""
from pathlib import Path
from tempfile import TemporaryDirectory
import math
import shutil
import zipfile

import bmesh
import bpy

ROOT = Path(__file__).resolve().parents[2]
EXPORTS = ROOT / "art-exports/meshy/royal-mausoleum-walls/original-exports"
UNITY_ART = ROOT / "Assets/MonsterDigger/Art/Cemetery/Zone02"


def build():
    source_archive, = EXPORTS.glob("*_texture.zip")
    with TemporaryDirectory() as folder, zipfile.ZipFile(source_archive) as archive:
        sources = {}
        for suffix in (".obj", ".mtl", ".png"):
            member, = (name for name in archive.namelist() if name.endswith(suffix))
            destination = Path(folder) / Path(member).name
            destination.write_bytes(archive.read(member))
            sources[suffix] = destination

        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        bpy.ops.wm.obj_import(filepath=str(sources[".obj"]), forward_axis="NEGATIVE_Z", up_axis="Y")
        walls = bpy.context.selected_objects[0]
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for vertex in walls.data.vertices:
            x, y, _ = vertex.co
            # Widen at the jambs and taper back into the original masonry.
            doorway = min(1.0, max(0.0, (abs(y) - .30) / .08))
            blend = max(0.0, min(1.0, (.24 - abs(x)) / .17))
            vertex.co.x += math.copysign(min(abs(x) * .54, .039) * blend * doorway, x)
            vertex.co.z += .177490

        modifier = walls.modifiers.new("Mobile triangle budget", "DECIMATE")
        modifier.ratio = .32
        modifier.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        if walls.data.has_custom_normals:
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
        for face in walls.data.polygons:
            face.use_smooth = True

        # Keep renderers local to each part of the arena so the camera can fade a single wall.
        def section(face):
            x, y, _ = face.calc_center_median()
            if y < -.34:
                return "Entrance arch"
            if y > .345:
                return "Royal arch"
            return "West walls" if x < 0 else "East walls"

        triangle_count = 0
        for label in ("Entrance arch", "Royal arch", "West walls", "East walls"):
            chunk = walls.copy()
            chunk.data = walls.data.copy()
            chunk.name = label
            bpy.context.collection.objects.link(chunk)
            parts = bmesh.new()
            parts.from_mesh(chunk.data)
            bmesh.ops.delete(parts, geom=[face for face in parts.faces if section(face) != label], context="FACES")
            parts.to_mesh(chunk.data)
            parts.free()
            chunk.select_set(True)
            chunk.data.calc_loop_triangles()
            triangle_count += len(chunk.data.loop_triangles)
        walls.select_set(False)
        bpy.context.view_layer.objects.active = None

        bpy.ops.export_scene.fbx(filepath=str(UNITY_ART / "RoyalMausoleumWalls.fbx"), use_selection=True,
                                 add_leaf_bones=False, bake_anim=False, axis_forward="-Z", axis_up="Y")
        shutil.copyfile(sources[".png"], UNITY_ART / "RoyalMausoleumWalls.png")
        print(f"Royal mausoleum: {triangle_count} triangles.")


if __name__ == "__main__":
    build()
