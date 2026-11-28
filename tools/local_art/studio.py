"""Shared browser/CLI creation workflow. Jobs own outputs; people own selections."""
from datetime import datetime, timezone
import fcntl
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
from uuid import uuid4
import deletion

MAX_REFERENCE_BYTES = 20 * 1024 * 1024
MAX_REFERENCES = 4
POSE_POLICY_VERSION = 2
LEGACY_POSE_PROMPT = ("Single full-body game creature, neutral rigging pose, bilateral symmetry. "
                      "Arms clearly away from the torso with open armpits, attached at shoulders. "
                      "T-pose for humanoids; open neutral stance appropriate to animal anatomy otherwise. "
                      "Legs, hands, wings and appendages separated by visible gaps in the front view. "
                      "Preserve physically correct occlusions in side and back views. "
                      "Clean stylized 3D shapes, satin material, plain light background, no ground shadow, "
                      "no text, no labels, no panel layout, nothing cropped.")
POSE_MODES = {
    "t_pose": ("STRICT T-POSE. For every existing arm, abduct the shoulder exactly 90 degrees: "
               "upper arms, straight elbows, forearms and wrists lie on one HORIZONTAL line at shoulder height. "
               "Both arms extend sideways, perpendicular to the upright torso, forming a capital T. "
               "Hands stay level with the shoulders, palms face down, fingers gently separated. "
               "No lowered arms, no bent elbows, no relaxed standing pose, no A-pose. "
               "Keep original limb lengths and anatomy. If the species has no arms, keep its anatomy "
               "and use a symmetric open resting stance; never invent human arms or extra limbs."),
    "a_pose": ("OPEN A-POSE. Existing arms extend sideways at 45 degrees below horizontal, "
               "elbows straight, wrists away from the hips and armpits completely open. "
               "Keep original anatomy; do not invent arms for a species without arms."),
    "anatomical": ("SYMMETRIC NEUTRAL ANATOMICAL POSE. Keep the exact original limb count. "
                   "Spread legs and appendages in a stable neutral stance. Extend wings symmetrically. "
                   "Open clear gaps between limbs and body in the front view. Do not impose a human skeleton.")
}
POSE_PROMPT = ("Preserve the species' natural body alignment. For bipeds, torso upright, head level, "
               "pelvis level, spine neutral and legs straight in a symmetric "
               "hip-width stance, feet flat and parallel; no walking, crouching, hip shift or action pose. "
               "All existing limbs stay attached at their joints, never fused to the sides of the torso. "
               "One complete character, every tip visible, generous equal margins, fixed full-body scale. "
               "Plain uniform light-grey background, soft even studio light, no ground shadow, "
               "no text, labels, layout panels, particles or extra accessories.")


def pose_instructions(asset):
    mode = asset.get("pose_mode", "t_pose")
    return POSE_MODES[mode] + "\n" + POSE_PROMPT


def initial_prompt(asset):
    return ("Create ONE full-body stylized game creature as a 3D rigging reference.\n"
            "APPEARANCE BRIEF: use the description below for species, shape, material and colours. "
            "Any pose or camera directions inside this brief are superseded by the production instructions after it.\n"
            + asset["prompt"] + "\nEND APPEARANCE BRIEF.\n"
            "Any attached images are appearance references only: retain identity and colours, "
            "but replace their pose and camera as specified below.\n"
            "PRODUCTION POSE:\n" + pose_instructions(asset)
            + "\nAdditional anatomical details: " + asset.get("pose_prompt", "")
            + "\nCAMERA: exact FRONT view, camera looking squarely at the chest, no three-quarter rotation, "
            "no head tilt, centred bilateral symmetry. Long lens with minimal perspective. "
            "The selected production pose and camera take priority over conflicting directions above.")


def read(path, default=None):
    return json.loads(path.read_text()) if path.is_file() else default


def write(path, value):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temporary.replace(path)


def project_root(root):
    return Path(read(root / "settings.json")["studio_root"]).resolve()


def identifier():
    return datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S-") + uuid4().hex[:8]


