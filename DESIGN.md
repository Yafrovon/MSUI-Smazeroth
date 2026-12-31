# MSUI: Smazeroth

A fighting game in the arenas and raids of The Burning Crusade, made of the spells and the big moments of Legends of Azeroth. The feel to go for is X-Men: Next Dimension, not its look. Started 27 December 2026. **Settled** is what Yafrovon decided. **Working values** are Claude's choices, there to be changed. **Open** waits for Yafrovon.

## Settled

- **Two fighters in one arena,** with the spells and the fifty moments that are already there. Which of the moments fit is something to find out: see [FINDINGS.md](FINDINGS.md).
- **The pace is fast and stays fast.** Slow motion belongs to the great blows only.
- **The arena is the battle area.** No artificial ring: one fights on the whole floor, up to the real walls and pillars.
- **Great moves are earned.** The meter fills a third slower than at first; between the two of them a great move comes about every thirteen seconds.
- **Nothing in this game is flat.** The Priest's painted tendrils, ribbon hands and thin puppet strings were weak, and so was the Shaman's wave. What grabs, holds or grows is a body with thickness, light on it and a place where it comes from (`godot/scripts/Fx.Dark.cs`, `godot/scripts/Fx.Sea.cs`).
- **The whole body moves.** A caster who only waves their hands is weak. They step, leap, spin and swing the staff; the rules own these ways (`Goes` in `Supers.cs`), the postures only draw them.
- **All nine classes,** each with ten great moves. Beasts, demons and animal forms appear inside a move, never as a third fighter.
- **A campaign of 40 to 60 bosses** with at least one from every raid and some from the dungeons. Whoever cannot move is fought as in Diablo 3: one moves around what they do. The others are two to three times as large as the hero and larger, and the camera goes back.
- **Armour is won, tier by tier from 0 to 6,** by each class for itself. One begins in plain things. A boss gives some pieces, the last boss of an act the rest. Its strength counts in the campaign only; in a duel it is a look.
- **Every boss wears all it has in the client:** helmet, shoulders, cape and weapons. `--try=bosses` checks each of them.
- **Nothing that somebody carries vanishes.** During a great move weapons and shield stay in the hands; where the move needs the hands for something else, they go onto the back, to the places the client has for them, and come back afterwards (`Rig.Stow`).
- **The menus are made for a controller first.** One cursor that nobody has to look for, one press for one thing, and a line at the bottom that says what there is to press. A page that is built anew leaves the cursor where it was (`Menu.Hand.cs`).
- **A boss is one long fight in three parts.**
- What was settled for the game before still counts here: strings of light and heavy that end in WoW's spells, a dodge that cancels a blow and its damage, a glow only on the last blow, a colour and a picture for every spell, voices on heavy blows, no roof or wall cut away for the camera.

## Working values

