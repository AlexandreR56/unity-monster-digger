#!/usr/bin/env python3
"""Independent local image CLI using a pinned CUDA build of stable-diffusion.cpp."""
import argparse
from datetime import datetime, timezone
import fcntl
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time

APP = Path(__file__).resolve().parent
ROOT = Path(os.environ.get("LOCAL_IMAGE_ROOT", APP.parent)).resolve()
CONFIG = json.loads((APP / "models.json").read_text())
ENGINE = ROOT / "build/bin/sd-cli"
GPU_LOCK = Path(os.environ.get("LOCAL_ART_GPU_LOCK", Path.home() / ".local/share/local-art/gpu.lock"))


def write(path, value):
    temp = path.with_suffix(path.suffix + ".tmp")
    temp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temp.replace(path)


def digest(path):
    sha = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            sha.update(chunk)
    return sha.hexdigest()


def fetch():
    os.environ.setdefault("HF_HOME", str(ROOT / "models/huggingface"))
    os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")
    from huggingface_hub import hf_hub_download

    (ROOT / "models").mkdir(parents=True, exist_ok=True)
    provenance = {}
    for key, spec in CONFIG["assets"].items():
        path = Path(hf_hub_download(spec["repo"], spec["file"], revision=spec["revision"]))
        target = ROOT / "models" / Path(spec["file"]).name
        if not target.exists():
            target.symlink_to(path)
        provenance[key] = {**spec, "path": str(target), "sha256": digest(target)}
        print(key + " téléchargé", flush=True)
    write(ROOT / "models/sources.json", provenance)


def generate(args):
    profile = CONFIG["profiles"][args.model]
    prompt = args.prompt_file.expanduser().resolve().read_text().strip()
    if not prompt:
        raise ValueError("Le prompt est vide.")
    refs = [path.expanduser().resolve() for path in args.reference]
    if refs and not profile["reference_images"]:
        raise ValueError("Ce profil produit des images depuis du texte ; utiliser flux2-base pour l’édition avec référence.")
    if any(not path.is_file() for path in refs):
        raise FileNotFoundError("Une référence image est introuvable.")
    if not ENGINE.is_file():
        raise RuntimeError("Le moteur CUDA n’est pas encore installé.")
    if args.width % 64 or args.height % 64 or not 256 <= args.width <= 1536 or not 256 <= args.height <= 1536:
        raise ValueError("Dimensions : multiples de 64, entre 256 et 1536 pixels.")
    weights = {}
    for role in ("diffusion", "encoder", "vae"):
        spec = CONFIG["assets"][profile[role]]
        path = ROOT / "models" / Path(spec["file"]).name
        if not path.is_file():
            raise FileNotFoundError("Poids absents : " + str(path))
        weights[role] = path
    output = args.output.expanduser().resolve()
    GPU_LOCK.parent.mkdir(parents=True, exist_ok=True)
    with GPU_LOCK.open("w") as gpu:
        fcntl.flock(gpu, fcntl.LOCK_EX)
        output.mkdir(parents=True, exist_ok=False)
        (output / "prompt.txt").write_text(prompt + "\n")
        for index, ref in enumerate(refs, 1):
            shutil.copy2(ref, output / f"reference-{index}{ref.suffix.lower()}")
        command = [str(ENGINE), "--diffusion-model", str(weights["diffusion"]),
                   "--llm", str(weights["encoder"]), "--vae", str(weights["vae"]),
                   "-p", prompt, "--steps", str(profile["steps"]), "--cfg-scale", str(profile["cfg"]),
                   "--sampling-method", profile["sampler"], "--seed", str(args.seed),
                   "-W", str(args.width), "-H", str(args.height), "--auto-fit", "on", "--max-vram", "-1",
                   "--mmap", "--flash-attn", "off,diffusion=on", "--threads", "6", "-o", str(output / "image.png")]
        for ref in refs:
            command += ["-r", str(ref)]
        manifest = {"kind": "image", "status": "generating", "created_utc": datetime.now(timezone.utc).isoformat(),
                    "model": args.model, "profile": profile, "engine_commit": CONFIG["engine_commit"],
                    "seed": args.seed, "width": args.width, "height": args.height,
                    "prompt": prompt, "references": [str(ref) for ref in refs],
                    "model_sources": {role: CONFIG["assets"][profile[role]] for role in weights},
                    "candidates": [], "approved_by_user": False}
        write(output / "manifest.json", manifest)
        atelier = Path.home() / ".local/bin/local-art"
        if atelier.is_file():
            subprocess.run([str(atelier), "register", str(output)], stdin=subprocess.DEVNULL,
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        started = time.monotonic()
        try:
            with (output / "engine.log").open("wb") as log:
                result = subprocess.run(command, stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
            if result.returncode or not (output / "image.png").is_file():
                raise RuntimeError(f"Le moteur a échoué (code {result.returncode}). Lire {output / 'engine.log'}")
            manifest["candidates"] = [{"image": "image.png", "sha256": digest(output / "image.png")}]
            manifest["status"] = "generated_awaiting_review"
            print("Image produite : " + str(output / "image.png"))
        except BaseException as error:
            manifest["status"] = "interrupted" if isinstance(error, KeyboardInterrupt) else "failed"
            manifest["error_type"] = type(error).__name__
            raise
        finally:
            manifest["seconds"] = round(time.monotonic() - started, 2)
            write(output / "manifest.json", manifest)


def main():
    parser = argparse.ArgumentParser(description="Images locales sur GPU, sans abonnement.")
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("fetch", help="Télécharger les révisions figées des modèles.")
    sub.add_parser("models", help="Afficher les deux profils installés.")
    job = sub.add_parser("generate", help="Générer une image et conserver sa provenance.")
    job.add_argument("--prompt-file", type=Path, required=True)
    job.add_argument("--reference", type=Path, action="append", default=[])
    job.add_argument("--model", choices=CONFIG["profiles"], default="flux2-base")
    job.add_argument("--output", type=Path, required=True)
    job.add_argument("--seed", type=int, default=56)
    job.add_argument("--width", type=int, default=1024)
    job.add_argument("--height", type=int, default=1024)
    args = parser.parse_args()
    if args.command == "fetch":
        fetch()
    elif args.command == "models":
        print(json.dumps(CONFIG["profiles"], ensure_ascii=False, indent=2))
    else:
        generate(args)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
    except Exception as error:
        print(f"local-image : {type(error).__name__}: {error}", file=sys.stderr)
        sys.exit(1)
