import glob, sys
from PIL import Image
c, tag, p = sys.argv[1:4]; r = '_work/shots/'; w, h = 640, 440; im = Image.new('RGB', (w * 3, h * 3))
for k in range(9):
    f = sorted(glob.glob(f'{r}{c}-{tag}*fine-{p}-{k}.png'), key=lambda x: -__import__('os').path.getmtime(x))
    if f: a = Image.open(f[0]).convert('RGB'); W, H = a.size; im.paste(a.crop((int(W * .18), int(H * .12), int(W * .82), int(H * .92))).resize((w, h)), (k % 3 * w, k // 3 * h))
im.save(f'{r}film-{c}-{p}.jpg', quality=86)