- **Nagrand Arena,** all of its floor, about a hundred yards across, measured from the client's own arena (`src/Legends.Core/Duel/Stage.cs`). The two gates are shut, since behind them is only a ramp. Whoever is thrown against a wall or a pillar takes damage and comes back to the attacker. Pillars stop shots and waves.
- **Every other room** is measured by the game itself, twice a yard, and outlined by `tools/outline.py`: 58 of them, up to their own walls. Where a room goes on through a wide gate or into open country, the edge is a wall of mist that one sees when somebody comes near. Twelve can be chosen for a duel.
- **56 bosses in seven acts** (`Bosses.cs`, `Bosses.Fights.cs`). Each has nine to twelve moves built around what it is known for: Thaddius shifts polarity and burns one half of the room, Sapphiron flies up and leaves only a few dry places, C'Thun's eye looks around and one walks with it. All of it can be seen coming: the floor warns a good second, and what is drawn is what hurts. Low waves are jumped over, high ones have a gap, some floors pull, some shots turn after the hero until a dodge shakes them off. Of a volley the first shot strikes in full, the rest only grazes.
- **How hard they are is measured** (`Bosses.Measured.cs`): a test player of normal skill in the armour of the act beats the bosses of act 1 in 91 of 100 fights, those of act 7 in 74, the last of all in 66. A fight takes 45 to 90 seconds.
- **They speak** with their own voices from the client, 239 lines, with the words written under their name; the same line again only every third time.
- **Best of three rounds of sixty seconds.** All nine classes can be chosen, for one or two players, or to watch two computers.
- **The camera** stands at the side as in a classic fighting game, turns slowly with the two, and never cuts. Beside a wall or a pillar it looks for the nearest side from which both can be seen, and opens as far as it takes. In an ordinary exchange there is floor around both of them, so that it is easy to follow. For the 29 great moves that are larger than such a picture (`Vistas` in `Match.cs`) it goes back in one sweep until all of the titan, the wave or the dragon can be seen; the others stay near. Up and down walk around the opponent, so the floor is a real floor.
- **Guard** holds from the front and wears down. At the last moment it is a parry. A throw goes through it. Two **dodges**, which come back with time.
- **The meter** has three sections and fills with blows dealt, taken and guarded. Each fighter takes three great moves along, one for each price.
- **A great move** follows the opponent until it is settled and then goes where it goes. Out of a string that met it is ready in a third of a second and holds the opponent until it arrives, also in the air. In the open it shows itself, and a blow or a dodge breaks it off; the dodge gives two thirds of the meter back.
- **The computer** sees what can be seen, a little late, and nothing else. Now and then it saves up for a bigger move. Normal beats easy in about 73 of 100 fights, hard beats normal in 78.
- **Balance:** between two equal strong computer players every class wins 45 to 57 of 100 fights, a round takes about 26 seconds. With weaker play it tips more.
- **Music, gong and crowd** are the client's own for its arenas.

## Open

- How it feels in the hand, and how it sounds.
- How close it should come to a classic fighting game: commands on the stick, juggles, counters.
- Whether the two moments that do not fit, The snap and The choir, become a scene after the last round.
- How hard the campaign should be for a person instead of a test player.
- The Mage's new movements, once they are ready in the repository it came from.

# The game it came from

## MSUI: Legends of Azeroth

A single-player, real-time action RPG in Azeroth and Outland, built from the 2.4.3 client and the CMaNGOS-TBC data. It should feel like a PS2 adventure. No single game is the target. The influences are Champions of Norrath, the Lord of the Rings games on PS2 and Spyro's movement and secrets. Dungeons, raids, elites and world bosses are about mechanics, and there we learn from Dark Souls and Rogue Galaxy. Dungeon Siege: Throne of Agony is only a very small part of the mix.

Started 26 December 2026. **Settled** is what Yafrovon decided. **Working values** are Claude's choices, there to be changed. **Open** waits for Yafrovon.

## Settled

