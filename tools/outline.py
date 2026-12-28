"""Turns the measured floor of a room into the outline the rules fight in, and writes src/Legends.Core/Duel/Rooms.cs.
First: bash tools/try.sh --try=scout --realm=NAME --fine --half=40. Then: python tools/outline.py. A picture of every outline goes to _work/tmp/outline-NAME.png.
A cell is floor when one can step onto it from the next one and no stone stands beside it. Doors narrower than twice `gate` are shut."""
import math, os
from collections import deque
from PIL import Image, ImageDraw
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CELL = .5
# How far from the middle, how wide a way out has to be to count as floor, how much a step may rise, how far floor may lie above or below the middle, and where the middle of the room is, seen from where it was measured.
ROOMS = {
    'monastery': dict(far=30, gate=2.0, step=.45, low=1.2, high=1.2, at=(0, 0)),
    'stratholme': dict(far=34, gate=2.0, step=.45, low=1.5, high=1.5, at=(0, 0)),
    'spire': dict(far=60, gate=2.0, step=.45, low=1.5, high=1.5, at=(0, 0)),
    # Everything below 1.05 yards lies under the lava. What is left is a ledge in the shape of a C, with the Firelord in the middle of it.
    'moltencore': dict(far=44, gate=1.4, step=.60, low=-1.05, high=3.4, at=(0, 0), start=(-20, 0)),
}

def near(cells, r):
    """Every cell that has one of these within r."""
    n = int(math.ceil(r / CELL)); disc = [(i, j) for i in range(-n, n + 1) for j in range(-n, n + 1) if (i * i + j * j) * CELL * CELL <= r * r + 1e-6]
    return {(x + i, z + j) for x, z in cells for i, j in disc}

def rings(cells):
    """The edges around a set of cells, as closed lines."""
    go = {}
    for x, z in cells:
        for a, b, n in (((x, z), (x + 1, z), (x, z - 1)), ((x + 1, z), (x + 1, z + 1), (x + 1, z)), ((x + 1, z + 1), (x, z + 1), (x, z + 1)), ((x, z + 1), (x, z), (x - 1, z))):
            if n not in cells: go.setdefault(a, []).append(b)
    out = []
    while go:
        start = next(iter(go)); line = [start]; at = start
        while True:
            ways = go[at]; to = ways.pop()
            if not ways: del go[at]
            if to == start: break
            line.append(to); at = to
        out.append(line)
    return out

def simpler(line, eps):
    """Douglas and Peucker, for a closed line."""
    def run(p):
        if len(p) < 3: return p
        (ax, az), (bx, bz) = p[0], p[-1]; n = math.hypot(bx - ax, bz - az) or 1e-9; best, k = -1, 0
        for i in range(1, len(p) - 1):
            x, z = p[i]; d = abs((bx - ax) * (az - z) - (ax - x) * (bz - az)) / n if n > 1e-6 else math.hypot(x - ax, z - az)
            if d > best: best, k = d, i
        return [p[0], p[-1]] if best <= eps else run(p[:k + 1])[:-1] + run(p[k:])
    half = max(range(len(line)), key=lambda i: math.dist(line[0], line[i])); return run(line[:half + 1])[:-1] + run(line[half:] + [line[0]])[:-1]

def smooth(line, n=2):
    k = len(line); return [(sum(line[(i + d) % k][0] for d in range(-n, n + 1)) / (2 * n + 1), sum(line[(i + d) % k][1] for d in range(-n, n + 1)) / (2 * n + 1)) for i in range(k)]

