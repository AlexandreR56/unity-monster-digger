#!/usr/bin/env python3
"""Export Brototo Project Tools, Gameplay Recorder and ByteBrew without opening Unity."""
import argparse
import io
from pathlib import Path
import re
import tarfile


def export(output=None):
    tools = Path(__file__).resolve().parents[2]
    project = next(parent for parent in tools.parents
                   if (parent / "Assets").is_dir() and (parent / "ProjectSettings").is_dir())
    bytebrew = project / "Assets/ByteBrewSDK"
    roots = (tools, tools.parent / "GameplayRecorder", bytebrew)
    destination = Path(output).resolve() if output else project / "art-exports/packages/Brototo.ProjectTools.unitypackage"
    destination.parent.mkdir(parents=True, exist_ok=True)
    entries = []
    guids = set()
    for root in roots:
        for asset in [root, *sorted(root.rglob("*"))]:
            # Old ByteBrew projects may contain local keys under the SDK root.
            if asset.is_relative_to(bytebrew / "Resources") or asset.name.lower() == "bytebrewsettings.asset":
                continue
            if asset.suffix == ".meta" or any(part.startswith(".") or part == "__pycache__" for part in asset.relative_to(project).parts):
                continue
            metadata = Path(str(asset) + ".meta")
            data = metadata.read_bytes()
            match = re.search(rb"^guid:\s*([a-f0-9]{32})\s*$", data, re.MULTILINE)
            if not match or match[1] in guids:
                raise ValueError("Missing or duplicate GUID: " + str(metadata))
            guids.add(match[1])
            entries.append((asset, data, match[1].decode(), asset.relative_to(project).as_posix()))
    temporary = destination.with_suffix(destination.suffix + ".tmp")
    try:
        with tarfile.open(temporary, "w:gz") as archive:
            for asset, metadata, guid, relative in entries:
                content = {"pathname": relative.encode("utf-8"), "asset.meta": metadata}
                if asset.is_file():
                    content["asset"] = asset.read_bytes()
                for name, data in content.items():
                    info = tarfile.TarInfo(guid + "/" + name)
                    info.size = len(data)
                    info.mode = 0o644
                    archive.addfile(info, io.BytesIO(data))
        temporary.replace(destination)
    finally:
        temporary.unlink(missing_ok=True)
    print("Exported: " + str(destination))
    return destination


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", help="Optional output .unitypackage path.")
    export(parser.parse_args().output)