- **Alone.** One hero, no companions. Everything is tuned for that.
- **PC first.** A simpler phone version may come later.
- **Two looks,** as in MSUI-TBC's `pocket`: sharp 3D, and the PS1 look (the same models at 270 lines with fewer colours). You can switch between them. The PS1 look does not need to go further than pocket's.
- **WoW's own spell effects** to start with.
- **Your spells are instant.** The old cast time becomes cost, cooldown and a short recovery.
- **Simple enemies cast instantly too,** or it gets too cheap for the player. Bosses may have both instant spells and cast times.
- **Camera as in pocket's 3D world.**
- **Going into a building is a short fake load.** Roofs and walls are never cut away. Inside, the camera follows the limits of MSUI-TBC-Client in normal MMO mode.
- **Dodge** on a few charges that refill, with no stamina bar. Shield users can also block, and a well-timed block is a parry.
- **What has begun is finished.** An attack pressed during a spell comes right after it. A roll or a block breaks a spell or attack off at any moment. Before its effect, it then does nothing and costs nothing.
- **The pace never breaks off.** Attacks and skills leave the hero running.
- **The Warrior has an answer to a crowd:** a stomp that stuns, paid with rage, to be built up again and used again.
- **Blocking has to be visible.** No project of ours shows it yet, so it gets built here.
- **The real spawns and the real enemies.** Single wolves and kobolds may become easy with better gear. Crowded places stay interesting. We tune aggro and how far a pull spreads.
- **Bosses:** tank and healer jobs become the hero's own. A tank hit is something to parry, healing is potions, adds are a choice of target.
- **Jumping, gliding and secrets** worth climbing for, and real flight in Outland.
- **Real zones at real size.** Basically all chain quests come in, and anything with a real story.
- **First slice: Hellfire Ramparts** with a Warrior and a Mage at level 60.
- **Light and heavy attacks in strings,** in the spirit of Devil May Cry. The mode with one button was tried and dropped.
- **Skills live in the button presses.** What a string ends in is one of WoW's own spells, and the player chooses which: light, light, light can end in Heroic Strike, Cleave or Bloodthirst. There is no skill bar. A page in the menu shows the strings. All five classes have this, with the same ten strings.
- **Outside the strings** stay potions, the dodge, the guard, one move per class (Charge, Blink) and one last resort.
- **The weapon lights up only at the end of a string,** so that the big blow is seen. The glow follows MSUIClient's Spell Workshop.
- **What is not ready is shown.** Next to the potions stand the endings that are recovering, with their seconds. They flash when they are back.
- **Slow motion now and then,** at random, so that a finisher and its effect can be seen. It can be switched off.
- **Every boss has a floor of its own.** The idea comes from the ground effects of SuperUI-ARPG, drawn finer. It comes on top of what CMaNGOS gives the boss.
- **A boss is a battle.** A normal dungeon boss takes one to two minutes and an end boss longer. Heroic and raid bosses, once they exist, take five, ten or fifteen, with real parts and not only more health.
- **Nobody gets away with standing still.** A caster at range has to move as much as somebody with a sword.
- **Effects are layered.** WoW's spell stays and gets more of its own particles. Ripple, cracks and dust from pocket's effects come on top.
- **Every spell has one picture of its own that you know it by,** and a colour of its own. A class is never all gold or all violet. Hammer of Justice is a huge white-blue hammer that falls out of the sky onto the spot where the string ends. WoW's effect takes on the spell's colour and carries the picture, it does not cover it. Mage and Warrior are good as they are.
- **The heroes have voices.** Short grunts go with blows, louder ones with heavy blows and finishers, never with every swing. Words are rare: at the start of a fight, on a charge, when a boss wakes and when he is dead. They are the client's own voices of each race and sex. The settings have a slider for them.
- **The world is heard.** Every area has the music the client gives it (five tracks for the peninsula, own ones for Thrallmar, Honor Hold, Falcon Watch, Telhamat, the Ramparts and the Blood Furnace), short pieces play when somebody comes to a place such as the Stair of Destiny, and under it lies the wind of the area. Fires, torches, banners, crystals, machines and portals sound where they stand, animals now and then, villagers greet and say goodbye in their own voices. The one change: WoW is silent for three to five minutes between two tracks, here it is 12 to 32 seconds. Two sliders in the settings, music and sounds of the world. `tools/alive.py` takes all of it from the client, `Soundscape.cs` plays it.
- **The Mage has reasons to step in close.** Blink into them, then heavy: the staff goes up, gathers light and comes down in an Arcane Explosion.
- **Loot is TBC's real items with rolled stats.** The starting point is the Lootifier in MSUI-TBC.
- **Dying takes you back** to the last inn or campfire and costs some gold. Resting fills you up and brings the enemies back.
- **TBC's talent trees stay,** but we make up what is in them.
- **Combat is not based on Azeroth-Wind.** That one is slow and heavy on purpose, in the spirit of Morrowind. It is not Azeroth Quest either: no screens full of enemies.

## Working values

- Everything is built from the 2.4.3 client alone. The compiler is copied in, so this repository stands on its own.
- Pocket's camera, measured: 13 yards back, 17 degrees down, 46 degrees field of view, turned by the player, pulled in to 3.2 yards by walls. The TBC client goes in to 1.5 yards and eases back out.
- Houses, inns, towers, mines and caves get the short fade. Porches, tents and city streets do not. Enemies do not follow through a door.
- Enemy bolts fly straight at where you were when they were released, so an instant spell can still be sidestepped. Melee skills show in the swing.
- Every hit that connects counts. There are no random misses. Critical hits stay.
- Casters can move while casting.
- Ordinary blows never move the hero, blocked or not. Only heavy ones push.
- A hit holds the two bodies for a few hundredths of a second, never the whole game. Only a parry, a perfect dodge, a heavy blow taken and a boss breaking down or dying slow down everything.
- Hunters and warlocks keep their pets. A pet is part of the class and not a companion.
- Kill and collect counts in quests get smaller. Named targets stay.

