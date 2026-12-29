"""Turns the measured floor of a room into the outline the rules fight in, and writes src/Legends.Core/Duel/Rooms.cs.
First: bash tools/try.sh --try=scout --realm=NAME --rooms=NAME,NAME. Then: python tools/outline.py [NAME …], or without names for all of them. A picture of every outline goes to _work/tmp/outline-NAME.png.
A cell is floor when one can step onto it from the next one and no stone stands beside it. Doors narrower than twice `gate` are shut."""
import glob, math, os, re, sys
from collections import deque
from multiprocessing import Pool
from PIL import Image, ImageDraw
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CELL = .5
# How far from the middle, how wide a way out has to be to count as floor, how much a step may rise, how far floor may lie above or below the middle, and where the middle of the room is, seen from where it was measured.
ROOMS = {
    'monastery': dict(far=30, gate=2.0, step=.45, low=1.2, high=1.2, at=(0, 0), post=(0, 9), door=(0, -5)),
    'stratholme': dict(far=34, gate=2.0, step=.45, low=1.5, high=1.5, at=(0, 0), post=(22, 3), door=(6, 3)),
    'spire': dict(far=60, gate=2.0, step=.45, low=1.5, high=1.5, at=(0, 0), post=(0, 8), door=(0, 24)),
    # Everything below 1.05 yards lies under the lava. What is left is a ledge in the shape of a C, with the Firelord in the middle of it.
    'moltencore': dict(far=44, gate=1.4, step=.60, low=-1.05, high=3.4, at=(0, 0), start=(-20, 0), post=(1, 4), door=(-4, -15)),
}
# What holds for every other room, and what is different in some of them. `post` and `door`: where the boss stands and where one comes in, if that is not to be found by itself.
USUAL = dict(far=68, gate=3.0, step=.45, low=2.5, high=2.5, at=(0, 0))
OWN = {
    'vancleef': dict(far=44, gate=1.6, start=(0, 14), post=(6, -21), door=(-7, -21)), 'arugal': dict(gate=2.0), 'gandling': dict(gate=2.0), 'thaurissan': dict(far=60, step=.7, low=9, start=(-20, 0), at=(-14, 0)), 'mandokir': dict(far=50, low=5, high=3), 'aeonus': dict(step=1.1, start=(0, 30), at=(0, 22), far=50), 'geddon': dict(gate=2.0),
    'curator': dict(seek=True), 'patchwerk': dict(gate=6.5, post=(8, 12), door=(-7, 12)), 'bladesedge': dict(far=62, gate=2.0), 'lordaeron': dict(far=62, gate=2.0, at=(-22, 0), start=(0, 0)),
    'kazzak': dict(seek=True, far=60, low=8, high=8, step=.6, start=(-18, 10)), 'winterchill': dict(far=60, low=10, high=10), 'archimonde': dict(far=60, low=10, high=10), 'azuregos': dict(far=60, low=8, high=8), 'azgalor': dict(far=60, low=8, high=8),
    # In the middle of these stands somebody who never moves.
    'cthun': dict(post=(-5.4, -8.8), fixed=True), 'kiljaeden': dict(post=(0, 0), fixed=True), 'murmur': dict(post=(56, 0), door=(36, 0), at=(10, 0), far=70, fixed=True),
}
def measured(name): return next(iter(glob.glob(f'_work/world/*/floor-{name}.txt')), f'_work/world/{name}/floor.txt')
for boss in re.findall(r'^        new\("(\w+)", ".*Pack = ', open('godot/scripts/Place.cs', encoding='utf-8').read(), re.M) + ['bladesedge', 'lordaeron']: ROOMS[boss] = USUAL | OWN.get(boss, {})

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

def seg(p, a, b):
    ex, ez = b[0] - a[0], b[1] - a[1]; t = max(0, min(1, ((p[0] - a[0]) * ex + (p[1] - a[1]) * ez) / ((ex * ex + ez * ez) or 1e-9))); return math.dist(p, (a[0] + ex * t, a[1] + ez * t))

def smooth(line, n=2):
    k = len(line); return [(sum(line[(i + d) % k][0] for d in range(-n, n + 1)) / (2 * n + 1), sum(line[(i + d) % k][1] for d in range(-n, n + 1)) / (2 * n + 1)) for i in range(k)]

