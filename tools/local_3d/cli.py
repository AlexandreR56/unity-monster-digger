#!/usr/bin/env python3
"""Local SPAR3D image-to-mesh workflow, independent of a Unity project."""

import argparse
import fcntl
import getpass
import hashlib
import json
import os
from pathlib import Path
import random
import shutil
import subprocess
import sys
import time
import urllib.request

APP = Path(__file__).resolve().parent
ROOT = Path(os.environ.get("LOCAL_3D_ROOT", APP.parent)).resolve()
VENDOR = ROOT / "vendor/spar3d"
MODEL = ROOT / "models/spar3d"
VERSIONS = json.loads((APP / "versions.json").read_text())
PROFILES = json.loads((APP / "profiles.json").read_text())

# Keep caches and credentials out of all game repositories.
os.environ.setdefault("HF_HOME", str(ROOT / "models/huggingface"))
os.environ.setdefault("TORCH_HOME", str(ROOT / "models/torch"))
os.environ.setdefault("ALPHA_CLIP_PATH", str(ROOT / "models/clip"))
os.environ.setdefault("TRANSPARENT_BACKGROUND_FILE_PATH", str(ROOT / "models"))
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")
os.environ.setdefault("DO_NOT_TRACK", "1")
os.environ.setdefault("NO_ALBUMENTATIONS_UPDATE", "1")


def write_json(path, data):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n")
    temporary.replace(path)


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def login():
    from huggingface_hub import login as hf_login

    previous = os.umask(0o077)
    try:
        token = getpass.getpass("Token Hugging Face de lecture (saisie masquée) : ")
        hf_login(token=token, add_to_git_credential=False)
    finally:
        os.umask(previous)
    print("Compte connecté localement. Prochaine commande : local-3d fetch")


def download_auxiliary(url, destination, algorithm, expected):
    destination.parent.mkdir(parents=True, exist_ok=True)
    def checksum(path):
        digest = hashlib.new(algorithm)
        with path.open("rb") as stream:
            for chunk in iter(lambda: stream.read(1024 * 1024), b""):
                digest.update(chunk)
        return digest.hexdigest()
    if destination.is_file() and checksum(destination) == expected:
        return
    print("Téléchargement du modèle auxiliaire : " + destination.name, flush=True)
    temporary = destination.with_suffix(destination.suffix + ".part")
    with urllib.request.urlopen(url, timeout=60) as response, temporary.open("wb") as stream:
        shutil.copyfileobj(response, stream, length=1024 * 1024)
    if checksum(temporary) != expected:
        raise RuntimeError("Empreinte incorrecte : " + str(temporary))
    temporary.replace(destination)


