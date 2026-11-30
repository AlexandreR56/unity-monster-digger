"""Prepare independent laboratory sprites from the supplied transparent plates."""

from pathlib import Path
import sys
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'art-source/environments/laboratory/interface/polish-v2'
TARGET = ROOT / 'Assets/MonsterDigger/Art/Creatures/PolishUI'
TARGET.mkdir(parents=True, exist_ok=True)


def cut(label, number, size, box=(0., 0., 1., 1.)):
    (path,) = SOURCE.glob(f'*-{number}.png')
    im = Image.open(path).convert('RGBA')
    x0, y0, x1, y1 = box
    im = im.crop((int(x0 * im.width), int(y0 * im.height), int(x1 * im.width), int(y1 * im.height)))
    alpha = im.getchannel('A').point(lambda value: 255 if value >= 18 else 0)
    im = im.crop(alpha.getbbox())
    im.thumbnail(size, Image.Resampling.LANCZOS)
    im.save(TARGET / (label + '.png'))


if '--gauges-only' not in sys.argv:
    cut('WorkbenchFrame', 1, (900, 600))
    cut('AnatomyFrame', 5, (256, 256))
    cut('TabRest', 4, (192, 164), (.33, 0, .662, 1))
    cut('TabGold', 4, (192, 164), (.662, 0, 1, 1))
    cut('ReviveFace', 6, (760, 224), (.12, 0, .88, .299))
    cut('TitlePlaque', 9, (720, 240))

cut('GaugeTrack', 6, (360, 72), (236/384, 201/256, 341/384, 230/256))
cut('GaugeHealth', 6, (100, 64), (235/384, 173/256, 270/384, 199/256))
cut('GaugeSpeed', 6, (100, 64), (270/384, 173/256, 305/384, 199/256))
cut('GaugePower', 6, (100, 64), (305/384, 173/256, 340/384, 199/256))
