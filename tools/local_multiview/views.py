"""Joint, camera-conditioned image-to-multiview generation on the local GPU."""
import argparse
from datetime import datetime, timezone
import fcntl
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time

APP = Path(__file__).resolve().parent
ROOT = Path(os.environ.get("LOCAL_MULTIVIEW_ROOT", APP.parent))
CONFIG = json.loads((APP / "views-models.json").read_text())
GPU_LOCK = Path(os.environ.get("LOCAL_ART_GPU_LOCK", Path.home() / ".local/share/local-art/gpu.lock"))
CAMERAS = {"front": 0, "left": 90, "back": 180, "right": 270}


def write(path, value):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n")
    temporary.replace(path)


def engine_error(output):
    with (output / "engine.log").open("rb") as log:
        log.seek(max(0, log.seek(0, 2) - 16384))
        lines = log.read().decode("utf-8", errors="replace").splitlines()
    return next((line[-600:] for line in reversed(lines) if "Error:" in line or "Exception:" in line), "Lire engine.log.")


def fetch():
    from huggingface_hub import snapshot_download
    state = {"status": "downloading", "detail": "Téléchargement MV-Adapter / SDXL", "sources": {}}
    path = ROOT / "views-state.json"
    write(path, state)
    try:
        for name in ("base", "vae", "adapter"):
            spec = CONFIG[name]
            state["detail"] = "Téléchargement multivue : " + spec["repo"]
            write(path, state)
            patterns = ["*.json", "tokenizer/*", "tokenizer_2/*", "*/*.fp16.safetensors"] if name == "base" else \
                ["config.json", "diffusion_pytorch_model.safetensors"] if name == "vae" else \
                ["mvadapter_i2mv_sdxl.safetensors", "README.md"]
            location = snapshot_download(spec["repo"], revision=spec["revision"], allow_patterns=patterns,
                                         cache_dir=str(ROOT / "models/views"), max_workers=2)
            state["sources"][name] = {**spec, "path": location}
            write(path, state)
        state.update(status="ready", detail="MV-Adapter : poids téléchargés")
    except Exception as error:
        state.update(status="failed", detail=str(error))
        raise
    finally:
        write(path, state)


def generate(args):
    state = json.loads((ROOT / "views-state.json").read_text())
    if state["status"] != "ready":
        raise RuntimeError("Installer les poids multivues avec tools/local_multiview/install_views.sh.")
    source = args.image.expanduser().resolve()
    prompt = args.prompt_file.read_text().strip()
    if not source.is_file() or not prompt:
        raise ValueError("Une image et un prompt non vide sont nécessaires.")
    output = args.output.expanduser().resolve()
    # The studio creates the variant directory before handing it to this worker.
    output.mkdir(parents=True, exist_ok=True)
    if (output / "manifest.json").exists() or any((output / name).exists() for name in CAMERAS):
        raise ValueError("Cette série contient déjà des sorties ; créer une nouvelle variante.")
    manifest = {"kind": "references", "model": "MV-Adapter · SDXL", "status": "queued",
                "created_utc": datetime.now(timezone.utc).isoformat(), "seed": args.seed,
                "source": str(source), "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                "cameras": CAMERAS, "elevation": 0, "projection": "orthographic", "size": 768,
                "steps": 50, "cfg": 3.0, "reference_conditioning_scale": 1.0,
                "prompt": prompt, "source_commit": CONFIG["source_commit"],
                "model_sources": state["sources"], "approved_by_user": False, "candidates": []}
    write(output / "manifest.json", manifest)
    GPU_LOCK.parent.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    try:
        with GPU_LOCK.open("w") as lock:
            fcntl.flock(lock, fcntl.LOCK_EX)
            manifest["status"] = "generating"
            write(output / "manifest.json", manifest)
            with (output / "engine.log").open("wb") as log:
                command = [ROOT / "env/bin/python", APP / "views_prepare.py", source, output / "reference.png"]
                prepared = subprocess.run(list(map(str, command)), stdout=log, stderr=subprocess.STDOUT)
                if prepared.returncode:
                    raise RuntimeError("Détourage multivue : " + engine_error(output))
                process = subprocess.run([sys.executable, str(APP / "views.py"), "_generate",
                                          "--image", str(output / "reference.png"), "--prompt-file", str(args.prompt_file.resolve()),
                                          "--output", str(output), "--seed", str(args.seed)], stdout=log, stderr=subprocess.STDOUT)
            if process.returncode:
                raise RuntimeError("MV-Adapter : " + engine_error(output))
            for view, angle in CAMERAS.items():
                file = output / view / "image.png"
                if not file.is_file():
                    raise RuntimeError("MV-Adapter n’a pas produit la vue " + view)
                manifest["candidates"].append({"view": view, "azimuth": angle, "image": str(file.relative_to(output)),
                                               "sha256": hashlib.sha256(file.read_bytes()).hexdigest()})
            manifest["status"] = "generated_awaiting_review"
    except BaseException as error:
        manifest.update(status="failed", error_message=str(error), error_type=type(error).__name__)
        raise
    finally:
        manifest["seconds"] = round(time.monotonic() - started, 2)
        write(output / "manifest.json", manifest)


