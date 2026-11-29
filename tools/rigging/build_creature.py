"""Author a configured creature in Blender; no Unity Play Mode or test run.

Usage: python3 tools/rigging/build_creature.py <project-relative rig.json> [--stage refs|build|export]
The default build uses the saved reference rig and its per-asset bone placements.
Blender preferences supply the installed Auto-Rig Pro extension. No vendor code is copied.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('config', type=Path, nargs='+', help='One or more creature configurations, authored in order.')
    parser.add_argument('--stage', choices=['refs', 'build', 'export'], default='build')
    parser.add_argument('--blender', default=os.environ.get('BLENDER_EXECUTABLE'))
    parser.add_argument('--unity', action='store_true', help='Copy owned exports into Assets and optionally invoke a project import menu.')
    args = parser.parse_args()
    configs = [(ROOT / path).resolve() for path in args.config]
    if any(not path.is_relative_to(ROOT) or not path.is_file() for path in configs):
        raise SystemExit('Expected rig configurations within this project.')
    if args.unity and args.stage == 'refs':
        raise SystemExit('Reference authoring does not produce a Unity export; use build or export.')
    executable = args.blender or shutil.which('blender')
    if not executable:
        candidate = Path('/mnt/c/Program Files/Blender Foundation/Blender 5.1/blender.exe')
        if candidate.is_file():
            executable = str(candidate)
    if not executable:
        raise SystemExit('Set BLENDER_EXECUTABLE or supply --blender.')
    script = ROOT / 'tools/rigging/blender_creature.py'
    def native(path):
        if str(executable).lower().endswith('.exe') and os.name != 'nt':
            return subprocess.check_output(['wslpath', '-w', str(path)], text=True).strip()
        return str(path)
    for config in configs:
        log = ROOT / 'Logs' / ('rigging-' + config.parent.parent.name + '.log')
        log.parent.mkdir(parents=True, exist_ok=True)
        command = [executable, '--background', '--disable-autoexec', '--python-exit-code', '1',
                   '--python', native(script), '--', native(config), args.stage]
        print('Authoring ' + config.parent.parent.name + ' (' + args.stage + '); log: ' + str(log.relative_to(ROOT)), flush=True)
        with log.open('w', encoding='utf-8') as output:
            result = subprocess.run(command, cwd=ROOT, stdout=output, stderr=subprocess.STDOUT)
        lines = log.read_text(errors='replace').splitlines()
        for line in lines:
            if line.startswith('[Creature]'):
                print(line)
        if result.returncode:
            print('\n'.join(lines[-35:]))
            raise SystemExit(result.returncode)
    if args.unity:
        files, menus = [], {}
        for config in configs:
            settings = json.loads(config.read_text())
            unity = settings['unity']
            files.append((config.parent / (settings['asset'] + '.fbx'), ROOT / unity['model']))
            for kind in ('texture', 'icon'):
                if unity.get('source_' + kind):
                    files.append((ROOT / unity['source_' + kind], ROOT / unity[kind]))
            if unity.get('anatomy_icons'):
                files.extend((icon, ROOT / unity['anatomy_icons'] / icon.name)
                             for icon in sorted((config.parent / 'icons').glob('*.png')))
            if unity.get('menu'):
                menus[unity['menu']] = unity.get('execute_method', '')
        for source, target in files:
            if not source.resolve().is_relative_to(ROOT) or not source.is_file():
                raise SystemExit('Unity export sources must be existing files within this project.')
            if not target.resolve().is_relative_to(ROOT / 'Assets'):
                raise SystemExit('Unity destinations must belong to this project Assets directory.')
        for source, target in files:
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source, target)  # Existing .meta files and GUIDs are retained.
        helper = ROOT / 'tools/unity/invoke_editor_menu.ps1'
        for menu, method in menus.items():
            subprocess.run(['powershell.exe', '-NoProfile', '-ExecutionPolicy', 'Bypass',
                            '-File', native(helper), '-MenuPath', menu, '-ExecuteMethod', method], check=True)
        print('Exports copied into Unity Assets. Open Unity to inspect the model import.')


if __name__ == '__main__':
    main()
