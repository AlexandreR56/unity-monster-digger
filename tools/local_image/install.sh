#!/usr/bin/env bash
set -euo pipefail
source_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
install_root="${LOCAL_IMAGE_ROOT:-$HOME/.local/share/local-image}"
env_root="$install_root/env"
mamba="$install_root/bootstrap/bin/micromamba"
vendor="$install_root/vendor/stable-diffusion.cpp"
mkdir -p "$install_root/bootstrap" "$install_root/vendor" "$install_root/app" "$HOME/.local/bin"
if [[ ! -x "$mamba" ]]; then
    curl -L --fail --silent --show-error https://micro.mamba.pm/api/micromamba/linux-64/latest -o "$install_root/bootstrap/micromamba.tar.bz2"
    tar -xjf "$install_root/bootstrap/micromamba.tar.bz2" -C "$install_root/bootstrap" bin/micromamba
fi
if [[ ! -x "$env_root/bin/python" ]]; then
    if [[ -f "$source_dir/environment-conda.lock.txt" ]]; then
        "$mamba" create -y -r "$install_root/mamba" -p "$env_root" -f "$source_dir/environment-conda.lock.txt"
    else
        "$mamba" create -y -r "$install_root/mamba" -p "$env_root" --override-channels \
          -c nvidia/label/cuda-12.4.1 -c conda-forge python=3.11 pip 'cmake<4' ninja 'gxx_linux-64=12' \
          cuda-nvcc=12.4 cuda-cudart-dev=12.4 cuda-cudart-static=12.4 cuda-driver-dev=12.4 cuda-cccl=12.4 libcublas-dev=12.4 libcublas=12.4
    fi
fi
export PATH="$env_root/bin:$PATH"
export LD_LIBRARY_PATH="$env_root/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
python -m pip install huggingface-hub==0.36.0 --progress-bar off
if [[ ! -d "$vendor/.git" ]]; then
    git clone --depth 1 --branch master-1068-fc350be --recursive --shallow-submodules \
      https://github.com/leejet/stable-diffusion.cpp.git "$vendor"
fi
git -C "$vendor" checkout --detach fc350be2ceeeb859bcc201ac435591ed7d46821d
cmake -S "$vendor" -B "$install_root/build" -G Ninja -DCMAKE_BUILD_TYPE=Release \
  -DSD_CUDA=ON -DCMAKE_CUDA_ARCHITECTURES=86 -DCUDAToolkit_ROOT="$env_root" \
  -DCMAKE_CUDA_COMPILER="$env_root/bin/nvcc" -DCMAKE_C_COMPILER="$env_root/bin/x86_64-conda-linux-gnu-cc" \
  -DCMAKE_CXX_COMPILER="$env_root/bin/x86_64-conda-linux-gnu-c++" \
  -DCMAKE_CUDA_HOST_COMPILER="$env_root/bin/x86_64-conda-linux-gnu-g++" \
  -DSD_WEBP=OFF -DSD_WEBM=OFF -DGGML_CUDA_FA_ALL_QUANTS=OFF
cmake --build "$install_root/build" --target sd-cli --parallel 2
cp "$source_dir/cli.py" "$source_dir/models.json" "$source_dir/README.md" "$install_root/app/"
python - "$install_root" "$HOME/.local/bin/local-image" <<'PY'
from pathlib import Path
import shlex, sys
root=Path(sys.argv[1]).resolve()
path=Path(sys.argv[2])
path.write_text('#!/usr/bin/env bash\nset -euo pipefail\nexport LOCAL_IMAGE_ROOT='+shlex.quote(str(root))+'\n'
    +'export LD_LIBRARY_PATH='+shlex.quote(str(root/'env/lib'))+'${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}\n'
    +'exec '+shlex.quote(str(root/'env/bin/python'))+' '+shlex.quote(str(root/'app/cli.py'))+' "$@"\n')
path.chmod(0o755)
PY
python -m pip freeze > "$install_root/app/environment-pip.lock.txt"
"$mamba" env export --explicit -p "$env_root" > "$install_root/app/environment-conda.lock.txt"
echo "Moteur installé. Télécharger les poids : $HOME/.local/bin/local-image fetch"
