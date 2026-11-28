#!/usr/bin/env python3
"""Commit all non-ignored changes and push in the background; Python stdlib and Git only."""
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import subprocess
import sys
import uuid


class PushError(RuntimeError):
    pass


def git(repo, *arguments, optional=False):
    result = subprocess.run(["git", "-C", str(repo), *arguments], capture_output=True,
                            text=True, encoding="utf-8", errors="replace")
    if result.stdout:
        print(result.stdout, end="", flush=True)
    if result.stderr:
        print(result.stderr, end="", file=sys.stderr, flush=True)
    if result.returncode and not optional:
        raise PushError("Git failed: " + arguments[0] + " (exit " + str(result.returncode) + ")")
    return result.stdout.strip() if result.returncode == 0 else ""


def query(repo, *arguments, optional=False):
    result = subprocess.run(["git", "-C", str(repo), *arguments], capture_output=True,
                            text=True, encoding="utf-8", errors="replace")
    if result.returncode and not optional:
        raise PushError(result.stderr.strip() or "Git command failed")
    return result.stdout.strip() if result.returncode == 0 else ""


def write_json(path, data):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    os.replace(temporary, path)


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def alive(pid):
    if not pid:
        return False
    if os.name == "nt":
        import ctypes
        kernel = ctypes.WinDLL("kernel32", use_last_error=True)
        kernel.OpenProcess.restype = ctypes.c_void_p
        handle = kernel.OpenProcess(0x1000, False, pid)
        if not handle:
            return ctypes.get_last_error() == 5
        code = ctypes.c_ulong()
        try:
            return not kernel.GetExitCodeProcess(ctypes.c_void_p(handle), ctypes.byref(code)) or code.value == 259
        finally:
            kernel.CloseHandle(ctypes.c_void_p(handle))
    try:
        os.kill(pid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True


def state_directory(repo):
    # git-path also works when .git is a file in a linked worktree.
    directory = Path(query(repo, "rev-parse", "--git-path", "brototo-project-tools/push"))
    return directory if directory.is_absolute() else repo / directory


def update(job, **values):
    path = job / "status.json"
    data = read_json(path)
    data.update(values, updated_at=datetime.now(timezone.utc).isoformat())
    write_json(path, data)
    return data


def worker(job):
    request = read_json(job / "request.json")
    repo = Path(request["repo"])
    lock = job.parent / "lock"
    write_json(lock / "owner.json", {"job": job.name, "pid": os.getpid()})
    try:
        update(job, state="running", phase="staging", pid=os.getpid())
        if query(repo, "symbolic-ref", "--short", "HEAD") != request["branch"]:
            raise PushError("The current branch changed before staging. Nothing was committed.")
        if query(repo, "rev-parse", "HEAD") != request["initial_head"]:
            raise PushError("HEAD changed before staging. Start a new push request.")
        git(repo, "add", "-A")
        if query(repo, "symbolic-ref", "--short", "HEAD") != request["branch"] or query(repo, "rev-parse", "HEAD") != request["initial_head"]:
            raise PushError("The branch or HEAD changed during staging. Staged files preserved; commit cancelled.")
        if query(repo, "diff", "--cached", "--name-only", "-z"):
            update(job, phase="committing")
            git(repo, "commit", "-m", request["message"])
        else:
            print("No file changes to commit; pushing the current branch.", flush=True)
        head = query(repo, "rev-parse", "HEAD")
        if query(repo, "symbolic-ref", "--short", "HEAD") != request["branch"]:
            raise PushError("The current branch changed. Commit preserved; push cancelled.")
        update(job, phase="pushing", commit=head)
        git(repo, "push", "--", request["remote"], head + ":" + request["destination"])
        update(job, state="succeeded", phase="complete", commit=head)
        return 0
    except Exception as error:
        update(job, state="failed", error=str(error))
        print(str(error), file=sys.stderr, flush=True)
        return 1
    finally:
        owner = lock / "owner.json"
        if owner.is_file() and read_json(owner).get("job") == job.name:
            owner.unlink()
            lock.rmdir()


def start(repo, args):
    branch = query(repo, "symbolic-ref", "--short", "HEAD")
    remote = args.remote or query(repo, "config", "--get", "branch." + branch + ".remote", optional=True) or "origin"
    if remote == ".":
        raise PushError("The upstream is local. Specify a publishing remote with --remote.")
    query(repo, "remote", "get-url", "--", remote)
    merge = query(repo, "config", "--get", "branch." + branch + ".merge", optional=True)
    configured = query(repo, "config", "--get", "branch." + branch + ".remote", optional=True)
    destination = merge if configured == remote and merge.startswith("refs/heads/") else "refs/heads/" + branch
    state = state_directory(repo)
    state.mkdir(parents=True, exist_ok=True)
    lock = state / "lock"
    try:
        lock.mkdir()
    except FileExistsError:
        raise PushError("A push is already reserved. Use status; use unlock only if its process was interrupted.") from None
    job = state / (datetime.now(timezone.utc).strftime("%Y%m%d-%H%M%S-") + uuid.uuid4().hex[:8])
    try:
        job.mkdir()
        write_json(lock / "owner.json", {"job": job.name, "pid": os.getpid()})
        request = {"repo": str(repo), "branch": branch, "remote": remote, "destination": destination,
                   "initial_head": query(repo, "rev-parse", "HEAD"), "message": args.message}
        write_json(job / "request.json", request)
        write_json(job / "status.json", {"job": job.name, "state": "queued", "phase": "starting",
                   "branch": branch, "remote": remote, "destination": destination, "log": str(job / "push.log")})
        options = {"start_new_session": True} if os.name != "nt" else {
            "creationflags": subprocess.DETACHED_PROCESS | subprocess.CREATE_NEW_PROCESS_GROUP}
        with (job / "push.log").open("wb") as log:
            process = subprocess.Popen([sys.executable, str(Path(__file__).resolve()), "_worker", str(job)],
                                       stdin=subprocess.DEVNULL, stdout=log, stderr=log, close_fds=True,
                                       env=dict(os.environ, GIT_TERMINAL_PROMPT="0"), **options)
        write_json(state / "latest.json", {"job": job.name})
        print(json.dumps({"state": "queued", "job": job.name, "pid": process.pid,
                          "status": str(job / "status.json"), "log": str(job / "push.log")}, ensure_ascii=False))
    except Exception:
        # After launch the worker owns cleanup, even if writing the latest pointer failed.
        if "process" not in locals():
            (lock / "owner.json").unlink(missing_ok=True)
            lock.rmdir()
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    begin = commands.add_parser("start", help="Stage everything, commit and push in a detached process.")
    begin.add_argument("-m", "--message", required=True)
    begin.add_argument("--remote", help="Default: branch upstream remote, otherwise origin.")
    inspect = commands.add_parser("status", help="Read the latest job; no network operation.")
    inspect.add_argument("--job")
    commands.add_parser("unlock", help="Release a reservation only if its owning process no longer exists.")
    run = commands.add_parser("_worker", help=argparse.SUPPRESS)
    run.add_argument("job")
    args = parser.parse_args()
    if args.command == "_worker":
        return worker(Path(args.job))
    repo = Path(query(Path(__file__).resolve().parent, "rev-parse", "--show-toplevel"))
    if args.command == "start":
        if not args.message.strip():
            raise PushError("Provide a non-empty commit message.")
        start(repo, args)
        return 0
    state = state_directory(repo)
    if args.command == "unlock":
        lock = state / "lock"
        owner = read_json(lock / "owner.json")
        if alive(owner["pid"]):
            raise PushError("The owning process is still running; the reservation is preserved.")
        update(state / owner["job"], state="interrupted", error="Worker interrupted; reservation released.")
        (lock / "owner.json").unlink()
        lock.rmdir()
        print("Interrupted push unlocked. Existing commits and staged files preserved.")
        return 0
    job_id = args.job or read_json(state / "latest.json")["job"]
    if Path(job_id).name != job_id or job_id in (".", ".."):
        raise PushError("Invalid job identifier.")
    data = read_json(state / job_id / "status.json")
    if data["state"] == "running" and not alive(data.get("pid")):
        data.update(state="interrupted", error="Worker stopped unexpectedly. Inspect the log, then use unlock.")
    print(json.dumps(data, ensure_ascii=False, indent=2))
    return 1 if data["state"] in ("failed", "interrupted") else 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except (PushError, OSError, ValueError, KeyError) as error:
        print(str(error), file=sys.stderr)
        sys.exit(1)