def project_path(root, key):
    if not re.fullmatch(r"[a-zA-Z0-9_-]{1,100}", str(key)):
        raise ValueError("Créature inconnue.")
    path = project_root(root) / key / "project.json"
    if not path.is_file():
        raise ValueError("Créature introuvable.")
    return path


def entry(project, key, stage=None):
    result = next((asset for asset in project["assets"] if asset["id"] == key), None)
    if not result or (stage and result["stage"] != stage):
        raise ValueError("Choisir un résultat de l’étape correspondante.")
    return result


def completed(asset):
    return read(Path(asset["folder"]) / "status.json", {}).get("status") == "done"


def upload_reference(root, key, filename, content):
    if not content or len(content) > MAX_REFERENCE_BYTES:
        raise ValueError("Chaque image doit peser au maximum 20 Mo.")
    is_image = content.startswith(b"\x89PNG\r\n\x1a\n") or content.startswith(b"\xff\xd8\xff") or \
        (content[:4] == b"RIFF" and content[8:12] == b"WEBP")
    if not is_image:
        raise ValueError("Formats acceptés : PNG, JPEG et WebP.")
    path = project_path(root, key)
    settings = read(root / "settings.json")
    python = Path(settings["image_python"])
    if not python.is_file():
        raise ValueError("Le traitement des images nécessite l’environnement local-3d installé.")
    folder = path.parent / "uploads"
    folder.mkdir(exist_ok=True)
    upload_id = uuid4().hex
    target = folder / (upload_id + ".png")
    # Decode in a separate CPU process, away from the web server and the GPU.
    try:
        result = subprocess.run([str(python), str(Path(__file__).parent / "prepare_reference.py"), str(target)],
                                input=content, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=45)
    except subprocess.TimeoutExpired:
        target.unlink(missing_ok=True)
        raise ValueError("Le décodage de cette image a dépassé le délai autorisé.") from None
    if result.returncode or not target.is_file():
        target.unlink(missing_ok=True)
        raise ValueError("Image illisible ou trop grande (maximum 25 millions de pixels).")
    with (root / "studio.lock").open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        project = read(path)
        uploads = project.setdefault("uploads", [])
        active = project.setdefault("image_references", [])
        sha = hashlib.sha256(target.read_bytes()).hexdigest()
        previous = next((upload for upload in uploads if upload["sha256"] == sha), None)
        if previous:
            target.unlink()
            upload_id = previous["id"]
        if upload_id not in active and len(active) >= MAX_REFERENCES:
            target.unlink(missing_ok=True)
            raise ValueError("Quatre références maximum : retirer une image avant d’en ajouter une autre.")
        if not previous:
            uploads.append({"id": upload_id, "name": filename.replace("\\", "/").split("/")[-1][:200],
                            "file": str(target), "sha256": sha})
        if upload_id not in active:
            active.append(upload_id)
        write(path, project)
    return {"project": key, "reference": upload_id}


def engine_status():
    root = Path.home() / ".local/share/local-3d"
    installed = (root / "env/bin/python").is_file() and (Path.home() / ".local/bin/local-3d").is_file()
    auxiliary = read(root / "models/auxiliary-sources.json", {})
    dino = auxiliary.get("dino_snapshot")
    ready = all(path.is_file() for path in (root / "models/spar3d/model.safetensors",
                                           root / "models/clip/ViT-L-14-336px.pt",
                                           root / "models/.transparent-background/ckpt_base.pth")) \
        and bool(dino) and (Path(dino) / "model.safetensors").is_file()
    return {"name": "SPAR3D", "installation": {"status": "installed" if installed else "missing",
            "detail": "SPAR3D installé" if installed else "Installer local-3d"},
            "models": {"status": "ready" if ready else "missing",
                       "detail": "Poids disponibles localement" if ready else "Poids à télécharger"},
            "ready": installed and ready}


