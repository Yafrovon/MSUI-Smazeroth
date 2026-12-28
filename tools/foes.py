"""Everybody who stands in a dungeon: where, how strong, with what in their hands and which way they walk. Writes _work/game/<name>.json. Usage: foes.py [name map]"""
import json, os, sqlite3, sys
from wowdata import DB
name, map_ = (sys.argv[1], int(sys.argv[2])) if len(sys.argv) > 2 else ('ramparts', 543)
db = sqlite3.connect(f'file:{DB}tbcdb.sqlite?mode=ro&immutable=1', uri=True); db.row_factory = sqlite3.Row; R = lambda q, *a: [dict(r) for r in db.execute(q, a)]
EXTRA = {543: (17536, 17537, 17540)}.get(map_, ())     # who only appears during a boss
kinds = {}
for t in R(f"select t.*, e.equipentry1 a, e.equipentry2 b, e.equipentry3 c from creature_template t left join creature_equip_template e on e.entry = t.EquipmentTemplateId where t.Entry in (select id from creature where map = ?) or t.Entry in ({','.join(map(str, EXTRA)) or 0})", map_):
    held = [f'item-{i}' for i in (t['a'], t['b'], t['c']) if i]
    kinds[t['Entry']] = dict(name=t['Name'], display=t['DisplayId1'], rank=t['Rank'], low=t['MinLevel'], high=t['MaxLevel'], health=t['MaxLevelHealth'], damage=[t['MinMeleeDmg'], t['MaxMeleeDmg']], swing=t['MeleeBaseAttackTime']/1000, run=t['SpeedRun'], walk=t['SpeedWalk'], sight=t['Detection'], held=held, kind=t['CreatureType'])
spawns = []
paths = {}
for w in R('select m.* from creature_movement m join creature c on c.guid = m.id where c.map = ? order by m.id, m.point', map_): paths.setdefault(w['id' if 'id' in w else 'Id'], []).append([round(w[k], 2) for k in w if k.lower() in ('position_x', 'position_y', 'position_z', 'positionx', 'positiony', 'positionz')])
for c in R('select * from creature where map = ? order by guid', map_): spawns.append(dict(guid=c['guid'], kind=c['id'], at=[round(c['position_x'], 3), round(c['position_y'], 3), round(c['position_z'], 3)], turn=round(c['orientation'], 3), roam=c['spawndist'], path=paths.get(c['guid'], [])))
groups = [dict(r) for r in db.execute('select g.Id, g.Name, s.Guid from spawn_group g join spawn_group_spawn s on s.Id = g.Id join creature c on c.guid = s.Guid where c.map = ? and g.Type = 0', (map_,))]
start = R('select * from areatrigger_teleport where target_map = ?', map_)[0]
json.dump(dict(map=map_, start=[start['target_position_x'], start['target_position_y'], start['target_position_z'], start['target_orientation']], kinds=kinds, spawns=spawns), open(f'_work/game/{name}.json', 'w'), indent=1)
print(len(kinds), 'kinds,', len(spawns), 'spawns,', sum(1 for s in spawns if s['path']), 'walk a path,', len(groups), 'in spawn groups', sorted({g['Name'] for g in groups})[:12])
