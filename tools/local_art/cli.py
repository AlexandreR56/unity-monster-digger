#!/usr/bin/env python3
"""Local art orchestration and browser studio; all work stays on this PC."""
import argparse
from datetime import datetime, timezone
import fcntl
import hashlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import sys
import time
from urllib.parse import parse_qs, quote, urlparse
from uuid import uuid4
import studio
import pipeline
import deletion

APP = Path(__file__).resolve().parent
ROOT = Path(os.environ.get("LOCAL_ART_ROOT", APP.parent)).resolve()
SETTINGS = ROOT / "settings.json"
GPU_LOCK = ROOT / "gpu.lock"


def write(path, value):
    temp = path.with_suffix(path.suffix + ".tmp")
    temp.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temp.replace(path)


def load(path):
    return json.loads(path.read_text())


def roots():
    return [Path(value).resolve() for value in load(SETTINGS)["output_roots"]]


def register(path):
    with (ROOT / "settings.lock").open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        settings = load(SETTINGS)
        value = str(path.expanduser().resolve())
        if value not in settings["output_roots"]:
            settings["output_roots"].append(value)
            write(SETTINGS, settings)


def manifests(folder):
    return sorted(path for path in folder.rglob("manifest.json") if "runtime-model" not in path.parts
                  and not any(part.startswith(".deleted-") for part in path.parts)) if folder.is_dir() else []


def media(path):
    return "/files?path=" + quote(str(path.resolve()), safe="") + "&v=" + str(path.stat().st_mtime_ns)


def snapshot():
    records = []
    seen = set()
    for folder in roots():
        for path in manifests(folder):
            if path in seen:
                continue
            seen.add(path)
            try:
                value = load(path)
                kind = value.get("kind", "mesh")
                images, models, preview_status = [], [], None
                for candidate in value.get("candidates", []):
                    if kind == "image":
                        image = path.parent / candidate["image"]
                        if image.is_file():
                            images.append({"label": "Image", "url": media(image)})
                    else:
                        mesh = path.parent / candidate["mesh"]
                        models.append({"url": media(mesh), "triangles": candidate.get("triangles")})
                        preview = mesh.parent / "previews"
                        preview_info = load(preview / "preview.json") if (preview / "preview.json").is_file() else {}
                        preview_status = preview_info.get("status")
                        views = [("quarter", "Trois-quarts"), ("front", "Face"), ("side", "Profil"), ("back", "Dos")]
                        if preview_info.get("renderer") == 1:
                            views = [("back", "Face"), ("side", "Profil"), ("front", "Dos"), ("quarter", "Trois-quarts arrière")]
                        for name, label in views:
                            image = preview / (name + ".png")
                            if image.is_file():
                                images.append({"label": label, "url": media(image)})
                references = sorted(ref for ref in path.parent.glob("reference*.*") if ref.suffix.lower() in (".png", ".jpg", ".jpeg", ".webp"))
                if references:
                    images.append({"label": "Référence", "url": media(references[0])})
                logs = [media(log) for log in path.parent.glob("*.log")]
                records.append({"id": str(path), "name": path.parent.name, "kind": kind,
                                "status": value.get("status", "unknown"), "created": value.get("created_utc", ""),
                                "model": value.get("model", "SPAR3D" if kind == "mesh" else "Image locale"),
                                "seed": value.get("seed", (value.get("candidates") or [{}])[0].get("seed")),
                                "images": images, "models": models, "logs": logs, "path": str(path.parent),
                                "manifest": media(path), "error": value.get("error_type"), "preview_status": preview_status})
                records[-1]["can_delete"] = deletion.can_delete(ROOT, path)
            except (OSError, ValueError, KeyError):
                continue
    jobs = []
    for path in sorted((ROOT / "jobs").glob("*/job.json"), reverse=True):
        try:
            job = load(path)
            jobs.append({"id": job["id"], "status": job["status"], "done": sum(task["status"] == "done" for task in job["tasks"]),
                         "total": len(job["tasks"]), "detail": job.get("detail", "")})
        except (OSError, ValueError, KeyError):
            continue
    return {"records": sorted(records, key=lambda item: item["created"], reverse=True), "jobs": jobs}


