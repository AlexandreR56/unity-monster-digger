"""Submit, observe or download an approved Meshy model, texture or rig; no automatic paid retries.

Adapted from Idle Egg Tycoon's collection_bin.py (credentials, API and atomic state).
Usage: python3 tools/meshy/image_to_3d.py balance | submit|status|download <asset folder>
The asset folder owns request.json and manifest.json. No credentials are persisted.
For an edited rig input, reference_model points to a project GLB instead of input_task_id.
"""
import argparse
import base64
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import subprocess
import urllib.error
import urllib.request
from urllib.parse import urlparse

ROOT = Path(__file__).resolve().parents[2]
ENDPOINT = "/openapi/v1/multi-image-to-3d"
IMAGE_ENDPOINT = "/openapi/v1/image-to-3d"
RETEXTURE_ENDPOINT = "/openapi/v1/retexture"


def write(path, value):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temporary.replace(path)


def key():
    value = os.environ.get("MESHY_API_KEY", "").strip()
    private_file = Path.home() / ".config/meshy/api-key"
    if not value and private_file.is_file():
        value = private_file.read_text().strip()
    if not value and os.name != "nt":
        try:
            result = subprocess.run(
                ["powershell.exe", "-NoProfile", "-Command",
                 '[Environment]::GetEnvironmentVariable("MESHY_API_KEY", "User")'],
                check=True, capture_output=True, text=True, timeout=15)
            value = result.stdout.strip()
        except (OSError, subprocess.SubprocessError):
            pass
    if not value:
        raise RuntimeError("MESHY_API_KEY is not configured locally. No request sent.")
    return value


