"""Everything a zone needs from the server's database, for the game to load: who stands where, what can be opened, who sells what, every quest and every item. Writes _work/game/hellfire/*.json.
Texts stay in _work with everything else that is not ours. Usage: zone.py"""
import collections, gzip, json, math, os, sqlite3, struct
from wowdata import DB, take, SPELL, low, spell_icon, describe
OUT = '_work/game/hellfire'; os.makedirs(OUT, exist_ok=True)
ZONE, MAPS = 3483, (530, 543, 542)
BOX = 'map = 530 and position_x between -1700 and 1500 and position_y between 800 and 5700'
db = sqlite3.connect(f'file:{DB}tbcdb.sqlite?mode=ro&immutable=1', uri=True); db.row_factory = sqlite3.Row
R = lambda q, *a: [dict(r) for r in db.execute(q, a)]
def save(name, data): json.dump(data, open(f'{OUT}/{name}.json', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':')); print(f'{name}: {len(data)}', f'{os.path.getsize(f"{OUT}/{name}.json")/1e6:.1f} MB')
ALLIANCE, HORDE = 1101, 690

# ── the client's tables: where the zone ends, who hates whom, where the gryphons land
names = ('FactionTemplate', 'AreaTable', 'WorldMapArea', 'WorldMapOverlay', 'GameObjectDisplayInfo', 'TaxiNodes', 'CreatureDisplayInfo', 'AreaTrigger')
if any(not os.path.exists(f'_work/client/dbc3/{n}.dbc') for n in names): take([rf'DBFilesClient\{n}.dbc' for n in names], '_work/client/dbc3')
def client(n):
    b = open(f'_work/client/dbc3/{n}.dbc', 'rb').read(); _, rows, cols, size, _ = struct.unpack('<4s4I', b[:20]); t = b[20+rows*size:]
    return [struct.unpack_from(f'<{cols}i', b, 20+i*size) for i in range(rows)], lambda o: t[o:t.index(b'\0', o)].decode('latin1')
real = lambda v: struct.unpack('f', struct.pack('i', v))[0]
rows, word = client('AreaTable'); AREA = {a[0]: (a[2], word(a[11])) for a in rows}; BIT = {a[3]: a[0] for a in rows if a[1] == 530}
# The grid holds the exploration bit of every piece of ground, not the number of its area.
grid = {}
for l in gzip.open(f'{DB}areagrid.tsv.gz', 'rt'):
    m, c, r, v = l.rstrip('\n').split('\t')[:4]
    if m == '530': grid[int(c), int(r)] = [BIT.get(int(x or 0), 0) for x in v.split(',')[:256]]
def area(x, y):
    fx, fy = 32-x/533.33333, 32-y/533.33333
    t = grid.get((int(fy), int(fx))) if ORDER else grid.get((int(fx), int(fy)))
    if not t: return 0
    cx, cy = int((fy % 1)*16), int((fx % 1)*16); return t[cy*16+cx] if ROWS else t[cx*16+cy]
# Which way round the grid is written is found out, not assumed: Thrallmar and Honor Hold have to come out where they are.
ORDER = ROWS = 0
for ORDER in (0, 1):
    for ROWS in (0, 1):
        if AREA.get(area(-673, 2717), (0, ''))[1] == 'Honor Hold' and AREA.get(area(180, 2640), (0, ''))[1] == 'Thrallmar': break
    else: continue
    break
else: raise SystemExit('the area grid does not fit')
def inside(x, y): a = area(x, y); return a == ZONE or AREA.get(a, (0,))[0] == ZONE
FACTION = {f[0]: f for f in client('FactionTemplate')[0]}
def hates(a, b):
    a, b = FACTION.get(a), FACTION.get(b)
    if not a or not b: return False
    if b[1] and b[1] in a[6:10]: return True
    if b[1] and b[1] in a[10:14]: return False
    return bool(a[5] & b[3])
def likes(a, b):
    a, b = FACTION.get(a), FACTION.get(b)
    if not a or not b: return False
    if b[1] and b[1] in a[6:10]: return False
    return bool(b[1] and b[1] in a[10:14]) or bool(a[4] & b[3])
