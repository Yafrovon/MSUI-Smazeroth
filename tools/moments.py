"""Cuts the film of the moments to what belongs to them and makes a sheet: tools/moments.py <folder> <name> <ffmpeg> <pictures a second>"""
import re, subprocess, sys, os
from PIL import Image
out, name, ff, fps = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]); log = open(f'{out}/{name}.log', encoding='utf-8', errors='replace').read(); avi = f'{out}/{name}.avi'
a = {int(n): (t.strip(), int(f)) for n, t, f in re.findall(r'\[moment\] (\d+) (.+?) from (\d+)', log)}; b = {int(n): int(f) for n, f in re.findall(r'\[moment\] (\d+) to (\d+)', log)}; done = [n for n in a if n in b]
if not done: print(name, 'nothing filmed'); sys.exit(1)
start, end = a[done[0]][1], b[done[-1]]; subprocess.run([ff, '-v', 'error', '-y', '-i', avi, '-ss', str(start / fps), '-t', str((end - start) / fps), '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '21', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '160k', f'{out}/{name}.mp4']); many = int(os.environ.get('PICTURES', 8)); w = int(os.environ.get('WIDE', 400)); h = w * 9 // 16; sheet = Image.new('RGB', (w * many, h * len(done)))
for y, n in enumerate(done):
    s, e = a[n][1], b[n]
    for x in range(many):
        at = s + (e - s) * (x + .5) / many; f = f'{out}/_{name}.png'; subprocess.run([ff, '-v', 'error', '-y', '-ss', str((at - start) / fps), '-i', f'{out}/{name}.mp4', '-frames:v', '1', '-vf', f'scale={w}:{h}', f])
        if os.path.exists(f): sheet.paste(Image.open(f), (x * w, y * h)); os.remove(f)
sheet.save(f'{out}/{name}.jpg', quality=86); os.remove(avi); print(name, len(done), 'moments', round((end - start) / fps, 1), 's')
