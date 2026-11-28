"""Install the standalone local dashboard without a Node/Python dependency stack."""
import argparse
import json
from pathlib import Path
import shlex
import shutil
import sys

source = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument("--project", type=Path, default=source.parents[1])
args = parser.parse_args()
root = Path.home() / ".local/share/local-art"
app = root / "app"
(app / "web").mkdir(parents=True, exist_ok=True)
for name in ("cli.py", "studio.py", "pipeline.py", "deletion.py", "prepare_reference.py", "render_meshes.py", "README.md"):
    shutil.copy2(source / name, app / name)
for path in (source / "web").iterdir():
    if path.is_file():
        shutil.copy2(path, app / "web" / path.name)
settings = root / "settings.json"
value = json.loads(settings.read_text()) if settings.exists() else {"output_roots": [str(args.project.resolve() / "art-exports/local-3d"), str(args.project.resolve() / "art-exports/local-image")]}
value.setdefault("studio_root", str(args.project.resolve() / "art-exports/local-art"))
value.setdefault("delete_roots", [str(args.project.resolve() / "art-exports" / name)
                                  for name in ("local-art", "local-image", "local-3d")])
if value["studio_root"] not in value["delete_roots"]:
    value["delete_roots"].append(value["studio_root"])
value.setdefault("blender", "/mnt/c/Program Files/Blender Foundation/Blender 5.1/blender.exe")
value.setdefault("rig_script", str(source.parents[1] / "tools/rigging/studio_creature.py"))
old_image_python = str(Path.home() / ".local/share/local-multiview/env/bin/python")
if not value.get("image_python") or value["image_python"] == old_image_python:
    value["image_python"] = str(Path.home() / ".local/share/local-3d/env/bin/python")
if value["studio_root"] not in value["output_roots"]:
    value["output_roots"].append(value["studio_root"])
Path(value["studio_root"]).mkdir(parents=True, exist_ok=True)
settings.write_text(json.dumps(value, indent=2) + "\n")
command = Path.home() / ".local/bin/local-art"
command.parent.mkdir(parents=True, exist_ok=True)
command.write_text('#!/usr/bin/env bash\nset -euo pipefail\nexport LOCAL_ART_ROOT=' + shlex.quote(str(root))
                   + '\nexec ' + shlex.quote(sys.executable) + ' ' + shlex.quote(str(app / "cli.py")) + ' "$@"\n')
command.chmod(0o755)
print("Atelier installé. Démarrer : ~/.local/bin/local-art serve --background")