"""foe: attacks everybody. prey: can be hunted, does not begin. alliance, horde: belongs to one side, both let the hero pass. friend: everybody's."""
def stand(t):
    f, a, h = t['Faction'], 1, 2; ha, hh = hates(f, a), hates(f, h)
    return 'foe' if ha and hh else 'alliance' if hh or likes(f, a) and not likes(f, h) else 'horde' if ha or likes(f, h) and not likes(f, a) else 'friend' if likes(f, a) and likes(f, h) else 'prey'

# ── quests: all of the zone but the repeatable ones, those for level 70 and those of the battle for the towers
def side(races): return 'both' if not races or races & ALLIANCE and races & HORDE else 'alliance' if races & ALLIANCE else 'horde'
quests, left = {}, collections.Counter()
for q in R('select * from quest_template where ZoneOrSort = ?', ZONE):
    why = 'repeatable' if q['SpecialFlags'] & 1 or q['QuestFlags'] & 0x1000 else 'level 70' if q['QuestLevel'] >= 70 else 'pvp' if q['Type'] == 41 else 'raid' if q['Type'] == 62 else None
    if why: left[why] += 1; continue
    wants = []
    for i in range(1, 5):
        c, n, item, m, spell = q[f'ReqCreatureOrGOId{i}'], q[f'ReqCreatureOrGOCount{i}'], q[f'ReqItemId{i}'], q[f'ReqItemCount{i}'], q[f'ReqSpellCast{i}']
        if c: wants.append(dict(kind='use' if spell else 'kill' if c > 0 else 'object', id=abs(c), count=n, on='creature' if c > 0 else 'object', text=q[f'ObjectiveText{i}'] or None))
        if item: wants.append(dict(kind='item', id=item, count=m))
    if q['SpecialFlags'] & 2 and not wants: wants.append(dict(kind='event', id=q['entry'], count=1, text=q['EndText'] or None))
    quests[q['entry']] = dict(title=q['Title'], level=q['QuestLevel'], min=q['MinLevel'], side=side(q['RequiredRaces']), classes=q['RequiredClasses'], details=q['Details'], goal=q['Objectives'], reward=q['OfferRewardText'], waiting=q['RequestItemsText'], wants=wants,
        before=q['PrevQuestId'], after=q['NextQuestId'], next=q['NextQuestInChain'], group=q['ExclusiveGroup'], money=q['RewOrReqMoney'], base=q['RewMoneyMaxLevel'], gives=q['SrcItemId'], source=[q[f'ReqSourceId{i}'] for i in range(1, 5) if q[f'ReqSourceId{i}']],
        choice=[[q[f'RewChoiceItemId{i}'], q[f'RewChoiceItemCount{i}']] for i in range(1, 7) if q[f'RewChoiceItemId{i}']], items=[[q[f'RewItemId{i}'], q[f'RewItemCount{i}']] for i in range(1, 5) if q[f'RewItemId{i}']], event=bool(q['SpecialFlags'] & 2), players=q['SuggestedPlayers'], at=[q['PointX'], q['PointY']] if q['PointMapId'] == 530 else None, start=[], end=[])
for table, key, on in (('creature_questrelation', 'start', 'creature'), ('creature_involvedrelation', 'end', 'creature'), ('gameobject_questrelation', 'start', 'object'), ('gameobject_involvedrelation', 'end', 'object')):
    for r in R(f'select id, quest from {table}'):
        if r['quest'] in quests: quests[r['quest']][key].append([on, r['id']])
for r in R('select entry, startquest from item_template where startquest > 0'):
    if r['startquest'] in quests: quests[r['startquest']]['start'].append(['item', r['entry']])
for r in R('select id, quest from areatrigger_involvedrelation'):
    if r['quest'] in quests: quests[r['quest']]['trigger'] = r['id']
# What nobody gives and nobody takes was never played: leftovers in the database. A quest that only lacks one of the two is kept and shown, to be looked at.
for k in [k for k, q in quests.items() if not q['start'] and not q['end'] and 'trigger' not in q]: del quests[k]; left['nobody gives or takes it'] += 1
save('quests', quests); print('   left out:', dict(left), '| no giver:', [k for k, q in quests.items() if not q['start']], '| no taker:', [k for k, q in quests.items() if not q['end']])

