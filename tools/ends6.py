"""All endings of one tag under each other, six moments each: tools/ends6.py <class> <tag>"""
import glob, os, re, sys
from PIL import Image, ImageDraw, ImageFont
c, t = sys.argv[1:3]; root = '_work/shots/'; w, h = 400, 275; ends = []
for f in sorted(glob.glob(f'{root}{c}-{t}*-end-*-a.png')): ends.append(f[:-6])
s = Image.new('RGB', (w * 6, h * len(ends))); pen = ImageDraw.Draw(s); font = ImageFont.truetype('arial.ttf', 18)
for y, e in enumerate(ends):
    for x, k in enumerate('abcdef'):
        if not os.path.exists(f'{e}-{k}.png'): continue
        a = Image.open(f'{e}-{k}.png').convert('RGB'); W, H = a.size; s.paste(a.crop((int(W * .16), int(H * .02), int(W * .84), int(H * .85))).resize((w, h)), (x * w, y * h))
    pen.text((8, y * h + 6), re.sub('.*-end-', '', e), fill='white', font=font, stroke_width=2, stroke_fill='black')
s.save(f'{root}{c}-{t}.jpg', quality=86); print(c, t, len(ends))