def api(endpoint, credential, body=None):
    request = urllib.request.Request(
        "https://api.meshy.ai" + endpoint,
        data=json.dumps(body).encode() if body is not None else None,
        headers={"Authorization": "Bearer " + credential,
                 "Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=60) as response:
            return json.load(response)
    except urllib.error.HTTPError as error:
        raise RuntimeError(f"Meshy HTTP {error.code}; no automatic resubmission.") from None
    except (OSError, ValueError):
        raise RuntimeError("Meshy response unavailable; inspect manifest before any new submission.") from None


def download_assets(folder, result, state, manifest):
    assets = []
    if state["endpoint"] == "/openapi/v1/rigging":
        output = result.get("result", {})
        for kind in ("fbx", "glb"):
            if output.get(f"rigged_character_{kind}_url"):
                assets.append((f"character-rigged.{kind}", output[f"rigged_character_{kind}_url"]))
        # Animations will come from Mixamo; do not collect alternate Meshy clips.
    else:
        for kind in ("fbx", "glb"):
            if result.get("model_urls", {}).get(kind):
                assets.append((f"character-source.{kind}", result["model_urls"][kind]))
        for index, textures in enumerate(result.get("texture_urls", [])):
            for kind, url in textures.items():
                if url:
                    extension = Path(urlparse(url).path).suffix or ".png"
                    assets.append((f"texture-{index}-{kind}{extension}", url))
        if result.get("thumbnail_url"):
            assets.append(("preview.png", result["thumbnail_url"]))
    if not assets:
        raise RuntimeError("Completed task returned no downloadable models.")
    records = {item["file"]: item for item in state.get("files", [])}
    for name, url in assets:
        path = folder / name
        if not path.exists():
            temporary = path.with_suffix(path.suffix + ".tmp")
            try:
                with urllib.request.urlopen(url, timeout=60) as response, temporary.open("wb") as output:
                    while block := response.read(1024 * 1024):
                        output.write(block)
            except OSError:
                raise RuntimeError("Download interrupted for " + name + "; rerun download, not submit.") from None
            if temporary.stat().st_size == 0:
                raise RuntimeError("Empty asset download: " + name)
            temporary.replace(path)
        records[name] = {"file": name, "bytes": path.stat().st_size,
                         "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
        state["files"] = list(records.values())
        write(manifest, state)
        print("Saved " + str(path.relative_to(ROOT)), flush=True)
    state["downloaded_at"] = datetime.now(timezone.utc).isoformat()
    write(manifest, state)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("balance", "submit", "status", "download"))
    parser.add_argument("asset_folder", type=Path, nargs="?")
    args = parser.parse_args()
    if args.action == "balance":
        if args.asset_folder is not None:
            parser.error("balance does not accept an asset folder")
        if type(api("/openapi/v1/balance", key()).get("balance")) is not int:
            raise RuntimeError("Unexpected Meshy balance response.")
        print("Meshy authenticated and balance endpoint responded.")
        return
    if args.asset_folder is None:
        parser.error(f"{args.action} requires an asset folder")
    folder = (ROOT / args.asset_folder).resolve()
    if not folder.is_relative_to(ROOT):
        raise RuntimeError("Asset folder must belong to this project.")
    manifest = folder / "manifest.json"
    state = json.loads(manifest.read_text()) if manifest.exists() else {}
    endpoint = state.get("endpoint", ENDPOINT)
    if endpoint not in (ENDPOINT, IMAGE_ENDPOINT, RETEXTURE_ENDPOINT, "/openapi/v1/rigging"):
        raise RuntimeError("Unsupported endpoint; expected model generation, retexture or rigging.")
    credential = key()

    if args.action == "submit":
        if state.get("submission_started") or state.get("task_id"):
            raise RuntimeError("Existing or ambiguous submission; use status, never submit twice.")
        if not state.get("design_approved") or not state.get("submission_authorized"):
            raise RuntimeError("Manifest must record design approval and submission authorization.")
        request = json.loads((folder / "request.json").read_text())
        paths = request.pop("reference_images", [])
        if endpoint == ENDPOINT and not 1 <= len(paths) <= 4:
            raise RuntimeError("Meshy requires one to four separate views.")
        if endpoint == IMAGE_ENDPOINT and len(paths) != 1:
            raise RuntimeError("Image to 3D requires exactly one reference image.")
        images, references = [], []
        for relative in paths:
            path = (ROOT / relative).resolve()
            if not path.is_relative_to(ROOT):
                raise RuntimeError("Reference image must belong to this project.")
            content = path.read_bytes()
            if not content or len(content) > 20 * 1024 * 1024:
                raise RuntimeError("Reference image is empty or exceeds 20 MB.")
            images.append("data:image/png;base64," + base64.b64encode(content).decode())
            references.append({"path": relative, "sha256": hashlib.sha256(content).hexdigest()})
        model_reference = request.pop("reference_model", None)
        if model_reference:
            if endpoint not in (RETEXTURE_ENDPOINT, "/openapi/v1/rigging") or "model_url" in request or "input_task_id" in request:
                raise RuntimeError("A local model must be the sole input model for retexture or rigging.")
            path = (ROOT / model_reference).resolve()
            if not path.is_relative_to(ROOT) or path.suffix.lower() != ".glb":
                raise RuntimeError("Reference model must be a project GLB file.")
            content = path.read_bytes()
            if not content or len(content) > 100 * 1024 * 1024:
                raise RuntimeError("Reference model is empty or exceeds the 100 MB data URI limit.")
            mime = "application/octet-stream" if endpoint == RETEXTURE_ENDPOINT else "model/gltf-binary"
            request["model_url"] = f"data:{mime};base64," + base64.b64encode(content).decode()
            references.append({"path": model_reference, "sha256": hashlib.sha256(content).hexdigest()})
        state["balance_before"] = api("/openapi/v1/balance", credential)
        if state["balance_before"].get("balance", 0) < state["announced_credits"]:
            raise RuntimeError("Insufficient credits; no generation submitted.")
        state.update(submission_started=True, status="SUBMITTING", references=references,
                     endpoint=endpoint, submitted_at=datetime.now(timezone.utc).isoformat())
        # An uncertain POST is never repeated automatically; reserve locally before sending.
        write(manifest, state)
        if images:
            if endpoint == IMAGE_ENDPOINT:
                request["image_url"] = images[0]
            else:
                request["image_urls"] = images
        response = api(endpoint, credential, request)
        state.update(task_id=response["result"], status="PENDING")
        write(manifest, state)
    else:
        if not state.get("task_id"):
            raise RuntimeError("No task ID recorded; no status request sent.")
        result = api(endpoint + "/" + state["task_id"], credential)
        # Asset URLs are temporary; keep the response locally, outside the tracked manifest.
        write(folder / "task-result.local.json", result)
        for field in ("status", "progress", "consumed_credits", "task_error", "created_at", "finished_at"):
            if field in result:
                state[field] = result[field]
        if state.get("status") in ("SUCCEEDED", "FAILED", "CANCELED"):
            state["balance_after"] = api("/openapi/v1/balance", credential)
        state["observed_at"] = datetime.now(timezone.utc).isoformat()
        write(manifest, state)
        if args.action == "download":
            if result["status"] != "SUCCEEDED":
                raise RuntimeError("Task is not ready for download; use status later.")
            download_assets(folder, result, state, manifest)
    print(json.dumps({field: state.get(field) for field in
                     ("task_id", "status", "progress", "announced_credits", "consumed_credits")}))


if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, OSError, ValueError, KeyError) as error:
        raise SystemExit(str(error))