## Facts the design rests on

Checked on 26 December 2026 against the local 2.4.3 client and the database copy in MSUI-Journey-to-the-Temple.

- TBC has no roll animation. `Dodge` is a flinch of one second. The roll has to be made.
- `ShieldBlock` and the parry animations exist in the models checked (human male, orc male, blood elf female). The character export in SuperUI-ARPG skips them, which is why blocking never showed.
- Of the spells that the database's AI tables give ordinary enemies, 73% are instant already (5,138 of 7,013). For elites and bosses it is 77%.
- The three boss encounters of the Ramparts have no spells in those tables. Their fights live in server scripts, so we write them.
- The Ramparts hold 107 creatures of 14 kinds.
- Of 6,599 quests, 4,844 are linked to at least one other. 590 chains have three or more quests (4,006 quests), 307 have five or more (3,026). "Part of a chain" alone therefore leaves out little.

## Hellfire Peninsula, as built

Yafrovon left these choices to Claude on 26 December 2026 ("Take your picks"). Every number is in `src/Legends.Core`: `Tune.cs`, `Skills.cs`, `Foes.cs`, `Wild.cs`, `Talents.cs`, `Gear.cs`.

- **One hero plays both sides.** Honor Hold and Thrallmar both take every class. Where one side's quest asks for the head of the other side's people, an enemy of both carries the thing instead.
- **Attacks are light and heavy only.** The one-button mode is gone. Each kind of weapon has its own strings. Light, light, light, heavy is the long one. Light, heavy throws an enemy up, and there are blows for the air. A short wait before the next press leads to other endings.
- **Strings that end in skills** (`Tricks.cs`), for Warrior and Mage:

  | Buttons | Warrior | Mage |
  |---|---|---|
  | Light, light, light | Heroic Strike, Cleave, Bloodthirst | Fireball, Frostbolt, Arcane Missiles |
  | Light, heavy | Overpower, Hamstring | Fire Blast, Dragon's Breath |
  | Light, light, heavy | Thunder Clap, Whirlwind | Arcane Explosion, Frost Nova |
  | Light, light, light, heavy | Mortal Strike, Execute, Slam | Pyroblast, Flamestrike |
  | Light, light, guard + light | Whirlwind, Thunder Clap, Shield Slam | Cone of Cold, Dragon's Breath, Flamestrike |
  | Own move, heavy | Slam, Cleave | Arcane Explosion, Frost Nova, out of the staff |
  | Guard + light | Shield Slam, Pummel | Frost Nova, Dragon's Breath |
  | Guard + heavy | Battle Shout, Spell Reflection | Ice Barrier, Mana Shield |
  | Own move | Charge | Blink |
  | Last resort | Last Stand, Recklessness | Icy Veins, Combustion |

  The first one is what a new hero has. A choice can be changed at any time and costs nothing. Without the rage or mana, or while the skill is not ready, the same blow comes without the skill and the weapon stays dark, so no press is ever dead. A Blink or Charge in the middle does not break a string. Close blows give the Mage two and a half times the mana.
