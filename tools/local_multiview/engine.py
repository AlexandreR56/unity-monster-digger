"""One isolated GPU generation process; exited before the Blender preview."""
import json
import os
from pathlib import Path
import sys

ROOT = Path(os.environ["LOCAL_MULTIVIEW_ROOT"])
os.environ["LOCALMESH_ROOT"] = str(ROOT)
os.environ.setdefault("HF_HOME", str(ROOT / "models/hf"))
os.environ.setdefault("HF_TOKEN_PATH", str(Path.home() / ".local/share/local-3d/models/huggingface/token"))
os.environ.setdefault("ATTN_BACKEND", "sdpa")
os.environ.setdefault("SPCONV_ALGO", "native")
from compat import install
install()
from localmesh_engine.pipeline import Engine, GenerateSettings
from localmesh_engine.meshops import FinishSettings

request = json.loads(Path(sys.argv[1]).read_text())
views = request["views"]
settings = GenerateSettings(images=[Path(views["front"])],
                            vues={"gauche": Path(views["left"]), "droite": Path(views["right"]), "dos": Path(views["back"])},
                            detail=request["tier"], seed=request["seed"], texture_size=1024,
                            transparency="opaque", up_axis="y", bake_normal_map=False,
                            finish=FinishSettings(target_faces=request["triangles"], topology="tri"))
engine = Engine(low_vram=True)
from localmesh_engine import matting
sources = json.loads((ROOT / "models-state.json").read_text())["sources"]
# Keep the downloaded, revision-pinned remover rather than fetching main at generation time.
matting.matter().model_id = sources["ZhengPeng7/BiRefNet_HR"]["path"]
output = Path(request["output"])


def progress(stage, fraction):
    value = {"stage": stage, "fraction": fraction}
    temporary = output / "progress.tmp"
    temporary.write_text(json.dumps(value, ensure_ascii=False))
    temporary.replace(output / "progress.json")
    print(f"{fraction:.0%} {stage}", flush=True)


result = engine.generate(settings, output, progress=progress)
(output / "result.json").write_text(json.dumps(result.as_dict(), ensure_ascii=False, indent=2) + "\n")