class Handler(BaseHTTPRequestHandler):
    def json_response(self, status, value):
        body = json.dumps(value, ensure_ascii=False).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        route = urlparse(self.path)
        if route.path not in ("/api/studio", "/api/upload"):
            self.send_error(404)
            return
        # A local web page cannot submit commands from another website.
        host = self.headers.get("Host", "")
        allowed = {f"localhost:{self.server.server_port}", f"127.0.0.1:{self.server.server_port}"}
        origin = self.headers.get("Origin")
        if host not in allowed or (origin and origin != "http://" + host) or self.headers.get("X-Local-Art") != "1":
            self.send_error(403)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if route.path == "/api/upload":
                if not 0 < length <= studio.MAX_REFERENCE_BYTES:
                    self.json_response(400, {"error": "Chaque image doit peser au maximum 20 Mo."})
                    return
                query = parse_qs(route.query)
                result = studio.upload_reference(ROOT, query.get("project", [""])[0],
                                                 query.get("name", ["reference"])[0], self.rfile.read(length))
                self.json_response(200, result)
                return
            if not 0 < length <= 65536 or self.headers.get("Content-Type", "").split(";")[0] != "application/json":
                raise ValueError("Requête JSON attendue, 64 Ko maximum.")
            request = json.loads(self.rfile.read(length))
            if not isinstance(request, dict):
                raise ValueError("Requête incorrecte.")
            self.json_response(200, studio.dispatch(ROOT, request, enqueue))
        except (ValueError, KeyError, TypeError) as error:
            self.json_response(400, {"error": str(error)})
        except Exception as error:
            self.json_response(500, {"error": type(error).__name__ + ": " + str(error)})

    def do_GET(self):
        request = urlparse(self.path)
        if request.path == "/api/studio":
            self.json_response(200, studio.snapshot(ROOT, media))
            return
        if request.path == "/api/status":
            body = json.dumps(snapshot(), ensure_ascii=False).encode()
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Cache-Control", "no-store")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        if request.path == "/":
            path = APP / "web/index.html"
            content_type = "text/html; charset=utf-8"
        elif request.path in ("/studio", "/studio.js", "/studio.css"):
            path = APP / "web" / ("studio.html" if request.path == "/studio" else request.path[1:])
            content_type = {"/studio": "text/html; charset=utf-8", "/studio.js": "text/javascript; charset=utf-8",
                            "/studio.css": "text/css; charset=utf-8"}[request.path]
        elif request.path == "/files":
            path = Path(parse_qs(request.query).get("path", [""])[0]).resolve()
            if not any(path.is_relative_to(root) for root in roots()) or path.suffix.lower() not in (".png", ".jpg", ".jpeg", ".webp", ".glb", ".blend", ".json", ".txt", ".log"):
                self.send_error(403)
                return
            content_type = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp",
                            ".glb": "model/gltf-binary", ".blend": "application/octet-stream", ".json": "application/json"}.get(path.suffix.lower(), "text/plain; charset=utf-8")
        else:
            self.send_error(404)
            return
        if not path.is_file():
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(path.stat().st_size))
        if request.path == "/files":
            self.send_header("Cache-Control", "private, max-age=3600")
        self.end_headers()
        try:
            with path.open("rb") as stream:
                shutil.copyfileobj(stream, self.wfile)
        except (BrokenPipeError, ConnectionResetError):
            pass


def native(path):
    return subprocess.check_output(["wslpath", "-w", str(path)], text=True).strip()


