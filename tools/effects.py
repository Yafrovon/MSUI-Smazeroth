"""The real spell effects of the 2.4.3 client: which model sits on the hands, flies, hits and lingers for every spell in the game, and those
models with their meshes, bones, moving textures, particle emitters and trails. Writes _work/game/effects.json and _work/game/effects/.
Usage: effects.py. data/spells.json says which spells. Lengths are yards, axes are the game's: x ahead, y up, z to the right. Times are milliseconds."""
import json, re, struct, subprocess, sys
from pathlib import Path
import clientdata as W
OUT, TMP = Path('_work/game/effects'), Path('_work/effects'); OUT.mkdir(parents=True, exist_ok=True); (TMP/'m2').mkdir(parents=True, exist_ok=True); (TMP/'png').mkdir(exist_ok=True)

# ───────────── the client's tables ─────────────
def take(names, into): W.take(names, str(into).replace('\\', '/'))
def table(name):
    b = (TMP/f'dbc/{name}.dbc').read_bytes(); _, n, f, size, _ = struct.unpack('<4s4I', b[:20]); text = b[20+n*size:]; return {struct.unpack_from('<I', b, 20+i*size)[0]: struct.unpack_from(f'<{f}I', b, 20+i*size) for i in range(n)}, lambda o: text[o:text.index(b'\0', o)].decode('latin1')
if not (TMP/'dbc/SpellVisual.dbc').exists(): (TMP/'dbc').mkdir(exist_ok=True); take([rf'DBFilesClient\{n}.dbc' for n in ('SpellVisual', 'SpellVisualKit', 'SpellVisualEffectName')], TMP/'dbc')
visuals, kits, (effects, words) = table('SpellVisual')[0], table('SpellVisualKit')[0], table('SpellVisualEffectName')
PLACES = ['head', 'chest', 'base', 'left', 'right', 'breath', 'leftweapon', 'rightweapon', 'special0', 'special1', 'special2', 'world']
def model(i):
    p = words(effects[i][2]) if i in effects else ''; return re.sub(r'\.md[xl]$', '.m2', p, flags=re.I) if p else None
used = {}                                                                                   # name -> path in the client
def name(path): n = path.split('\\')[-1][:-3].lower(); used.setdefault(n, path); return n
def kit(i): return [[place, name(model(e))] for place, e in zip(PLACES, kits[i][3:15]) if model(e)] if i in kits else []
def look(v):
    v = visuals.get(v)
    if v is None: return None
    d = dict(pre=kit(v[1]), cast=kit(v[2]), hit=kit(v[3]), state=kit(v[4]), channel=kit(v[5]), area=kit(v[24])); d['missile'] = name(model(v[7])) if v[6] and model(v[7]) else ''; return {k: x for k, x in d.items() if x} or None
# 2.4.3 Spell.dbc stores the three triggered spell IDs at columns 117-119.
LOOK, triggers = {}, {}
for row in W.rows('Spell', 'I'):
    LOOK[row[0]], triggers[row[0]] = row[122], row[117:120]
every = [dict(id=i, name=n) for g in json.load(open('data/spells.json')).values() for n, i in g.items()]; spells = {}
for s in every:
    if s['name'] in spells: continue
    d = look(LOOK.get(s['id'], 0)) or {}
    # Arcane Missiles channels a second spell that supplies the missile.
    for t in triggers.get(s['id'], ()):
        if t and 'missile' not in d and 'area' not in d and (e := look(LOOK.get(t, 0))): [d.setdefault(x, e[x]) for x in ('missile', 'hit') if x in e]
    if d: spells[s['name']] = d
# Some effects have siblings of other strengths that no spell of ours uses. Stronger ranks borrow them.
GROW = [['fire_precast_low_hand', 'fire_precast_hand', 'fire_precast_uber_hand'], ['ice_precast_low_hand', 'ice_precast_med_hand', 'ice_precast_high_hand', 'ice_precast_uber_hand'], ['holy_precast_low_hand', 'holy_precast_med_hand', 'holy_precast_high_hand', 'holy_precast_uber_hand'], ['shadow_precast_low_hand', 'shadow_precast_uber_hand'],
    ['fireball_missile_low', 'fireball_missile_high'], ['arcane_missile_lvl1', 'arcane_missile_lvl2', 'arcane_missile_lvl3', 'arcane_missile_lvl4'], ['holy_missile_low', 'holy_missile_med', 'holy_missile_high', 'holy_missile_uber'],
    ['fire_impactdd_low_chest', 'fire_impactdd_med_chest', 'fire_impactdd_high_chest', 'fire_impactdd_uber_chest'], ['fire_impactdd_high_base', 'fire_impactdd_uber_base'], ['ice_impactdd_low_chest', 'ice_impactdd_med_chest'], ['holy_impactdd_low_chest', 'holy_impactdd_med_chest', 'holy_impactdd_high_chest', 'holy_impactdd_uber_chest'], ['holy_impactdd_high_base', 'holy_impactdd_uber_base'], ['shadow_impactdd_low_chest', 'shadow_impactdd_med_chest', 'shadow_impactdd_high_chest', 'shadow_impactdd_uber_chest'], ['holy_precast_high_base', 'holy_precast_uber_base'], ['ice_precast_high_base', 'ice_precast_uber_base']]
