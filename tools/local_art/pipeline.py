"""Explicit local A-to-Z production. No artistic approval or Unity import is implied."""
from datetime import datetime, timezone
import json
from pathlib import Path
import subprocess
import time
from uuid import uuid4

import studio
import deletion


def command(arguments):
    executable = Path.home() / ".local/bin/local-art"
    result = subprocess.run([str(executable), *map(str, arguments)], capture_output=True, text=True)
    if result.returncode:
        raise RuntimeError(result.stderr.strip()[-2000:] or "La commande locale a échoué.")
    return json.loads(result.stdout.strip())


def start(root, args, launch):
    if args.project:
        project = args.project
    else:
        if not args.prompt_file:
            raise ValueError("Fournir --prompt-file pour une nouvelle créature.")
        project = command(["create", "--name", args.name, "--prompt-file", args.prompt_file])["project"]
    path = studio.project_path(root, project)
    folder = path.parent / "pipeline"
    folder.mkdir(exist_ok=True)
    previous = studio.read(folder / "status.json", {})
    if previous.get("status") in ("queued", "running"):
        raise ValueError("Une chaîne A→Z est déjà active sur cette fiche.")
    for reference in args.reference:
        command(["attach", project, reference])
    with deletion.lock(root):
        if args.image and args.from_asset:
            raise ValueError("Choisir --image ou --from-asset.")
        initial = args.from_asset or args.image
        if initial:
            asset = studio.entry(studio.read(path), initial)
            if asset["stage"] not in ("image", "mesh"):
                raise ValueError("Reprendre depuis une image ou un maillage.")
            if args.image and asset["stage"] != "image":
                raise ValueError("--image attend une image ; utiliser --from-asset pour les autres étapes.")
        total = 2 if args.until == "mesh" else 3
        for marker in ("FINI.txt", "ERREUR.txt"):
            (path.parent / marker).unlink(missing_ok=True)
        request = {"project": project, "profile": args.profile, "seed": args.seed, "initial_asset": initial,
                   "mesh_profile": "hypercasual", "pose_mode": "t_pose",
                   "until": args.until,
                   "automatic_selection_authorized": True, "artistic_approval": False, "unity_import": False}
        studio.write(folder / "request.json", request)
        studio.write(folder / "status.json", {"status": "queued", "step": 0, "total": total, "detail": "Chaîne locale en file"})
        if args.background:
            process = launch(["_pipeline", str(folder / "request.json")], folder / "process.log")
            return {"project": project, "pid": process.pid, "url": "http://localhost:8765/studio?project=" + project}
    work(root, folder / "request.json")
    return {"project": project}


def work(root, request_path):
    request = studio.read(request_path)
    project_path = studio.project_path(root, request["project"])
    folder = request_path.parent
    stages = ("image", "mesh") if request.get("until") == "mesh" else ("image", "mesh", "rig")
    state = {"status": "running", "step": 0, "total": len(stages), "assets": {},
             "started_utc": datetime.now(timezone.utc).isoformat(), "artistic_approval": False}

    def action(value, name):
        path = folder / (name + ".json")
        studio.write(path, {"project": request["project"], "request_id": uuid4().hex, **value})
        return command(["action", path])

    def wait_for(asset_id, job_id=None):
        asset = studio.entry(studio.read(project_path), asset_id)
        deadline = time.monotonic() + 4 * 60 * 60
        while time.monotonic() < deadline:
            status = studio.read(Path(asset["folder"]) / "status.json", {})
            if status.get("status") == "done":
                return
            if status.get("status") in ("failed", "interrupted"):
                raise RuntimeError(status.get("error", "La génération s’est arrêtée."))
            if job_id:
                job = studio.read(root / "jobs" / job_id / "job.json", {})
                if job.get("status") == "finished_with_errors":
                    raise RuntimeError("La tâche locale a échoué ; consulter les journaux de cette étape.")
            time.sleep(2)
        raise RuntimeError("Délai dépassé pour cette étape ; les sorties existantes sont conservées.")

    try:
        source = None
        initial = request.get("initial_asset") or request.get("initial_image")
        first_step = 1
        if initial:
            ancestor = studio.entry(studio.read(project_path), initial)
            first_step = stages.index(ancestor["stage"]) + 1
            while ancestor:
                state["assets"][ancestor["stage"]] = ancestor["id"]
                ancestor = studio.entry(studio.read(project_path), ancestor["source"]) if ancestor.get("source") else None
        for index, stage in enumerate(stages, 1):
            if index < first_step:
                continue
            state.update(step=index, detail={"image": "Image de base", "mesh": "Maillage SPAR3D", "rig": "Rig et aperçu animé"}[stage])
            studio.write(folder / "status.json", state)
            if index == first_step and initial:
                asset_id = initial
                job_id = None
            else:
                result = action({"action": stage, "source": source, "seed": request["seed"],
                                 "pose_mode": request["pose_mode"], "mesh_profile": request["mesh_profile"],
                                 "profile": request["profile"]}, f"{index:02}-{stage}")
                asset_id, job_id = result["asset"], result["job"]
            state["assets"][stage] = asset_id
            studio.write(folder / "status.json", state)
            wait_for(asset_id, job_id)
            action({"action": "select", "asset": asset_id}, f"{index:02}-select")
            source = asset_id
        state.update(status="done", detail="Production terminée · à examiner", finished_utc=datetime.now(timezone.utc).isoformat())
        detail = "Image, GLB SPAR3D et captures produits" + (", rig et aperçu animé" if "rig" in stages else "")
        (project_path.parent / "FINI.txt").write_text(detail + ". À examiner par l’utilisateur.\n")
    except Exception as error:
        state.update(status="failed", error=str(error), detail="Chaîne arrêtée · consulter les journaux")
        (project_path.parent / "ERREUR.txt").write_text(str(error) + "\n")
        raise
    finally:
        studio.write(folder / "status.json", state)
