#!/usr/bin/env bash
set -euo pipefail
source_dir="${LOCAL_MULTIVIEW_SOURCE:-$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)}"
install_root="${LOCAL_MULTIVIEW_ROOT:-$HOME/.local/share/local-multiview}"
env_root="$install_root/env"
mkdir -p "$install_root/bootstrap" "$install_root/vendor" "$install_root/app" "$HOME/.local/bin"
if [[ -z "${LOCAL_MULTIVIEW_INSTALL_SNAPSHOT:-}" ]]; then
  snapshot="$install_root/bootstrap/install-$(date +%s)-$$.sh"
  cp "${BASH_SOURCE[0]}" "$snapshot"
  export LOCAL_MULTIVIEW_INSTALL_SNAPSHOT=1
  export LOCAL_MULTIVIEW_SOURCE="$source_dir"
  exec bash "$snapshot"
fi
export LOCAL_MULTIVIEW_ROOT="$install_root"
status() { python3 - "$install_root/install.json" "$1" "$2" <<'PY'
import json,sys
from pathlib import Path
p=Path(sys.argv[1]);t=p.with_suffix('.tmp')
t.write_text(json.dumps({'status':sys.argv[2],'detail':sys.argv[3]},ensure_ascii=False));t.replace(p)
PY
}
trap 'install_result=$?; if [[ $install_result -ne 0 ]]; then status failed "Installation interrompue ; consulter install.log."; fi' EXIT
status installing "Préparation Python 3.12 et CUDA 12.8"
mamba="$install_root/bootstrap/bin/micromamba"
if [[ ! -x "$mamba" ]]; then
  curl -L --fail --silent --show-error https://micro.mamba.pm/api/micromamba/linux-64/latest -o "$install_root/bootstrap/micromamba.tar.bz2"
  tar -xjf "$install_root/bootstrap/micromamba.tar.bz2" -C "$install_root/bootstrap" bin/micromamba
fi
if [[ ! -x "$env_root/bin/python" ]]; then
  if [[ -f "$source_dir/environment-conda.lock.txt" ]]; then
    "$mamba" create -y -r "$install_root/mamba" -p "$env_root" -f "$source_dir/environment-conda.lock.txt"
  else
    "$mamba" create -y -r "$install_root/mamba" -p "$env_root" --override-channels \
      -c nvidia/label/cuda-12.8.1 -c conda-forge python=3.12 pip 'cmake<4' ninja 'gxx_linux-64=12' \
      cuda-nvcc=12.8 cuda-cudart-dev=12.8 cuda-cudart-static=12.8 cuda-driver-dev=12.8 cuda-cccl=12.8
  fi