def preview(folder):
    folder = folder.expanduser().resolve()
    register(folder)
    items, targets = [], []
    for manifest in manifests(folder):
        data = load(manifest)
        if data.get("kind", "mesh") != "mesh":
            continue
        for candidate in data.get("candidates", []):
            mesh = manifest.parent / candidate["mesh"]
            target = mesh.parent / "previews"
            previous = load(target / "preview.json") if (target / "preview.json").is_file() else {}
            sha = candidate.get("mesh_sha256") or hashlib.sha256(mesh.read_bytes()).hexdigest()
            front_axis = data.get("front_axis", "+Y")
            if previous.get("status") == "done" and previous.get("source_sha256") == sha and previous.get("renderer") == 2 and previous.get("front_axis") == front_axis:
                continue
            items.append({"mesh": native(mesh), "output": native(target), "sha256": sha, "front_axis": front_axis})
            targets.append(target)
    if not items:
        return
    blender = Path(os.environ.get("BLENDER_EXECUTABLE", "/mnt/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"))
    if not blender.is_file():
        raise FileNotFoundError("Blender introuvable ; définir BLENDER_EXECUTABLE.")
    config = folder / "preview-plan.local.json"
    write(config, {"items": items})
    GPU_LOCK.parent.mkdir(parents=True, exist_ok=True)
    with GPU_LOCK.open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        with (folder / "preview.log").open("ab") as log:
            result = subprocess.run([str(blender), "--background", "--disable-autoexec", "--python-exit-code", "1",
                                     "--python", native(APP / "render_meshes.py"), "--", native(config)],
                                    stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
        if result.returncode:
            raise RuntimeError("Le rendu Blender a échoué ; consulter preview.log.")
        failed = [target for target in targets if not (target / "preview.json").is_file()
                  or load(target / "preview.json").get("status") != "done"]
        if failed:
            raise RuntimeError(f"{len(failed)} aperçu(s) incomplet(s) ; consulter les fichiers previews/preview.json.")


def launch(arguments, log):
    with log.open("ab") as stream:
        return subprocess.Popen([sys.executable, str(APP / "cli.py"), *arguments], stdin=subprocess.DEVNULL,
                                stdout=stream, stderr=subprocess.STDOUT, start_new_session=True, close_fds=True)


def run_plan(path, background):
    with deletion.lock(ROOT):
        result = queue_plan(path, background)
    if not background:
        work(result)
    else:
        return result


def queue_plan(path, background):
    plan = load(path.expanduser().resolve())
    identifier = datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S-%f")
    folder = ROOT / "jobs" / identifier
    folder.mkdir(parents=True)
    tasks = []
    for task in plan["tasks"]:
        if task["kind"] not in ("image", "mesh", "preview", "studio", "fetch_models"):
            raise ValueError("Type de tâche inconnu.")
        task = {**task, "status": "queued", "output": str(Path(task["output"]).expanduser().resolve())}
        register(Path(task["output"]))
        tasks.append(task)
    write(folder / "job.json", {"id": identifier, "status": "queued", "tasks": tasks})
    if background:
        process = launch(["_worker", str(folder)], folder / "worker.log")
        return {"job": identifier, "pid": process.pid, "tasks": len(tasks)}
    else:
        return folder


def enqueue(plan):
    folder = ROOT / "requests"
    folder.mkdir(exist_ok=True)
    path = folder / (uuid4().hex + "-plan.json")
    write(path, plan)
    return run_plan(path, True)


def work(folder):
    with (ROOT / "queue.lock").open("w") as queue:
        fcntl.flock(queue, fcntl.LOCK_EX)
        path = folder / "job.json"
        job = load(path)
        job["status"] = "running"
        write(path, job)
        for index, task in enumerate(job["tasks"], 1):
            task["status"] = "running"
            job["detail"] = task["kind"] + " · " + Path(task["output"]).name
            write(path, job)
            command = []
            try:
                if task["kind"] == "studio":
                    studio.execute(task, APP, ROOT, GPU_LOCK, native)
                elif task["kind"] == "fetch_models":
                    executable = Path.home() / ".local/bin/local-3d"
                    with (folder / f"{index:02}.log").open("wb") as log:
                        subprocess.run([str(executable), "fetch"], stdin=subprocess.DEVNULL, stdout=log,
                                       stderr=subprocess.STDOUT, check=True)
                elif task["kind"] == "preview":
                    preview(Path(task["output"]))
                else:
                    executable = Path.home() / ".local/bin" / ("local-image" if task["kind"] == "image" else "local-3d")
                    command = [str(executable), "generate", "--output", task["output"], "--seed", str(task.get("seed", 56))]
                    if task["kind"] == "image":
                        command += ["--model", task.get("model", "flux2-base"), "--prompt-file", task["prompt_file"]]
                        for reference in task.get("references", []):
                            command += ["--reference", reference]
                    else:
                        command += [task["image"], "--profile", task.get("profile", "hypercasual"),
                                    "--memory", "low", "--variants", "1"]
                    with (folder / f"{index:02}.log").open("wb") as log:
                        result = subprocess.run(command, stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT)
                    if result.returncode:
                        raise RuntimeError("Le processus a échoué, code " + str(result.returncode))
                task["status"] = "done"
            except Exception as error:
                task["status"] = "failed"
                task["error"] = str(error)
            write(path, job)
        job["status"] = "done" if all(task["status"] == "done" for task in job["tasks"]) else "finished_with_errors"
        job["detail"] = "Lot terminé" if job["status"] == "done" else "Lot terminé avec des erreurs"
        write(path, job)


def serve(port, background):
    if background:
        current = service()
        if current and current["port"] == port:
            print("Atelier local : http://localhost:" + str(port))
            return
        ready = ROOT / "ready.json"
        ready.unlink(missing_ok=True)
        process = launch(["serve", "--port", str(port)], ROOT / "server.log")
        for _ in range(30):
            if ready.is_file():
                print("Atelier local : http://localhost:" + str(port))
                return
            if process.poll() is not None:
                raise RuntimeError("Le serveur n’a pas démarré ; consulter server.log.")
            time.sleep(.1)
        raise RuntimeError("Démarrage non confirmé ; consulter server.log.")
    server = ThreadingHTTPServer(("127.0.0.1", port), Handler)
    write(ROOT / "ready.json", {"pid": os.getpid(), "port": port})
    print("Atelier local : http://localhost:" + str(port), flush=True)
    server.serve_forever()


def service():
    path = ROOT / "ready.json"
    if not path.is_file():
        return None
    try:
        value = load(path)
        command = Path(f'/proc/{int(value["pid"])}/cmdline').read_bytes()
        return value if str(APP / "cli.py").encode() in command and b"serve\x00" in command else None
    except (OSError, ValueError, KeyError):
        return None


def main():
    ROOT.mkdir(parents=True, exist_ok=True)
    parser = argparse.ArgumentParser(description="Atelier local : suivi web, aperçus et lots en arrière-plan.")
    sub = parser.add_subparsers(dest="command", required=True)
    web = sub.add_parser("serve")
    web.add_argument("--port", type=int, default=8765)
    web.add_argument("--background", action="store_true")
    sub.add_parser("status")
    sub.add_parser("studio-status", help="Fiches, sélections et état moteur ; même contenu que l’interface.")
    sub.add_parser("stop", help="Arrêter le serveur web de cet atelier.")
    create = sub.add_parser("create", help="Créer une fiche de créature dans l’atelier.")
    create.add_argument("--name", required=True)
    create.add_argument("--prompt-file", type=Path)
    action = sub.add_parser("action", help="Même opération que l’interface, décrite dans un JSON.")
    action.add_argument("request", type=Path)
    attach = sub.add_parser("attach", help="Ajouter une référence au prompt, comme le glisser-déposer.")
    attach.add_argument("project")
    attach.add_argument("images", type=Path, nargs="+")
    chain = sub.add_parser("pipeline", help="Enchaîner explicitement image, mesh, rig et aperçu.")
    identity = chain.add_mutually_exclusive_group(required=True)
    identity.add_argument("--project")
    identity.add_argument("--name")
    chain.add_argument("--prompt-file", type=Path)
    chain.add_argument("--reference", type=Path, action="append", default=[])
    chain.add_argument("--image", help="Reprendre l’image déjà lancée, sans la régénérer.")
    chain.add_argument("--from-asset", help="Reprendre depuis une image ou un maillage déjà produits.")
    chain.add_argument("--profile", choices=("biped", "floating", "quadruped", "arachnid", "arachnid-biped", "winged", "body"), required=True)
    chain.add_argument("--seed", type=int, default=56)
    chain.add_argument("--until", choices=("mesh", "rig"), default="rig", help="Dernière étape à produire.")
    chain.add_argument("--background", action="store_true")
    chain_worker = sub.add_parser("_pipeline", help=argparse.SUPPRESS)
    chain_worker.add_argument("request", type=Path)
    root = sub.add_parser("register")
    root.add_argument("folder", type=Path)
    image = sub.add_parser("preview")
    image.add_argument("folder", type=Path)
    image.add_argument("--background", action="store_true")
    batch = sub.add_parser("run")
    batch.add_argument("plan", type=Path)
    batch.add_argument("--background", action="store_true")
    worker = sub.add_parser("_worker", help=argparse.SUPPRESS)
    worker.add_argument("folder", type=Path)
    args = parser.parse_args()
    if args.command == "serve":
        serve(args.port, args.background)
    elif args.command == "stop":
        current = service()
        if current:
            os.kill(current["pid"], signal.SIGTERM)
            (ROOT / "ready.json").unlink(missing_ok=True)
        print("Serveur arrêté.")
    elif args.command == "register":
        register(args.folder)
    elif args.command == "studio-status":
        print(json.dumps(studio.snapshot(ROOT, media), ensure_ascii=False, indent=2))
    elif args.command == "create":
        request = {"action": "create", "name": args.name, "request_id": uuid4().hex,
                   "prompt": args.prompt_file.read_text() if args.prompt_file else ""}
        print(json.dumps(studio.dispatch(ROOT, request, enqueue), ensure_ascii=False))
    elif args.command == "action":
        request = load(args.request)
        request.setdefault("request_id", uuid4().hex)
        print(json.dumps(studio.dispatch(ROOT, request, enqueue), ensure_ascii=False))
    elif args.command == "attach":
        for image in args.images:
            image = image.expanduser().resolve()
            if image.stat().st_size > studio.MAX_REFERENCE_BYTES:
                raise ValueError("Chaque image doit peser au maximum 20 Mo.")
            print(json.dumps(studio.upload_reference(ROOT, args.project, image.name, image.read_bytes()), ensure_ascii=False))
    elif args.command == "pipeline":
        print(json.dumps(pipeline.start(ROOT, args, launch), ensure_ascii=False))
    elif args.command == "_pipeline":
        pipeline.work(ROOT, args.request)
    elif args.command == "preview":
        if args.background:
            run_plan_value = ROOT / "preview-request.json"
            write(run_plan_value, {"tasks": [{"kind": "preview", "output": str(args.folder.resolve())}]})
            print(json.dumps(run_plan(run_plan_value, True), ensure_ascii=False))
        else:
            preview(args.folder)
    elif args.command == "run":
        result = run_plan(args.plan, args.background)
        if result:
            print(json.dumps(result, ensure_ascii=False))
    elif args.command == "_worker":
        work(args.folder)
    else:
        print(json.dumps(snapshot(), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        sys.exit(130)
    except Exception as error:
        print(f"local-art : {type(error).__name__}: {error}", file=sys.stderr)
        sys.exit(1)
