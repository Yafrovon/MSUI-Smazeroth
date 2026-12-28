"""Puts test pictures side by side: sheet.py <out> <name> [name ...], names without .png, * allowed."""
import glob, os, re, sys
from PIL import Image, ImageDraw
root = os.path.join(os.path.dirname(__file__), '..', '_work', 'shots'); w, cols = 640, 4; h = w * 9 // 16; files = []
for n in sys.argv[2:]: files += sorted(glob.glob(os.path.join(root, n + '.png')), key=lambda f: [int(x) if x.isdigit() else x for x in re.split(r'(\d+)', f)])
sheet = Image.new('RGB', (cols * w, max(1, (len(files) + cols - 1) // cols) * h))
for i, f in enumerate(files):
    im = Image.open(f).convert('RGB').resize((w, h)); ImageDraw.Draw(im).text((6, 6), os.path.basename(f)[:-4], fill='white'); sheet.paste(im, (i % cols * w, i // cols * h))
sheet.save(os.path.join(root, sys.argv[1] + '.jpg'), quality=88); print(len(files), 'pictures')