fi
export PATH="$env_root/bin:$PATH"
export LD_LIBRARY_PATH="$env_root/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export CUDA_HOME="$env_root"
export CUDACXX="$env_root/bin/nvcc"
export CC="$env_root/bin/x86_64-conda-linux-gnu-cc"
export CXX="$env_root/bin/x86_64-conda-linux-gnu-g++"
export CUDAHOSTCXX="$CXX"
export CPATH="$env_root/targets/x86_64-linux/include:$env_root/include${CPATH:+:$CPATH}"
export LIBRARY_PATH="$env_root/targets/x86_64-linux/lib:$env_root/targets/x86_64-linux/lib/stubs${LIBRARY_PATH:+:$LIBRARY_PATH}"
export TORCH_CUDA_ARCH_LIST=8.6
export CMAKE_CUDA_ARCHITECTURES=86
export MAX_JOBS=2
export CMAKE_BUILD_PARALLEL_LEVEL=2
export NATTEN_CUDA_ARCH=8.6
export NATTEN_N_WORKERS=2
status installing "Installation PyTorch et dépendances du moteur"
python -m pip install torch==2.8.0 torchvision==0.23.0 --index-url https://download.pytorch.org/whl/cu128 --progress-bar off
python -m pip install 'setuptools<81' wheel packaging ninja 'numpy>=2' --progress-bar off
# PyTorch's CUDA wheels also carry headers used by the native modules (cuSPARSE,
# cuSOLVER, etc.); Conda's small compiler SDK does not include these libraries.
for include_path in "$env_root"/lib/python3.12/site-packages/nvidia/*/include; do
  export CPATH="$include_path:$CPATH"
done
clone() {
  local name="$1" url="$2" revision="$3"
  if [[ ! -d "$install_root/vendor/$name/.git" ]]; then
    git clone --recursive "$url" "$install_root/vendor/$name"
  fi
  git -C "$install_root/vendor/$name" checkout --detach "$revision"
  git -C "$install_root/vendor/$name" submodule update --init --recursive
}
revision() { python -c 'import json,sys;print(json.load(open(sys.argv[1]))[sys.argv[2]])' "$source_dir/versions.json" "$1"; }
clone localmesh-engine https://github.com/Quentincls/localmesh-engine.git "$(revision engine)"
python -m pip install -e "$install_root/vendor/localmesh-engine" --progress-bar off
cp "$source_dir/cli.py" "$source_dir/engine.py" "$source_dir/compat.py" "$source_dir/fetch.py" "$source_dir/versions.json" "$source_dir/weights.json" "$source_dir/README.md" "$install_root/app/"
python - "$install_root" "$HOME/.local/bin/local-multiview" <<'PY'
from pathlib import Path
import shlex,sys
r=Path(sys.argv[1]);p=Path(sys.argv[2]);q=shlex.quote
p.write_text('#!/usr/bin/env bash\nset -euo pipefail\nexport LOCAL_MULTIVIEW_ROOT='+q(str(r))+'\nexport LOCALMESH_ROOT='+q(str(r))+'\nexport PATH='+q(str(r/'env/bin'))+':$PATH\nexport CUDA_HOME='+q(str(r/'env'))+'\nexport LD_LIBRARY_PATH='+q(str(r/'env/lib'))+'${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}\nexec '+q(str(r/'env/bin/python'))+' '+q(str(r/'app/cli.py'))+' "$@"\n');p.chmod(0o755)
PY
# Download weights while the CPU compiles native dependencies; no generation is run.
if [[ -f "$install_root/bootstrap/fetch.pid" ]] && kill -0 "$(cat "$install_root/bootstrap/fetch.pid")" 2>/dev/null; then
  fetch_pid="$(cat "$install_root/bootstrap/fetch.pid")"
  fetch_child=false
else
  python "$install_root/app/fetch.py" > "$install_root/bootstrap/fetch.log" 2>&1 &
  fetch_pid=$!
  echo "$fetch_pid" > "$install_root/bootstrap/fetch.pid"
  fetch_child=true
fi
status installing "Compilation CuMesh (RTX 3060)"
clone CuMesh https://github.com/JeffreyXiang/CuMesh.git "$(revision cumesh)"
python -m pip install --no-deps --no-build-isolation "$install_root/vendor/CuMesh" --progress-bar off
status installing "Compilation FlexGEMM (RTX 3060)"
clone FlexGEMM https://github.com/JeffreyXiang/FlexGEMM.git "$(revision flexgemm)"
python -m pip install --no-deps --no-build-isolation "$install_root/vendor/FlexGEMM" --progress-bar off
status installing "Compilation O-Voxel et NATTEN pour le multivue"
clone TRELLIS.2 https://github.com/microsoft/TRELLIS.2.git "$(revision trellis2)"
python -m pip install --no-deps --no-build-isolation "$install_root/vendor/TRELLIS.2/o-voxel" --progress-bar off
status installing "Installation du binaire NATTEN officiel (dernière dépendance)"
python -m pip install 'natten==0.21.1+torch280cu128' -f https://whl.natten.org --only-binary=natten --progress-bar off
python -m pip uninstall -y plyfile
if "$fetch_child"; then
  wait "$fetch_pid"
else
  while [[ "$(python3 -c 'import json,sys;print(json.load(open(sys.argv[1]))["status"])' "$install_root/models-state.json")" == downloading ]]; do sleep 2; done
fi
python -m pip freeze > "$install_root/app/environment-pip.lock.txt"
"$mamba" env export --explicit -p "$env_root" > "$install_root/app/environment-conda.lock.txt"
status installed "Moteur installé ; disponibilité des poids dans models-state.json"
bash "$source_dir/install_views.sh"