- **Style.** Different moves in a row fill a meter from Bold to Legendary. It gives rage or mana and better drops. Taking a hit costs style.
- **Attributes.** Strength: damage and stagger. Agility: critical hits and speed. Stamina: health. Intellect: spell power and mana. Spirit: health and mana back with each hit. Hit, parry and dodge ratings break guards, widen the parry and quicken the roll.
- **The staff smash** is worked out on the skeleton: the Mage raises the staff over the head, it glows, comes down, and the Mage kneels. While it is raised it cannot be broken off, and blows do half their damage.
- **Seals.** Some of the Paladin's and Shaman's endings leave a light on the weapon that works on for a while: Seal of Command, Seal of Light, Windfury.
- **Talents:** a board per class with three paths. A node costs points and sometimes things found on the way or old gear. Nodes change moves. Ten points to begin with, two more with each level.
- **Items** are TBC's own, with rolled additions. One ordinary enemy in eight drops gear, elites and bosses always do.
- **Potions** come in stacks of 100 and are drunk while running. Traders in every camp sell them. They replaced the flasks.
- **Quests:** 151 of the zone's quests. Left out: repeatable ones, player against player, and level 70. Counts are about a third of WoW's. Eight begin with something an enemy carries. The two bombing missions are flights you steer. The exorcism in Honor Hold is a small fight.
- **Enemies** fight by what they are; the 113 kinds in the open share some 35 ways in `Wild.cs`, and named ones get extra moves. Everybody in the open hits 13% harder with each level of the hero, because good gear takes away more than half.
- **Ramparts:** Gargolmar, Omor, then Vazruden, and Nazan with him. **Blood Furnace:** the Maker, the cells and Broggok, and Keli'dan with his five channelers.
- **Floors of the bosses.** A red border warns for one to two seconds. What is drawn is exactly what hurts.

  | Boss | Floor | Answer |
  | --- | --- | --- |
  | Gargolmar | Shock waves that run outward, up to three; three cracks in the ground | Jump; stand between them |
  | Omor | A wheel of shadow with three or four turning arms; blows that hunt whoever keeps at range | Walk with the wheel; keep running |
  | Nazan | Far fire, then near fire, and the other way round | In, then out |
  | The Maker | Acid under every second plate, then under the others | Change the plate |
  | Broggok | Slime rises everywhere but in three dry places | Get to one |
  | Keli'dan | Walls of fire too high to jump, each with one hole | Run round to the hole |

  Named enemies in the open have one small floor each: a wave, cracks, a ring of fire or turning beams. Vazruden has none of his own; Nazan spits from above in his fight.
- **How a boss fight runs.** At two thirds and at one third of its health a boss roars, its floor comes at once, and from then on everything comes sooner. The big announced attacks do most of the harm: each takes between a sixth and two thirds of a full bar, the ordinary blows in between 5 to 18%. No single blow kills anybody with full health. Whoever stands still is dead within seconds.
- **Bosses keep coming.** A boss does not wait for its own floor. It walks at the hero while the floor works and while it shoots, and strikes whoever it reaches, but starts nothing else on the floor meanwhile. Omor carries his wheel along with him.
- **The ring.** With every dungeon boss one is locked up in a ring of flame, 21 to 27 yards from its middle. Nobody gets out, neither on foot nor by dodge, blink, charge or a blow, and neither does the boss. The flames are faint far off, blaze where the hero comes near, and burn whoever leans on them for 7% of a bar. A boss wakes only when the hero stands inside. The ring goes down with the boss or with the hero.
- **Close fighters** lose time whenever the floor burns, so their blows are harder: the Warrior's by 35%, the Shaman's by 30%. The Paladin has the best weapon of all to begin with and gets a quarter less. On top of that every hero hits 12% harder since the bosses do.
- **The Paladin begins** in the Field Marshal's armour with the Grand Marshal's Battle Hammer. The others begin with the first dungeon set.
- **Fel Reaver:** both walk their rounds. You run. It loses you after about 60 yards.
- **Dying** costs a tenth of the gold and takes you back to the last inn, or in a dungeon to the fire of the last boss. What you had beaten in a dungeon stays beaten. Resting brings it back. The menu has a way out of a dungeon.
- **Waiting for level 70:** the Shattered Halls, Magtheridon and Kazzak.

### What the spells look like

Mage and Warrior are in `Fx.Grand.cs`, the other three in `Fx.Paladin.cs`, `Fx.Shaman.cs` and `Fx.Priest.cs`. The pieces they are made of are in `Fx.Relics.cs`: real weapons and creatures of the game as bodies of light, chains, feathers, signs in the air and pictures on the ground. The hammer, the lances, the scythe, the wolves and the angel are WoW's own models.