# ── creatures
# What only stands there during a festival is left out.
festive = {r['guid'] for r in R('select guid from game_event_creature where event > 0')}; festive_things = {r['guid'] for r in R('select guid from game_event_gameobject where event > 0')}
spawns = R(f'select guid, id, map, position_x x, position_y y, position_z z, orientation o, spawndist d, MovementType m from creature where ({BOX}) or map in (542, 543)')
# Some places have no fixed inhabitant but a choice of several. They are dealt out in turn.
choice = collections.defaultdict(list); [choice[r['guid']].append(r['entry']) for r in R('select guid, entry from creature_spawn_entry order by guid, entry')]
for s in spawns:
    if s['id'] == 0 and choice[s['guid']]: s['id'] = choice[s['guid']][s['guid'] % len(choice[s['guid']])]
all_ = len(spawns); spawns = [s for s in spawns if s['guid'] not in festive and (s['map'] != 530 or inside(s['x'], s['y']))]; print('   cut at the border:', all_-len(spawns)); spawns_all = spawns
targets = {w['id'] for q in quests.values() for w in q['wants'] if w.get('on') == 'creature'} | {i for q in quests.values() for on, i in q['start'] + q['end'] if on == 'creature'}
CALLED = {16939, 20145}     # who only comes when a quest calls
ids = {s['id'] for s in spawns} | targets | CALLED | {17536, 17537, 17540}; paths = collections.defaultdict(list)
for w in R(f'select m.* from creature_movement m join creature c on c.guid = m.Id where (c.{BOX.replace("position_", "c.position_")}) or c.map in (542, 543) order by m.Id, m.Point'):
    paths[w['Id']].append([round(w['PositionX'], 1), round(w['PositionY'], 1), round(w['PositionZ'], 1), round(w.get('WaitTime', 0)/1000, 1)])
kinds, loot_ids = {}, set()
marks = ','.join(map(str, sorted(ids)))
for t in R(f'select t.*, e.equipentry1 a, e.equipentry2 b, e.equipentry3 c from creature_template t left join creature_equip_template e on e.entry = t.EquipmentTemplateId where t.Entry in ({marks})'):
    stands = stand(t); marks_ = t['CreatureType'] == 10 and not t['NpcFlags'] and (t['ExtraFlags'] & 128 or any(w in t['Name'] for w in ('Trigger', 'Marker', 'Bunny', 'Invis', 'Air Force', 'Camera', '[PH]', 'Target', 'Void Spawner', 'Dummy', 'Fear Controller', '[DND]')))
    kinds[t['Entry']] = dict(side='mark' if marks_ else stands, name=t['Name'], sub=t['SubName'] or None, displays=[t[f'DisplayId{i}'] for i in range(1, 5) if t[f'DisplayId{i}']], rank=t['Rank'], low=t['MinLevel'], high=t['MaxLevel'], health=t['MaxLevelHealth'], damage=[t['MinMeleeDmg'], t['MaxMeleeDmg']], swing=t['MeleeBaseAttackTime']/1000, run=t['SpeedRun'], walk=t['SpeedWalk'], sight=t['Detection'],
        type=t['CreatureType'], family=t['Family'], faction=t['Faction'], npc=t['NpcFlags'], unit=t['UnitFlags'], held=[f'item-{i}' for i in (t['a'], t['b'], t['c']) if i], scale=t['Scale'], loot=t['LootId'], gold=[t['MinLootGold'], t['MaxLootGold']], cls=t['UnitClass'], spells=t['SpellList'], vendor=t['VendorTemplateId'], extra=t['ExtraFlags'], credit=[t[f'KillCredit{i}'] for i in (1, 2) if t[f'KillCredit{i}']], fly=bool(t['InhabitType'] & 4 and not t['InhabitType'] & 1))
    if t['LootId']: loot_ids.add(t['LootId'])
save('kinds', kinds); save('spawns', [dict(guid=s['guid'], kind=s['id'], map=s['map'], at=[round(s['x'], 2), round(s['y'], 2), round(s['z'], 2)], turn=round(s['o'], 3), area=area(s['x'], s['y']) if s['map'] == 530 else 0, roam=s['d'] if s['m'] == 1 else 0, path=paths.get(s['guid'], [])) for s in spawns if s['id'] in kinds])
print('   on the ground by map:', dict(collections.Counter(s['map'] for s in spawns)), '| walk a path:', sum(1 for s in spawns if paths.get(s['guid'])), '| targets that stand nowhere:', sorted(targets-{s['id'] for s in spawns}))

