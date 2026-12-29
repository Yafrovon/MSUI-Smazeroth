"""Takes everything the later classes and the campaign need out of the client: the beasts, demons, spells and sounds of Rogue, Hunter, Warlock and Druid, the bosses, their rooms and voices, the armour of all tiers and the pictures of the loading screens.
Run after tools/setup.py, or in a checkout that has the data of the older game. What is there already is left alone; --force makes it anew. Usage: python tools/campaign.py [--force] [classes bosses rooms gear sounds pictures]"""
import glob, hashlib, json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); CLIENT = open('_work/client.txt', encoding='utf-8').read().strip() + '/Data'; FORCE = '--force' in sys.argv; WANT = [a for a in sys.argv[1:] if not a.startswith('--')] or ['classes', 'bosses', 'rooms', 'gear', 'sounds', 'pictures']; os.makedirs('_work/logs', exist_ok=True)
# Folder under _work/world, the client's name for the map, and for a large one which part of it: column, row and how many pieces of map around that.
ROOMS = {
    'monastery': 'MonasteryInstances', 'stratholme': 'Stratholme', 'spire': 'BlackRockSpire', 'moltencore': 'MoltenCore', 'bladesedge': 'bladesedgearena', 'lordaeron': 'PVPLordaeron',
    'deadmines': 'DeadminesInstance', 'shadowfang': 'Shadowfang', 'maraudon': 'Mauradon', 'depths': 'BlackrockDepths', 'scholomance': 'SchoolofNecromancy', 'zulgurub': "Zul'gurub", 'onyxia': 'OnyxiaLairInstance', 'blackwing': 'BlackwingLair', 'ruins': 'AhnQiraj', 'temple': 'AhnQirajTemple',
    'azshara': ('Kalimdor', '43,27', 1), 'naxxramas': 'Stratholme Raid', 'shattered': 'HellfireMilitary', 'morass': 'CavernsOfTime', 'labyrinth': 'AuchindounShadow', 'karazhan': 'Karazahn', 'gruul': 'GruulsLair', 'magtheridon': 'HellfireRaid', 'doom': ('Expansion01', '27,30', 1), 'serpentshrine': 'CoilfangRaid',
    'tempest': 'TempestKeepRaid', 'zulaman': 'ZulAman', 'hyjal': 'HyjalPast', 'blacktemple': 'BlackTemple', 'sunwell': 'SunwellPlateau',
}
PICTURES = ['Monastery', 'Strathome', 'BlackrockSpire', 'MoltenCore', 'NagrandArenaBattlegrounds', 'BladesEdgeArena', 'RuinsofLordaeronBattlegrounds', 'BlackWingLair', 'Naxxramas', 'Karazhan', 'TempestKeep', 'BlackTemple', 'Raid', 'Outland', 'Deadmines', 'ShadowFangKeep', 'Maraudon', 'BlackrockDepths', 'Scholomance', 'ZulGurub', 'AhnQiraj20man', 'AhnQiraj40man', 'Kalimdor', 'HellfireCitadel', 'CavernsTime', 'Auchindoun', 'GruulsLair', 'HellfireCitadelRaid', 'CoilFang', 'ZulAman', 'Sunwell']
def run(name, *a):
    log = f'_work/logs/campaign-{name}.log'
    with open(log, 'wb') as out: code = subprocess.run(['dotnet', *a], stdout=out, stderr=subprocess.STDOUT).returncode
    if code: raise SystemExit(f'{name} failed, see {log}:\n' + '\n'.join(open(log, encoding='utf-8', errors='replace').read().splitlines()[-12:]))
    print('done:', name, flush=True)
bake = lambda name, *a: run(name, '_work/bin/bake/Legends.Bake.dll', *a); pack = lambda name, kind, out, *a: run(name, '_work/bin/bake/Arpg.PackBuilder.dll', kind, '--client-data', CLIENT, '--output', '_work/' + out, *a, '--force'); missing = lambda path: FORCE or not os.path.exists('_work/' + path)
# What was made from other lists than those of today is made anew. A stamp says from which.
os.makedirs('_work/stamps', exist_ok=True)
def print_of(*what): return hashlib.sha1('\n'.join(open(w, encoding='utf-8').read() if os.path.exists(w) else w for w in what).encode()).hexdigest()
def stale(name, there, *what): return FORCE or not os.path.exists('_work/' + there) or not os.path.exists('_work/stamps/' + name) or open('_work/stamps/' + name).read() != print_of(*what)
def stamped(name, job, *what):
    def go(): job(); open('_work/stamps/' + name, 'w').write(print_of(*what))
    return go
