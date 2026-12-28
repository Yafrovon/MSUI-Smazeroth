"""Reads the 2.4.3 tables: the client's own (_work/client/dbc, taken with take()) and the server's (world.sqlite of Journey to the Temple)."""
import os, re, sqlite3, struct
from clientdata import CLIENT, take, dbc, rows, text, spell_icon
DB = open('_work/tbcdata.txt').read().strip()+'/' if os.path.exists('_work/tbcdata.txt') else '../MSUI-Journey-to-the-Temple/data/source/'
def base(n): c = sqlite3.connect(f'file:{DB}{n}.sqlite?mode=ro&immutable=1', uri=True); c.row_factory = sqlite3.Row; return c
world = base('world')
SPELL = {r['Id']: dict(r) for r in world.execute('select * from spell_template')}
_words = text('Spell'); WORDS = {r[0]: (_words(r[127]), _words(r[144]), _words(r[161]), _words(r[178]), r[124]) for r in rows('Spell', 'I')}
DURATION = {r[0]: r[1] for r in rows('SpellDuration')}; CAST = {r['id']: r['ms'] for r in world.execute('select id,ms from dbc_spellcasttimes')}; RADIUS = dict((r[0], struct.unpack('f', struct.pack('i', r[1]))[0]) for r in rows('SpellRadius')); RANGE = {r['id']: r['maxyd'] for r in world.execute('select * from dbc_spellrange')}
def low(s, k): return s[f'EffectBasePoints{k}']+s[f'EffectBaseDice{k}'] if s[f'EffectDieSides{k}'] else s[f'EffectBasePoints{k}']+s[f'EffectBaseDice{k}']
def high(s, k): return s[f'EffectBasePoints{k}']+max(s[f'EffectDieSides{k}'], s[f'EffectBaseDice{k}'])
def seconds(ms): return f'{ms/1000:g} sec' if ms < 60000 else f'{ms/60000:g} min' if ms < 3600000 else f'{ms/3600000:g} hour'+('s' if ms > 3600000 else '')
def describe(i, which=2):
    """The client's tooltip with its placeholders filled in."""
    if i not in WORDS or i not in SPELL: return ''
    def value(token, sid):
        s = SPELL.get(int(sid) if sid else i); m = re.fullmatch(r'([a-zA-Z])(\d?)', token)
        if s is None or m is None: return None
        c, k = m[1], int(m[2] or 1); k = min(max(k, 1), 3); d = DURATION.get(s['DurationIndex'], 0)
        if c == 's': a, b = abs(low(s, k)), abs(high(s, k)); return f'{min(a, b)} to {max(a, b)}' if a != b else str(a)
        if c == 'm': return str(abs(low(s, k)))
        if c == 'M': return str(abs(high(s, k)))
        if c == 'o': t = s[f'EffectAmplitude{k}'] or 3000; return str(abs(low(s, k))*max(1, d//t))
        if c == 't': return f"{(s[f'EffectAmplitude{k}'] or 3000)/1000:g}"
        if c in 'dD': return seconds(d) if d > 0 else 'until cancelled'
        if c == 'a': return f"{RADIUS.get(s[f'EffectRadiusIndex{k}'], 0):g}"
        if c == 'x': return str(s.get(f'EffectChainTarget{k}') or 1)
        if c == 'n': return str(s['ProcCharges'])
        if c == 'h': return str(s['ProcChance'])
        if c == 'i': return str(s['MaxAffectedTargets'] or '')
        if c == 'r': return f"{RANGE.get(s['RangeIndex'], 0):g}"
        if c == 'q': return str(abs(s[f'EffectMiscValue{k}']))
        if c == 'b': return f"{s[f'EffectPointsPerComboPoint{k}']:g}"
        if c == 'e': return f"{s.get('EffectMultipleValue1') or 1:g}"
        if c == 'u': return str(s['StackAmount'])
        if c == 'v': return str(s['MaxLevel'])
        return None
    t = WORDS[i][which]
    def math(m):
        e = re.sub(r'\$(\d*)([a-zA-Z]\d?)', lambda q: (value(q[2], q[1]) or '0').split(' ')[0], m[1])
        if not re.fullmatch(r'[\d\s.+*/()-]+', e): return '?'
        try: return f'{eval(e):.{m[2] or 0}f}'
        except Exception: return '?'
    t = re.sub(r'\$\{([^}]*)\}(?:\.(\d))?', math, t)
    t = re.sub(r'\$([*/])([\d.]+);(\d*)([a-zA-Z]\d?)', lambda m: (lambda v: '?' if v is None else ' to '.join(f'{float(x)*float(m[2]) if m[1] == "*" else float(x)/float(m[2]):g}' for x in v.split(' to ')))(value(m[4], m[3])), t)
    last = ['1']
    def plain(m):
        v = value(m[2], m[1]); last[0] = (v or '1').split(' ')[-1]; return v if v is not None else '?'
    t = re.sub(r'\$(\d*)([a-zA-Z]\d?)(?![a-zA-Z:])', plain, t); t = re.sub(r'\$[lL]([^:;]*):([^;]*);', lambda m: m[1] if last[0] == '1' else m[2], t); t = re.sub(r'\$g([^:;]*):([^;]*);', r'\1', t)
    return re.sub(r'\s+', ' ', t).strip()