# ── things that can be opened, picked, read or used
objs = R(f'select guid, id, map, position_x x, position_y y, position_z z, orientation o, rotation2 r2, rotation3 r3 from gameobject where ({BOX}) or map in (542, 543)')
choice = collections.defaultdict(list); [choice[r['guid']].append(r['entry']) for r in R('select guid, entry from gameobject_spawn_entry order by guid, entry')]
for o in objs:
    if o['id'] == 0 and choice[o['guid']]: o['id'] = choice[o['guid']][o['guid'] % len(choice[o['guid']])]
objs = [o for o in objs if o['guid'] not in festive_things and (o['map'] != 530 or inside(o['x'], o['y']))]
oid = {o['id'] for o in objs} | {w['id'] for q in quests.values() for w in q['wants'] if w.get('on') == 'object'} | {i for q in quests.values() for on, i in q['start'] + q['end'] if on == 'object'}
things = {t['entry']: t for t in R(f"select * from gameobject_template where entry in ({','.join(map(str, sorted(oid)))})")}
save('objects', dict(kinds={k: dict(name=t['name'], type=t['type'], display=t['displayId'], size=t['size'], data=[t[f'data{i}'] for i in range(0, 24)], flags=t.get('flags', 0)) for k, t in things.items()}, spawns=[dict(guid=o['guid'], kind=o['id'], map=o['map'], at=[round(o['x'], 2), round(o['y'], 2), round(o['z'], 2)], turn=round(o['o'], 3)) for o in objs if o['id'] in things]))

rows, word = client('GameObjectDisplayInfo'); model = {r_[0]: word(r_[1]) for r_ in rows}; looks = sorted({t['displayId'] for t in things.values() if t['displayId'] in model and t['type'] not in (6, 7)})
os.makedirs('_work/recipes', exist_ok=True); open('_work/recipes/objects.txt', 'w').write('\n'.join(f'{i}|{model[i]}' for i in looks)); print('   object looks:', len(looks), 'of them whole buildings:', sum(1 for i in looks if model[i].lower().endswith('.wmo')))
voices = sorted({d for e, k in kinds.items() if k['side'] != 'mark' for d in k['displays']}); snd = json.load(open('data/sounds.json')); old = {k: v for k, v in snd['voices'].items() if not k.isdigit()}; snd['voices'] = old | {str(d): d for d in voices}; json.dump(snd, open('_work/recipes/sounds.json', 'w'), indent=1)

# ── who sells what, and what falls from whom
shops = collections.defaultdict(list)
for e, k in kinds.items():
    for r in R('select item from npc_vendor where entry = ?', e) + (R('select item from npc_vendor_template where entry = ?', k['vendor']) if k['vendor'] else []): shops[e].append(r['item'])
save('shops', {k: sorted(set(v)) for k, v in shops.items()})
refs = {}
def table(name, i, deep=0):
    out = []
    for r in R(f'select * from {name} where entry = ?', i):
        ref = r['mincountOrRef']
        if ref < 0:
            if deep < 4: out.append(dict(ref=-ref, chance=abs(r['ChanceOrQuestChance']), group=r['groupid'], times=r['maxcount'])); refs.setdefault(-ref, None)
        else: out.append(dict(item=r['item'], chance=abs(r['ChanceOrQuestChance']), quest=r['ChanceOrQuestChance'] < 0, group=r['groupid'], low=ref, high=r['maxcount']))
    return out
loot = {i: table('creature_loot_template', i) for i in sorted(loot_ids)}; chests = {t['data1']: table('gameobject_loot_template', t['data1']) for t in things.values() if t['type'] in (3, 25) and t['data1']}
while any(v is None for v in refs.values()):
    for k in [k for k, v in refs.items() if v is None]: refs[k] = table('reference_loot_template', k, 1)
save('loot', dict(creatures=loot, objects=chests, shared=refs))

