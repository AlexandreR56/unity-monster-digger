#!/usr/bin/env python3
"""Compatibility entry point for the Brototo Android builder."""

from pathlib import Path
import runpy


if __name__ == "__main__":
    project = Path(__file__).resolve().parents[1]
    runpy.run_path(str(project / "Assets/Brototo/ProjectTools/Editor/CLI/build_android.py"), run_name="__main__")
