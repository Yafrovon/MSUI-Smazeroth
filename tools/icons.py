"""The icons of the spells in data/spells.json, into _work/game/icons/."""
import json, os
import clientdata as W
from PIL import Image
want = {n: W.spell_icon(i) for g in json.load(open('data/spells.json')).values() for n, i in g.items()}; want |= {'Flask': 'INV_Potion_54', 'Dodge': 'Ability_Rogue_Feint', 'Block': 'INV_Shield_05', 'Attack': 'INV_Sword_04'}
W.take([rf'Interface\Icons\{v}.blp' for v in want.values() if v], '_work/client/icons'); os.makedirs('_work/game/icons', exist_ok=True); have = {f.lower(): f for f in os.listdir('_work/client/icons')}
for n, v in want.items():
    f = have.get(f'{v.lower()}.png')
    if f: Image.open(f'_work/client/icons/{f}').convert('RGBA').save(f'_work/game/icons/{n}.png')
    else: print('no icon for', n, v)
W.take([r'Fonts\FRIZQT__.TTF', r'Interface\Glues\LoadingScreens\LoadScreenHellfireCitadel.blp'], '_work/game/misc')
if not os.path.exists('_work/game/hellfire/items.json'):
    raise SystemExit(0)
# Every item has a picture for the bags. Several items share one, so the game asks by the picture's name.
import struct
items = json.load(open('_work/game/hellfire/items.json', encoding='utf-8')); W.take([r'DBFilesClient\ItemDisplayInfo.dbc'], '_work/client/dbc2'); b = open('_work/client/dbc2/ItemDisplayInfo.dbc', 'rb').read(); _, n, f, size, _ = struct.unpack('<4s4I', b[:20]); s = b[20+n*size:]
name = lambda o: s[o:s.index(b'\0', o)].decode('latin1'); icon = {r[0]: name(r[5]) for r in (struct.unpack_from(f'<{f}I', b, 20+i*size) for i in range(n))}
use = {i: icon.get(x['display'], '') for i, x in items.items()}; W.take(sorted({rf'Interface\Icons\{v}.blp' for v in use.values() if v}), '_work/client/icons2'); os.makedirs('_work/game/icons/items', exist_ok=True); have = {x.lower(): x for x in os.listdir('_work/client/icons2')}; done = set()
for v in set(use.values()):
    x = have.get(v.lower()+'.png')
    if x: Image.open(f'_work/client/icons2/{x}').convert('RGBA').save(f'_work/game/icons/items/{v.lower()}.png'); done.add(v)
json.dump({i: v.lower() for i, v in use.items() if v in done}, open('_work/game/hellfire/icons.json', 'w')); print(len(done), 'pictures for', len(items), 'items, without one:', sum(1 for v in use.values() if v not in done))
