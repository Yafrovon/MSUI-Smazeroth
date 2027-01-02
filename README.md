# MSUI: Smazeroth

Smazeroth is a local fighting game for one or two players, built from the arenas, raids, heroes and spells of your own Burning Crusade client. All nine classes are in it, each with ten great moves and its own strings of blows. Fight each other in twelve arenas, or go through a campaign of 56 bosses, from the Deadmines to the Sunwell, and win the armour of tiers 0 to 6.

## Screenshots

| Nagrand Arena · Mage vs. Shaman | Molten Core · Warrior vs. Ragnaros |
| --- | --- |
| [![A golden dragon breathes fire across Nagrand Arena as the Mage’s combo counter reaches seven hits.](docs/screenshots/nagrand-duel.png)](docs/screenshots/nagrand-duel.png) | [![Ragnaros raises his hammer while a red arc on the ground surrounds the Warrior.](docs/screenshots/ragnaros.png)](docs/screenshots/ragnaros.png) |
| **Chain your attacks.** The Mage catches the Shaman with *The dragon behind me*. The counter on the left tracks hits and damage. | **Watch the floor.** The red arc shows where the hammer will land. Dodge clear, then move back in to break the boss’s stance. |

## Build and play on Windows

You need your own **World of Warcraft: The Burning Crusade 2.4.3** installation with its original `Data` folder and MPQ archives. Setup reads that folder and writes to `_work/` in this checkout. No server, account, database export or sibling project is needed for the arena.

Install Git, the .NET 9 SDK, Python 3.12 and the **.NET edition of Godot 4.6.3**. Keep Godot's support files beside its executable. Run the following in PowerShell, replacing both example paths with your own.

```powershell
git clone https://github.com/Yafrovon/MSUI-Smazeroth.git
cd MSUI-Smazeroth
python -m pip install Pillow
python tools/setup.py "D:\Games\World of Warcraft 2.4.3"
python tools/campaign.py
$env:GODOT = "D:\Godot\Godot_v4.6.3-stable_mono_win64.exe"
.\Play.cmd
```

The first build restores NuGet packages, then extracts the fighters, their equipment, effects, icons, sounds and the arena. See `_work/setup.log` for details. You can pass the client's `Data` folder directly. If you change clients, use a fresh clone so cached files stay separate.

For double-click launch, put the full path of your Godot executable on one line in `_work/godot.txt` without quotes, or put `godot.exe` on your PATH. The `GODOT` environment variable takes precedence. Run `Play.cmd` again to rebuild the code and play. Rerun setup after changes to extraction recipes.

## Duels

Twelve arenas: Nagrand, Blade's Edge, the Ruins of Lordaeron, and nine rooms out of the dungeons and raids, among them Onyxia's Lair, C'Thun's chamber, Kael'thas' hall and the Sunwell. Every room is fought in up to its own walls. Only Nagrand comes with `tools/setup.py`; the others are there after `tools/campaign.py`.

## The campaign

`python tools/campaign.py` takes the later classes' beasts and spells, the bosses, their rooms and voices, the armour of all tiers and the loading pictures out of the same client. The rooms need about 3 GB in `_work/world` and between six minutes and a quarter of an hour the first time. It leaves alone what is already there and still up to date; `--force` makes everything anew. Without it the duels in Nagrand work as before and the campaign stays closed.

Seven acts, one for each tier of armour from 0 to 6, with 56 bosses. Every raid of the game up to patch 2.4.3 is in it, and each boss stands in its own room and speaks with its own voice.

| Act | Armour | Where |
|---|---|---|
| 1 | Tier 0 | The Deadmines to Blackrock Spire: VanCleef, Arugal, Herod, Theradras, Thaurissan, Gandling, Rivendare, Drakkisath |
| 2 | Tier 1 | Molten Core and Zul'Gurub: Lucifron, Magmadar, Geddon, Golemagg, Majordomo, Mandokir, Hakkar, Ragnaros |
| 3 | Tier 2 | Onyxia, Blackwing Lair and Ahn'Qiraj: Onyxia, Vaelastrasz, Broodlord, Chromaggus, Nefarian, Ossirian, Vek'lor, C'Thun |
| 4 | Tier 3 | Azuregos and Naxxramas: Anub'Rekhan, Faerlina, Patchwerk, Thaddius, Sapphiron, Kel'Thuzad |
| 5 | Tier 4 | Outland's dungeons, Karazhan, Gruul, Magtheridon: Kargath, Aeonus, Murmur, Attumen, the Curator, Malchezaar |
| 6 | Tier 5 | Kazzak, Serpentshrine Cavern and Tempest Keep: Hydross, Leotheras, Vashj, Al'ar, Void Reaver, Kael'thas |
| 7 | Tier 6 | Zul'Aman, Hyjal, the Black Temple and the Sunwell: Zul'jin, Winterchill, Azgalor, Archimonde, Gorefiend, Shahraz, Illidan, Brutallus, Felmyst, Kil'jaeden |