def room(name, o):
    rows = [l.split() for l in open(f'_work/world/{name}/floor.txt')]; half = len(rows) // 2; cx, cz = o['at']; floor = {}; walls = set()
    for j, row in enumerate(rows):
        for i, t in enumerate(row):
            x, z = i - half, j - half
            if t == 'x' or math.hypot(x * CELL - cx, z * CELL - cz) > o['far']: continue
            h = float(t.rstrip('w'))
            if -o['low'] <= h <= o['high']: floor[x, z] = h
            if t.endswith('w'): walls.add((x, z))
    # From the middle outward, step by step. In the Molten Core the middle is lava, so it begins on the ledge.
    start = (round(cx / CELL), round(cz / CELL))
    if o.get('start'): start = tuple(round(v / CELL) for v in o['start'])
    open_ = {c for c in floor if c not in walls}
    if start not in open_: start = min(open_, key=lambda c: math.dist(c, start))
    seen = {start}; todo = deque(seen)
    while todo:
        c = todo.popleft()
        for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = c[0] + d[0], c[1] + d[1]
            if n in open_ and n not in seen and abs(floor[n] - floor[c]) <= o['step']: seen.add(n); todo.append(n)
    # Narrow ways are closed: only what is still there after a wide body has been everywhere belongs to the room.
    box = {(x, z) for x in range(-half - 1, half + 2) for z in range(-half - 1, half + 2)}; core = box - near(box - seen, o['gate']); part = set(); s = min(core, key=lambda c: math.dist(c, start)); part.add(s); todo = deque([s])
    while todo:
        c = todo.popleft()
        for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = c[0] + d[0], c[1] + d[1]
            if n in core and n not in part: part.add(n); todo.append(n)
    keep = near(part, o['gate']) & seen; lines = sorted(rings(keep), key=len, reverse=True); outer = simpler(smooth(lines[0]), .7); pillars = []
    for l in lines[1:]:
        x = sum(p[0] for p in l) / len(l); z = sum(p[1] for p in l) / len(l); r = sum(math.dist(p, (x, z)) for p in l) / len(l)
        if len(l) >= 8: pillars.append((x * CELL, z * CELL, r * CELL))
    line = [(x * CELL, z * CELL) for x, z in outer]; k = 9; im = Image.new('RGB', (half * k, half * k), (18, 16, 20)); d = ImageDraw.Draw(im); to = lambda x, z: ((x / CELL + half) * k / 2, (z / CELL + half) * k / 2)
    for (x, z), h in floor.items(): a = to(x * CELL, z * CELL); c = (70, 100, 70) if (x, z) in keep else (110, 60, 50) if (x, z) in walls else (60, 60, 80); d.rectangle([a[0], a[1], a[0] + k / 2, a[1] + k / 2], fill=c)
    d.polygon([to(*p) for p in line], outline=(255, 220, 90)); [d.ellipse([*to(x - r, z - r), *to(x + r, z + r)], outline=(255, 120, 60)) for x, z, r in pillars]; a = to(0, 0); d.ellipse([a[0] - 4, a[1] - 4, a[0] + 4, a[1] + 4], fill=(255, 255, 255)); im.save(f'_work/tmp/outline-{name}.png')
    print(f"{name}: {len(line)} corners, {len(keep) * CELL * CELL:.0f} square yards, pillars {[tuple(round(v, 1) for v in p) for p in pillars]}, x {min(p[0] for p in line):.0f} to {max(p[0] for p in line):.0f}, z {min(p[1] for p in line):.0f} to {max(p[1] for p in line):.0f}"); return line, pillars

if __name__ == '__main__':
    os.makedirs('_work/tmp', exist_ok=True); text = ['using System.Numerics;', 'namespace Legends.Duel;', '', '/// <summary>The rooms of the campaign as the rules see them. Written by tools/outline.py from the floors of the client\'s own buildings; not meant to be changed by hand.</summary>', 'static class Rooms', '{', '    public static readonly Dictionary<string, (float[] Line, (float X, float Z, float R)[] Pillars)> All = new()', '    {']
    for name, o in ROOMS.items():
        if not os.path.exists(f'_work/world/{name}/floor.txt'): print(name, 'has not been measured'); continue
        line, pillars = room(name, o); f = lambda v: f'{v:.1f}'.replace('-0.0', '0.0') + 'f'; text.append(f'        ["{name}"] = ([{", ".join(f(v) for p in line for v in p)}],'); text.append(f'            [{", ".join(f"({f(x)}, {f(z)}, {f(r)})" for x, z, r in pillars)}]),')
    open('src/Legends.Core/Duel/Rooms.cs', 'w', newline='\n').write('\n'.join(text + ['    };', '}', '']))
