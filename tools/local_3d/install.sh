#!/usr/bin/env bash
set -euo pipefail

# Install outside any game repository; never change the system Python or driver.
source_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
install_root="${LOCAL_3D_ROOT:-${XDG_DATA_HOME:-$HOME/.local/share}/local-3d}"
env_root="$install_root/env"
mamba="$install_root/bootstrap/bin/micromamba"
vendor_root="$install_root/vendor/spar3d"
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
            -c nvidia/label/cuda-12.4.1 -c conda-forge python=3.10 pip \
            cuda-nvcc=12.4 cuda-cudart-dev=12.4 cuda-cudart-static=12.4 cuda-cccl=12.4 'cmake<4' ninja 'gxx_linux-64=12'
    fi
fi
if [[ ! -d "$vendor_root/.git" ]]; then
    git clone https://github.com/Stability-AI/stable-point-aware-3d.git "$vendor_root"
fi
git -C "$vendor_root" checkout --detach fdc311b16809e6a8adc2f5a3407ebb3db1a95bd1

export PATH="$env_root/bin:$PATH"
export CUDA_HOME="$env_root"
export LD_LIBRARY_PATH="$env_root/lib${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
export CC="$env_root/bin/x86_64-conda-linux-gnu-cc"
export CXX="$env_root/bin/x86_64-conda-linux-gnu-c++"
export TORCH_CUDA_ARCH_LIST="${LOCAL_3D_CUDA_ARCH_LIST:-8.6}"
export MAX_JOBS=2
python -m pip install 'setuptools==69.5.1' 'wheel==0.45.1'
python -m pip install torch==2.5.1 torchvision==0.20.1 --index-url https://download.pytorch.org/whl/cu124 --progress-bar off
python -m pip install huggingface-hub==0.23.4 --progress-bar off

cp "$source_dir/cli.py" "$source_dir/profiles.json" "$source_dir/versions.json" "$source_dir/README.md" "$install_root/app/"
python - "$install_root" "$HOME/.local/bin/local-3d" <<'PY'
import pathlib, shlex, sys
root = pathlib.Path(sys.argv[1]).resolve()
launcher = pathlib.Path(sys.argv[2])
launcher.write_text('#!/usr/bin/env bash\nset -euo pipefail\n'
    + 'export LOCAL_3D_ROOT=' + shlex.quote(str(root)) + '\n'
    + 'export LD_LIBRARY_PATH=' + shlex.quote(str(root / 'env/lib')) + '${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}\n'
    + 'exec ' + shlex.quote(str(root / 'env/bin/python')) + ' '
    + shlex.quote(str(root / 'app/cli.py')) + ' "$@"\n')
launcher.chmod(0o755)
PY
echo "Connexion déjà disponible dans un autre terminal : $HOME/.local/bin/local-3d login"

cp "$source_dir/constraints.txt" "$install_root/app/constraints.txt"
python - "$vendor_root" "$install_root/app/requirements.txt" <<'PY'
import pathlib, sys
source = pathlib.Path(sys.argv[1], 'requirements.txt').read_text().splitlines()
# Compile the vendor's extensions separately, after installing Torch.
lines = [line for line in source if not line.startswith(('./', 'git+'))]
lines += [
    'git+https://github.com/openai/CLIP.git@d05afc436d78f1c48dc0dbf8e5980a9d471f35f6',
    'git+https://github.com/SunzeY/AlphaCLIP.git@ef9262bc539728bf8ef2dfe9c402ae12bbfcd9ff',
    'pynanoinstantmeshes==0.0.3', 'gpytoolbox==0.2.0',
]
pathlib.Path(sys.argv[2]).write_text('\n'.join(lines) + '\n')
PY
if [[ -f "$source_dir/requirements.lock.txt" ]]; then
    cp "$source_dir/requirements.lock.txt" "$install_root/app/requirements.txt"
fi
python -m pip install --no-build-isolation -c "$install_root/app/constraints.txt" -r "$install_root/app/requirements.txt" --progress-bar off
# PyTorch's CUDA wheels provide library headers outside CUDA_HOME/include.
export NVCC_PREPEND_FLAGS="$(python - "$env_root" <<'PY'
import pathlib, shlex, sys
base = pathlib.Path(sys.argv[1], 'lib/python3.10/site-packages/nvidia')
print(' '.join('-I' + shlex.quote(str(path)) for path in sorted(base.glob('*/include'))))
PY
)${NVCC_PREPEND_FLAGS:+ $NVCC_PREPEND_FLAGS}"
python -m pip install --no-build-isolation --no-deps "$vendor_root/texture_baker" "$vendor_root/uv_unwrapper" --progress-bar off

python -m pip freeze > "$install_root/app/environment-pip.lock.txt"
"$mamba" env export --explicit -p "$env_root" > "$install_root/app/environment-conda.lock.txt"
echo "Installation terminée. Authentification locale : $HOME/.local/bin/local-3d login"
echo "Puis téléchargement des poids : $HOME/.local/bin/local-3d fetch"
