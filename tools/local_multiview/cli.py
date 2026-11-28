#!/usr/bin/env python3
"""Four separate views to a mobile mesh, through LocalMesh Engine / Pixal3D."""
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

APP = Path(__file__).resolve().parent
ROOT = Path(os.environ.get("LOCAL_MULTIVIEW_ROOT", APP.parent)).resolve()
GPU_LOCK = Path(os.environ.get("LOCAL_ART_GPU_LOCK", Path.home() / ".local/share/local-art/gpu.lock"))


def write(path, value):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temporary.replace(path)


def generate(args):
    state_path = ROOT / "models-state.json"
    state = json.loads(state_path.read_text()) if state_path.is_file() else {}
    installation = ROOT / "install.json"
    if not installation.is_file() or json.loads(installation.read_text()).get("status") != "installed":
        raise RuntimeError("Installation du moteur incomplète ; consulter l’atelier.")
    if state.get("status") != "ready":
        raise RuntimeError(state.get("detail", "Poids absents ; lancer local-multiview fetch."))
    output = args.output.expanduser().resolve()
    inputs = {name: getattr(args, name).expanduser().resolve() for name in ("front", "left", "right", "back")}
    if any(not path.is_file() for path in inputs.values()):
        raise FileNotFoundError("Les quatre vues doivent être disponibles.")
    output.mkdir(parents=True, exist_ok=False)
    source = {}
    for name, path in inputs.items():
        target = output / ("reference-" + name + path.suffix.lower())
        shutil.copy2(path, target)
        source[name] = {"path": str(target), "sha256": hashlib.sha256(target.read_bytes()).hexdigest()}
    manifest = {"kind": "mesh", "model": "LocalMesh · Pixal3D multivue", "profile_name": "hypercasual",
                "created_utc": datetime.now(timezone.utc).isoformat(), "status": "queued", "seed": args.seed,
                "tier": args.tier, "target_triangles": args.triangles, "texture_size": 1024,
                "references": source, "engine": json.loads((APP / "versions.json").read_text()),
                "model_sources": state["sources"], "candidates": [], "approved_by_user": False,
                "front_axis": "-Y"}
    write(output / "manifest.json", manifest)
    request = {"views": {name: value["path"] for name, value in source.items()}, "output": str(output),
               "seed": args.seed, "tier": args.tier, "triangles": args.triangles}
    write(output / "request.json", request)
    GPU_LOCK.parent.mkdir(parents=True, exist_ok=True)
    try:
        with GPU_LOCK.open("w") as lock:
            fcntl.flock(lock, fcntl.LOCK_EX)
            manifest["status"] = "generating"
            write(output / "manifest.json", manifest)
            with (output / "engine.log").open("wb") as log:
                result = subprocess.run([sys.executable, str(APP / "engine.py"), str(output / "request.json")],
                                        stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
            if result.returncode:
                with (output / "engine.log").open("rb") as log:
                    log.seek(max(0, log.seek(0, 2) - 16384))
                    lines = log.read().decode("utf-8", errors="replace").splitlines()
                detail = next((line.strip() for line in reversed(lines)
                               if "Error:" in line or "Exception:" in line), "Lire engine.log.")
                raise RuntimeError("Le moteur multivue a échoué : " + detail[:600])
            receipt = json.loads((output / "result.json").read_text())
            mesh = Path(receipt["glb"])
            if not mesh.is_file() or not mesh.is_relative_to(output):
                raise RuntimeError("Le moteur n’a pas produit de GLB dans le dossier demandé.")
            manifest["candidates"] = [{"mesh": str(mesh.relative_to(output)), "seed": receipt["seed"],
                                       "triangles": receipt["faces"], "vertices": receipt.get("vertices"),
                                       "mesh_sha256": hashlib.sha256(mesh.read_bytes()).hexdigest()}]
            manifest["engine_result"] = receipt
            manifest["status"] = "generated_awaiting_review"
            write(output / "manifest.json", manifest)
        # The generator process has exited and released its GPU context before rendering.
        atelier = Path.home() / ".local/bin/local-art"
        if atelier.is_file():
            preview = subprocess.run([str(atelier), "preview", str(output)])
            if preview.returncode:
                manifest["preview_error"] = "Captures incomplètes ; consulter preview.log. Le GLB reste disponible."
                write(output / "manifest.json", manifest)
                print(manifest["preview_error"], file=sys.stderr)
        print(str(mesh), flush=True)
    except BaseException as error:
        if not manifest["candidates"]:
            manifest["status"] = "interrupted" if isinstance(error, KeyboardInterrupt) else "failed"
            manifest["error_type"] = type(error).__name__
            manifest["error_message"] = str(error)
        else:
            manifest["preview_error"] = str(error)
        write(output / "manifest.json", manifest)
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("fetch", help="Reprendre les téléchargements, notamment après accord DINOv3.")
    commands.add_parser("status", help="Afficher installation et poids, sans charger le GPU.")
    references = commands.add_parser("references", help="Créer quatre vues avec les caméras MV-Adapter.")
    references.add_argument("--image", type=Path, required=True)
    references.add_argument("--prompt-file", type=Path, required=True)
    references.add_argument("--output", type=Path, required=True)
    references.add_argument("--seed", type=int, default=56)
    job = commands.add_parser("generate")
    for view in ("front", "left", "right", "back"):
        job.add_argument("--" + view, type=Path, required=True)
    job.add_argument("--output", type=Path, required=True)
    job.add_argument("--seed", type=int, default=56)
    job.add_argument("--tier", choices=("standard", "high"), default="high")
    job.add_argument("--triangles", type=int, choices=(5000, 10000, 20000), default=5000)
    args = parser.parse_args()
    if args.command == "fetch":
        subprocess.run([sys.executable, str(APP / "fetch.py")], check=True)
        views_python = ROOT / "views-env/bin/python"
        if views_python.is_file() and (APP / "views.py").is_file():
            subprocess.run([str(views_python), str(APP / "views.py"), "fetch"], check=True)
    elif args.command == "references":
        python = ROOT / "views-env/bin/python"
        if not python.is_file():
            raise RuntimeError("Installer les vues avec tools/local_multiview/install_views.sh.")
        subprocess.run([str(python), str(APP / "views.py"), "generate", "--image", str(args.image),
                        "--prompt-file", str(args.prompt_file), "--output", str(args.output),
                        "--seed", str(args.seed)], check=True)
    elif args.command == "status":
        print(json.dumps({name: json.loads((ROOT / file).read_text()) if (ROOT / file).is_file() else {}
                          for name, file in (("installation", "install.json"), ("models", "models-state.json"),
                                             ("views", "views-state.json"))}, ensure_ascii=False))
    else:
        generate(args)


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(f"local-multiview : {type(error).__name__}: {error}", file=sys.stderr)
        sys.exit(1)