# More that stronger ranks may add: what breaks out of the ground, and rings.
EXTRA = ['lesserheal_base', 'firenova_area', 'frost_nova_area', 'arcaneexplosion_base', 'moltenblast_missile_lvl2', 'moltenblast_missile_lvl3', 'incinerate_low_base', 'spike_low_base']
paths = {p.split('\\')[-1][:-3].lower(): p for p in map(model, effects) if p}
for f in GROW:
    for n in f[:]:
        if n in paths: name(paths[n])
        else: f.remove(n); print('no', n)

for n in EXTRA:
    if n in paths: name(paths[n])
    else: print('no', n)

# ───────────── models ─────────────
class M2:
    def __init__(m, path):
        m.b = path.read_bytes(); m.v = m.u32(4); assert m.b[:4] == b'MD20' and 256 <= m.v < 264, (path, m.v); m.tbc = m.v >= 260
        m.clock = [m.u32(m.u32(0x18)+4*i) for i in range(m.u32(0x14))]; o = m.u32(0x20); m.play = [struct.unpack_from('<HHII', m.b, o+68*i) for i in range(m.u32(0x1c))]; m.first = 0
    def u32(m, o): return struct.unpack_from('<I', m.b, o)[0]
    def u16(m, o): return struct.unpack_from('<H', m.b, o)[0]
    def f(m, o, n=1): return struct.unpack_from(f'<{n}f', m.b, o)
    def track(m, o, kind, still=None):
        """One moving value. Left out where it never differs from `still`."""
        how, clock, nr, ro, nt, to, nk, ko = struct.unpack_from('<Hh6I', m.b, o)
        if nk == 0: return None
        size, get = dict(f=(4, lambda p: m.f(p)), v=(12, lambda p: m.f(p, 3)), q=(16, lambda p: m.f(p, 4)), s=(2, lambda p: (struct.unpack_from('<h', m.b, p)[0]/32767,)), b=(1, lambda p: (float(m.b[p]),)), w=(2, lambda p: (float(m.u16(p)),)), c=(8, lambda p: tuple((x+32768 if x < 0 else x-32767)/32767 for x in struct.unpack_from('<4h', m.b, p))))[kind]
        many = 3 if how in (2, 3) else 1; a, z = 0, nk-1
        if clock < 0 and nr > m.first: a, z = struct.unpack_from('<2I', m.b, ro+8*m.first); a = min(a, nk-1); z = min(max(z, a), nk-1)
        start = m.play[m.first][2] if clock < 0 and m.play else 0; t = [max(0, m.u32(to+4*i)-start) for i in range(a, z+1)] if nt >= nk else [0]*(z-a+1); keys = [get(ko+size*many*i) for i in range(a, z+1)]
        if still is not None and all(abs(x-y) < 1e-4 for k in keys for x, y in zip(k, still)): return None
        d = dict(t=t, v=[round(x, 5) for k in keys for x in k])
        if len(t) > 1 and all(k == keys[0] for k in keys): d = dict(t=[0], v=list(keys[0]))
        if how == 0 and len(d['t']) > 1: d['step'] = True
        if clock >= 0: d['round'] = m.clock[clock] if clock < len(m.clock) else 0
        return d
def turn(t, scale=False):                      # the client has z up and y to the left
    if t: n = len(t['v'])//len(t['t']); t['v'] = [x for i in range(0, len(t['v']), n) for x in ((t['v'][i], t['v'][i+2], t['v'][i+1] if scale else -t['v'][i+1])+tuple(t['v'][i+3:i+n]))]
    return t
