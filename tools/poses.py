"""Puts all pose pictures of the last round under each other: tools/poses.py <name of the sheet>"""
import glob, sys
from PIL import Image, ImageDraw
r = '_work/shots/'; fs = sorted(glob.glob(r + 'poses-*?ale.png')); im = Image.new('RGB', (1600, 210 * len(fs))); d = ImageDraw.Draw(im)
for i, f in enumerate(fs):
    a = Image.open(f).convert('RGB'); a = a.resize((1600, int(a.height * 1600 / a.width))); im.paste(a.crop((0, 0, 1600, 210)), (0, 210 * i)); d.text((4, 210 * i + 4), f.split('poses-')[1], fill=(255, 255, 0))
im.save(f'{r}{sys.argv[1]}.jpg', quality=86)
