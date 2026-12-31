using System.Text.Json;
using Godot;
using Legends.Core;
using Legends.Duel;
namespace Legends;

/// <summary>The way into the game: the title, who fights, where, and everything that can be set.</summary>
public partial class Menu
{
    // ───────────── pictures ─────────────
    static readonly Dictionary<string, Texture2D?> pictures = []; const string Usual = "NagrandArenaBattlegrounds";
    /// <summary>One of the client's loading screens.</summary>
    static Texture2D? Picture(string name) { if (pictures.TryGetValue(name, out var t)) return t; if (Paint(name).Result is not { } i) return pictures[name] = Cover; painted.Remove(name); using (i) return pictures[name] = ImageTexture.CreateFromImage(i); }
    /// <summary>Cutting and smoothing them takes its time, so it is done beside the game. All that the arenas need is begun with the title.</summary>
    static readonly Dictionary<string, Task<Image?>> painted = []; static Task<Image?> Paint(string name) => painted.TryGetValue(name, out var t) ? t : painted[name] = Task.Run(() => Cut(name)); static bool Dry(string name) => pictures.ContainsKey(name) || Paint(name).IsCompleted;
    static Image? Cut(string name) { string f = $"{Main.Work}game/misc/LoadScreen{name}.png"; if (!File.Exists(f)) return null; using var i = Image.LoadFromFile(f); /* Only the painting: above it is the name of the other game, below it a frame. The file is square, the picture is not. */ int w = i.GetWidth(), h = i.GetHeight(); float top = name is "Deadmines" or "ShadowFangKeep" or "Maraudon" or "BlackrockDepths" or "Scholomance" or "ZulGurub" or "AhnQiraj20man" or "AhnQiraj40man" or "Kalimdor" or "Monastery" or "Strathome" or "BlackrockSpire" or "MoltenCore" or "BlackWingLair" or "Naxxramas" or "Raid" ? .242f : .282f /* the sign of the Burning Crusade hangs lower */, tall = .798f - top; var part = i.GetRegion(new Rect2I(0, (int)(h * top), w, (int)(h * tall))); part.Resize(w * 4, (int)(h * tall * 3), Image.Interpolation.Cubic); part.GenerateMipmaps(); return part; }
    TextureRect? scenery_; /// <summary>Another painting behind the same page.</summary>
    void Painted(string name) { if (scenery_ is { } at && IsInstanceValid(at)) { wall = name; Comes(at, () => Dry(name), () => { if (wall == name) at.Texture = Picture(name); }); } }
    string wall = "";
    /// <summary>Puts something in as soon as it is there. Until then the page goes on without it, and when the page is gone nothing happens.</summary>
    async void Comes(Control at, Func<bool> ready, Action put) { while (!ready()) { await G.Frame(); if (!IsInstanceValid(at) || !at.IsInsideTree()) return; } put(); }
    /// <summary>While a part of a page is built anew: what belongs to it goes in here and not onto the page.</summary>
    Control? into; Control Ground => into ?? page!;
    void Backdrop(float veil, string name)
    {
        scenery_ = null; if (Picture(name) is { } p) { var t = scenery_ = In(page!, new TextureRect { Texture = p, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Size = root.Size, TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore }); page!.ClipContents = true; page.MoveChild(t, 1); } In(page!, new ColorRect { Color = new(.03f, .012f, .012f, veil), Size = root.Size, MouseFilter = MouseFilterEnum.Ignore });
    }
    Label Big(string s, int size, float y, Color? c = null, float x = 0, float w = 0, int align = 1) { var t = In(Ground, Text(s, size, c ?? new(1, .84f, .46f))); t.AddThemeConstantOverride("outline_size", Math.Max(6, size / 5)); t.AddThemeColorOverride("font_outline_color", new(.10f, .02f, 0)); t.Size = new(w > 0 ? w : W, size + 20); t.HorizontalAlignment = align == 1 ? HorizontalAlignment.Center : HorizontalAlignment.Left; t.Position = new(x, y); return t; }