textures, shapes, solid = {}, {}, {}
def convert(n, play=0):
    m = M2(TMP/f'm2/{n}.m2'); m.first = next((i for i, p in enumerate(m.play) if p[0] == play), 0); d = dict(long=(m.play[m.first][3]-m.play[m.first][2]) if m.play else 0); o = m.u32(0x60); tex = []; wrap = []
    for i in range(m.u32(0x5c)):
        kind, flags, ln, lo = struct.unpack_from('<4I', m.b, o+16*i); p = m.b[lo:lo+ln].split(b'\0')[0].decode('latin1'); key = re.sub(r'[^a-z0-9]+', '_', p.lower().removesuffix('.blp').removeprefix('spells\\')) if p else ''
        if p: textures[key] = p
        tex.append(key); wrap.append(flags & 3)
    size, o = (112 if m.tbc else 108), m.u32(0x38); d['bones'] = []
    for i in range(m.u32(0x34)):
        b = o+size*i; k = 16 if m.tbc else 12; q = m.f(b+size-12, 3); flags = m.u32(b+4)
        d['bones'].append({k2: v2 for k2, v2 in dict(up=struct.unpack_from('<h', m.b, b+8)[0], at=[q[0], q[2], -q[1]], face=1 if flags & 8 else 2 if flags & 0x70 else 0, t=turn(m.track(b+k, 'v', (0, 0, 0))), r=turn(m.track(b+k+28, 'c' if m.tbc else 'q')), s=turn(m.track(b+k+56, 'v', (1, 1, 1)), True)).items() if v2 not in (None, 0) or k2 == 'up'})
    def look(o, n): return [m.u16(m.u32(o+4)+2*i) for i in range(m.u32(o))]
    d['meshes'] = []; vo = m.u32(0x48)
    if m.u32(0x4c) and m.u32(0x44):
        s = struct.unpack_from('<11I', m.b, m.u32(0x50)); step = 48 if m.tbc else 32; tl, wl, al = look(0x94, 0), look(0xa4, 0), look(0xac, 0); bl = look(0x8c, 0)
        for i in range(s[8]):
            flags, plane, shade, sub, _, colour, how, _, _, t, _, w, a = struct.unpack_from('<BbHHHhHHHHHHH', m.b, s[9]+24*i); part = struct.unpack_from('<10H', m.b, s[7]+step*sub); how1, blend = struct.unpack_from('<HH', m.b, m.u32(0x88)+4*how); idx = [m.u16(s[3]+2*(part[4]+k)) for k in range(part[5])]; own = sorted(set(idx)); to = {v: k for k, v in enumerate(own)}; e = dict(blend=blend, flags=how1, order=plane, tex=tex[tl[t]] if t < len(tl) and tl[t] < len(tex) else '', wrap=wrap[tl[t]] if t < len(tl) and tl[t] < len(tex) else 3, p=[], uv=[], b=[], w=[], i=[to[k] for k in idx])
            for v in own:
                q = vo+48*m.u16(s[1]+2*v); x, y, z = m.f(q, 3); e['p'] += [round(x, 4), round(z, 4), round(-y, 4)]; ws = m.b[q+12:q+16]; e['w'] += list(ws); e['b'] += list(m.b[q+16:q+20]); u = m.f(q+32, 2); e['uv'] += [round(u[0], 4), round(u[1], 4)]
            if len({(e['b'][k], e['w'][k]) for k in range(0, len(e['b']), 4)}) == 1 and e['w'][0] == 255: e['bone'] = e['b'][0]; del e['b'], e['w']
            if 0 <= colour < m.u32(0x54): c = m.u32(0x58)+56*colour; e['rgb'] = m.track(c, 'v', (1, 1, 1)); e['alpha'] = m.track(c+28, 's', (1,))
            if w < len(wl) and wl[w] < m.u32(0x64): e['weight'] = m.track(m.u32(0x68)+28*wl[w], 's', (1,))
            if a < len(al) and al[a] < m.u32(0x74): c = m.u32(0x78)+84*al[a]; e['ut'] = m.track(c, 'v', (0, 0, 0)); e['ur'] = m.track(c+28, 'q'); e['us'] = m.track(c+56, 'v', (1, 1, 1))
            d['meshes'].append({k: v for k, v in e.items() if v is not None})
    d['emitters'] = []
    for i in range(m.u32(0x13c)):
        o = m.u32(0x140)+504*i; x, y, z = m.f(o+8, 3); g, go = m.u32(o+24), m.u32(o+28); t = m.u16(o+22)
        e = dict(flags=m.u32(o+4), at=[x, z, -y], bone=m.u16(o+20), tex=tex[t] if t < len(tex) else '', blend=m.b[o+40], kind=m.b[o+41] or m.b[o+42], ends=m.b[o+44],     # newer models have one byte each; ends: 0 a picture, 1 a streak, 2 both
            rows=max(1, m.u16(o+48)), cols=max(1, m.u16(o+50)), mid=round(m.f(o+332)[0], 4), rgba=[[m.b[o+336+4*k+c]/255 for c in (2, 1, 0, 3)] for k in range(3)], size=list(m.f(o+348, 3)), cells=list(struct.unpack_from('<10H', m.b, o+360)), tail=m.f(o+380)[0], twinkle=list(m.f(o+384, 4)), burst=m.f(o+400)[0], drag=m.f(o+404)[0], spin=m.f(o+408)[0], wind=list(m.f(o+436, 4)), follow=list(m.f(o+452, 4)))
        if g > 1: p = m.b[go:go+g].split(b'\0')[0].decode('latin1'); p = re.sub(r'\.md[xl]$', '.m2', p, flags=re.I); solid[p.split('\\')[-1][:-3].lower()] = p; e['shape'] = p.split('\\')[-1][:-3].lower()
        for k, key in enumerate(('speed', 'vary', 'vertical', 'horizontal', 'gravity', 'life', 'rate', 'length', 'width', 'source')): e[key] = m.track(o+52+28*k, 'f')
        e['on'] = m.track(o+476, 'b', (1,)); d['emitters'].append({k: [round(q, 4) if isinstance(q, float) else q for q in v] if isinstance(v, list) and k != 'rgba' else v for k, v in e.items() if v is not None})
    d['trails'] = []
    for i in range(m.u32(0x134)):
        o = m.u32(0x138)+220*i; x, y, z = m.f(o+8, 3); t = m.u16(m.u32(o+24)) if m.u32(o+20) else 999; h = m.u16(m.u32(o+32)) if m.u32(o+28) else 0; blend = m.u16(m.u32(0x88)+4*h+2) if h < m.u32(0x84) else 4
        d['trails'].append({k: v for k, v in dict(bone=m.u16(o+4), at=[x, z, -y], tex=tex[t] if t < len(tex) else '', blend=blend, rgb=m.track(o+36, 'v', (1, 1, 1)), alpha=m.track(o+64, 's', (1,)), above=m.track(o+92, 'f'), below=m.track(o+120, 'f'), rate=m.f(o+148)[0], life=m.f(o+152)[0], gravity=m.f(o+156)[0], rows=max(1, m.u16(o+160)), cols=max(1, m.u16(o+162)), cell=m.track(o+164, 'w', (0,)), on=m.track(o+192, 'b', (1,))).items() if v is not None})
    return d