def room(name, o):
    rows = [l.split() for l in open(measured(name))]; half = len(rows) // 2; cx, cz = o['at']; floor = {}; walls = set()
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
    # Where the boss stands: near the place it has in the game, but with room around it. One comes in some way off, in sight of it.
    def clear(p, cap): return min(cap, min(seg(p, line[i - 1], line[i]) for i in range(len(line))), *(math.dist(p, (x, z)) - r for x, z, r in pillars), 99)
    spots = [(x * CELL, z * CELL) for x, z in keep if x % 2 == 0 and z % 2 == 0]; post, door = o.get('post'), o.get('door')
    if post is None: post = max(spots, key=lambda p: clear(p, 8) - math.dist(p, (cx, cz)) * .12)
    def seen_(a, b): n = int(math.dist(a, b) * 2) + 1; return all((round((a[0] + (b[0] - a[0]) * i / n) / CELL), round((a[1] + (b[1] - a[1]) * i / n) / CELL)) in keep for i in range(n + 1))
    # The camera looks at the two from the side, so there has to be room on one side of the line between them.
    def side(p):
        mx, mz = (p[0] + post[0]) / 2, (p[1] + post[1]) / 2; n = math.dist(p, post) or 1; wx, wz = -(p[1] - post[1]) / n, (p[0] - post[0]) / n; best = 0
        for s in (1, -1):
            f = 0
            while f < 27 and (round((mx + wx * s * f) / CELL), round((mz + wz * s * f) / CELL)) in keep: f += 1
            best = max(best, f)
        return best
    # Among pillars both places are looked for together: from where, on one side, does one see both of them, also when one goes round a little?
    if o.get('seek'):
        def free(a, w, far): return next((i for i in range(far) if (round((a[0] + w[0] * i) / CELL), round((a[1] + w[1] * i) / CELL)) not in keep), far)
        def view(a, b):
            mx, mz = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2; turn = math.atan2(b[1] - a[1], b[0] - a[0]); best = 0
            for s in (1, -1):
                total = 0
                for t in range(-40, 41, 10):
                    c = mx + 22 * math.cos(turn + s * math.pi / 2 + math.radians(t)), mz + 22 * math.sin(turn + s * math.pi / 2 + math.radians(t))
                    for q in (a, b): n = math.dist(q, c); total += min(18, free(q, ((c[0] - q[0]) / n, (c[1] - q[1]) / n), 18))
                best = max(best, total / 18)
            return best
        few = [p for p in spots if round(p[0] / CELL) % 8 == 0 and round(p[1] / CELL) % 8 == 0 and clear(p, 5) >= 3]
        post, door = max(((a, b) for a in few for b in few if 11 < math.dist(a, b) < 17 and seen_(a, b)), key=lambda ab: view(*ab) * .5 + clear(ab[0], 6) * .8 + clear(ab[1], 4) * .4)
    if door is None: door = max((p for p in spots if 9 < math.dist(p, post) < 19 or o.get('fixed')), key=lambda p: clear(p, 4) - abs(math.dist(p, post) - 14) * .5 + (0 if o.get('fixed') else side(p) * .22) - (0 if o.get('fixed') or seen_(p, post) else 50), default=max(spots, key=lambda p: math.dist(p, post)))
    for p, c in ((post, (255, 80, 220)), (door, (90, 220, 255))): a = to(*p); d.ellipse([a[0] - 7, a[1] - 7, a[0] + 7, a[1] + 7], fill=c)
    im.save(f'_work/tmp/outline-{name}.png')
    print(f"{name}: {len(line)} corners, {len(keep) * CELL * CELL:.0f} square yards, pillars {[tuple(round(v, 1) for v in p) for p in pillars]}, x {min(p[0] for p in line):.0f} to {max(p[0] for p in line):.0f}, z {min(p[1] for p in line):.0f} to {max(p[1] for p in line):.0f}"); return line, pillars, post, door

def one(name):
    try: return name, room(name, ROOMS[name])
    except Exception as e: print(f'{name}: {type(e).__name__} {e}'); return name, None

if __name__ == '__main__':
    os.makedirs('_work/tmp', exist_ok=True); part = '--part' in sys.argv; names = [a for a in sys.argv[1:] if a[0] != '-'] or list(ROOMS); some = names != list(ROOMS); there = [n for n in names if os.path.exists(measured(n))]
    if len(there) < len(names): print('not measured yet:', *[n for n in names if n not in there])
    with Pool(8) as pool: done = [(n, r) for n, r in pool.map(one, there, chunksize=1) if r]
    # Twelve pictures on a sheet, to look them over.
    for k in range(0, len(done), 12):
        sheet = Image.new('RGB', (4 * 400, 3 * 400))
        for i, (n, _) in enumerate(done[k:k + 12]): im = Image.open(f'_work/tmp/outline-{n}.png').resize((396, 396)); ImageDraw.Draw(im).text((8, 6), n, fill=(255, 255, 255), font_size=22); sheet.paste(im, (i % 4 * 400, i // 4 * 400))
        sheet.save(f'_work/tmp/outlines-{k // 12}.png')
    if some: sys.exit()
    if len(done) < len(ROOMS) and not part: sys.exit('Rooms.cs stays as it is: some are missing.')
    f = lambda v: f'{v:.1f}'.replace('-0.0', '0.0') + 'f'; text = ['namespace Legends.Duel;', '', '/// <summary>The rooms of the campaign as the rules see them: the outline, what stands in it, where the boss is and where one comes in. Written by tools/outline.py from the floors of the client\'s own buildings; not meant to be changed by hand.</summary>', 'static class Rooms', '{', '    public static readonly Dictionary<string, (float[] Line, (float X, float Z, float R)[] Pillars, (float X, float Z) Post, (float X, float Z) Door)> All = new()', '    {']
    for name, (line, pillars, post, door) in done: text.append(f'        ["{name}"] = ([{", ".join(f(v) for p in line for v in p)}],'); text.append(f'            [{", ".join(f"({f(x)}, {f(z)}, {f(r)})" for x, z, r in pillars)}], ({f(post[0])}, {f(post[1])}), ({f(door[0])}, {f(door[1])})),')
    open('src/Legends.Core/Duel/Rooms.cs', 'w', newline='\n').write('\n'.join(text + ['    };', '}', '']))
