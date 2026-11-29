"""Slice the supplied painted sheets into runtime sprites and one ground atlas."""
from pathlib import Path
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'art-source/environments/cemetery/2d/world-polish'
OUTPUT = ROOT / 'Assets/MonsterDigger/Art/Cemetery/Polish'
OUTPUT.mkdir(exist_ok=True, parents=True)


def read(prefix):
    (image,) = SOURCE.glob(prefix + '*.png')
    return Image.open(image).convert('RGBA')


def tiles(prefix, columns, rows):
    image = read(prefix)
    for y in range(rows):
        for x in range(columns):
            region = image.crop((x * image.width // columns, y * image.height // rows,
                                 (x + 1) * image.width // columns, (y + 1) * image.height // rows))
            yield region.crop(region.getchannel('A').getbbox())


def framed(image, size, padding):
    result = Image.new('RGBA', (size, size))
    image = ImageOps.contain(image, (size - padding * 2, size - padding * 2), Image.Resampling.LANCZOS)
    result.paste(image, ((size - image.width) // 2, (size - image.height) // 2))
    return result


atlas = Image.new('RGBA', (1024, 512))
sources = [
    list(tiles('Planche de neuf ombres', 3, 3))[:2],
    list(tiles('Planche de six touffes', 2, 3)),
    list(tiles('Planche de mousses', 2, 2)),
    list(tiles('Planche de racines', 2, 2)),
    list(tiles('Planche d’éléments', 2, 2)),
    list(tiles('Planche de rochers', 2, 3)),
    list(tiles('Planche de squelettes', 2, 2)),
]
for i, image in enumerate(item for group in sources for item in group):
    if i < 2:
        # Keep the painted alpha and a cool tint with a stronger core rather than grey fog.
        shadow = Image.new('RGBA', image.size, (20, 13, 35, 0))
        shadow.putalpha(image.getchannel('A'))
        image = shadow
    atlas.paste(framed(image, 128, 5), (i % 8 * 128, i // 8 * 128))
atlas.save(OUTPUT / 'GroundDetails.png')
for name, prefix in [('Discovery', 'Marqueur de découverte'), ('Dust', 'Explosion de poussière')]:
    image = read(prefix)
    framed(image.crop(image.getchannel('A').getbbox()), 256, 6).save(OUTPUT / (name + '.png'))
for i, image in enumerate(tiles('Quatre monticules', 2, 2)):
    framed(image, 256, 6).save(OUTPUT / f'Mound{i + 1}.png')
