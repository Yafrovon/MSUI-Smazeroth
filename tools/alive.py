"""What one hears of the world: the music and the wind of every area, what fires, banners, machines and crystals sound like where they stand, how animals and villagers sound. All of it from the client's own tables.
Writes _work/sounds/alive.json and the sounds beside it. Run it after the worlds are built (tools/zone.py): python tools/alive.py"""
import collections, glob, json, os, re, shutil, struct, subprocess
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CLIENT = open('_work/client.txt').read().strip()+'/Data'; TMP = '_work/tmp/alive'; OUT = '_work/sounds'
def take(names, into):
    os.makedirs(into, exist_ok=True); lst = f'{into}/list.txt'; open(lst, 'w').write('\n'.join(sorted(set(names), key=str.lower))); r = subprocess.run(['dotnet', '_work/bin/bake/Legends.Bake.dll', 'files', CLIENT, into, lst], capture_output=True, text=True); print(into, (r.stdout.strip().splitlines() or [r.stderr[-300:]])[-1][:200])
def table(n):
    b = open(f'{TMP}/dbc/{n}.dbc', 'rb').read(); _, rows, _, size, _ = struct.unpack('<4s4I', b[:20]); s = b[20+rows*size:]; return {r[0]: r for r in (struct.unpack_from(f'<{size//4}I', b, 20+i*size) for i in range(rows))}, lambda o: s[o:s.index(b'\0', o)].decode('latin1') if o < len(s) else ''
take([rf'DBFilesClient\{n}.dbc' for n in ('SoundEntries', 'ZoneMusic', 'SoundAmbience', 'ZoneIntroMusicTable', 'AreaTable', 'WMOAreaTable', 'CreatureSoundData', 'NPCSounds', 'CreatureDisplayInfo', 'CreatureModelData', 'GameObjectDisplayInfo')], f'{TMP}/dbc')
SND, sname = table('SoundEntries'); real = lambda i: struct.unpack('<f', struct.pack('<I', i))[0]; sounds = {}; wanted = {}
def use(i, loop=False):
    """Notes a sound of the client by its number. Gives the number back, or 0 when there is none."""
    if i not in SND: return 0
    if i not in sounds:
        r = SND[i]; folder = sname(r[23]).rstrip('\\'); files = [folder+'\\'+sname(r[k]) for k in range(3, 13) if sname(r[k])]
        if not files: return 0
        wanted[i] = files; sounds[i] = {'name': sname(r[2]), 'files': [], 'volume': round(real(r[24]), 3), 'near': round(real(r[26]), 1), 'far': round(real(r[27]), 1), 'loop': loop}
    return i
# ───── areas ─────
MUSIC, _ = table('ZoneMusic'); AMB, _ = table('SoundAmbience'); INTRO, _ = table('ZoneIntroMusicTable'); AREA, aname = table('AreaTable'); WMO, _ = table('WMOAreaTable'); areas = {}
def air(amb, music, intro): a = {}; a.update({'wind': use(AMB[amb][1], True)} if amb in AMB else {}); a.update({'music': use(MUSIC[music][6])} if music in MUSIC else {}); a.update({'moment': use(INTRO[intro][2]), 'every': INTRO[intro][4]} if intro in INTRO else {}); return {k: v for k, v in a.items() if v}
for r in AREA.values():
    if r[0] == 3483 or r[2] == 3483: areas[str(r[0])] = air(r[7], r[8], r[9])
for key, area in (('ramparts', 3562),): areas[key] = air(AREA[area][7], AREA[area][8], AREA[area][9])
areas['title'] = {'music': use(10925)}
# The Blood Furnace has nothing in the table of areas: its building brings its own.
for r in WMO.values():
    if r[6] in AMB and 'BloodFurnace' in sname(SND[AMB[r[6]][1]][2]) and r[3] == 0xffffffff: areas['bloodfurnace'] = air(r[6], r[7], r[8])
# ───── things that stand in the world ─────
def turn(q, v): x, y, z, w = q; a, b, c = v; tx, ty, tz = 2*(y*c-z*b), 2*(z*a-x*c), 2*(x*b-y*a); return a+w*tx+y*tz-z*ty, b+w*ty+z*tx-x*tz, c+w*tz+x*ty-y*tx
placed = []; models = set()
for zone in ('hellfire', 'ramparts', 'bloodfurnace'):
    corner = json.load(open(f'_work/world/{zone}/world.json'))['mapCorner']; seen = set()
    for f in glob.glob(f'_work/world/{zone}/tile_*/manifest.json'):
        d = json.load(open(f)); path = {x['id']: x.get('metadata', {}).get('wowPath') for x in d['assets'] if x['kind'] == 'model'}; a = next(x for x in d['assets'] if x['kind'] == 'data'); r = json.load(open(f'_work/world/{zone}/'+a['objectPath'])); o = r['origin']
        for p in r['placements']:
            m = (path.get(p['assetId']) or '').lower()
            if not m.endswith('.m2'): continue
            at = [o[i]+p['position'][i] for i in range(3)]; k = (m, *(round(x) for x in at))
            if k in seen: continue
            seen.add(k); models.add(m); placed.append((zone, corner, m, at, p['rotation'], p['scale'][0]))