    // ───────────── the title ─────────────
    /// <summary>The first thing one sees. Behind it two computers fight, as soon as the arena is there.</summary>
    public void Front()
    {
        titled = true; back = null; bool live = G.Showing; Fresh("Front", Front, live ? new(0, 0, 0, 0) : Colors.Black); if (!live) Backdrop(.30f, Usual);
        // A soft shadow on the left, on which the words stand.
        var shade = new GradientTexture2D { Gradient = new Gradient { Colors = [new(.02f, .01f, .01f, .92f), new(.02f, .01f, .01f, .55f), new(0, 0, 0, 0)], Offsets = [0, .45f, 1] }, FillFrom = new(0, 0), FillTo = new(1, 0), Width = 256, Height = 4 }; In(page!, new TextureRect { Texture = shade, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new(W * .62f, root.Size.Y), MouseFilter = MouseFilterEnum.Ignore });
        Big("SMAZEROTH", 104, 84, null, 92, 900, 0); Big("The arena, the raids, and everything that lives there", 23, 210, new(.95f, .76f, .56f), 98, 900, 0); var c = Col(page!, 13); c.Position = new(98, 292); int down = Roads.Beaten, all = Bosses.All.Count(b => b.Ready);
        Button One(string name, string say, Action go) => Card(c, name, say, go, 580, 94, true, 29);
        var first = One("Campaign", Cast.Campaign ? $"{all} bosses are waiting. {(down == 0 ? "None of them has met you yet." : $"You have beaten {down}.")}" : "Run python tools/campaign.py once to take its bosses out of the client.", () => { if (Cast.Campaign) { act = 0; aimed = null; Campaign(); } else Say("Run python tools/campaign.py first"); }); One("Versus", "Against the computer, or two of you on one screen", () => Select(0)); One("Options", "Sound, picture, rules and keys", () => Options(Front)); One("Moves and keys", "What every class can do", () => Moves(Chosen.A, Front)); One("Leave", "Back to the desktop", () => GetTree().Quit());
        Foot(new Hint_("A", "Choose")); Aim(first); G.Attract(); if (live) Warm(); foreach (var (realm, _) in places) if (There(realm)) Paint(Scene(realm));
    }

    /// <summary>The bodies of all the classes are made one after the other beside the game, so that whoever is chosen stands there at once.</summary>
    static async void Warm() { if (warm) return; warm = true; foreach (string k in Folk) foreach (bool second in new[] { false, true }) { var life = Wearing.Of(k, Usually(k, second)); while (!Cast.Soon(life)) await G.Frame(); } } static bool warm;

