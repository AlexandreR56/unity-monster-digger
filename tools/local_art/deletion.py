"""Delete owned generated results; never grant deletion through read access alone."""
from contextlib import contextmanager
import fcntl
import hashlib
import json
from pathlib import Path
import shutil
from uuid import uuid4

ACTIVE = {"queued", "running", "preparing", "generating", "rendering"}


def read(path, default=None):
    return json.loads(path.read_text()) if path.is_file() else default


@contextmanager
def lock(root):
    with (root / "artifacts.lock").open("w") as stream:
        fcntl.flock(stream, fcntl.LOCK_EX)
        yield


def allowed_roots(root):
    return [Path(path).resolve() for path in read(root / "settings.json").get("delete_roots", [])]


def owned_path(root, value):
    raw = Path(value).absolute()
    path = raw.resolve()
    if raw != path or any(part in ("Assets", "concepts") for part in path.parts):
        raise ValueError("Cette source est protégée ; seuls les résultats générés peuvent être supprimés.")
    if not any(path != parent and path.is_relative_to(parent) for parent in allowed_roots(root)):
        raise ValueError("Ce dossier est en lecture seule dans l’atelier.")
    return path


def can_delete(root, manifest):
    try:
        owned_path(root, manifest.parent)
        return True
    except ValueError:
        return False


def projects(root):
    parent = Path(read(root / "settings.json")["studio_root"]).resolve()
    for path in parent.glob("*/project.json"):
        if path.parent.name.startswith(".deleted-") or path.resolve() != path.absolute():
            continue
        yield path, read(path)


def related(task, paths):
    values = [task.get("output"), task.get("image"), task.get("prompt_file"), task.get("project")]
    values += list(task.get("references", [])) + list(task.get("views", {}).values())
    for value in filter(None, values):
        candidate = Path(value).resolve()
        if any(candidate.is_relative_to(path) or path.is_relative_to(candidate) for path in paths):
            return True
    return False


def plan(root, request):
    with lock(root):
        value = build_plan(root, request)
    return {key: value[key] for key in ("token", "name", "count", "derived", "whole_project")}


def build_plan(root, request):
    project_path = project = selected = None
    manifest = None
    if request.get("manifest"):
        raw = Path(request["manifest"]).absolute()
        manifest = owned_path(root, raw)
        if manifest != raw or manifest.name != "manifest.json" or not manifest.is_file():
            raise ValueError("Résultat introuvable.")
        for candidate_path, candidate in projects(root):
            selected = next((asset for asset in candidate["assets"]
                             if manifest.is_relative_to(Path(asset["folder"]).resolve())), None)
            if selected:
                project_path, project = candidate_path, candidate
                break
            if manifest.is_relative_to(candidate_path.parent):
                raise ValueError("Ce fichier n’est pas rattaché à une variante de la fiche.")
    else:
        key = str(request.get("project", ""))
        project_path, project = next(((path, value) for path, value in projects(root)
                                      if value["id"] == key), (None, None))
        if project is None:
            raise ValueError("Fiche introuvable.")
        if request.get("asset"):
            selected = next((asset for asset in project["assets"] if asset["id"] == request["asset"]), None)
            if selected is None:
                raise ValueError("Variante introuvable.")
    whole_project = project is not None and selected is None
    removed = set()
    if project is not None:
        removed = {selected["id"]} if selected else {asset["id"] for asset in project["assets"]}
        while True:
            expanded = removed | {asset["id"] for asset in project["assets"] if asset.get("source") in removed}
            if expanded == removed:
                break
            removed = expanded
        assets = [asset for asset in project["assets"] if asset["id"] in removed]
        for asset in assets:
            folder = owned_path(root, asset["folder"])
            if folder != project_path.parent / asset["id"]:
                raise ValueError("Dossier de variante incohérent ; suppression refusée.")
            if read(folder / "status.json", {}).get("status") in ACTIVE:
                raise ValueError("Une variante concernée est en cours. Attendre sa fin avant de supprimer.")
        pipeline = read(project_path.parent / "pipeline/status.json", {})
        pipeline_request = read(project_path.parent / "pipeline/request.json", {})
        used = set(pipeline.get("assets", {}).values()) | {pipeline_request.get("initial_asset")}
        if pipeline.get("status") in ACTIVE and (whole_project or removed & used):
            raise ValueError("Cette création est utilisée par la chaîne en cours. Attendre sa fin.")
        paths = [owned_path(root, project_path.parent)] if whole_project else [Path(asset["folder"]) for asset in assets]
        name = project["name"] if whole_project else project["name"] + " · " + {"image": "image", "mesh": "modèle 3D", "rig": "rig"}.get(selected["stage"], "variante")
        fingerprint = project_path.read_text()
        count = len(assets)
    else:
        data = read(manifest)
        if data.get("kind", "mesh") not in ("image", "mesh"):
            raise ValueError("Ce fichier n’est pas un résultat généré supprimable.")
        if data.get("status") in ACTIVE:
            raise ValueError("La génération est en cours. Attendre sa fin avant de supprimer.")
        paths = [owned_path(root, manifest.parent)]
        name, fingerprint, count = manifest.parent.name, manifest.read_text(), 1
    for folder in paths:
        for preview in folder.rglob("preview.json"):
            if read(preview, {}).get("status") in ACTIVE:
                raise ValueError("Un aperçu concerné est en cours de rendu. Attendre sa fin.")
    for job_path in (root / "jobs").glob("*/job.json"):
        job = read(job_path)
        if job.get("status") in ACTIVE and any(task.get("status") in ACTIVE and task.get("kind") != "fetch_models"
                                                and related(task, paths) for task in job.get("tasks", [])):
            raise ValueError("Des fichiers concernés sont utilisés par une tâche en cours. Attendre sa fin.")
    token = hashlib.sha256(json.dumps([str(path) for path in paths], sort_keys=True).encode() + fingerprint.encode()).hexdigest()
    return {"token": token, "name": name, "count": count, "derived": max(0, count - 1) if selected else 0,
            "whole_project": whole_project, "paths": paths, "project_path": project_path,
            "project": project, "removed": removed}


