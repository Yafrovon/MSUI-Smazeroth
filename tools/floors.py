"""Four pictures of every floor move of the bosses under each other: tools/floors.py <name of the sheet> <part of the file names>…"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont
name, want = sys.argv[1], sys.argv[2:]; root = '_work/shots/'; w, h = 480, 290; font = ImageFont.truetype('arial.ttf', 18)
rows = sorted({os.path.basename(f).split('floor-')[1][:-6] for f in glob.glob(f'{root}*floor-*-a.png')}); rows = [r for r in rows if not want or any(x in r for x in want)]
sheet = Image.new('RGB', (w * 4, h * len(rows))); pen = ImageDraw.Draw(sheet)
for y, r in enumerate(rows):
    for x, k in enumerate('abcd'):
        f = sorted(glob.glob(f'{root}*floor-{r}-{k}.png'), key=os.path.getmtime)
        if f: a = Image.open(f[-1]).convert('RGB'); W, H = a.size; sheet.paste(a.crop((int(W * .06), int(H * .06), int(W * .94), int(H * .94))).resize((w, h)), (x * w, y * h))
    pen.text((8, y * h + 6), r.replace('_', ' '), fill='white', font=font, stroke_width=2, stroke_fill='black')
sheet.save(f'{root}{name}.jpg', quality=88); print(name, len(rows))