    // ───────────── who fights ─────────────
    /// <summary>Everybody whose clothes have been taken out of the client.</summary>
    public static string[] Folk { get { if (folk_ is null) { folk_ = [.. Kit.Classes.Where(c => Calling.Begins[c].All(i => Goods.All.ContainsKey(i)))]; if (folk_.Length < 2) folk_ = Kit.Classes; } return folk_; } } static string[]? folk_;
    int picking; static readonly (string Say, (int A, int B) Is)[] ways_ = [("Against the computer", (1, 0)), ("Two players", (1, 1)), ("Watch the computer", (0, 0))];
    static Guise Usually(string cls, bool second) => new(Calling.Peoples[cls][second && Calling.Peoples[cls].Length > 1 ? 1 : 0], "Male", second ? [2, 2, 3, 3, 2] : [1, 1, 1, 1, 1]);
    public static Guise Seen(Bill b, bool one) { string cls = one ? b.A : b.B; var g = one ? b.LookA : b.LookB; return g is not null && Calling.Peoples[cls].Contains(g.Race) ? Roads.Of(cls).Owns(g.Tier) || Main.Trying ? g : g with { Tier = -1 } : Usually(cls, !one && b.A == b.B); }
    /// <summary>The looks and great moves of whoever was chosen before, so that nobody loses them only because the cursor went by.</summary>
    static readonly Dictionary<(bool, string), (int[]? Great, Guise? Look)> laid = [];
    static void Take(bool one, string cls) { var b = Chosen; string was = one ? b.A : b.B; if (was == cls) return; laid[(one, was)] = one ? (b.GreatA, b.LookA) : (b.GreatB, b.LookB); var (great, look) = laid.GetValueOrDefault((one, cls)); Chosen = one ? b with { A = cls, GreatA = great, LookA = look } : b with { B = cls, GreatB = great, LookB = look }; }
    static void Empty(Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }
    /// <summary>A button that also has a button of the controller. The cursor does not go there.</summary>
    Button Keyed(Node to, string key, string name, string text, Action go, float wide, float high, int size = 18) { var b = In(to, Do(text, go, wide, size)); b.CustomMinimumSize = new(wide, high); b.FocusMode = FocusModeEnum.None; b.SetMeta("name", name); if (key != "") In(b, new Knob(key, "", 28)).Position = new(12, (high - 28) / 2); return b; }
    /// <summary>One side after the other: both stand there large, and between them is everybody one can be. Whoever the cursor is on already stands there.</summary>
    public void Select(int side)
    {
        bool turned = side != picking, one = side == 0; picking = side; titled = true; back = one ? Front : () => Select(0); Fresh("Select", () => Select(picking), Colors.Black); if (turned) stood.Remove("Select"); Backdrop(.62f, Usual);
        string Whose(bool a) => a ? Chosen.PlayerA > 0 ? "You" : "Computer" : Chosen.PlayerB > 0 ? "Second player" : "Computer"; string Who() => one ? Chosen.A : Chosen.B; Big(one ? Chosen.PlayerA > 0 ? "Choose your fighter" : "Choose the first fighter" : Chosen.PlayerB > 0 ? "Second player, choose your fighter" : "Choose the opponent", 42, 14);
        float wide = Math.Min(440, (W - 720) / 2), mid = W / 2 - 310; Control[] places_ = [In(page!, new Control { MouseFilter = MouseFilterEnum.Ignore }), In(page!, new Control { MouseFilter = MouseFilterEnum.Ignore })];
        void Fill(bool a)
        {
            var at = places_[a ? 0 : 1]; Empty(at); into = at; try
            {
                bool on = a == one; string cls = a ? Chosen.A : Chosen.B; float x = a ? 30 : W - 30 - wide; var p = Pane(x, 84, wide, 752, on ? new(.13f, .09f, .07f, .90f) : new(.05f, .04f, .045f, .80f)); if (on) p.AddThemeStyleboxOverride("panel", Box(new(.13f, .09f, .07f, .90f), head, 2, 7, 16)); Big(Whose(a), 19, 96, dim, x + 24, wide - 40, 0); Big(cls, 42, 116, on ? head : ink, x + 24, wide - 40, 0); var life = Wearing.Of(cls, Seen(Chosen, a)); var spot = In(at, new Control { MouseFilter = MouseFilterEnum.Ignore }); Comes(spot, () => Cast.Soon(life), () => Doll(Cast.Hero(life), x + 12, 176, wide - 24, on ? 540 : 480, spot, a ? .5f : -.5f));
                var l = Col(at, 1); l.Position = new(x + 24, on ? 728 : 668); int n = 1; foreach (var s in a ? Chosen.SupersA : Chosen.SupersB) In(l, Text($"{n++}   {s.Name}", 18, ink)); if (!on) { var b = Keyed(at, "", a ? "First side" : "Second side", "Choose this one", () => Select(a ? 0 : 1), wide - 48, 48); b.Position = new(x + 24, 772); }
            }
            finally { into = null; }
        }
        // Everybody, and what they are like.
        var cards = new List<(string Cls, Button B, Label Name, Label Tag)>(); var grid = In(page!, new GridContainer { Columns = 5, Position = new(mid, 84) }); grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); var says_ = In(page!, Text("", 19, ink, true, 620)); says_.Position = new(mid, 420); says_.Size = new(620, 56); says_.HorizontalAlignment = HorizontalAlignment.Center; says_.VerticalAlignment = VerticalAlignment.Center;
        void Mark() { foreach (var (k, b, n, t) in cards) { Lit(b, k == Who()); n.AddThemeColorOverride("font_color", k == Who() ? head : ink); t.Text = k == Chosen.A && k == Chosen.B ? "Both" : k == Chosen.A ? Whose(true) : k == Chosen.B ? Whose(false) : ""; } says_.Text = What(Who()); } void Meet(string cls) { Take(one, cls); Fill(one); Mark(); } void On() { if (one) Select(1); else Arenas(); }
        foreach (string k in Folk)
        {
            string cls = k; var b = In(grid, Do("", () => { if (Mousing) Meet(cls); else { Take(one, cls); On(); } }, 117)); b.CustomMinimumSize = new(117, 158); b.SetMeta("name", k); b.FocusEntered += () => { if (!Mousing && Who() != cls) Soon(() => Meet(cls)); }; In(b, new TextureRect { Texture = Hud.Icon(Kit.Of(k).Strings["LLL"].Spell ?? ""), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Position = new(21, 16), Size = new(75, 75), MouseFilter = MouseFilterEnum.Ignore });
            Label Mid(int size, Color c, float y) { var t = In(b, Text("", size, c, false, 117)); t.Position = new(0, y); t.HorizontalAlignment = HorizontalAlignment.Center; return t; } var name = Mid(20, ink, 97); name.Text = k; cards.Add((k, b, name, Mid(16, soft, 125)));
        }
        var any = In(grid, Do("Anybody", () => { string k; do k = Folk[(int)(GD.Randi() % Folk.Length)]; while (k == Who()); Meet(k); if (!Mousing) cards.First(c => c.Cls == k).B.GrabFocus(); }, 117, 20)); any.CustomMinimumSize = new(117, 158);
        var c = Col(page!, 12); c.Position = new(mid, 494); Pick<(int A, int B)>(c, "Who plays", 620, ways_, () => (Chosen.PlayerA, Chosen.PlayerB), v => { Chosen = Chosen with { PlayerA = v.A, PlayerB = v.B }; Select(picking); }); var two = Row(c, 12); Keyed(two, "X", "Looks", "Looks and armour", () => Looks(one), 304, 58, 20); Keyed(two, "Y", "Great moves", "Great moves", () => Greats(one), 304, 58, 20); string next = one ? Chosen.PlayerB > 0 ? "Second player" : "Choose the opponent" : "Choose the arena"; Keyed(c, "", next, next, On, 620, 84, 30);
        Fill(true); Fill(false); Mark(); Warm(); Foot(new("A", one ? "Take and go on" : "Take and choose the arena", On), new("X", "Looks and armour", () => Looks(one)), new("Y", "Great moves", () => Greats(one)), new("B", "Back", back)); Aim(cards.FirstOrDefault(k => k.Cls == Who()).B);
    }
    /// <summary>People, body, face and armour of one side.</summary>
    void Looks(bool one)
    {
        titled = true; back = () => Select(one ? 0 : 1); Fresh("Looks", () => Looks(one), Colors.Black); Backdrop(.62f, Usual); string who = one ? Chosen.A : Chosen.B; Big($"How the {who} looks", 42, 14); float left = Math.Min(640, W * .42f), x = left + 80, wide = Math.Min(820, W - x - 40); Pane(40, 84, left, 752, new(.09f, .065f, .055f, .88f)); var stand = In(page!, new Control { MouseFilter = MouseFilterEnum.Ignore }); void Stand() { Empty(stand); var life = Wearing.Of(who, Seen(Chosen, one)); var spot = In(stand, new Control { MouseFilter = MouseFilterEnum.Ignore }); Comes(spot, () => Cast.Soon(life), () => Doll(Cast.Hero(life), 56, 96, left - 32, 728, spot, one ? .4f : -.4f)); }
        Guise Is() => Seen(Chosen, one); void Now(Guise n) { Chosen = one ? Chosen with { LookA = n } : Chosen with { LookB = n }; Stand(); } var folk = Calling.Peoples[who]; var road = Roads.Of(who); int[] owned = [.. Enumerable.Range(-1, Wardrobe.Tiers + 1).Where(t => road.Owns(t) && Cast.Campaign)]; if (owned.Length == 0) owned = [-1]; var c = Col(page!, 12); c.Position = new(x, 110);
        var first = Dial(c, "People", wide, () => Is().Race, by => { var g = Is(); Now(g with { Race = folk[(Array.IndexOf(folk, g.Race) + by + folk.Length) % folk.Length], Face = null }); }, many: folk.Length, which: () => Array.IndexOf(folk, Is().Race)); Dial(c, "Body", wide, () => Is().Sex, _ => { var g = Is(); Now(g with { Sex = g.Sex == "Male" ? "Female" : "Male", Face = null }); }, many: 2, which: () => Is().Sex == "Male" ? 0 : 1);
        Dial(c, "Face and hair", wide, () => { int[] f = Is().Face ?? [1, 1, 1, 1, 1]; return $"Look {f[1] * 7 % 11 + f[2] + 1}"; }, _ => { var g = Is(); var look = Cast.Reference(Wearing.Of(who, g)); var next = new int[5]; for (int d = 0; d < 5; d++) { var all = Cast.Looks.Choices(look, d); next[d] = all.Length == 0 ? 0 : all[GD.Randi() % all.Length]; } Now(g with { Face = next }); });
        Dial(c, "Armour", wide, () => Cast.Campaign ? Wardrobe.Of(who, Is().Tier).Name : "What there is", by => { var g = Is(); Now(g with { Tier = owned[(Math.Max(0, Array.IndexOf(owned, g.Tier)) + by + owned.Length) % owned.Length] }); }, many: owned.Length, which: () => Math.Max(0, Array.IndexOf(owned, Is().Tier))); In(c, Text(Cast.Campaign ? owned.Length <= Wardrobe.Tiers ? "More armour is won in the campaign, tier by tier. A whole set can be worn here." : "Every set there is belongs to you." : "", 17, dim, true, wide)); Stand(); Foot(new("LR", "Change"), new("B", "Back", back)); Aim(first);
    }

    // ───────────── where ─────────────
    /// <summary>Where a duel can take place. A room of the campaign is there as soon as it has been taken out of the client.</summary>
    static readonly (string Realm, string Say)[] places =
    [
        ("nagrand", "Four pillars and the whole crowd of Outland"), ("bladesedge", "Between the spikes and under the bridge of the ogres"), ("lordaeron", "Among the graves before the dead king's palace"), ("monastery", "The round hall of the Scarlet Champion. Nowhere to run"),
        ("stratholme", "The slaughterhouse of the dead city"), ("spire", "The great hall high in the mountain"), ("hakkar", "On the altar of the Soulflayer, above the jungle"), ("onyxia", "A cave, black rock and very old bones"),
        ("cthun", "Where an old god sleeps under the sand"), ("vashj", "On the round platform in the middle of her lake"), ("kaelthas", "Before the throne of the blood elves"), ("kiljaeden", "On the rim of the Sunwell itself"),
    ];
    static readonly Dictionary<string, string> scenery = new()
    {
        ["nagrand"] = "NagrandArenaBattlegrounds", ["bladesedge"] = "BladesEdgeArena", ["lordaeron"] = "RuinsofLordaeronBattlegrounds", ["monastery"] = "Monastery", ["stratholme"] = "Strathome", ["spire"] = "BlackrockSpire", ["moltencore"] = "MoltenCore", ["deadmines"] = "Deadmines", ["shadowfang"] = "ShadowFangKeep", ["maraudon"] = "Maraudon", ["depths"] = "BlackrockDepths",
        ["scholomance"] = "Scholomance", ["zulgurub"] = "ZulGurub", ["onyxia"] = "Raid", ["blackwing"] = "BlackWingLair", ["ruins"] = "AhnQiraj20man", ["temple"] = "AhnQiraj40man", ["azshara"] = "Kalimdor", ["naxxramas"] = "Naxxramas", ["shattered"] = "HellfireCitadel", ["morass"] = "CavernsTime", ["labyrinth"] = "Auchindoun", ["karazhan"] = "Karazhan", ["gruul"] = "GruulsLair",
        ["magtheridon"] = "HellfireCitadelRaid", ["doom"] = "Outland", ["serpentshrine"] = "CoilFang", ["tempest"] = "TempestKeep", ["zulaman"] = "ZulAman", ["hyjal"] = "CavernsTime", ["blacktemple"] = "BlackTemple", ["sunwell"] = "Sunwell",
    };
    /// <summary>The client's painting of the place a room lies in.</summary>
    public static Texture2D? Painting(string realm) => Realm.All.TryGetValue(realm, out var r) ? Picture(scenery.GetValueOrDefault(r.Folder, "Outland")) : null; static string Scene(string realm) => scenery.GetValueOrDefault(Realm.All[realm].Folder, "Outland");
    static bool There(string realm) => Realm.All.TryGetValue(realm, out var r) && File.Exists($"{Main.Work}world/{r.Folder}/world.json");
    /// <summary>Where, and by which rules. The arena on which the cursor stands is seen behind the page at once.</summary>
    public void Arenas()
    {
        titled = true; back = () => Select(1); Fresh("Arenas", Arenas, Colors.Black); if (!places.Any(p => p.Realm == Chosen.Realm) || !There(Chosen.Realm)) Chosen = Chosen with { Realm = "nagrand" }; Backdrop(.56f, Scene(Chosen.Realm)); Big("Choose the arena", 42, 14); float w = (W - 80 - 5 * 14) / 6; const float h = 190; var tiles = new List<(string Realm, Button B, Label Name)>(); var name = Big("", 32, 486); var says_ = Big("", 19, 530, ink);
        void Meet(string realm) { if (Chosen.Realm != realm) Chosen = Chosen with { Realm = realm }; Painted(Scene(realm)); name.Text = Realm.All[realm].Title; says_.Text = places.First(p => p.Realm == realm).Say; foreach (var (r, b, n) in tiles) { Lit(b, r == realm); n.AddThemeColorOverride("font_color", b.Disabled ? dim : r == realm ? head : ink); } } void Go() => _ = Start(Chosen);
        for (int i = 0; i < places.Length; i++)
        {
            string realm = places[i].Realm; bool there = There(realm); var b = In(page!, Do("", () => { Meet(realm); if (!Mousing) Go(); }, w, 17, there)); b.Position = new(40 + i % 6 * (w + 14), 84 + i / 6 * (h + 12)); b.Size = b.CustomMinimumSize = new(w, h); b.SetMeta("name", Realm.All[realm].Title); b.FocusEntered += () => { if (!Mousing && Chosen.Realm != realm) Soon(() => Meet(realm)); }; In(b, new TextureRect { Texture = Painting(realm), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Position = new(9, 9), Size = new(w - 18, h - 50), MouseFilter = MouseFilterEnum.Ignore, Modulate = there ? Colors.White : new(.25f, .25f, .25f), ClipContents = true });
            var t = In(b, Text(Realm.All[realm].Title, w < 210 ? 14 : 18, ink)); t.ClipText = true; t.Position = new(5, h - 36); t.Size = new(w - 10, 28); t.VerticalAlignment = VerticalAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; tiles.Add((realm, b, t));
        }
        float wide = Math.Min(860, W * .55f); var c = Col(page!, 9); c.Position = new(40, 580); Rules(c, wide); var go = In(page!, Do("Fight", Go, W - wide - 110, 46)); go.Position = new(wide + 70, 580); go.CustomMinimumSize = new(W - wide - 110, 180); var who = In(go, Text($"{Chosen.A} against {Chosen.B}", 20, soft)); who.Size = new(W - wide - 110, 30); who.Position = new(0, 22); who.HorizontalAlignment = HorizontalAlignment.Center;
        if (places.Any(p => !There(p.Realm))) Big("Run python tools/campaign.py, then all of them are open.", 17, 790, dim); Meet(Chosen.Realm); Foot(new("A", "Fight", Go), new("LR", "Change a rule"), new("B", "Back", back)); Aim(tiles.FirstOrDefault(t => t.Realm == Chosen.Realm).B);
    }
    /// <summary>What can be agreed on before a duel.</summary>
    void Rules(Node c, float wide)
    {
        Pick(c, "The computer", wide, [("Easy", .45f), ("Normal", 1f), ("Hard", 1.6f)], () => Chosen.Skill, v => Chosen = Chosen with { Skill = v }); Pick(c, "Rounds to win", wide, [("One", 1), ("Two", 2), ("Three", 3)], () => Chosen.Goal, v => Chosen = Chosen with { Goal = v }); Pick(c, "Seconds in a round", wide, [("30", 30f), ("60", 60f), ("99", 99f), ("No limit", 0f)], () => Chosen.Long, v => Chosen = Chosen with { Long = v });
    }

    // ───────────── options ─────────────
    static readonly string[] sheets = ["Sound and picture", "The fight", "Keys"]; string tab = sheets[0]; (int Player, string Id)? waits;
    public void Options(Action to)
    {
        back = to; void Again_() => Options(to); Fresh("Options", Again_, titled ? Colors.Black : new(.02f, .015f, .02f, .92f)); if (titled) Backdrop(.70f, Usual); Big("Options", 42, 14); int at = Array.IndexOf(sheets, tab); void Sheet(int n) { tab = sheets[(n + sheets.Length) % sheets.Length]; waits = null; Again_(); } Tabs(W / 2 - 396, 78, [.. sheets.Select(s => (s, s, true))], at, 230, Sheet); bool keys = tab == "Keys"; float w = keys ? 1010 : 880, wide = w - 48; Pane(W / 2 - w / 2, 138, w, keys ? 698 : 560); var c = Col(page!, keys ? 5 : 9); c.Position = new(W / 2 - w / 2 + 24, 156); Button? first = null;
        void Slide(string n, Func<float> now, float high, Action<float> set) { void To(float v) { set(Math.Clamp(MathF.Round(v * 20) / 20, 0, high)); G.Save(); } var b = Dial(c, n, wide, () => $"{now() * 100:0}%", by => To(now() + by * .05f), () => now() / high, v => To(v * high)); first ??= b; }
        void Set<T>(string n, (string, T)[] what, Func<T> now, Action<T> set) { var b = Pick(c, n, wide, what, now, v => { set(v); G.Save(); }); first ??= b; }
        switch (tab)
        {
            case "Sound and picture":
                Slide("Loudness", () => G.Loud, 1, G.Volume); Slide("Music", () => Soundscape.Music, 1, v => { Soundscape.Music = v; Soundscape.Level(); }); Slide("Voices", () => Game.Voices, 1.5f, v => Game.Voices = v); Set("Window", [("Full screen", true), ("Window", false)], () => G.IsFull, G.Full); Set("Look", [("Sharp", false), ("PlayStation", true)], () => Game.Rough, v => { if (v != Game.Rough) G.SwitchLook(); }); Set("Sharpness", [("Low", .67f), ("Normal", 1f), ("High", 1.4f)], () => Game.Sharpness, v => { Game.Sharpness = v; G.Refit(); }); Set("Smooth edges", [("Off", 0), ("Some", 2), ("Best", 4)], () => Game.Smooth, v => { Game.Smooth = v; G.Refit(); }); Set("Wait for the screen", [("On", true), ("Off", false)], () => Game.Steady, v => { Game.Steady = v; G.Refit(); }); break;
            case "The fight": Set("Slow motion on big hits", [("On", true), ("Off", false)], () => Game.Slowly, v => Game.Slowly = v); Slide("Shaking", () => Game.Shaking, 1.5f, v => Game.Shaking = v); Line(c); In(c, Text("Usual rules of a duel", 20, head)); Rules(c, wide); break;
            default:
            {
                var h = Row(c, 8); In(h, Text("", 15, dim, false, 290)); foreach (string t in new[] { "First player", "Second player", "Controller" }) In(h, Text(t, 18, head, false, 214)); foreach (var (id, name) in Keys.Actions) { var r = Row(c, 8); In(r, Text(name, 18, ink, false, 290)); for (int p = 1; p <= 3; p++) { int player = p; string act = id; bool on = waits == (player, act), can = p < 3 || Keys.OnPad(id); var b = In(r, Do(on ? "Press it now" : p < 3 ? Keys.Name(p, id) : Keys.Pad(id), () => { waits = (player, act); Again_(); }, 214, 17, can)); b.CustomMinimumSize = new(214, 38); b.SetMeta("name", $"{name}, {player}"); Lit(b, on); first ??= b; } }
                break;
            }
        }
        if (keys) Foot(new("A", "Change"), new("X", "As they were at first", () => { Keys.Reset(); waits = null; Again_(); }), new("LBRB", "Pages", () => Sheet(at + 1), () => Sheet(at - 1)), new("B", "Back", to)); else Foot(new("LR", "Change"), new("LBRB", "Pages", () => Sheet(at + 1), () => Sheet(at - 1)), new("B", "Back", to)); Aim(first);
    }
    /// <summary>In the options, while a new key is awaited.</summary>
    bool Caught(InputEvent e)
    {
        if (waits is not { } w || Page != "Options") return false; if (e is InputEventKey { Pressed: true, Echo: false } k) { if (k.PhysicalKeycode != Key.Escape && w.Player < 3) Keys.Set(w.Player, w.Id, k.PhysicalKeycode); else if (k.PhysicalKeycode != Key.Escape) return true; } else if (e is InputEventJoypadButton { Pressed: true } b) { if (w.Player == 3) Keys.Set(w.Id, b.ButtonIndex); } else return e is InputEventKey or InputEventJoypadButton; waits = null; Again?.Invoke(); return true;
    }
}

