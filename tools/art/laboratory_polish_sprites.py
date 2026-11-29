"""Prepare independent laboratory sprites from the supplied transparent plates."""

from pathlib import Path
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


cut('WorkbenchFrame', 1, (900, 600))
cut('AnatomyFrame', 5, (256, 256))
cut('TabRest', 4, (192, 164), (.33, 0, .662, 1))
cut('TabGold', 4, (192, 164), (.662, 0, 1, 1))
cut('ReviveFace', 6, (760, 224), (.12, 0, .88, .299))
cut('TitlePlaque', 9, (720, 240))
