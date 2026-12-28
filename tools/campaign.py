"""Takes everything the campaign needs out of the client: the bosses, their rooms and voices, the armour of all tiers and the pictures of the loading screens.
Run after tools/setup.py, or in a checkout that has the data of the older game. What is there already is left alone; --force makes it anew. Usage: python tools/campaign.py [--force] [bosses rooms gear sounds pictures]"""
import json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); CLIENT = open('_work/client.txt', encoding='utf-8').read().strip() + '/Data'; FORCE = '--force' in sys.argv; WANT = [a for a in sys.argv[1:] if not a.startswith('--')] or ['bosses', 'rooms', 'gear', 'sounds', 'pictures']; os.makedirs('_work/logs', exist_ok=True)
ROOMS = {'monastery': 'MonasteryInstances', 'stratholme': 'Stratholme', 'spire': 'BlackRockSpire', 'moltencore': 'MoltenCore', 'bladesedge': 'bladesedgearena', 'lordaeron': 'PVPLordaeron'}
PICTURES = ['Monastery', 'Strathome', 'BlackrockSpire', 'MoltenCore', 'NagrandArenaBattlegrounds', 'BladesEdgeArena', 'RuinsofLordaeronBattlegrounds', 'BlackWingLair', 'Naxxramas', 'Karazhan', 'TempestKeep', 'BlackTemple', 'Raid', 'Outland']
def run(name, *a):
    log = f'_work/logs/campaign-{name}.log'
    with open(log, 'wb') as out: code = subprocess.run(['dotnet', *a], stdout=out, stderr=subprocess.STDOUT).returncode
    if code: raise SystemExit(f'{name} failed, see {log}:\n' + '\n'.join(open(log, encoding='utf-8', errors='replace').read().splitlines()[-12:]))
    print('done:', name, flush=True)
bake = lambda name, *a: run(name, '_work/bin/bake/Legends.Bake.dll', *a); pack = lambda name, kind, out, *a: run(name, '_work/bin/bake/Arpg.PackBuilder.dll', kind, '--client-data', CLIENT, '--output', '_work/' + out, *a, '--force'); missing = lambda path: FORCE or not os.path.exists('_work/' + path)
if not os.path.exists('_work/bin/bake/Legends.Bake.dll') or 'build' in sys.argv or FORCE: run('build', 'build', 'src/Legends.Bake', '-c', 'Release', '-o', '_work/bin/bake', '-nologo', '-v', 'q')
def gear():
    bake('items', 'campaign', CLIENT, '_work'); bake('gear', 'gear', CLIENT, '_work/recipes/campaign', '_work/packs/campaign-gear'); bad = json.load(open('_work/packs/campaign-gear.coverage.json')).get('failures')
    if bad: print('without a look:', json.dumps(bad)[:600])
def pictures():
    os.makedirs('_work/tmp', exist_ok=True); os.makedirs('_work/game/misc', exist_ok=True); open('_work/tmp/pictures.txt', 'w').write('\n'.join(rf'Interface\Glues\LoadingScreens\LoadScreen{p}.blp' for p in PICTURES)); bake('pictures', 'files', CLIENT, '_work/game/misc', '_work/tmp/pictures.txt')
jobs = []
if 'bosses' in WANT and missing('packs/bosses/manifest.json'): looks = re.findall(r'new\("[a-z]+", "[^"]+", "[^"]+", \d, (\d+)\)', open('src/Legends.Core/Duel/Bosses.cs', encoding='utf-8').read()); jobs.append(lambda: pack('bosses', 'vanilla-creatures', 'packs/bosses', '--displays', ','.join(looks)))
if 'rooms' in WANT: jobs += [lambda n=n, m=m: pack('room-' + n, 'vanilla-world', 'world/' + n, '--map', m, '--all') for n, m in ROOMS.items() if missing(f'world/{n}/world.json')]
if 'gear' in WANT and missing('packs/campaign-gear/manifest.json'): jobs.append(gear)
if 'sounds' in WANT and missing('sounds/bosses/sounds.json'): jobs.append(lambda: bake('sounds', 'sounds', CLIENT, 'data/boss-sounds.json', '_work/sounds/bosses'))
if 'pictures' in WANT and missing('game/misc/LoadScreenMoltenCore.png'): jobs.append(pictures)
with ThreadPoolExecutor(4) as pool: [f.result() for f in [pool.submit(j) for j in jobs]]
print('The campaign is ready.')
