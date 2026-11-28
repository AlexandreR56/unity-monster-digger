"""Adapt LocalMesh's wheel APIs to the pinned Linux CUDA dependencies."""
import inspect
import logging
import os


def install():
    # LocalMesh registers its licensed rasterizer and PLY import adapters first.
    from localmesh_engine import config
    config.bootstrap()
    import o_voxel.convert as conversion

    def tiled_mesh(*args, **kwargs):
        if os.environ.get("LUMENGEN_FIX_TILED_MESH", "1") == "0":
            raise RuntimeError("This O-Voxel build has no legacy tiled extractor; keep LUMENGEN_FIX_TILED_MESH=1.")
        # Resolve lazily: owned_tiled_mesh imports this symbol for its optional
        # legacy path, but provides the actual, corrected tiled implementation.
        from localmesh_engine.owned_tiled_mesh import tiled_flexible_dual_grid_to_mesh
        return tiled_flexible_dual_grid_to_mesh(*args, **kwargs)

    if not hasattr(conversion, "tiled_flexible_dual_grid_to_mesh"):
        conversion.tiled_flexible_dual_grid_to_mesh = tiled_mesh
    install_remeshing()


def install_remeshing():
    import cumesh.remeshing as remeshing
    import torch
    from cumesh.bvh import cuBVH

    native = remeshing.remesh_narrow_band_dc
    if "remove_inner_faces" in inspect.signature(native).parameters:
        return

    def remesh(vertices, faces, center, scale, resolution, band=1,
               project_back=0, verbose=False, bvh=None, remove_inner_faces=False):
        # Use the actual upstream DC kernels. UDF contouring produces inner and
        # outer shells; filter before optional projection so the sign is retained.
        bvh = bvh if bvh is not None else cuBVH(vertices, faces)
        out_vertices, out_faces = native(vertices, faces, center, scale, resolution,
                                         band=band, project_back=0, verbose=verbose, bvh=bvh)
        if remove_inner_faces:
            tolerance = band * scale / resolution * 0.1
            kept = []
            for chunk in out_faces.split(131072):
                centers = out_vertices[chunk.long()].mean(dim=1)
                distances = bvh.signed_distance(centers)[0]
                kept.append(chunk[distances >= -tolerance])
            out_faces = torch.cat(kept).contiguous()
            if not out_faces.numel():
                raise RuntimeError("CuMesh: inner-shell removal left no exterior surface.")
            used, inverse = torch.unique(out_faces.long(), return_inverse=True)
            out_vertices = out_vertices[used].contiguous()
            out_faces = inverse.reshape(-1, 3).int().contiguous()
        if project_back > 0:
            for chunk in out_vertices.split(131072):
                _, face_id, uvw = bvh.unsigned_distance(chunk, return_uvw=True)
                projected = (vertices[faces[face_id.long()].long()] * uvw.unsqueeze(-1)).sum(dim=1)
                chunk.lerp_(projected, project_back)
        return out_vertices, out_faces

    def reconstruct(vertices, faces, resolution, band=1, verbose=False, remove_inner_faces=False):
        lower, upper = vertices.amin(dim=0), vertices.amax(dim=0)
        center = (lower + upper) * 0.5
        scale = float((upper - lower).max()) * (resolution + 3 * band) / resolution
        logging.getLogger(__name__).info("Linux CuMesh: native DC triangle remeshing @ %d", resolution)
        return remesh(vertices, faces, center, scale, resolution, band=band,
                      verbose=verbose, remove_inner_faces=remove_inner_faces)

    remeshing.remesh_narrow_band_dc = remesh
    # LocalMesh's cleanup calls its wheel-only name even for triangle exports.
    # Its caller consumes triangles and subsequently decimates them. This bridge
    # supports our triangle profile, not quad export (which remains unavailable).
    if not hasattr(remeshing, "reconstruct_mesh_dc_quad"):
        remeshing.reconstruct_mesh_dc_quad = reconstruct