A boss does not reel and cannot be thrown. It shows what it is about to do, with its body and on the floor, and one steps, jumps or dodges out of it. Blows wear down its stance until it breaks and lies open for a moment. At two thirds and one third of its health a new part of the fight begins. Ragnaros, C'Thun, Murmur and Kil'jaeden never leave their place: there one moves around what they do.

Every class earns its own armour, a few pieces from each boss, and the last boss of an act completes the set. In the campaign it makes blows harder and wounds lighter; in a duel a finished set is only a look. Progress lies in `user://campaign.json`, changed keys in `user://keys.json`.

To check: `dotnet run --project tools/duels -c Release -- boss all 8 1` lets every class fight every boss, and `-- fit 1,2,3,4,5,6,7 9` measures how hard each of them should strike (`Bosses.Measured.cs`). `--try=campaign` plays the way through the menus, `--try=bosses` shows all 56 side by side and says whether a helmet, a shoulder or a weapon is missing, and `--try=feats --boss=illidan` pictures everything a boss can do. A new room: give it a place in `Place.cs`, then `--try=scout --rooms=NAME` and `python tools/outline.py`.

## Source and local files

The authored attacks, ninety great moves and all boss fights live in `src/Legends.Core/Duel`, `godot/scripts/Duel` and `godot/scripts/Moments`. The shaders, spell IDs in `data/spells.json` and sound selections in `data/sounds.json` are versioned too. The client supplies the models, textures, effects, fonts and audio. Keep all client files, generated packs, local settings and recordings out of Git.

To build and test the code without a client, run these commands from the project root.

```powershell
dotnet build godot/Legends.csproj
dotnet build src/Legends.Bake -c Release
dotnet test tests/Legends.Tests
```

The combat tests run without game data. Tests that use the older Hellfire game skip automatically when its separate data export is absent. After setup, run `.\Play.cmd --try=fightmenu` to exercise the menu, both players, a great move, pause and rematch selection. `--try=menupad` goes through every page and from one fight to the next with nothing but a controller (`--keys` takes the arrows, `--part=mouse` the mouse, `--part=fights --won` the way after a victory). `--try=greats --a=Warrior` plays all ten great moves of a class and says whether any weapon or shield vanished on the way; `--try=wardrobe --stowed` shows how they hang on the back. Screenshots go to `_work/shots/`.

## Controls

| | First player | Second player | Controller |
|---|---|---|---|
| Walk; up and down go around the opponent | W A S D (alone also the arrows) | Arrows | Left stick |
| Light, heavy | J or left mouse, K or Q or E | Num 4, Num 5 | X, Y |
| Guard (hold) | L or right mouse | Num 6 or + | LT |
| Jump, dodge | Space, Shift | Num 0, Num 1 | A, B |
| Throw, rush | U or F, I or R | Num 2, Num 3 | LB, RB |
| Great moves for one, two, three sections of the meter | 1, 2, 3 | Num 7, 8, 9 | RT with X, Y, B |
| Pause | Escape | Escape | Start |

- In the menus the left stick, the cross, W A S D, the arrows and the mouse all move the same cursor. A, Enter or a click chooses; B or Escape goes back. X and Y (F and G) and the shoulder buttons (Q and E) do what the line at the bottom of the page says.
- Strings end in the class's own spells. The page "Moves and keys" lists them.
- Guard at the last moment and the attacker staggers. A throw goes through every guard; press throw yourself to get out.
- A dodge gets you out of nearly everything, also out of your own blow, and then that blow does nothing.
- A great move that comes out of a string which met is ready at once. Thrown out by itself it shows what is coming, and a blow breaks it off.
- [FINDINGS.md](FINDINGS.md) says for each of the first fifty moments whether it works as a great move, and why.

## Developer tools

Run shell scripts with Git Bash. Set `GODOT` to the console executable for logs and `FFMPEG` to the FFmpeg executable for recording, or put both commands on PATH.

Run these commands from the repository root after setup.

```bash
# Play a seeded match off-screen
bash tools/try.sh --try=duel --a=Priest --b=Shaman --seed=3

# Show selected great moves against a stationary opponent
bash tools/try.sh --try=greats --a=Mage --n=1,4

# Record all twenty great moves across three rounds at 1440p60
bash tools/film.sh showcase --a=Mage --b=Shaman --seed=3 --parade
```

The film appears in `_work/films/showcase.mp4`. Set `--ga=4,5,2` to pick the first fighter's moves in a regular duel. Use `--rich` to cycle through all ten.

For fast simulations without graphics or client data, run `dotnet run --project tools/duels -c Release -- 200 1.4`. The simulator reports wins and move usage. Run `dotnet run --project tools/duels -c Release -- parade Mage Shaman 1500` to search for seeds where every great move connects.

## Background and license

Smazeroth grew out of MSUI: Legends of Azeroth (branch `moments`, commit `81ca42e`). The shared engine and older RPG development tools remain here. The setup above builds the fighting game with its duels and its campaign of bosses. The older role-playing game requires additional data outside this repository.

See [design notes](DESIGN.md), [the GPL license](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md).
