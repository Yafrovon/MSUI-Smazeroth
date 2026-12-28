"""The music of the arenas, the sounds of a match and the gates, out of the client into _work/sounds and _work/game/things. Run after the base sound extraction."""
import json, os, re, shutil, struct, subprocess, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CLIENT = open('_work/client.txt', encoding='utf-8').read().strip()+'/Data'; TMP = '_work/tmp/alive'; OUT = '_work/sounds'
def take(names, into):
    os.makedirs(into, exist_ok=True); lst = f'{into}/list.txt'; open(lst, 'w').write('\n'.join(sorted(set(names), key=str.lower))); subprocess.run(['dotnet', '_work/bin/bake/Legends.Bake.dll', 'files', CLIENT, into, lst], stdout=subprocess.PIPE, text=True, check=True)
if not os.path.exists(f'{TMP}/dbc/SoundEntries.dbc'): take([rf'DBFilesClient\{n}.dbc' for n in ('SoundEntries', 'ZoneMusic', 'AreaTable')], f'{TMP}/dbc')
def table(n):
    b = open(f'{TMP}/dbc/{n}.dbc', 'rb').read(); _, rows, _, size, _ = struct.unpack('<4s4I', b[:20]); s = b[20+rows*size:]; return {r[0]: r for r in (struct.unpack_from(f'<{size//4}I', b, 20+i*size) for i in range(rows))}, lambda o: s[o:s.index(b'\0', o)].decode('latin1') if o < len(s) else ''
SND, name = table('SoundEntries'); MUSIC, _ = table('ZoneMusic'); AREA, aname = table('AreaTable'); real = lambda i: struct.unpack('<f', struct.pack('<I', i))[0]
files = lambda r: [name(r[23]).rstrip('\\')+'\\'+name(r[k]) for k in range(3, 13) if name(r[k])]
if '--list' in sys.argv:
    for r in AREA.values():
        if r[1] in (559, 562, 572, 489, 529, 30, 566): print('area', r[0], 'map', r[1], aname(r[11]), 'music', MUSIC[r[8]][6] if r[8] in MUSIC else 0)
    for i, r in SND.items():
        if re.search('pvp|arena|gong|bell|battleground|cheer|crowd', name(r[2])+name(r[23]), re.I): print(i, name(r[2]), files(r)[:3], round(real(r[24]), 2))
    sys.exit()
def bring(ids, key):
    """The files of some of the client's sounds, under one name of ours."""
    got = []
    for i in ids:
        for f in files(SND[i]):
            into = f'{TMP}/arena/{i}'; take([f], into); src = next((x for x in os.listdir(into) if x.lower() == f.split('\\')[-1].lower()), None)
            if src: own = f'{key}{i}-{len(got)}'+os.path.splitext(src)[1].lower(); shutil.copyfile(f'{into}/{src}', f'{OUT}/{own}'); got.append(own)
    return got
alive = (json.load(open(f'{OUT}/alive.json')) if os.path.exists(f'{OUT}/alive.json')
         else dict(sounds={}, areas={}, spots={}, who={}))
r = SND[8233]; alive['sounds']['8233'] = {'name': name(r[2]), 'files': bring([8233], ''), 'volume': round(real(r[24]), 3), 'near': 0, 'far': 0, 'loop': False}
for a in ('nagrand', 'bladesedge', 'lordaeron'): alive['areas'][a] = {'music': 8233}
json.dump(alive, open(f'{OUT}/alive.json', 'w')); own = json.load(open(f'{OUT}/sounds.json'))
for key, ids, loud in (('match/gong', [4654], 1), ('match/fight', [8232], .8), ('match/crowd', [8571, 8572, 8573, 8574], .8), ('match/victory', [8454, 8455], .9), ('sea/rise', [1407], 1), ('sea/crash', [1097, 10012], 1), ('sea/hit', [11808], 1), ('sea/step', [1045], .8), ('sea/roar', [1408, 9849], .9)): own[key] = {'files': bring(ids, 'match-'), 'volume': loud}; print(key, own[key])
json.dump(own, open(f'{OUT}/sounds.json', 'w')); print(alive['sounds']['8233'])
# The gates of Nagrand Arena are things of the server's and do not come with the world.
gates = f'{TMP}/gates'; os.makedirs(gates, exist_ok=True); os.makedirs('_work/game/things', exist_ok=True); lst = f'{gates}/list.txt'
open(lst, 'w').write('\n'.join(f'{i}|WORLD\\EXPANSION01\\DOODADS\\PVP\\ACTIVEDOODADS\\DOORS\\PVP_ORC_DOOR_{n}.MDX' for i, n in ((7031, 'FRONT'), (7032, 'INTERIOR'))))
print(subprocess.run(['dotnet', '_work/bin/bake/Legends.Bake.dll', 'objects', CLIENT, gates, lst], stdout=subprocess.PIPE, text=True, check=True).stdout.strip().split('\n')[-1])
for i in (7031, 7032): shutil.copyfile(f'{gates}/{i}.glb', f'_work/game/things/{i}.glb')
