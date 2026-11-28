"""Download local engine assets; an unavailable Meta gate never hides public progress."""
import json
import fcntl
import os
from pathlib import Path

ROOT = Path(os.environ.get("LOCAL_MULTIVIEW_ROOT", Path.home() / ".local/share/local-multiview"))
os.environ.setdefault("HF_HOME", str(ROOT / "models/hf"))
os.environ.setdefault("HF_TOKEN_PATH", str(Path.home() / ".local/share/local-3d/models/huggingface/token"))
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")
from huggingface_hub import HfApi, snapshot_download


def write(path, value):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n")
    temporary.replace(path)


def fetch():
    ROOT.mkdir(parents=True, exist_ok=True)
    state = {"status": "downloading", "detail": "Téléchargement des poids multivues", "sources": {}}
    state_path = ROOT / "models-state.json"
    write(state_path, state)
    lock_path = ROOT / "model-revisions.json"
    defaults = Path(__file__).resolve().parent / "weights.json"
    revisions = json.loads(lock_path.read_text()) if lock_path.is_file() else json.loads(defaults.read_text())
    write(lock_path, revisions)
    sets = [("Qtn-Cls/LocalMeshEngine", ROOT / "models", None),
            ("ZhengPeng7/BiRefNet_HR", ROOT / "models/hf/birefnet", None),
            ("facebook/dinov3-vitl16-pretrain-lvd1689m", ROOT / "models/facebook/dinov3-vitl16-pretrain-lvd1689m",
             ["config.json", "preprocessor_config.json", "model.safetensors", "LICENSE*", "README.md"])]
    for repo, destination, patterns in sets:
        try:
            if repo not in revisions:
                revisions[repo] = HfApi().model_info(repo).sha
                write(lock_path, revisions)
            state["detail"] = "Téléchargement : " + repo
            write(state_path, state)
            if repo == "ZhengPeng7/BiRefNet_HR":
                actual = snapshot_download(repo, revision=revisions[repo])
            else:
                actual = snapshot_download(repo, revision=revisions[repo], local_dir=destination, allow_patterns=patterns)
            state["sources"][repo] = {"revision": revisions[repo], "path": str(actual), "status": "downloaded"}
        except Exception as error:
            # Do not log request headers or credentials. Access can be resumed later.
            response = getattr(error, "response", None)
            pending = response is not None and "awaiting a review" in response.headers.get("X-Error-Message", "")
            state["sources"][repo] = {"status": "missing", "error_type": type(error).__name__, "awaiting_review": pending}
        write(state_path, state)
    missing = [repo for repo, spec in state["sources"].items() if spec["status"] != "downloaded"]
    state["status"] = "awaiting_access" if missing == [sets[-1][0]] else "incomplete" if missing else "ready"
    gated = state["sources"].get(sets[-1][0], {})
    gate_message = "DINOv3 : demande en attente d’approbation par Meta" if gated.get("awaiting_review") else \
        "DINOv3 : accès non accordé ou droits du jeton insuffisants"
    state["detail"] = gate_message if state["status"] == "awaiting_access" else \
        "Poids manquants : " + ", ".join(missing) if missing else "Poids téléchargés"
    write(state_path, state)
    print(state["detail"], flush=True)


if __name__ == "__main__":
    ROOT.mkdir(parents=True, exist_ok=True)
    with (ROOT / "fetch.lock").open("w") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        fetch()
