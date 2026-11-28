"""Decode a user-uploaded image on the CPU; keep pixels and fix EXIF orientation."""
from io import BytesIO
from pathlib import Path
import sys
import warnings
from PIL import Image, ImageOps

Image.MAX_IMAGE_PIXELS = 25_000_000
warnings.simplefilter("error", Image.DecompressionBombWarning)
target = Path(sys.argv[1])
content = sys.stdin.buffer.read(20 * 1024 * 1024 + 1)
if len(content) > 20 * 1024 * 1024:
    raise ValueError("Image too large")
with Image.open(BytesIO(content)) as source:
    if source.format not in ("PNG", "JPEG", "WEBP") or source.width * source.height > Image.MAX_IMAGE_PIXELS:
        raise ValueError("Unsupported image")
    source.load()
    image = ImageOps.exif_transpose(source).convert("RGBA")
    image.save(target, format="PNG")