def snapshot(root, media):
    projects = []
    for path in sorted(project_root(root).glob("*/project.json"), reverse=True):
        if path.parent.name.startswith(".deleted-"):
            continue
        try:
            project = read(path)
            if project is None:
                continue
            assets = []
            for asset in project["assets"]:
                folder = Path(asset["folder"])
                state = read(folder / "status.json", {"status": "queued"})
                result = {**asset, **state, "images": [], "downloads": [], "frames": []}
                result["conditioning_images"] = [{"label": f"Entrée {index}", "url": media(Path(reference))}
                                                 for index, reference in enumerate(asset.get("image_references", []), 1)
                                                 if Path(reference).is_file()]
                image_files = [("Image", folder / "output/image.png")] if asset["stage"] == "image" else []
                if asset["stage"] == "mesh":
                    manifest = read(folder / "output/manifest.json", {})
                    for candidate in manifest.get("candidates", []):
                        mesh = folder / "output" / candidate["mesh"]
                        if mesh.is_file():
                            result["downloads"].append({"name": "Maillage GLB", "url": media(mesh)})
                            result["triangles"] = candidate.get("triangles")
                            for name in ("quarter", "front", "side", "back"):
                                image_files.append((name, mesh.parent / "previews" / (name + ".png")))
                if asset["stage"] == "rig":
                    for name, file in (("GLB animé", "rigged.glb"), ("Source Blender", "rigged.blend")):
                        if (folder / "output" / file).is_file():
                            result["downloads"].append({"name": name, "url": media(folder / "output" / file)})
                    result["frames"] = [media(frame) for frame in sorted((folder / "output/animation").glob("*.png"))]
                    if result["frames"]:
                        image_files.append(("Déformation", folder / "output/animation/001.png"))
                result["images"] = [{"label": label, "url": media(image)} for label, image in image_files if image.is_file()]
                result["logs"] = [media(log) for log in folder.rglob("*.log")]
                assets.append(result)
            active = project.get("image_references", [])
            uploads = {upload["id"]: upload for upload in project.get("uploads", [])}
            reference_images = [{"id": key, "name": uploads[key]["name"], "url": media(Path(uploads[key]["file"]))}
                                for key in active if key in uploads and Path(uploads[key]["file"]).is_file()]
            chain = read(path.parent / "pipeline/status.json", {})
            projects.append({**project, "assets": assets, "reference_images": reference_images, "pipeline": chain})
        except (ValueError, KeyError, OSError):
            continue
    return {"projects": projects, "engine": engine_status(), "pose_prompt": "", "pose_policy_version": POSE_POLICY_VERSION,
            "legacy_pose_prompt": LEGACY_POSE_PROMPT,
            "rig_profiles": ["biped", "floating", "quadruped", "arachnid", "arachnid-biped", "winged", "body"]}


def dispatch(root, request, enqueue):
    # One mutation lock also makes duplicate browser submissions idempotent.
    request_id = request.get("request_id", "")
    if not re.fullmatch(r"[a-zA-Z0-9_-]{8,100}", request_id):
        raise ValueError("Identifiant de requête manquant.")
    cache = root / "requests"
    cache.mkdir(exist_ok=True)
    receipt = cache / (request_id + ".json")
    with (root / "studio.lock").open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        if receipt.is_file():
            return read(receipt)
        response = _dispatch(root, request, enqueue)
        write(receipt, response)
        return response


