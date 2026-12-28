"""Puts gallery pictures under each other: tools/gallery.py <class> <tag> <name of the sheet>. Rows are effects, columns moments."""
import glob, re, sys
from PIL import Image, ImageDraw, ImageFont
cls, tag, name = sys.argv[1:4]; root = '_work/shots/'; rows = {}
for f in glob.glob(f'{root}{cls}-{tag}-*gal-*.png'):
    m = re.search(r'gal-(.+)-(\d)\.png$', f.replace('\\', '/')); rows.setdefault(m[1], {})[int(m[2])] = f
w, h = 480, 300; sheet = Image.new('RGB', (w * 4, h * len(rows))); pen = ImageDraw.Draw(sheet); font = ImageFont.truetype('arial.ttf', 20)
for y, (k, shots) in enumerate(sorted(rows.items(), key=lambda r: min(__import__('os').path.getmtime(f) for f in r[1].values()))):
    for x, f in shots.items():
        a = Image.open(f).convert('RGB'); W, H = a.size; sheet.paste(a.crop((int(W * .14), int(H * .14), int(W * .86), int(H * .94))).resize((w, h)), (x * w, y * h))
    pen.text((8, y * h + 6), k, fill='white', font=font, stroke_width=2, stroke_fill='black')
sheet.save(f'{root}{name}.jpg', quality=86); print(name, list(rows))
