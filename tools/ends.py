"""Pictures of string endings under each other, four moments each: tools/ends.py <class> <tag> <name of the sheet> <path-skill>…"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont
cls, tag, name, ends = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]; root = '_work/shots/'; w, h = 480, 330
sheet = Image.new('RGB', (w * 4, h * len(ends))); pen = ImageDraw.Draw(sheet); font = ImageFont.truetype('arial.ttf', 20)
for y, e in enumerate(ends):
    for x, k in enumerate('abcd'):
        f = sorted(glob.glob(f'{root}{cls}-{tag}*-end-{e}-{k}.png'), key=os.path.getmtime)
        if not f: continue
        a = Image.open(f[-1]).convert('RGB'); W, H = a.size; sheet.paste(a.crop((int(W * .18), int(H * .10), int(W * .82), int(H * .885))).resize((w, h)), (x * w, y * h))
    pen.text((8, y * h + 6), e, fill='white', font=font, stroke_width=2, stroke_fill='black')
sheet.save(f'{root}{name}.jpg', quality=88); print(name, len(ends))