# ── items: whatever can be won, bought, found or worn at these levels
wanted = {i for v in shops.values() for i in v} | {w['id'] for q in quests.values() for w in q['wants'] if w['kind'] == 'item'} | {i for q in quests.values() for i, _ in q['choice'] + q['items']} | {q['gives'] for q in quests.values()} | {i for q in quests.values() for i in q['source']} | {i for q in quests.values() for on, i in q['start'] if on == 'item'}
for part in (loot, chests, refs): wanted |= {r['item'] for v in part.values() for r in v or [] if 'item' in r}
wanted |= {r['entry'] for r in R("select entry from item_template where class in (2, 4) and InventoryType > 0 and Quality in (2, 3, 4) and RequiredLevel between 55 and 65 and name not like '%Test%' and name not like '%Deprecated%' and name not like 'Monster -%' and name not like '%[PH]%' and name not like '%OLD%'")}
wanted |= {16730, 16731, 16732, 16733, 16734, 16735, 16736, 16737, 18348, 12602, 17076, 16682, 16683, 16684, 16685, 16687, 16688, 16689, 18842, *range(16722, 16730), 18717, *range(16469, 16477), 18867, 20666, *range(16666, 16674), 19104, 18531, 16690, 16691, 16692, *range(16694, 16698), 22335}     # what the heroes begin with
wanted |= set(range(22572, 22579)) | {21877, 14047, 3928, 13446, 22829, 6149, 13444, 22832}     # motes and cloth for talents, potions
wanted.discard(0); items = {}
for r in R(f"select * from item_template where entry in ({','.join(map(str, sorted(wanted)))})"):
    items[r['entry']] = dict(name=r['name'], cls=r['class'], sub=r['subclass'], display=r['displayid'], quality=r['Quality'], slot=r['InventoryType'], level=r['ItemLevel'], need=r['RequiredLevel'], buy=r['BuyPrice'], count=r['BuyCount'], sell=r['SellPrice'], stack=r['stackable'], classes=r['AllowableClass'], races=r['AllowableRace'], bond=r['bonding'], set=r['itemset'],
        stats={str(r[f'stat_type{i}']): r[f'stat_value{i}'] for i in range(1, 11) if r[f'stat_value{i}']}, low=r['dmg_min1'], high=r['dmg_max1'], delay=r['delay'], armor=r['armor'], block=r['block'], spells=[[r[f'spellid_{i}'], r[f'spelltrigger_{i}']] for i in range(1, 6) if r[f'spellid_{i}']], random=r['RandomProperty'] or -r['RandomSuffix'], text=r['description'] or None, quest=r['startquest'], food=r['FoodType'])
# What an item does while it is worn stands in spells, not in its lines. The plain ones become numbers here: attack power, spell power, healing, mana per five seconds and ratings.
RATING = {1: 12, 2: 13, 3: 14, 4: 15, 5: 31, 6: 31, 7: 18, 8: 32, 9: 32, 10: 21, 14: 35, 15: 35, 16: 35, 17: 36, 18: 36, 19: 30, 23: 37}
def worn(i):
    out, s = collections.Counter(), SPELL.get(i)
    if not s: return out
    for k in (1, 2, 3):
        if s[f'Effect{k}'] != 6: continue
        aura, n, misc = s[f'EffectApplyAuraName{k}'], low(s, k), s[f'EffectMiscValue{k}']
        if aura == 99: out['ap'] += n
        elif aura == 124 and not out['ap']: out['ap'] += n
        elif aura == 13 and misc & 126: out['sp'] = max(out['sp'], n)
        elif aura == 135: out['heal'] = max(out['heal'], n)
        elif aura == 85 and misc == 0: out['mp5'] += n
        elif aura == 189: 
            hit = {RATING[b] for b in RATING if misc & 1 << b}; 
            for x in list(hit)[:1]: out[str(x)] += n
        elif aura == 158: out['blockvalue'] += n
        elif aura == 22 and misc & 1: out['armor'] += n
    return out
plain = odd = 0
for i in items.values():
    more = collections.Counter(); left = []
    for sp, trig in i['spells']:
        w = worn(sp) if trig == 1 else None
        if w: more.update(w); plain += 1
        elif i['cls'] in (2, 4): left.append([sp, trig]); odd += 1
        else: left.append([sp, trig])
    for k, v in more.items(): i['stats'][k] = i['stats'].get(k, 0) + v
    i['spells'] = left
    if i['cls'] == 0 and left:
        sp = SPELL.get(left[0][0]); i['use'] = {}
        for k in (1, 2, 3):
            if sp and sp[f'Effect{k}'] == 10: i['use']['health'] = [low(sp, k), low(sp, k)+max(0, sp[f'EffectDieSides{k}']-1)]
            if sp and sp[f'Effect{k}'] == 30: i['use']['mana'] = [low(sp, k), low(sp, k)+max(0, sp[f'EffectDieSides{k}']-1)]
