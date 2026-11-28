#!/usr/bin/env python3
"""Build an Android APK or AAB for the Unity project containing Brototo Project Tools."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time
import uuid

CLI = Path(__file__).resolve().parent
PROJECT = CLI.parents[4]
STATE = PROJECT / "Library/BrototoAndroidBuild"
LOCK = STATE / "active"
OWNER = LOCK / "owner.json"
LAST = STATE / "last-request.json"
QUEUE = STATE / "request.json"
FINISHED = {"Succeeded", "Failed"}


class BuildError(RuntimeError):
    pass


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig")) if path.is_file() else {}


def write_json(path, data):
    temporary = path.with_name(f"{path.name}.{uuid.uuid4().hex}.tmp")
    temporary.write_text(json.dumps(data, indent=2), encoding="utf-8")
    os.replace(temporary, path)


def unity_editor():
    version_file = PROJECT / "ProjectSettings/ProjectVersion.txt"
    version = re.search(r"^m_EditorVersion:\s*(\S+)", version_file.read_text(), re.MULTILINE)
    if not version:
        raise BuildError("Cannot read the Unity version from ProjectVersion.txt.")
    version = version[1]
    override = os.environ.get("UNITY_EDITOR")
    if override:
        if sys.platform != "win32" and re.match(r"^[A-Za-z]:[\\/]", override):
            override = subprocess.check_output(["wslpath", "-u", override], text=True).strip()
        candidates = [Path(override).expanduser()]
    elif sys.platform == "win32":
        candidates = [Path(os.environ.get("ProgramFiles", "C:/Program Files"))
                      / "Unity/Hub/Editor" / version / "Editor/Unity.exe"]
    elif sys.platform == "darwin":
        candidates = [Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"]
    else:
        candidates = [
            Path("/mnt/c/Program Files/Unity/Hub/Editor") / version / "Editor/Unity.exe",
            Path.home() / "Unity/Hub/Editor" / version / "Editor/Unity",
            Path("/opt/Unity/Hub/Editor") / version / "Editor/Unity",
        ]
    for path in candidates:
        if path.is_file():
            return path.resolve()
    raise BuildError(f"Unity {version} was not found. Set UNITY_EDITOR to its executable.")


def native_path(path, editor):
    path = str(Path(path).resolve())
    if sys.platform != "win32" and editor.suffix.lower() == ".exe":
        return subprocess.check_output(["wslpath", "-w", path], text=True).strip()
    return path


def windows_tool(editor, action, pid=0):
    result = subprocess.run(
        ["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
         native_path(CLI / "unity_build_editor.ps1", editor), "-ProjectPath", native_path(PROJECT, editor),
         "-Action", action, "-EditorPid", str(pid)],
        capture_output=True, text=True, encoding="utf-8", errors="replace",
    )
    if result.returncode:
        raise BuildError("Cannot contact the Windows Unity editor. " + result.stderr.strip())
    if action == "discover":
        return json.loads(result.stdout.strip() or "[]")


def status_path(request):
    return STATE / (request["id"] + ".json")


def process_path(request):
    return STATE / (request["id"] + ".process.json")


def log_path(request):
    return STATE / (request["id"] + ".unity.log")


def release_lock(request):
    # Only one monitor may release a given job, even if several terminals resumed it.
    if read_json(OWNER).get("id") != request["id"]:
        return
    try:
        (STATE / (request["id"] + ".released")).touch(exist_ok=False)
    except FileExistsError:
        return
    OWNER.unlink()
    LOCK.rmdir()


def reserve(request):
    previous = read_json(OWNER)
    if previous and read_json(status_path(previous)).get("state") in FINISHED:
        release_lock(previous)
    try:
        LOCK.mkdir()
    except FileExistsError:
        raise BuildError("An Android build is reserved. Use --resume to follow it.") from None
    try:
        write_json(OWNER, request)
        write_json(LAST, request)
    except OSError:
        OWNER.unlink(missing_ok=True)
        LOCK.rmdir()
        raise


def make_request(args, editor):
    build = args.build or "apk"
    release = args.release or build != "apk"
    signing = ""
    if release:
        configured = os.environ.get("BROTOTO_ANDROID_SIGNING_CONFIG", ".signing/android/signing.json")
        path = PROJECT / Path(configured).expanduser()
        if not path.is_file():
            raise BuildError("Publication requires the project's local signing file "
                             ".signing/android/signing.json. See the Brototo README.")
        signing = native_path(path, editor)

    return {
        "id": uuid.uuid4().hex,
        "build": build,
        "release": release,
        "scene": args.scene or "",
        "version": args.version or "",
        "signingConfig": signing,
    }


def launch(request, editor, editors):
    write_json(QUEUE, request)
    if editors:
        pid = editors[0]["pid"]
        write_json(process_path(request), {"mode": "editor", "pid": pid})
        try:
            windows_tool(editor, "refresh", pid)
        except BuildError as error:
            print(f"{error} The open editor can still pick up the request.", file=sys.stderr, flush=True)
        return None

    command = [
        str(editor), "-batchmode", "-nographics", "-quit", "-projectPath", native_path(PROJECT, editor),
        "-buildTarget", "Android", "-executeMethod", "Brototo.ProjectTools.Editor.AndroidBuildAutomation.RunBatch",
        "-logFile", native_path(log_path(request), editor),
    ]
    detached = ({"creationflags": subprocess.CREATE_NEW_PROCESS_GROUP} if sys.platform == "win32"
                else {"start_new_session": True})
    try:
        process = subprocess.Popen(command, cwd=PROJECT, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                                   stderr=subprocess.DEVNULL, **detached)
    except OSError as error:
        if read_json(QUEUE).get("id") == request["id"]:
            QUEUE.unlink(missing_ok=True)
        write_json(status_path(request), {"state": "Failed", "error": f"Could not start Unity: {error}"})
        release_lock(request)
        raise BuildError(f"Could not start Unity: {error}") from error
    write_json(process_path(request), {"mode": "batch", "pid": process.pid})
    return process


def editor_running(editor, request):
    job = read_json(process_path(request))
    if editor.suffix.lower() == ".exe":
        editors = windows_tool(editor, "discover")
        if job.get("mode") == "editor":
            return any(item["pid"] == job["pid"] and not item["batch"] for item in editors)
        return any(item["batch"] for item in editors)
    pid = job.get("pid")
    if not pid:
        return False
    try:
        os.kill(pid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True


def report(status, request):
    if status["state"] == "Succeeded":
        print(f'{status["version"]} (Android code {status["versionCode"]})', flush=True)
        for artifact in status["artifacts"]:
            print(f'{artifact["format"].upper()}  {artifact["path"]}', flush=True)
        if status.get("warning"):
            print(status["warning"], file=sys.stderr, flush=True)
        else:
            print("Report  " + status["report"], flush=True)
        return 0
    message = status.get("error") or "Unity build failed."
    if status.get("report") and not status.get("warning"):
        message += "\nReport: " + status["report"]
    if request.get("batch") and log_path(request).is_file():
        message += "\nUnity log: " + str(log_path(request))
    raise BuildError(message)


def monitor(request, editor, process, timeout, resumed=False):
    start = time.monotonic()
    last_update = start
    next_check = start + 15
    phase = None
    while True:
        status = read_json(status_path(request))
        if status.get("state") in FINISHED:
            release_lock(request)
            return report(status, request)

        now = time.monotonic()
        if process is not None and process.poll() is not None:
            break
        if now >= next_check:
            job = read_json(process_path(request))
            if (resumed or job.get("mode") == "editor") and not editor_running(editor, request):
                break
            if job.get("mode") == "editor" and status.get("phase", "").startswith("Building "):
                windows_tool(editor, "dialogs", job["pid"])
            next_check = now + 15
        current = status.get("phase", "Waiting for Unity")
        if phase != current or now - last_update >= 60:
            print(f"{current} ({int(now - start)} s)", flush=True)
            phase, last_update = current, now
        if now - start >= timeout:
            raise BuildError("Monitoring timed out. Unity can still be building. Use --resume.")
        time.sleep(1)

    # Unity can exit immediately after its final write.
    status = read_json(status_path(request))
    if status.get("state") not in FINISHED:
        if read_json(QUEUE).get("id") == request["id"]:
            QUEUE.unlink(missing_ok=True)
        status.update(state="Failed", error="Unity stopped before reporting completion.")
        write_json(status_path(request), status)
    release_lock(request)
    return report(status, request)


def main():
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--build", choices=("apk", "aab", "both"), help="Artifact to produce (default: apk).")
    parser.add_argument("--release", action="store_true", help="Sign an APK with the project's publication key.")
    parser.add_argument("--version", metavar="X.Y.Z", help="Set the public version and increment the Android code once.")
    parser.add_argument("--scene", help="Build one Assets/.../Scene.unity instead of the enabled build scenes.")
    parser.add_argument("--resume", action="store_true", help="Follow the previous job without starting another build.")
    parser.add_argument("--timeout", type=int, default=3600, help="Monitoring timeout in seconds.")
    args = parser.parse_args()
    if args.timeout <= 0:
        parser.error("--timeout must be positive.")
    if args.version is not None and not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", args.version):
        parser.error("--version expects X.Y.Z, for example 1.2.0.")
    if args.scene is not None and (not args.scene.startswith("Assets/") or not args.scene.endswith(".unity")
                                   or ".." in Path(args.scene).parts or not (PROJECT / args.scene).is_file()):
        parser.error("--scene must be an existing Assets/.../*.unity path.")
    if args.resume:
        if args.build or args.release or args.version or args.scene:
            parser.error("--resume uses the original build options.")
        request = read_json(OWNER) or read_json(LAST)
        if not request:
            raise BuildError("No build to resume.")
        status = read_json(status_path(request))
        if status.get("state") in FINISHED:
            release_lock(request)
            return report(status, request)
        return monitor(request, unity_editor(), None, args.timeout, resumed=True)

    editor = unity_editor()
    request = make_request(args, editor)
    editors = windows_tool(editor, "discover") if editor.suffix.lower() == ".exe" else []
    if len(editors) > 1 or (editors and editors[0]["batch"]):
        raise BuildError("Another Unity build or multiple editors are using this project.")
    request["batch"] = not editors
    STATE.mkdir(parents=True, exist_ok=True)
    reserve(request)
    process = launch(request, editor, editors)
    return monitor(request, editor, process, args.timeout)


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (BuildError, OSError, ValueError, subprocess.SubprocessError) as error:
        print(f"BUILD ERROR: {error}", file=sys.stderr)
        sys.exit(1)
    except KeyboardInterrupt:
        print("Monitoring interrupted. Use --resume to follow the same build.", file=sys.stderr)
        sys.exit(130)
