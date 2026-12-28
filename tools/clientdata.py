"""Client tables shared by the arena and the optional RPG tools."""
import functools, os, struct, subprocess

os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
CLIENT = open('_work/client.txt', encoding='utf-8').read().strip()+'/Data'
def take(names, into):
    """Copies files out of the client. Pictures become .png."""
    os.makedirs(into, exist_ok=True)
    lst = f'{into}/list.txt'
    with open(lst, 'w', encoding='utf-8') as listing:
        listing.write('\n'.join(sorted(set(names), key=str.lower)))
    result = subprocess.run(['dotnet', '_work/bin/bake/Legends.Bake.dll', 'files', CLIENT, str(into), lst],
                            stdout=subprocess.PIPE, text=True, check=True)
    print(f'{into}:', (result.stdout.strip().splitlines() or ['no output'])[-1])


_need = [n for n in ('Spell', 'SpellDuration', 'SpellRadius', 'SpellIcon') if not os.path.exists(f'_work/client/dbc/{n}.dbc')]
if _need: take([rf'DBFilesClient\{n}.dbc' for n in _need], '_work/client/dbc')
@functools.lru_cache(None)
def dbc(n):
    b = open(f'_work/client/dbc/{n}.dbc', 'rb').read(); _, rows, cols, size, _ = struct.unpack('<4s4I', b[:20]); s = b[20+rows*size:]
    return b[20:20+rows*size], rows, cols, size, lambda o: s[o:s.index(b'\0', o)].decode('utf-8', 'replace') if 0 < o < len(s) else ''
def rows(n, fmt='i'): b, r, c, size, _ = dbc(n); return [struct.unpack_from(f'<{c}{fmt}', b, i*size) for i in range(r)]
def text(n): return dbc(n)[4]
SPELL_ICONS = {r[0]: r[124] for r in rows('Spell', 'I')}
_ip = text('SpellIcon'); ICON = {r[0]: _ip(r[1]).split('\\')[-1] for r in rows('SpellIcon', 'I')}
def spell_icon(i): return ICON.get(SPELL_ICONS[i], '') if i in SPELL_ICONS else ''