def fetch(aux_only=False):
    with (ROOT / "download.lock").open("w") as download_lock:
        try:
            fcntl.flock(download_lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise RuntimeError("Un téléchargement local-3d est déjà en cours.") from None
        _fetch_locked(aux_only)


def _fetch_locked(aux_only=False):
    from huggingface_hub import snapshot_download

    MODEL.parent.mkdir(parents=True, exist_ok=True)
    dino = snapshot_download(
        VERSIONS["dino_repository"], revision=VERSIONS["dino_revision"],
        allow_patterns=["config.json", "model.safetensors"],
    )
    write_json(ROOT / "models/auxiliary-sources.json", {
        "dino_snapshot": str(dino), "dino_revision": VERSIONS["dino_revision"],
        "clip_url": VERSIONS["clip_url"], "background_url": VERSIONS["background_url"],
    })
    download_auxiliary(VERSIONS["clip_url"], ROOT / "models/clip/ViT-L-14-336px.pt",
                       "sha256", VERSIONS["clip_sha256"])
    download_auxiliary(VERSIONS["background_url"], ROOT / "models/.transparent-background/ckpt_base.pth",
                       "md5", VERSIONS["background_md5"])
    if aux_only:
        print("Modèles auxiliaires disponibles localement.")
        return
    downloaded = snapshot_download(
        VERSIONS["model_repository"],
        revision=VERSIONS["model_revision"],
        allow_patterns=["config.yaml", "model.safetensors", "LICENSE.md"],
    )
    if MODEL.exists() and MODEL.resolve() != Path(downloaded).resolve():
        raise RuntimeError("Le dossier du modèle existe avec une autre révision : " + str(MODEL))
    if not MODEL.exists():
        MODEL.symlink_to(downloaded, target_is_directory=True)
    write_json(ROOT / "models/model-source.json", {
        "repository": VERSIONS["model_repository"],
        "revision": VERSIONS["model_revision"],
        "snapshot": str(downloaded),
        "weights_sha256": sha256(MODEL / "model.safetensors"),
    })
    print("Poids SPAR3D disponibles : " + str(MODEL))
    print("SPAR3D et ses modèles auxiliaires sont en cache local.")


def generate(args):
    reference = args.image.expanduser().resolve()
    if not reference.is_file():
        raise FileNotFoundError("Image introuvable : " + str(reference))
    if not (MODEL / "model.safetensors").is_file():
        raise RuntimeError("Poids absents. Exécuter local-3d login puis local-3d fetch.")
    if not 1 <= args.variants <= 8 or args.seed < 0 or args.seed + args.variants > 2**32:
        raise ValueError("Choisir 1 à 8 variantes et des seeds compris entre 0 et 2^32 - 1.")

    # Prevent concurrent jobs from exhausting the shared GPU memory.
    shared_lock = Path(os.environ.get("LOCAL_ART_GPU_LOCK", Path.home() / ".local/share/local-art/gpu.lock"))
    shared_lock.parent.mkdir(parents=True, exist_ok=True)
    with shared_lock.open("w") as gpu_lock:
        fcntl.flock(gpu_lock, fcntl.LOCK_EX)
        _generate_locked(args, reference)
    # Release reconstruction memory before Blender renders on the same GPU.
    import gc

    gc.collect()
    torch = sys.modules.get("torch")
    if torch is not None:
        torch.cuda.empty_cache()
    atelier = Path.home() / ".local/bin/local-art"
    if atelier.is_file() and not args.no_preview:
        with (args.output.expanduser().resolve() / "preview-launch.log").open("wb") as log:
            result = subprocess.run([str(atelier), "preview", str(args.output.expanduser().resolve())],
                                    stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
        if result.returncode:
            manifest_path = args.output.expanduser().resolve() / "manifest.json"
            manifest = json.loads(manifest_path.read_text())
            manifest["preview_error"] = "Maillage produit ; captures incomplètes. Consulter preview-launch.log."
            write_json(manifest_path, manifest)
            print("Maillage produit ; les captures ont échoué. Consulter preview-launch.log.")


def prepare_surface(mesh, profile):
    import numpy as np

    material = mesh.visual.material
    if not profile.get("normal_map", True):
        material.normalTexture = None
    # The vendor marks both textures as JPEG; lossless storage avoids introducing
    # compression artifacts into normal data and flat cartoon colour regions.
    for texture in (material.baseColorTexture, material.normalTexture):
        if texture is not None:
            texture.format = "PNG"
    if profile.get("smooth_normals", False):
        # UV islands duplicate positions. Average across those duplicates without
        # welding vertices or destroying UVs, so seams do not become shading breaks.
        positions, groups = np.unique(mesh.vertices, axis=0, return_inverse=True)
        triangles = mesh.vertices[mesh.faces]
        face_normals = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
        averaged = np.zeros_like(positions)
        for corner in range(3):
            np.add.at(averaged, groups[mesh.faces[:, corner]], face_normals)
        averaged /= np.maximum(np.linalg.norm(averaged, axis=1, keepdims=True), 1e-12)
        mesh.vertex_normals = averaged[groups]


def _generate_locked(args, reference):
    profile = PROFILES[args.profile]
    output = args.output.expanduser().resolve()
    output.mkdir(parents=True, exist_ok=False)
    shutil.copy2(reference, output / ("reference" + reference.suffix.lower()))
    manifest = {
        "kind": "mesh", "model": "SPAR3D", "front_axis": "+Y", "seed": args.seed,
        "status": "preparing", "created_utc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime()),
        "reference": str(reference), "reference_sha256": sha256(reference),
        "versions": VERSIONS, "profile_name": args.profile, "profile": profile,
        "memory_mode": args.memory, "crop_ratio": args.crop_ratio,
        "candidates": [], "approved_by_user": False, "game_ready": False,
    }
    manifest_path = output / "manifest.json"
    write_json(manifest_path, manifest)
    try:
        os.environ["HF_HUB_OFFLINE"] = "1"
        os.environ["TRANSFORMERS_OFFLINE"] = "1"
        import numpy as np
        from PIL import Image
        import torch

        sys.path.insert(0, str(VENDOR))
        from spar3d.system import SPAR3D
        from spar3d.utils import foreground_crop, remove_background

        if not torch.cuda.is_available():
            raise RuntimeError("CUDA indisponible : aucune génération CPU de remplacement lancée.")
        manifest["gpu"] = torch.cuda.get_device_name(0)
        manifest["torch"] = torch.__version__
        manifest["cuda_runtime"] = torch.version.cuda
        image = Image.open(reference).convert("RGBA")
        # A supplied alpha mask is preserved. Only opaque inputs need segmentation.
        if image.getextrema()[3][0] == 255:
            from transparent_background import Remover

            remover = Remover(device="cpu")
            image = remove_background(image, remover)
            del remover
        image = foreground_crop(image, crop_ratio=args.crop_ratio)
        image.save(output / "input-rgba.png")

        from omegaconf import OmegaConf

        auxiliary = json.loads((ROOT / "models/auxiliary-sources.json").read_text())
        config = OmegaConf.load(MODEL / "config.yaml")
        # Local paths pin the encoder without changing the vendor's source config.
        for key in ("image_tokenizer", "pdiff_image_tokenizer"):
            if key in config and "pretrained_model_name_or_path" in config[key]:
                if config[key].pretrained_model_name_or_path != VERSIONS["dino_repository"]:
                    raise RuntimeError("Encodeur inattendu : préparer ses poids avant génération.")
            config[key].pretrained_model_name_or_path = auxiliary["dino_snapshot"]
        runtime_model = output / "runtime-model"
        runtime_model.mkdir()
        OmegaConf.save(config, runtime_model / "config.yaml")
        (runtime_model / "model.safetensors").symlink_to(MODEL / "model.safetensors")
        # All weights have been downloaded explicitly; inference uses no cloud calls.
        model = SPAR3D.from_pretrained(
            str(runtime_model), config_name="config.yaml", weight_name="model.safetensors",
            low_vram_mode=args.memory == "low",
        ).to("cuda").eval()
        manifest["status"] = "generating"
        write_json(manifest_path, manifest)
        for offset in range(args.variants):
            seed = args.seed + offset
            candidate = output / f"seed-{seed}"
            candidate.mkdir()
            random.seed(seed)
            np.random.seed(seed)
            torch.manual_seed(seed)
            torch.cuda.manual_seed_all(seed)
            torch.cuda.reset_peak_memory_stats()
            started = time.monotonic()
            with torch.inference_mode(), torch.autocast("cuda", dtype=torch.bfloat16):
                mesh, extras = model.run_image(
                    image, bake_resolution=profile["texture_resolution"],
                    remesh=profile["remesh"], vertex_count=profile["target_vertices"],
                    return_points=True,
                )
            torch.cuda.synchronize()
            if len(mesh.vertices) == 0 or len(mesh.faces) == 0:
                raise RuntimeError("Le modèle a produit un maillage vide.")
            prepare_surface(mesh, profile)
            mesh.export(candidate / "mesh.glb", include_normals=True)
            extras["point_clouds"][0].export(candidate / "points.ply")
            record = {
                "seed": seed, "mesh": str(candidate.relative_to(output) / "mesh.glb"),
                "triangles": len(mesh.faces), "vertices": len(mesh.vertices),
                "seconds": round(time.monotonic() - started, 2),
                "peak_allocated_vram_mib": round(torch.cuda.max_memory_allocated() / 1024**2),
                "mesh_sha256": sha256(candidate / "mesh.glb"),
            }
            manifest["candidates"].append(record)
            write_json(manifest_path, manifest)
            print(json.dumps(record, ensure_ascii=False), flush=True)
            del mesh, extras
        manifest["status"] = "generated_awaiting_review"
        print("Génération terminée. Examiner le GLB et le détourage dans Blender avant le rig.")
    except BaseException as error:
        manifest["status"] = "interrupted" if isinstance(error, KeyboardInterrupt) else "failed"
        manifest["error_type"] = type(error).__name__
        manifest["error_message"] = str(error)
        raise
    finally:
        write_json(manifest_path, manifest)


def main():
    parser = argparse.ArgumentParser(description="Génération 3D locale SPAR3D pour Blender/Unity.")
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("login", help="Connexion Hugging Face ; token saisi uniquement dans le terminal.")
    download = sub.add_parser("fetch", help="Télécharger les révisions figées des modèles.")
    download.add_argument("--aux-only", action="store_true", help="Préparer les modèles publics avant connexion.")
    sub.add_parser("profiles", help="Afficher les réglages de génération.")
    job = sub.add_parser("generate", help="Produire des candidats GLB sans modifier Unity.")
    job.add_argument("image", type=Path)
    job.add_argument("--output", type=Path, required=True, help="Nouveau dossier, jamais écrasé.")
    job.add_argument("--profile", choices=PROFILES, default="hypercasual")
    # Older detached jobs may still pass this flag; it never changes the texture.
    job.add_argument("--palette", help=argparse.SUPPRESS)
    job.add_argument("--seed", type=int, default=56)
    job.add_argument("--variants", type=int, default=1)
    job.add_argument("--memory", choices=["low", "normal"], default="low")
    job.add_argument("--crop-ratio", type=float, default=1.3)
    job.add_argument("--no-preview", action="store_true", help="Produire le GLB sans lancer les captures locales.")
    args = parser.parse_args()
    if args.command == "login":
        login()
    elif args.command == "fetch":
        fetch(args.aux_only)
    elif args.command == "profiles":
        print(json.dumps(PROFILES, ensure_ascii=False, indent=2))
    else:
        if not 1.05 <= args.crop_ratio <= 2.0:
            parser.error("--crop-ratio doit être compris entre 1.05 et 2.0.")
        generate(args)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
    except Exception as error:
        print(f"local-3d : {type(error).__name__}: {error}", file=sys.stderr)
        sys.exit(1)
