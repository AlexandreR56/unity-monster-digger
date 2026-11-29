"""Generate a saved list of Meshy props sequentially in a detached WSL process."""

import argparse
from dataclasses import dataclass
import fcntl
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time

from image_to_3d import ENDPOINT, IMAGE_ENDPOINT, ROOT, api, key, write


TOOLS = Path(__file__).resolve().parent
EXPORTS = ROOT / "art-exports/meshy"
RUNS = ROOT / "Temp-agent/meshy"
CREDITS_PER_ASSET = 15
TARGET_TRIANGLES = 1200
TERMINAL_FAILURES = {"FAILED", "CANCELED"}
TEXTURE_DIRECTION = (
    "Hand-painted cartoon gothic cemetery prop, with solid materials and detailed bevels. "
    "Keep the base color free of painted black outlines, stroke lines, dark silhouette "
    "borders, and baked shadows or glow. Let the geometry and lighting define the edges."
)


@dataclass(frozen=True)
class Asset:
    name: str
    references: tuple[Path, ...]
    description: str
    triangles: int
    t_pose: bool

    @property
    def endpoint(self):
        return ENDPOINT if len(self.references) > 1 else IMAGE_ENDPOINT

    @property
    def folder(self):
        return EXPORTS / self.name

    def state(self):
        path = self.folder / "manifest.json"
        return json.loads(path.read_text(encoding="utf-8")) if path.is_file() else {}

    def complete(self, state):
        if state.get("status") != "SUCCEEDED" or not state.get("downloaded_at"):
            return False
        base_colors = list(self.folder.glob("texture-*-base_color.*"))
        return bool(base_colors) and all(
            path.is_file() and path.stat().st_size > 0
            for path in (*base_colors, self.folder / "character-source.fbx", self.folder / "character-source.glb")
        )

    def prepare(self):
        self.folder.mkdir(parents=True, exist_ok=True)
        write(self.folder / "request.json", {
            "reference_images": [path.relative_to(ROOT).as_posix() for path in self.references],
            **({"should_remesh": True, "ai_model": "meshy-6-lite"} if self.endpoint == ENDPOINT else
               {"model_type": "smart-topology", "ai_model": "meshy-t2.5"}),
            **({"pose_mode": "t-pose"} if self.t_pose else {}),
            "topology": "triangle",
            "target_polycount": self.triangles,
            "should_texture": True,
            "enable_pbr": False,
            "texture_resolution": "2k",
            "texture_prompt": f"{self.description} {TEXTURE_DIRECTION}",
            "target_formats": ["fbx", "glb"],
        })
        write(self.folder / "manifest.json", {
            "endpoint": self.endpoint,
            "design_approved": True,
            "submission_authorized": True,
            "announced_credits": CREDITS_PER_ASSET,
        })


def load_plan(path):
    plan = json.loads(path.read_text(encoding="utf-8"))
    source_root = (ROOT / plan["reference_root"]).resolve()
    assets = []
    names = set()
    for item in plan["assets"]:
        name = item["id"]
        if not re.fullmatch(r"[a-z0-9]+(?:-[a-z0-9]+)*", name) or name in names:
            raise ValueError(f"Identifiant d’asset invalide ou répété : {name}")
        names.add(name)
        views = item["references"] if "references" in item else [item["reference"]]
        if not isinstance(views, list) or not 1 <= len(views) <= 4 or len(set(views)) != len(views):
            raise ValueError(f"Nombre de vues incorrect ou vues répétées : {name}")
        references = tuple((source_root / view).resolve() for view in views)
        for reference in references:
            if not source_root.is_relative_to(ROOT) or not reference.is_relative_to(source_root):
                raise ValueError(f"Référence hors projet : {name}")
            if reference.suffix.lower() != ".png" or not 0 < reference.stat().st_size <= 20 * 1024 * 1024:
                raise ValueError(f"Référence PNG invalide ou absente : {name}")
            with reference.open("rb") as image:
                if image.read(8) != b"\x89PNG\r\n\x1a\n":
                    raise ValueError(f"Référence PNG illisible : {name}")
        description = item["description"].strip()
        if not description or len(description) + 1 + len(TEXTURE_DIRECTION) > 800:
            raise ValueError(f"Description manquante ou trop longue : {name}")
        triangles = item.get("target_triangles", TARGET_TRIANGLES)
        t_pose = item.get("t_pose", False)
        if type(triangles) is not int or not 100 <= triangles <= 300000 or type(t_pose) is not bool or (t_pose and len(views) == 1):
            raise ValueError(f"Profil Meshy invalide : {name}")
        assets.append(Asset(name, references, description, triangles, t_pose))
    if not assets:
        raise ValueError("La liste Meshy est vide.")
    return assets


def pending_credits(assets):
    return CREDITS_PER_ASSET * sum(
        not (state.get("task_id") or state.get("submission_started"))
        for state in (asset.state() for asset in assets)
    )


def report(assets):
    for index, asset in enumerate(assets, 1):
        state = asset.state()
        if asset.complete(state):
            label = "téléchargé"
        elif state.get("task_id"):
            label = state.get("status", "en cours")
        elif state.get("submission_started"):
            label = "soumission incertaine"
        else:
            label = f"{CREDITS_PER_ASSET} crédits"
        print(f"{index:02d}. {asset.name} — {label}")
    print(f"{len(assets)} modèles dans la liste, {pending_credits(assets)} crédits estimés pour les nouvelles tâches.")