print(f'   worn effects turned into numbers: {plain}, left as effects: {odd}')
save('items', items); gear = [i for i in items.values() if i['cls'] in (2, 4) and i['slot']]
print('   gear:', len(gear), dict(collections.Counter(i['quality'] for i in gear)), '| wanted but unknown:', len(wanted-set(items)))

# ── places: names, the map of the menu and where one can fly
T = {t[0]: (t[1], *[round(real(v), 1) for v in t[2:6]]) for t in client('AreaTrigger')[0]}; doors = [dict(map=T[r['id']][0], at=T[r['id']][1:4], to=r['target_map'], land=[round(r[f'target_position_{k}'], 1) for k in 'xyz'], turn=round(r['target_orientation'], 2)) for r in R('select * from areatrigger_teleport') if r['id'] in T and {T[r['id']][0], r['target_map']} <= {530, 542, 543}]
rows, word = client('TaxiNodes'); fly = [dict(id=x[0], name=word(x[5]), at=[round(real(v), 1) for v in x[2:5]]) for x in rows if x[1] == 530 and inside(real(x[2]), real(x[3])) and 'Quest' not in word(x[5]) and 'Dark Portal' not in word(x[5]) or x[0] in (129, 130)]
w = next(x for x in client('WorldMapArea')[0] if x[2] == ZONE); bounds = [real(v) for v in w[4:8]]
spots = collections.defaultdict(list)
for (c, r_), t in grid.items():
    for i, a in enumerate(t):
        if AREA.get(a, (0,))[0] == ZONE: spots[a].append((c, r_, i))
cell = 533.33333/16; centre = {}
for a in spots:
    pts = [(x, y) for x in range(-1700, 1500, 30) for y in range(800, 5700, 30) if area(x, y) == a]
    if pts: centre[a] = [round(sum(p[0] for p in pts)/len(pts)), round(sum(p[1] for p in pts)/len(pts)), len(pts)]
trig = {t[0]: [real(t[2]), real(t[3]), real(t[4]), real(t[5])] for t in client('AreaTrigger')[0]}
save('places', dict(bounds=bounds, areas={a: dict(name=AREA[a][1], at=centre[a]) for a in centre}, flights=fly, doors=doors, graves=[[round(r['x'], 1), round(r['y'], 1), round(r['z'], 1)] for r in spawns_all if r['id'] == 6491], triggers={q['trigger']: trig[q['trigger']] for q in quests.values() if q.get('trigger') in trig},
    cells=[[area(1500-j*33.3333-16, 5700-i*33.3333-16) for i in range(147)] for j in range(96)]))
from PIL import Image
if not os.path.exists('_work/client/map/Hellfire12.png'): rows, word = client('WorldMapOverlay'); take([rf'Interface\WorldMap\Hellfire\Hellfire{i}.blp' for i in range(1, 13)]+[rf'Interface\WorldMap\Hellfire\{word(o[8])}{i}.blp' for o in rows if o[1] == w[0] and word(o[8]) for i in range(1, 13)], '_work/client/map')
m = Image.new('RGBA', (1024, 768)); [m.paste(Image.open(f'_work/client/map/Hellfire{i+1}.png').convert('RGBA'), (i % 4*256, i//4*256)) for i in range(12)]
rows, word = client('WorldMapOverlay'); have = {f.lower(): f for f in os.listdir('_work/client/map')}
for o in rows:
    n = word(o[8]) if o[8] else ''
    if o[1] != w[0] or not n: continue
    wide, high, x, y = o[9], o[10], o[11], o[12]; across = math.ceil(wide/256)
    for i in range(across*math.ceil(high/256)):
        f = have.get(f'{n}{i+1}.png'.lower())
        if f: t = Image.open(f'_work/client/map/{f}').convert('RGBA'); m.alpha_composite(t, (x+i % across*256, y+i//across*256))
m.crop((0, 0, 1002, 668)).convert('RGB').save(f'{OUT}/map.png'); print('   map drawn,', len(fly), 'flight points:', [f['name'].split(',')[0] for f in fly])