def _dispatch(root, request, enqueue):
    action = request.get("action")
    if action == "delete_preview":
        return deletion.plan(root, request)
    if action == "delete":
        return deletion.remove(root, request)
    if action == "fetch_models":
        return enqueue({"tasks": [{"kind": "fetch_models", "output": str(project_root(root))}]})
    if action == "create":
        name = str(request.get("name", "")).strip()[:100]
        if not name:
            raise ValueError("Donner un nom à la créature.")
        key = identifier()
        folder = project_root(root) / key
        folder.mkdir(parents=True)
        project = {"id": key, "name": name, "prompt": str(request.get("prompt", ""))[:16000],
                   "created": datetime.now(timezone.utc).isoformat(), "assets": [], "selected": {}}
        write(folder / "project.json", project)
        return {"project": key}
    path = project_path(root, request.get("project"))
    project = read(path)
    if action == "remove_reference":
        reference = request.get("reference")
        project["image_references"] = [key for key in project.get("image_references", []) if key != reference]
        # Originals remain immutable: already queued variants may still need them.
        write(path, project)
        return {"project": project["id"]}
    if action == "save_prompt":
        project["prompt"] = str(request.get("prompt", ""))[:16000]
        write(path, project)
        return {"project": project["id"]}
    if action == "select":
        selected = entry(project, request.get("asset"))
        if not completed(selected):
            raise ValueError("Attendre la fin du résultat avant de le choisir.")
        # Restore the exact lineage, not whichever newer upstream variant is selected.
        chain = {}
        while selected:
            chain[selected["stage"]] = selected["id"]
            selected = entry(project, selected["source"]) if selected.get("source") else None
        project["selected"] = chain
        write(path, project)
        return {"project": project["id"]}
    if action == "import_image":
        source = Path(str(request.get("image", ""))).resolve()
        allowed = [Path(value).resolve() for value in read(root / "settings.json")["output_roots"]]
        if not source.is_file() or not any(source.is_relative_to(parent) for parent in allowed) or source.suffix.lower() not in (".png", ".jpg", ".jpeg", ".webp"):
            raise ValueError("L’image doit appartenir à la bibliothèque de cet atelier.")
        asset_id = identifier()
        folder = path.parent / asset_id
        (folder / "output").mkdir(parents=True)
        # Preserve the actual source encoding; the engine decodes by content.
        shutil.copy2(source, folder / "output/image.png")
        asset = {"id": asset_id, "stage": "image", "folder": str(folder), "prompt": "Image importée", "origin": str(source)}
        project["assets"].append(asset)
        project["selected"] = {"image": asset_id}
        write(folder / "status.json", {"status": "done"})
        write(path, project)
        return {"project": project["id"]}
    if action not in ("image", "mesh", "rig"):
        raise ValueError("Action inconnue.")
    seed = int(request.get("seed", 56))
    if not 0 <= seed <= 2147483647:
        raise ValueError("Seed comprise entre 0 et 2147483647.")
    source = None
    if action != "image":
        previous = {"mesh": "image", "rig": "mesh"}[action]
        source = entry(project, request.get("source", project["selected"].get(previous)), previous)
        if not completed(source):
            raise ValueError("Choisir un résultat terminé à l’étape précédente.")
    if action == "mesh" and not engine_status()["ready"]:
        raise ValueError("Le moteur ou les poids ne sont pas encore prêts. Voir l’état du moteur.")
    if action == "image":
        image_cli = Path.home() / ".local/bin/local-image"
        if not image_cli.is_file():
            raise ValueError("Le moteur FLUX.2 n’est pas installé.")
    prompt = str(request.get("prompt", project.get("prompt", ""))).strip()[:16000]
    if action == "image" and not prompt:
        raise ValueError("Écrire un prompt avant de générer.")
    mesh_profile = request.get("mesh_profile", "hypercasual")
    if mesh_profile not in ("hypercasual", "source"):
        raise ValueError("Profil SPAR3D inconnu.")
    profile = request.get("profile", "biped")
    if profile not in ("biped", "floating", "quadruped", "arachnid", "arachnid-biped", "winged", "body"):
        raise ValueError("Profil anatomique inconnu.")
    pose_mode = request.get("pose_mode", project.get("pose_mode", "t_pose"))
    if pose_mode not in POSE_MODES:
        raise ValueError("Pose de production inconnue.")
    pose_notes = str(request.get("pose_prompt", ""))[:8000]
    if pose_notes == LEGACY_POSE_PROMPT:
        pose_notes = ""
    references = []
    if action == "image":
        keys = request.get("reference_images", project.get("image_references", []))
        if not isinstance(keys, list) or len(keys) > MAX_REFERENCES or any(not isinstance(key, str) for key in keys):
            raise ValueError("Quatre références maximum.")
        uploads = {upload["id"]: upload for upload in project.get("uploads", [])}
        for key in dict.fromkeys(keys):
            if key not in uploads or not Path(uploads[key]["file"]).is_file():
                raise ValueError("Une référence image est introuvable ; la déposer à nouveau.")
            references.append(uploads[key]["file"])
    asset_id = identifier()
    folder = path.parent / asset_id
    folder.mkdir()
    asset = {"id": asset_id, "stage": action, "source": source["id"] if source else None,
             "folder": str(folder), "prompt": prompt, "seed": seed, "mesh_profile": mesh_profile,
             "profile": profile, "pose_prompt": pose_notes,
             "image_references": references, "pose_mode": pose_mode, "pose_policy_version": POSE_POLICY_VERSION}
    project["assets"].append(asset)
    if action == "image":
        project["prompt"] = prompt
        project["pose_mode"] = pose_mode
    write(folder / "status.json", {"status": "queued"})
    write(path, project)
    task = {"kind": "studio", "project": str(path), "asset": asset_id, "output": str(folder)}
    try:
        job = enqueue({"tasks": [task]})
    except Exception as error:
        write(folder / "status.json", {"status": "failed", "error": str(error)})
        raise
    return {"project": project["id"], "asset": asset_id, **job}