def invoke(action, asset):
    result = subprocess.run(
        [sys.executable, str(TOOLS / "image_to_3d.py"), action, str(asset.folder)],
        cwd=ROOT, text=True, encoding="utf-8", capture_output=True,
        env=dict(os.environ, PYTHONUTF8="1"),
    )
    if result.stdout:
        print(result.stdout.rstrip(), flush=True)
    if result.returncode:
        raise RuntimeError(result.stderr.strip() or f"{action} a échoué pour {asset.name}.")


def read_or_download(action, asset):
    for attempt in range(3):
        try:
            invoke(action, asset)
            return
        except RuntimeError:
            if attempt == 2:
                raise
            time.sleep(10)


def validate_submissions(assets, approved_credits):
    for asset in assets:
        state = asset.state()
        if state.get("submission_started") and not state.get("task_id"):
            raise RuntimeError(f"Soumission incertaine pour {asset.name}. Vérifier la tâche Meshy avant de reprendre.")
        if state.get("task_id") and (
            state.get("endpoint") != asset.endpoint or state.get("announced_credits") != CREDITS_PER_ASSET
        ):
            raise RuntimeError(f"La tâche existante de {asset.name} ne correspond pas à ce lot.")
    credits = pending_credits(assets)
    if credits > approved_credits:
        raise RuntimeError(f"Le lot demande {credits} crédits pour un maximum autorisé de {approved_credits}.")
    return credits


def monitor(asset):
    deadline = time.monotonic() + 45 * 60
    while True:
        read_or_download("status", asset)
        state = asset.state()
        if (state.get("consumed_credits") or 0) > CREDITS_PER_ASSET:
            raise RuntimeError(f"Coût Meshy supérieur à l’estimation pour {asset.name}.")
        if state["status"] == "SUCCEEDED":
            read_or_download("download", asset)
            if not asset.complete(asset.state()):
                raise RuntimeError(f"FBX, GLB ou albédo manquant pour {asset.name}.")
            return True
        if state["status"] in TERMINAL_FAILURES:
            print(f"{asset.name} — {state['status']}", flush=True)
            return False
        if time.monotonic() >= deadline:
            raise RuntimeError(f"Attente interrompue pour {asset.name}. Relancer le lot reprend la tâche enregistrée.")
        time.sleep(20)


def run(assets, approved_credits):
    validate_submissions(assets, approved_credits)
    failures = []
    # Finish any saved task before paying for a new one.
    for asset in sorted(assets, key=lambda item: not item.state().get("task_id")):
        state = asset.state()
        if asset.complete(state):
            continue
        print(f"\nMeshy — {asset.name}", flush=True)
        if state.get("status") in TERMINAL_FAILURES:
            failures.append(asset.name)
            continue
        if not state.get("task_id"):
            asset.prepare()
            invoke("submit", asset)
        if not monitor(asset):
            failures.append(asset.name)
    report(assets)
    if failures:
        raise RuntimeError(f"Tâches à examiner : {', '.join(failures)}.")


def start(plan, assets, approved_credits):
    validate_submissions(assets, approved_credits)
    if all(asset.complete(asset.state()) for asset in assets):
        print("Tous les modèles sont déjà téléchargés.")
        return
    RUNS.mkdir(parents=True, exist_ok=True)
    with (RUNS / "batch.lock").open("a") as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise RuntimeError("Un lot Meshy est déjà en cours sur ce projet.") from None
        credits = validate_submissions(assets, approved_credits)
        if credits and api("/openapi/v1/balance", key())["balance"] < credits:
            raise RuntimeError(f"Solde Meshy insuffisant pour les {credits} crédits estimés.")
        log_path = RUNS / f"{plan.stem}.log"
        with log_path.open("a", encoding="utf-8") as log:
            worker = subprocess.Popen(
                [sys.executable, "-u", str(Path(__file__).resolve()), "_worker",
                 "--plan", str(plan), "--approve-credits", str(approved_credits),
                 "--lock-fd", str(lock.fileno())],
                stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                cwd=ROOT, start_new_session=True, pass_fds=(lock.fileno(),),
            )
    print(f"Lot Meshy lancé en arrière-plan (PID {worker.pid}).")
    print(f"Journal : {log_path.relative_to(ROOT)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("estimate", "status", "start", "_worker"))
    parser.add_argument("--plan", type=Path, default=TOOLS / "cemetery-props.json")
    parser.add_argument("--approve-credits", type=int)
    parser.add_argument("--lock-fd", type=int, help=argparse.SUPPRESS)
    args = parser.parse_args()
    plan = args.plan.resolve()
    assets = load_plan(plan)
    if args.action in {"estimate", "status"}:
        report(assets)
        return
    if args.approve_credits is None or args.approve_credits < 0:
        parser.error("start exige --approve-credits avec le budget autorisé.")
    if args.action == "start":
        start(plan, assets, args.approve_credits)
    else:
        if args.lock_fd is None:
            parser.error("Utiliser start pour lancer le processus.")
        with os.fdopen(args.lock_fd, "a"):
            run(assets, args.approve_credits)


if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, OSError, ValueError, KeyError) as error:
        raise SystemExit(str(error)) from None