| Paladin | Shaman | Priest |
| --- | --- | --- |
| Hammer of Justice: the hammer from the sky, small ones circle over the stunned | Stormstrike: two storm hammers cross in the enemy | Smite: light falls through a halo |
| Judgement: three great ruby swords fall in a fan | Earth Shock: a pillar of stone and flying rocks | Mind Blast: an eye opens over the enemy |
| Crusader Strike: a burning cross | Flame Shock: fire winds up around the enemy | Mind Flay: whips of shadow |
| Consecration: a church window on the ground, its colours stand in the air | Frost Shock: a block of ice and a crystal | Vampiric Touch: claws, and blood that runs back |
| Holy Wrath: rings of lances out of the ground | Fire Nova, Magma, Earthbind and Searing Totem: horned totems as tall as a tree, each with its own ground | Holy Nova: a flower of light and feathers |
| Exorcism: the enemy's dark double is torn out and burns | Lightning Bolt: a storm cloud strikes | Psychic Scream: black angels fly out |
| Holy Shock: a small sun goes off | Chain Lightning: thick bolts from one to the next | Shadow Word: Death: a scythe |
| Hammer of Wrath: a thrown crimson hammer that breaks into small ones | Healing Wave: water rises | Shadow Word: Pain: thorns along the ground |
| Avenger's Shield: your own shield flies from one to the next and back | Lightning Shield: a cage of lightning | Holy Fire: a bird of fire rises |
| Holy Shield: shields circle for as long as it lasts | Heroism: a giant orc ancestor roars, wolves run ahead | Power Word: Shield, Renew: wings; leaves that wind upward |
| Flash of Light: feathers and a halo | Shamanistic Rage: a whirlwind with lightning | Power Infusion: a halo behind the back |
| Divine Shield: an angel; Avenging Wrath: the wings | Ghost Wolf: the hero is a wolf for the leap | Shadowform: a black angel goes into the priest |

What bosses throw is in `Fx.Bosses.cs`: their bolts have a burning core, tails and a blow at the end, a storm of bolts comes out of a whirl, and Keli'dan's "Come closer" is four chains of shadow. Broggok is drawn at 62% of his size and hangs lower, so that one sees him and not only his tentacles.

### What the test player found

The game can play itself. It walks, fights, drinks, talks, buys and flies with the same keys a player has. It reacts to about two thirds of the blows. It does not judge how things feel.

Measured on 27 December 2026 with a Quadro RTX 4000 at 1600 by 900:

- **Every quest can be finished with every class.** Warrior, Paladin, Mage and Shaman played all 151 in one go from a new hero, with none to two deaths. The Priest did it in two sittings with three. All ended at level 63.
- **Ramparts** at level 61: Warrior, Priest and Mage killed all 106 enemies and every boss in 11 to 14 minutes. The Mage died twice at Omor. **Blood Furnace** at level 62: the Shaman beat all three bosses in 19 minutes and died once; the Paladin and the Mage did it in parts.
- **With the strings,** Warrior and Mage played all 151 quests again from a new hero to level 63, the Warrior without dying, the Mage with one death. In Ramparts both killed all 106 enemies and every boss in about 11 minutes, the Mage with one death. The Warrior beat the three bosses of the Blood Furnace in 19 minutes without dying.
- **Bosses, measured with a test player who keeps moving** (seconds until the boss is dead, in the gear a hero begins with, level 61 or 62):

  | Boss | Warrior | Paladin | Shaman | Mage | Priest |
  | --- | --- | --- | --- | --- | --- |
  | Gargolmar | 98 | 69 | 101 | 109 | not measured since he got tougher |
  | Omor | 129 | 87 | 128 | 108 | 126 |
  | The Maker | 143 | 112 | lost at 31% | 108 | 114 |
  | Broggok | 115 | 73 | 132 | 68 | 64 |
  | Keli'dan | 95, 119 | 75 | 128, 138 | 110, 118 | 118, 124 |

  Vazruden and Nazan together take two to three and a quarter minutes; all five classes win. Measured with the ring, with bosses that follow and with the harder announced attacks (28 of 29 fights won).
- **Both dungeons from door to end boss with the ring and the harder bosses,** all bosses beaten: Ramparts at level 61 by the Mage (15 minutes, one death), the Priest (15, none) and the Warrior (20, one); the Blood Furnace at level 62 by the Mage (16, one), the Shaman (15, none) and the Paladin (16, none).
- **A group of three to five** in the open costs a new hero between a tenth (Priest) and a quarter (Shaman) of their health; the Warrior a fifth, the Paladin a sixth.
- **60 frames per second** in the towns, on the road and at the portal, with single frames of up to 70 thousandths of a second while people are being made.

## Open

1. How the strings, the weight of blows and the floors of the bosses feel in the hand, and how the voices sound: how often, how loud, and whether the words fit.
2. Whether the open land is hard enough. The test player rarely dies there.
3. Whether resting in a dungeon should bring all enemies back.
