#!/usr/bin/env bash
set -euo pipefail
source_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
install_root="${LOCAL_MULTIVIEW_ROOT:-$HOME/.local/share/local-multiview}"
mkdir -p "$install_root/app" "$install_root/vendor"
cp "$source_dir/views.py" "$source_dir/views_prepare.py" "$source_dir/views-models.json" "$install_root/app/"
revision="$(python3 -c 'import json,sys;print(json.load(open(sys.argv[1]))["source_commit"])' "$source_dir/views-models.json")"
if [[ ! -d "$install_root/vendor/MV-Adapter/.git" ]]; then
  git clone https://github.com/huanngzh/MV-Adapter.git "$install_root/vendor/MV-Adapter"
fi
git -C "$install_root/vendor/MV-Adapter" checkout --detach "$revision"
# Share the installed CUDA/PyTorch binaries. Overlay Diffusers' own versions in a
# separate venv so the LocalMesh/Transformers environment is never upgraded/downgraded.
if [[ ! -x "$install_root/views-env/bin/python" ]]; then
  "$install_root/env/bin/python" -m venv --system-site-packages "$install_root/views-env"
fi
"$install_root/views-env/bin/python" -m pip install 'diffusers==0.32.2' 'transformers==4.48.3' 'accelerate==1.3.0' --progress-bar off
"$install_root/views-env/bin/python" "$install_root/app/views.py" fetch
"$install_root/views-env/bin/python" -m pip freeze > "$install_root/app/views-environment-pip.lock.txt"
