"""Which items get a look: what the test heroes wear and what the enemies of a place hold. Writes _work/recipes/gear.json for the gear compiler and _work/game/items.json for the game.
Usage: gear.py. Reads the TBC database copy named in _work/tbcdata.txt, or the one in MSUI-Journey-to-the-Temple beside this repository."""
import json, os, sqlite3
os.chdir(os.path.join(os.path.dirname(__file__), '..'))
DATA = open('_work/tbcdata.txt').read().strip() if os.path.exists('_work/tbcdata.txt') else '../MSUI-Journey-to-the-Temple/data/source'
db = sqlite3.connect(f'file:{DATA}/tbcdb.sqlite?mode=ro&immutable=1', uri=True); db.row_factory = sqlite3.Row
SLOT = {1: 'Head', 3: 'Shoulder', 4: 'Shirt', 5: 'Chest', 20: 'Chest', 6: 'Waist', 7: 'Legs', 8: 'Feet', 9: 'Wrist', 10: 'Hands', 16: 'Back', 19: 'Tabard', 13: 'MainHand', 21: 'MainHand', 17: 'MainHand', 22: 'OffHand', 14: 'OffHand', 23: 'OffHand', 15: 'Ranged', 26: 'Ranged', 25: 'Ranged'}
# What each class begins with: the first dungeon set of WoW, without its last pieces, and an honest weapon.
HEROES = {
    'Warrior': [16730, 16731, 16732, 16733, 16734, 16735, 16736, 16737, 18348, 12602, 17076],   # Valor, Quel'Serrar, Draconian Deflector, Bonereaver's Edge
    'Mage': [16682, 16683, 16684, 16685, 16687, 16688, 16689, 18842],                            # Magister's without the crown, Staff of Dominance
    'Paladin': [16474, 16476, 16473, 16470, 16475, 16472, 16469, 16471, 18867, 20666, 12602],     # Field Marshal's Lamellar, Grand Marshal's Battle Hammer, Hardened Steel Warhammer and shield
    'Shaman': [16666, 16667, 16668, 16669, 16670, 16671, 16672, 16673, 19104, 12602, 18531],      # Elements, Stormstrike Hammer and shield, Unyielding Maul
    'Priest': [16690, 16691, 16692, 16694, 16695, 16696, 16697, 22335],                           # Devout without the crown, Lord Valthalak's Staff
}
held = [r[0] for r in db.execute('select distinct e.v from (select equipentry1 v, entry from creature_equip_template union select equipentry2, entry from creature_equip_template union select equipentry3, entry from creature_equip_template) e join creature_template t on t.EquipmentTemplateId = e.entry where e.v > 0 and (t.Entry in (select id from creature where map in (542, 543)) or t.Entry in (17536, 17537) or t.Entry in (select id from creature where map = 530 and position_x between -1700 and 1500 and position_y between 800 and 5700))')]
zone = json.load(open('_work/game/hellfire/items.json', encoding='utf-8')); drops = [int(i) for i, x in zone.items() if x['cls'] in (2, 4) and x['slot'] in SLOT and x['slot'] not in (15, 25, 26, 28) and x['quality'] >= 1]
items, looks = [], {}
for entry in sorted({*held, *drops, *sum(HEROES.values(), [])}):
    r = db.execute('select * from item_template where entry = ?', (entry,)).fetchone()
    if r is None: print('not in the database:', entry); continue
    kind = r['InventoryType']; slot = SLOT.get(kind)
    if slot is None: print('cannot be worn:', entry, r['name'], kind); continue
    id = f"item-{entry}"; armour = 'Shield' if kind == 14 else None
    # A bow in an enemy's ranged slot is held like any other weapon, so it is baked as one.
    items.append(dict(id=id, displayName=r['name'], slot='MainHand' if slot == 'Ranged' else slot, visual=dict(displayId=r['displayid'], sourceEra='vanilla', armorClass=armour, weaponClass=None, inventoryType=13 if slot == 'Ranged' else kind)))
    looks[id] = dict(entry=entry, name=r['name'], slot=slot, kind=kind, sort=r['subclass'], weapon=r['class'] == 2, level=r['ItemLevel'], quality=r['Quality'], low=r['dmg_min1'], high=r['dmg_max1'], delay=r['delay'], armor=r['armor'], stats={str(r[f'stat_type{k}']): r[f'stat_value{k}'] for k in range(1, 11) if r[f'stat_value{k}']})
os.makedirs('_work/recipes', exist_ok=True); os.makedirs('_work/game', exist_ok=True)
json.dump(dict(items=items), open('_work/recipes/gear.json', 'w'), indent=1); json.dump(dict(items=looks, heroes={k: [f'item-{i}' for i in v] for k, v in HEROES.items()}), open('_work/game/items.json', 'w'), indent=1); print(len(items), 'items')