def render(args):
    # Deliberately import only the image pipeline, not the vendor's optional mesh
    # utilities / renderer. Camera controls follow its official I2MV recipe.
    import torch
    from PIL import Image
    from diffusers import AutoencoderKL
    sys.path.insert(0, str(ROOT / "vendor/MV-Adapter"))
    from mvadapter.pipelines.pipeline_mvadapter_i2mv_sdxl import MVAdapterI2MVSDXLPipeline
    from mvadapter.schedulers.scheduling_shift_snr import ShiftSNRScheduler

    sources = json.loads((ROOT / "views-state.json").read_text())["sources"]
    vae = AutoencoderKL.from_pretrained(sources["vae"]["path"], torch_dtype=torch.float16, local_files_only=True)
    pipe = MVAdapterI2MVSDXLPipeline.from_pretrained(sources["base"]["path"], vae=vae, variant="fp16",
                                                   torch_dtype=torch.float16, local_files_only=True,
                                                   add_watermarker=False)
    pipe.scheduler = ShiftSNRScheduler.from_scheduler(pipe.scheduler, shift_mode="interpolated", shift_scale=8.0)
    # The trained adapter supplies all additional MV/reference attention weights.
    # Skip their temporary initialization from copies of the full UNet state.
    pipe.init_custom_adapter(num_views=4, copy_attn_weights=False)
    pipe.load_custom_adapter(sources["adapter"]["path"], weight_name="mvadapter_i2mv_sdxl.safetensors", local_files_only=True)
    # Newly installed attention processors start in FP32 even when the base UNet
    # was loaded in FP16. Match the official recipe before moving image modules.
    pipe.to(dtype=torch.float16)
    pipe.enable_vae_slicing()
    pipe.enable_vae_tiling()
    # Accelerate's UNet hook recursively copies dictionaries, losing the mutable
    # reference-attention cache that MV-Adapter fills on its first UNet pass.
    # Encode text separately, move its encoders back to CPU, then keep the image
    # modules resident. This retains the full trained image/reference attention.
    pipe.text_encoder.to("cuda")
    pipe.text_encoder_2.to("cuda")
    with torch.inference_mode():
        embeddings = pipe.encode_prompt(args.prompt_file.read_text(), device=torch.device("cuda"),
                                        do_classifier_free_guidance=True,
                                        negative_prompt="watermark, text, cropped, extra limbs, deformed, blurry, low quality, action pose")
    pipe.text_encoder.to("cpu")
    pipe.text_encoder_2.to("cpu")
    torch.cuda.empty_cache()
    pipe.unet.to("cuda")
    pipe.vae.to("cuda")
    pipe.cond_encoder.to(device="cuda", dtype=torch.float16)
    # Official orthographic conditioning concatenates the world view direction
    # and unit camera position, expanded as six constant image channels. The
    # recipe subtracts 90 degrees from user-facing azimuths (front = world -Y).
    angles = torch.tensor(list(CAMERAS.values()), device="cuda", dtype=torch.float32).sub(90).deg2rad()
    position = torch.stack((angles.cos(), angles.sin(), torch.zeros_like(angles)), dim=1)
    control = torch.cat((-position, position), dim=1)[:, :, None, None].expand(-1, -1, 768, 768)
    control = ((control + 1) / 2).clamp(0, 1)
    def progress(_pipe, index, _timestep, values):
        write(args.output / "progress.json", {"stage": "Quatre rotations cohérentes · MV-Adapter", "fraction": (index + 1) / 50})
        return values
    with torch.inference_mode():
        images = pipe(prompt_embeds=embeddings[0], negative_prompt_embeds=embeddings[1],
                      pooled_prompt_embeds=embeddings[2], negative_pooled_prompt_embeds=embeddings[3],
                      height=768, width=768, num_inference_steps=50,
                      guidance_scale=3.0, num_images_per_prompt=4, control_image=control,
                      control_conditioning_scale=1.0, reference_image=Image.open(args.image).convert("RGB"),
                      reference_conditioning_scale=1.0, generator=torch.Generator(device="cuda").manual_seed(args.seed),
                      callback_on_step_end=progress).images
    if len(images) != 4:
        raise RuntimeError("Le moteur doit produire exactement quatre vues.")
    for name, image in zip(CAMERAS, images):
        folder = args.output / name
        folder.mkdir()
        image.save(folder / "image.png")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("fetch", "generate", "_generate"))
    parser.add_argument("--image", type=Path)
    parser.add_argument("--prompt-file", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--seed", type=int, default=56)
    args = parser.parse_args()
    if args.command == "fetch":
        fetch()
    elif args.command == "generate":
        generate(args)
    else:
        render(args)