def execute(task, app, root, gpu_lock, native):
    project = read(Path(task["project"]))
    asset = entry(project, task["asset"])
    folder = Path(asset["folder"])
    stage = asset["stage"]
    state = {"status": "running", "detail": "Préparation"}
    write(folder / "status.json", state)
    source = entry(project, asset["source"]) if asset.get("source") else None

    def run(command):
        with (folder / "process.log").open("ab") as log:
            process = subprocess.run([str(arg) for arg in command], stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT)
        if process.returncode:
            failed_manifest = read(folder / "output/manifest.json", {})
            raise RuntimeError(failed_manifest.get("error_message") or
                               "La génération a échoué ; consulter les journaux de cette variante.")

    try:
        if stage == "image":
            image_cli = Path.home() / ".local/bin/local-image"
            prompt = folder / "prompt.txt"
            (folder / "design-prompt.txt").write_text(asset["prompt"])
            prompt.write_text(initial_prompt(asset))
            command = [image_cli, "generate", "--model", "flux2-base", "--prompt-file", prompt,
                       "--output", folder / "output", "--seed", asset["seed"]]
            for reference in asset.get("image_references", []):
                command += ["--reference", reference]
            run(command)
        elif stage == "mesh":
            state["detail"] = "SPAR3D · reconstruction depuis l’image choisie"
            write(folder / "status.json", state)
            run([Path.home() / ".local/bin/local-3d", "generate", Path(source["folder"]) / "output/image.png",
                 "--output", folder / "output", "--seed", asset["seed"], "--profile", asset["mesh_profile"],
                 "--memory", "low", "--variants", "1"])
        elif stage == "rig":
            manifest = read(Path(source["folder"]) / "output/manifest.json")
            mesh = Path(source["folder"]) / "output" / manifest["candidates"][0]["mesh"]
            output = folder / "output"
            output.mkdir()
            settings = read(root / "settings.json")
            config = {"source": native(mesh), "output": native(output), "profile": asset["profile"],
                      "front_axis": manifest.get("front_axis", "+Y")}
            write(folder / "rig-request.json", config)
            with gpu_lock.open("w") as lock:
                fcntl.flock(lock, fcntl.LOCK_EX)
                run([settings["blender"], "--background", "--disable-autoexec", "--python-exit-code", "1",
                     "--python", native(Path(settings["rig_script"])), "--", native(folder / "rig-request.json")])
        manifest = read(folder / "output/manifest.json", {})
        detail = manifest.get("preview_error") or "À examiner"
        write(folder / "status.json", {"status": "done", "detail": detail})
    except BaseException as error:
        write(folder / "status.json", {"status": "failed", "error": str(error)})
        raise