def all_of(n):
    """An effect opens with its first movement, some then hold (158) until they decay (159). A few missiles move differently in flight (144)."""
    shapes[n] = convert(n)
    for p in M2(TMP/f'm2/{n}.m2').play:
        if p[0] in (144, 158, 159): d = convert(n, p[0]); [e.pop(k, None) for e in d['meshes'] for k in ('p', 'uv', 'b', 'w', 'i')]; shapes[f'{n}#{p[0]}'] = d
def fetch(names): need = [p for n, p in names.items() if not (TMP/f'm2/{n}.m2').exists()]; need and take(need, TMP/'m2'); [f.rename(f.with_name(f.name.lower())) for f in (TMP/'m2').iterdir() if f.name != f.name.lower()]
fetch(used); bad = []
for n in sorted(used):
    if not (TMP/f'm2/{n}.m2').exists(): bad.append(n); continue
    all_of(n)
fetch(solid)
for n in sorted(solid):
    if n not in shapes and (TMP/f'm2/{n}.m2').exists(): all_of(n)
have = {f.stem for f in OUT.glob('*.png')}; lost = [p for k, p in textures.items() if k not in have]
if lost: take(lost, TMP/'png')
import shutil
from PIL import Image
files = {f.stem.lower(): f for f in (TMP/'png').glob('*.png')}
for k, p in textures.items():
    f = files.get(p.split('\\')[-1].lower().removesuffix('.blp'))
    if k not in have and f: im = Image.open(f).convert('RGBA'); im.save(OUT/f'{k}.png', optimize=True)
# The fewest effects that together have every kind of surface. The game draws them once ahead of time, so that no spell waits for a shader.
def kinds(d): return {('m', e['blend'], not e['flags'] & 4 and e['blend'] < 2, e['wrap'] == 0, 'b' in e) for e in d['meshes']} | {('p', e['blend'], bool(e.get('shape'))) for e in d['emitters'] if e.get('rate') and max(e['rate']['v']) >= 10} | {('t', e['blend']) for e in d['trails']}
open_kinds, warm = set().union(*(kinds(d) for n, d in shapes.items() if n in used)), []
while open_kinds: n = max((n for n in shapes if n in used), key=lambda n: (len(kinds(shapes[n]) & open_kinds), -len(shapes[n]['emitters']))); warm.append(n); open_kinds -= kinds(shapes[n])
print('to draw ahead of time:', ', '.join(warm))
json.dump(dict(spells=spells, grow=GROW, warm=warm, models=shapes), open('_work/game/effects.json', 'w'), separators=(',', ':'))
print(len(spells), 'spells,', len(shapes), 'effects,', sum(len(s['emitters']) for s in shapes.values()), 'emitters,', sum(len(s['trails']) for s in shapes.values()), 'trails,', sum(len(s['meshes']) for s in shapes.values()), 'meshes,', len(textures), 'textures,', Path('_work/game/effects.json').stat().st_size//1024, 'KB; not in the client:', bad)