def remove(root, request):
    with lock(root):
        value = build_plan(root, request)
        if request.get("token") != value["token"]:
            raise ValueError("Les résultats ont changé depuis la confirmation. Recommencer la suppression.")
        staged = []
        project_path, project = value["project_path"], value["project"]
        try:
            for path in value["paths"]:
                if not path.exists():
                    continue
                temporary = path.with_name(".deleted-" + uuid4().hex)
                path.rename(temporary)
                staged.append((path, temporary))
            if project is not None and not value["whole_project"]:
                updated = {**project, "assets": [asset for asset in project["assets"] if asset["id"] not in value["removed"]],
                           "selected": {stage: key for stage, key in project["selected"].items() if key not in value["removed"]}}
                temporary = project_path.with_suffix(".json.tmp")
                temporary.write_text(json.dumps(updated, ensure_ascii=False, indent=2) + "\n")
                temporary.replace(project_path)
        except BaseException:
            for path, temporary in reversed(staged):
                temporary.rename(path)
            raise
        warnings = []
        for _, temporary in staged:
            try:
                shutil.rmtree(temporary)
            except OSError:
                warnings.append("Résultat retiré, mais certains fichiers restent à effacer dans " + str(temporary))
        if project is not None and not value["whole_project"]:
            pipeline = read(project_path.parent / "pipeline/status.json", {})
            if value["removed"] & set(pipeline.get("assets", {}).values()):
                shutil.rmtree(project_path.parent / "pipeline", ignore_errors=True)
                for name in ("FINI.txt", "ERREUR.txt"):
                    (project_path.parent / name).unlink(missing_ok=True)
        for job_path in (root / "jobs").glob("*/job.json"):
            job = read(job_path)
            tasks = job.get("tasks", [])
            if job.get("status") not in ACTIVE and tasks and all(task.get("output") and
                    any(Path(task["output"]).resolve().is_relative_to(path) for path in value["paths"]) for task in tasks):
                shutil.rmtree(job_path.parent, ignore_errors=True)
        return {"deleted": value["count"], "project_deleted": project["id"] if value["whole_project"] else None,
                "warnings": warnings}