/// <summary>Somebody dressed for a fight.</summary>
public static class Wearing
{
    public static Life Of(string cls, Guise g, int? pieces = null)
    {
        var life = Calling.New(cls, cls, g.Race, g.Sex, g.Face is { Length: 5 } f ? f : null); if (!Cast.Campaign || !Wardrobe.Has(cls)) return life; life.Worn.Clear(); life.Gear.Clear();
        foreach (int id in Wardrobe.Worn(cls, g.Tier, pieces ?? g.Pieces)) if (Goods.All.TryGetValue(id, out var b)) { var s = Slots.Of(b.slot); if (s == Slot.Main && life.Worn.ContainsKey(s)) s = Slot.Off; life.Worn[s] = new Item { Id = id, New = false }; } return life;
    }
}

/// <summary>How far every class has come in the campaign, kept in `user://campaign.json`.</summary>
public static class Roads
{
    /* Tests leave it alone, unless they bring a file of their own: `--save=tmp/road.json`, in `_work`. */ static readonly string? own = Main.Value("--save"); static bool Off => Main.Trying && own is null; static readonly string file = own is null ? ProjectSettings.GlobalizePath("user://campaign.json") : Main.Work + own; sealed record Kept(Dictionary<string, Road> Roads, string Last, float Skill); static Kept? kept;
    static Kept Now { get { if (kept is null) { try { if (File.Exists(file) && !Off) kept = JsonSerializer.Deserialize<Kept>(File.ReadAllText(file)); } catch (Exception e) { GD.PrintErr("campaign.json: " + e.Message); /* What cannot be read is put aside and not written over. */ try { File.Copy(file, file + ".old", true); } catch (IOException) { } } kept ??= new([], "Warrior", 1); } return kept; } }
    public static Road Of(string cls) { if (!Now.Roads.TryGetValue(cls, out var r)) Now.Roads[cls] = r = new(); return r; }
    public static string Last { get => Kit.Classes.Contains(Now.Last) ? Now.Last : "Warrior"; set { kept = Now with { Last = value }; Save(); } } public static float Skill { get => Now.Skill; set { kept = Now with { Skill = value }; Save(); } } public static int Beaten => Now.Roads.Values.SelectMany(r => r.Down.Keys).Distinct().Count();
    public static void Save() { if (Off) return; try { string next = file + ".new"; File.WriteAllText(next, JsonSerializer.Serialize(Now, new JsonSerializerOptions { WriteIndented = true })); File.Move(next, file, true); } catch (IOException e) { GD.PrintErr("campaign.json: " + e.Message); } }
}