GO, gname = table('GameObjectDisplayInfo'); things = json.load(open('_work/game/hellfire/objects.json')); house = {530: 'hellfire', 543: 'ramparts', 542: 'bloodfurnace'}; stood = []
for s in things['spawns']:
    kind = things['kinds'].get(str(s['kind'])); g = GO.get(kind['display']) if kind else None
    if g and s['map'] in house: m = gname(g[1]).lower().replace('.mdx', '.m2').replace('.mdl', '.m2'); models.add(m); stood.append((house[s['map']], m, s['at'], s['turn'], kind['size']))
names = collections.defaultdict(list); [names[m.split('\\')[-1]].append(m) for m in models]; take([v[0] for v in names.values()], f'{TMP}/m2'); again = [m for v in names.values() for m in v[1:]]
for i, m in enumerate(again): take([m], f'{TMP}/m2/more{i}')
def calls(m):
    """What a model says it sounds like, and where on it."""
    k = names[m.split('\\')[-1]].index(m); f = next((x for x in glob.glob(f'{TMP}/m2/*.m2' if k == 0 else f'{TMP}/m2/more{again.index(m)}/*.m2') if os.path.basename(x).lower() == m.split('\\')[-1]), None)
    if f is None: return []
    b = open(f, 'rb').read(); n, o = struct.unpack_from('<2I', b, 0x114); return [] if n > 200 or o+n*44 > len(b) else [(d, (x, z, -y)) for t, d, _, x, y, z in (struct.unpack_from('<4s2I3f', b, o+i*44) for i in range(n)) if t == b'$DSL' and d in SND and not re.search('open|close|custom|destroy|spawn', sname(SND[d][2]), re.I)]
heard = {m: calls(m) for m in models}; spots = collections.defaultdict(list)
for zone, corner, m, at, q, size in placed:
    for s, off in heard[m]: v = turn(q, [x*size for x in off]); p = [at[i]+v[i] for i in range(3)]; spots[zone].append([use(s, True), round(corner-p[2], 1), round(corner-p[0], 1), round(p[1], 1)])
for zone, m, at, _, size in stood:
    for s, off in heard[m]: spots[zone].append([use(s, True), round(at[0], 1), round(at[1], 1), round(at[2]+off[1]*size, 1)])
spots = {z: [list(p) for p in sorted({(p[0], *(round(x) for x in p[1:])): tuple(p) for p in v}.values())] for z, v in spots.items()}
# ───── who lives there ─────
VOICE, _ = table('CreatureSoundData'); LOOK, _ = table('CreatureDisplayInfo'); BODY, _ = table('CreatureModelData'); TALK, _ = table('NPCSounds'); who = {}; shown = set()
for f in ('hellfire/kinds.json', 'ramparts.json', 'bloodfurnace.json'):
    if os.path.exists('_work/game/'+f): k = json.load(open('_work/game/'+f)); shown |= {d for v in k.get('kinds', k).values() if isinstance(v, dict) for d in (v.get('displays') or [v.get('display')]) if d}
for d in sorted(shown):
    r = LOOK.get(d)
    if not r: continue
    s = r[2] if r[2] in VOICE else BODY[r[1]][13] if r[1] in BODY else 0; v = VOICE.get(s); one = {}
    if v: one['idle'] = [use(x) for x in v[14:19] if x in SND and 'attack' not in sname(SND[x][2]).lower()]; one['hum'] = use(v[24], True)
    if r[12] in TALK: one['hello'] = use(TALK[r[12]][1]); one['bye'] = use(TALK[r[12]][2])
    one = {k: x for k, x in one.items() if x}
    if one: who[str(d)] = one
# ───── the files ─────
names = collections.defaultdict(list); [names[f.lower().split('\\')[-1]].append(f) for fs in wanted.values() for f in fs]; take([sorted(set(v), key=str.lower)[0] for v in names.values()], f'{TMP}/wav'); have = {os.path.basename(f).lower(): f for f in glob.glob(f'{TMP}/wav/*')}; twice = {f.lower() for v in names.values() for f in sorted(set(v), key=str.lower)[1:]}
for i, fs in wanted.items():
    for k, f in enumerate(fs):
        base = f.lower().split('\\')[-1]
        if f.lower() in twice: take([f], f'{TMP}/wav/own'); src = next((x for x in glob.glob(f'{TMP}/wav/own/*') if os.path.basename(x).lower() == base), None)
        else: src = have.get(base)
        if src: own = f'{i}-{k}'+os.path.splitext(base)[1]; shutil.copyfile(src, f'{OUT}/{own}'); sounds[i]['files'].append(own)
gone = [i for i, s in sounds.items() if not s['files']]; print('without a file:', [sounds[i]['name'] for i in gone][:12])
json.dump({'sounds': sounds, 'areas': areas, 'spots': spots, 'who': who}, open(f'{OUT}/alive.json', 'w')); print({z: len(v) for z, v in spots.items()}, len(who), 'voices,', len(sounds), 'sounds,', round(sum(os.path.getsize(f'{OUT}/{f}') for s in sounds.values() for f in s['files'])/1e6), 'MB'); print({k: areas[k] for k in ('3483', '3536', '3539', 'ramparts', 'bloodfurnace')})