CORE = 'src/Legends.Core/Duel/'; TOOLS = sorted(glob.glob('src/Legends.Bake/*.cs')) + [CORE + 'Wardrobe.cs', 'src/Legends.Core/Gear.cs']
if stale('tools', 'bin/bake/Legends.Bake.dll', *TOOLS) or 'build' in sys.argv: stamped('tools', lambda: run('build', 'build', 'src/Legends.Bake', '-c', 'Release', '-o', '_work/bin/bake', '-nologo', '-v', 'q'), *TOOLS)()
def gear():
    bake('items', 'campaign', CLIENT, '_work'); bake('gear', 'gear', CLIENT, '_work/recipes/campaign', '_work/packs/campaign-gear'); bad = json.load(open('_work/packs/campaign-gear.coverage.json')).get('failures')
    if bad: print('without a look:', json.dumps(bad)[:600])
def pictures():
    os.makedirs('_work/tmp', exist_ok=True); os.makedirs('_work/game/misc', exist_ok=True); open('_work/tmp/pictures.txt', 'w').write('\n'.join(rf'Interface\Glues\LoadingScreens\LoadScreen{p}.blp' for p in PICTURES)); bake('pictures', 'files', CLIENT, '_work/game/misc', '_work/tmp/pictures.txt')
# The beasts and demons that Hunter, Warlock and Druid call, and what their spells look and sound like.
FRIENDS = '5305,9492,20007,20964,14559,616,169,1912,14255,4162,4449,2346,2281,892,15374,1923,860,15364,1917,19585,21322,1229'
def spells():
    for tool in ('icons', 'effects'):
        with open(f'_work/logs/campaign-{tool}.log', 'wb') as out: code = subprocess.run([sys.executable, '-X', 'utf8', f'tools/{tool}.py'], stdout=out, stderr=subprocess.STDOUT).returncode
        if code: raise SystemExit(f'{tool} failed, see _work/logs/campaign-{tool}.log')
        print('done:', tool, flush=True)
def known():
    try: have = json.load(open('_work/game/effects.json', encoding='utf-8'))['spells']
    except (OSError, ValueError): return False
    return 'Eviscerate' in have
jobs = []
if 'classes' in WANT and stale('friends', 'packs/friends/manifest.json', FRIENDS): jobs.append(stamped('friends', lambda: pack('friends', 'vanilla-creatures', 'packs/friends', '--displays', FRIENDS), FRIENDS))
if 'classes' in WANT and (FORCE or not known()): jobs.append(spells)
if 'classes' in WANT and stale('class-sounds', 'sounds/classes/sounds.json', 'data/class-sounds.json'): jobs.append(stamped('class-sounds', lambda: bake('class-sounds', 'sounds', CLIENT, 'data/class-sounds.json', '_work/sounds/classes'), 'data/class-sounds.json'))
looks = ','.join(re.findall(r'new\("[a-z]+", "[^"]+", "[^"]+", \d, (\d+)\)', open(CORE + 'Bosses.cs', encoding='utf-8').read()))
# Who else stands in their rooms: C'Thun's maw and his tentacles.
looks += ',15787,15788,15789,15790'
if 'bosses' in WANT and stale('bosses', 'packs/bosses/manifest.json', looks): jobs.append(stamped('bosses', lambda: pack('bosses', 'vanilla-creatures', 'packs/bosses', '--displays', looks), looks))
if 'rooms' in WANT: jobs += [lambda n=n, m=m: pack('room-' + n, 'vanilla-world', 'world/' + n, '--map', *([m, '--all'] if isinstance(m, str) else [m[0], '--around', m[1], '--radius', str(m[2])]), '--max-tiles', '1200') for n, m in ROOMS.items() if missing(f'world/{n}/world.json')]
if 'gear' in WANT and stale('gear', 'packs/campaign-gear/manifest.json', CORE + 'Wardrobe.cs', 'src/Legends.Bake/ArenaGear.cs'): jobs.append(stamped('gear', gear, CORE + 'Wardrobe.cs', 'src/Legends.Bake/ArenaGear.cs'))
if 'sounds' in WANT and stale('sounds', 'sounds/bosses/sounds.json', 'data/boss-sounds.json'): jobs.append(stamped('sounds', lambda: bake('sounds', 'sounds', CLIENT, 'data/boss-sounds.json', '_work/sounds/bosses'), 'data/boss-sounds.json'))
if 'pictures' in WANT and stale('pictures', 'game/misc/LoadScreenMoltenCore.png', *PICTURES): jobs.append(stamped('pictures', pictures, *PICTURES))
with ThreadPoolExecutor(3) as pool: [f.result() for f in [pool.submit(j) for j in jobs]]
print('The campaign is ready.')
