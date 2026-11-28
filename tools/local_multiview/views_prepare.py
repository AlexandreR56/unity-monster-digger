"""Prepare the image with the existing, pinned BiRefNet in the 3D environment."""
import json
import os
from pathlib import Path
import sys

from PIL import Image

root = Path(os.environ["LOCAL_MULTIVIEW_ROOT"])
os.environ["LOCALMESH_ROOT"] = str(root)
from localmesh_engine import config
config.bootstrap()
from localmesh_engine.matting import Matter

state = json.loads((root / "models-state.json").read_text())
image = Image.open(sys.argv[1]).convert("RGB")
matte = Matter(state["sources"]["ZhengPeng7/BiRefNet_HR"]["path"])
alpha = matte.alpha(image)
box = alpha.point(lambda value: 255 if value > 127 else 0).getbbox()
if box is None:
    raise RuntimeError("Le détourage de la référence ne contient aucun sujet.")
image.putalpha(alpha)
image = image.crop(box)
size = 768
image.thumbnail((int(size * .9), int(size * .9)), Image.Resampling.LANCZOS)
canvas = Image.new("RGB", (size, size), (128, 128, 128))
canvas.paste(image, ((size - image.width) // 2, (size - image.height) // 2), image)
canvas.save(sys.argv[2])
