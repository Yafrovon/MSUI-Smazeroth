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
    static Texture2D? Picture(string name) { if (pictures.TryGetValue(name, out var t)) return t; string f = $"{Main.Work}game/misc/LoadScreen{name}.png"; if (!File.Exists(f)) return pictures[name] = Cover; using var i = Image.LoadFromFile(f); /* Only the painting: above it is the name of the other game, below it a frame. The file is square, the picture is not. */ int w = i.GetWidth(), h = i.GetHeight(); float top = name is "Deadmines" or "ShadowFangKeep" or "Maraudon" or "BlackrockDepths" or "Scholomance" or "ZulGurub" or "AhnQiraj20man" or "AhnQiraj40man" or "Kalimdor" or "Monastery" or "Strathome" or "BlackrockSpire" or "MoltenCore" or "BlackWingLair" or "Naxxramas" or "Raid" ? .242f : .282f /* the sign of the Burning Crusade hangs lower */, tall = .798f - top; using var part = i.GetRegion(new Rect2I(0, (int)(h * top), w, (int)(h * tall))); part.Resize(w * 4, (int)(h * tall * 3), Image.Interpolation.Cubic); part.GenerateMipmaps(); return pictures[name] = ImageTexture.CreateFromImage(part); }
    void Backdrop(float veil, string name)
    {
        if (Picture(name) is { } p) { var t = In(page!, new TextureRect { Texture = p, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Size = root.Size, TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore }); page!.ClipContents = true; page.MoveChild(t, 1); } In(page!, new ColorRect { Color = new(.03f, .012f, .012f, veil), Size = root.Size, MouseFilter = MouseFilterEnum.Ignore });
    }
    Label Big(string s, int size, float y, Color? c = null, float x = 0, float w = 0, int align = 1) { var t = In(page!, Text(s, size, c ?? new(1, .84f, .46f))); t.AddThemeConstantOverride("outline_size", Math.Max(6, size / 5)); t.AddThemeColorOverride("font_outline_color", new(.10f, .02f, 0)); t.Size = new(w > 0 ? w : W, size + 20); t.HorizontalAlignment = align == 1 ? HorizontalAlignment.Center : HorizontalAlignment.Left; t.Position = new(x, y); return t; }

    // ───────────── the title ─────────────
    /// <summary>The first thing one sees. Behind it two computers fight, as soon as the arena is there.</summary>
    public void Front()
    {
        titled = true; back = null; bool live = G.Showing; Fresh("Front", Front, live ? new(0, 0, 0, 0) : Colors.Black); if (!live) Backdrop(.30f, Usual);
        // A soft shadow on the left, on which the words stand.
        var shade = new GradientTexture2D { Gradient = new Gradient { Colors = [new(.02f, .01f, .01f, .92f), new(.02f, .01f, .01f, .55f), new(0, 0, 0, 0)], Offsets = [0, .45f, 1] }, FillFrom = new(0, 0), FillTo = new(1, 0), Width = 256, Height = 4 }; In(page!, new TextureRect { Texture = shade, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new(W * .62f, root.Size.Y), MouseFilter = MouseFilterEnum.Ignore });
        Big("SMAZEROTH", 104, 112, null, 92, 900, 0); Big("The arena, the raids, and everything that lives there", 23, 238, new(.95f, .76f, .56f), 98, 900, 0); var c = Col(page!, 14); c.Position = new(98, 330); var road = Roads.Of(Roads.Last); int down = Roads.Beaten, all = Bosses.All.Count(b => b.Ready);
        Button One(string name, string say, Action go) { var b = In(c, Do("", go, 520)); b.CustomMinimumSize = new(520, 78); var v = Col(b, 0); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(22, 10); In(v, Text(name, 28, head)); In(v, Text(say, 15, dim)); b.SetMeta("name", name); return b; }
        var first = One("Campaign", Cast.Campaign ? $"{all} bosses are waiting. {(down == 0 ? "None of them has met you yet." : $"You have beaten {down}.")}" : "Run python tools/campaign.py once to take its bosses out of the client.", () => { if (Cast.Campaign) { act = 0; aimed = null; Campaign(); } else Say("Run python tools/campaign.py first"); }); One("Versus", "Against the computer, or two of you on one screen", () => Select(0)); One("Options", "Sound, picture, rules and keys", () => Options(Front)); One("Moves and keys", "What every class can do", () => Moves(Chosen.A, Front)); One("Leave", "Back to the desktop", () => GetTree().Quit());
        Aim(first); G.Attract();
    }

    // ───────────── who fights ─────────────
    /// <summary>Everybody whose clothes have been taken out of the client.</summary>
    public static string[] Folk { get { if (folk_ is null) { folk_ = [.. Kit.Classes.Where(c => Calling.Begins[c].All(i => Goods.All.ContainsKey(i)))]; if (folk_.Length < 2) folk_ = Kit.Classes; } return folk_; } } static string[]? folk_;
    int picking; static readonly (string Name, int A, int B)[] ways_ = [("Against the computer", 1, 0), ("Two players", 1, 1), ("Watch", 0, 0)];
    static Guise Usually(string cls, bool second) => new(Calling.Peoples[cls][second && Calling.Peoples[cls].Length > 1 ? 1 : 0], "Male", second ? [2, 2, 3, 3, 2] : [1, 1, 1, 1, 1]);
    public static Guise Seen(Bill b, bool one) { string cls = one ? b.A : b.B; var g = one ? b.LookA : b.LookB; return g is not null && Calling.Peoples[cls].Contains(g.Race) ? Roads.Of(cls).Owns(g.Tier) || Main.Trying ? g : g with { Tier = -1 } : Usually(cls, !one && b.A == b.B); }
    void Put(bool one, Func<Bill, Bill> change) { Chosen = change(Chosen); Select(one ? 0 : 1); }
    /// <summary>Both fighters, large, and between them everybody one can be.</summary>
    public void Select(int side)
    {
        picking = side; titled = true; back = Front; Fresh("Select", () => Select(picking), Colors.Black); Backdrop(.62f, Usual); var bill = Chosen; bool one = side == 0; Big("Choose your fighters", 42, 16); string Whose(bool a) => a ? bill.PlayerA > 0 ? "You" : "Computer" : bill.PlayerB > 0 ? "Second player" : "Computer";
        for (int i = 0; i < 2; i++)
        {
            bool a = i == 0, on = a == one; string cls = a ? bill.A : bill.B; float x = a ? 30 : W - 480; var p = Pane(x, 92, 450, 770, on ? new(.13f, .09f, .07f, .90f) : new(.05f, .04f, .045f, .80f)); if (on) p.AddThemeStyleboxOverride("panel", Box(new(.13f, .09f, .07f, .90f), head, 2, 7, 16)); Big(Whose(a), 18, 104, dim, x + 22, 300, 0); Big(cls, 40, 122, on ? head : ink, x + 22, 400, 0); Doll(Cast.Hero(Wearing.Of(cls, Seen(bill, a))), x + 15, 176, 420, 560, page!, a ? .5f : -.5f);
            var names = In(page!, Text(string.Join("   ", (a ? bill.SupersA : bill.SupersB).Select(s => s.Name)), 15, dim, true, 410)); names.Position = new(x + 20, 752); names.HorizontalAlignment = HorizontalAlignment.Center; var row = Row(page!, 8); row.Position = new(x + 20, 804); bool side_ = a; In(row, Do(on ? "Being chosen" : "Choose this one", () => Select(side_ ? 0 : 1), 201, 17)); In(row, Do("Great moves", () => Greats(side_), 201, 17));
        }
        float mid = W / 2 - 280; var c = Col(page!, 10); c.Position = new(mid, 92); c.CustomMinimumSize = new(560, 0); var how = Row(c, 8); foreach (var (name, a, b) in ways_) Lit(In(how, Do(name, () => { Chosen = Chosen with { PlayerA = a, PlayerB = b }; Select(picking); }, 181, 17)), bill.PlayerA == a && bill.PlayerB == b); string who = one ? bill.A : bill.B; Button? first = null;
        var grid = In(c, new GridContainer { Columns = 5 }); grid.AddThemeConstantOverride("h_separation", 6); grid.AddThemeConstantOverride("v_separation", 6); foreach (string k in Folk)
        {
            string cls = k; var b = In(grid, Do("", () => { Put(one, x => one ? x with { A = cls, GreatA = null, LookA = null } : x with { B = cls, GreatB = null, LookB = null }); }, 107)); b.CustomMinimumSize = new(107, 116); Lit(b, k == who); if (k == who) first = b; In(b, new TextureRect { Texture = Hud.Icon(Kit.Of(k).Strings["LLL"].Spell ?? ""), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Position = new(27, 9), Size = new(53, 53), MouseFilter = MouseFilterEnum.Ignore }); void Mid(string say, int size, Color ink_, float y) { var t = In(b, Text(say, size, ink_, false, 107)); t.Position = new(0, y); t.HorizontalAlignment = HorizontalAlignment.Center; t.MouseFilter = MouseFilterEnum.Ignore; } Mid(k, 17, k == who ? head : ink, 65); Mid(k == bill.A && k == bill.B ? "Both" : k == bill.A ? Whose(true) : k == bill.B ? Whose(false) : "", 12, dim, 90); b.SetMeta("name", k);
        }
        var any = In(grid, Do("Anybody", () => { string k; do k = Folk[(int)(GD.Randi() % Folk.Length)]; while (k == who); Put(one, x => one ? x with { A = k, GreatA = null, LookA = null } : x with { B = k, GreatB = null, LookB = null }); }, 107, 17)); any.CustomMinimumSize = new(107, 116); In(c, Text(What(who), 17, ink, true, 560)); Line(c);
        var g = Seen(bill, one); void Now(Guise n) => Put(one, x => one ? x with { LookA = n } : x with { LookB = n }); void Dial(string name, string now, Action<int> turn, string? id = null) { var r = Row(c, 8); In(r, Text(name, 17, ink, false, 120)); var l = In(r, Do("‹", () => turn(-1), 46, 24)); l.SetMeta("name", "less " + name); var t = In(r, Text(now, 17, head, false, 322)); t.HorizontalAlignment = HorizontalAlignment.Center; var m = In(r, Do("›", () => turn(1), 46, 24)); m.SetMeta("name", "more " + name); }
        var folk = Calling.Peoples[who]; Dial("People", g.Race, by => Now(g with { Race = folk[(Array.IndexOf(folk, g.Race) + by + folk.Length) % folk.Length], Face = null })); Dial("Body", g.Sex, _ => Now(g with { Sex = g.Sex == "Male" ? "Female" : "Male", Face = null })); int[] faces = g.Face ?? [1, 1, 1, 1, 1]; Dial("Face and hair", $"Look {faces[1] * 7 % 11 + faces[2] + 1}", by => { var life = Wearing.Of(who, g); var look = Cast.Reference(life); var next = new int[5]; for (int d = 0; d < 5; d++) { var all = Cast.Looks.Choices(look, d); next[d] = all.Length == 0 ? 0 : all[GD.Randi() % all.Length]; } Now(g with { Face = next }); });
        var road = Roads.Of(who); int[] owned = [.. Enumerable.Range(-1, Wardrobe.Tiers + 1).Where(t => road.Owns(t) && Cast.Campaign)]; if (owned.Length == 0) owned = [-1]; Dial("Armour", Cast.Campaign ? Wardrobe.Of(who, g.Tier).Name : "What there is", by => Now(g with { Tier = owned[(Array.IndexOf(owned, g.Tier) + by + owned.Length) % owned.Length] })); if (owned.Length == 1) In(c, Text(Cast.Campaign ? "More armour is won in the campaign, tier by tier." : "", 14, dim));
        var low = Row(page!, 14); low.Position = new(mid, 802); In(low, Do("Back", Front, 170, 24)); var next_ = In(low, Do(one && bill.PlayerB > 0 ? "Second player" : "Choose the arena", () => { if (one && Chosen.PlayerB > 0) Select(1); else Arenas(); }, 376, 26)); next_.CustomMinimumSize = new(376, 56); Aim(first);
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
    public void Arenas()
    {
        titled = true; back = () => Select(picking); Fresh("Arenas", Arenas, Colors.Black); var bill = Chosen; if (!places.Any(p => p.Realm == bill.Realm) || !There(bill.Realm)) Chosen = bill = bill with { Realm = "nagrand" }; Backdrop(.66f, Scene(bill.Realm)); Big("Choose the arena", 42, 16); Button? first = null; float w = (W - 120 - 5 * 14) / 6;
        string told = ""; for (int i = 0; i < places.Length; i++)
        {
            var (realm, say) = places[i]; bool there = There(realm), on = realm == bill.Realm; float x = 60 + i % 6 * (w + 14), y = 88 + i / 6 * 184; var b = In(page!, Do("", () => { Chosen = Chosen with { Realm = realm }; Arenas(); }, w, 17, there)); b.Position = new(x, y); b.Size = b.CustomMinimumSize = new(w, 172); Lit(b, on); if (on) first = b; var t = In(b, new TextureRect { Texture = Painting(realm), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Position = new(8, 8), Size = new(w - 16, 122), MouseFilter = MouseFilterEnum.Ignore, Modulate = there ? on ? Colors.White : new(.72f, .70f, .70f) : new(.25f, .25f, .25f) }); t.ClipContents = true;
            var v = Col(b, 2); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(14, 136); In(v, Text(Realm.All[realm].Title, 17, on ? head : there ? ink : dim)); if (on || !there) told = there ? say : "Run python tools/campaign.py first, then more of them are open."; b.SetMeta("name", Realm.All[realm].Title);
        }
        Big(places.First(p => p.Realm == bill.Realm).Say, 19, 456, dim); if (told.StartsWith("Run")) Big(told, 15, 484, dim);
        Pane(W / 2 - 430, 512, 860, 226); var c = Col(page!, 14); c.Position = new(W / 2 - 400, 530); Rules(c); var low = Row(page!, 14); low.Position = new(W / 2 - 330, 770); In(low, Do("Back", () => Select(picking), 200, 26)).CustomMinimumSize = new(200, 72); var go = In(low, Do("Fight", () => _ = Start(Chosen), 446, 36)); go.CustomMinimumSize = new(446, 72); Aim(go);
    }
    /// <summary>What can be agreed on before a duel.</summary>
    void Rules(VBoxContainer c)
    {
        var bill = Chosen; void Of<T>(string name, (string, T)[] what, T now, Func<Bill, T, Bill> set) { var r = Row(c, 8); In(r, Text(name, 18, ink, false, 250)); foreach (var (t, v) in what) Lit(In(r, Do(t, () => { Chosen = set(Chosen, v); Again?.Invoke(); }, (540 - 8 * (what.Length - 1)) / what.Length, 17)), Equals(v, now)); }
        Of("The computer", [("Easy", .45f), ("Normal", 1f), ("Hard", 1.6f)], bill.Skill, (b, v) => b with { Skill = v }); Of("Rounds to win", [("One", 1), ("Two", 2), ("Three", 3)], bill.Goal, (b, v) => b with { Goal = v }); Of("Seconds in a round", [("30", 30f), ("60", 60f), ("99", 99f), ("No limit", 0f)], bill.Long, (b, v) => b with { Long = v });
    }

    // ───────────── options ─────────────
    string tab = "Sound and picture"; (int Player, string Id)? waits;
    public void Options(Action to)
    {
        back = to; void Again_() => Options(to); Fresh("Options", Again_, titled ? Colors.Black : new(.02f, .015f, .02f, .92f)); if (titled) Backdrop(.70f, Usual); Big("Options", 42, 16); var tabs_ = Row(page!, 10); tabs_.Position = new(W / 2 - 335, 84); Button? first = null; foreach (string t in new[] { "Sound and picture", "The fight", "Keys" }) { var b = In(tabs_, Do(t, () => { tab = t; waits = null; Again_(); }, 216, 19)); Lit(b, t == tab); if (t == tab) first = b; }
        float w = tab == "Keys" ? 980 : 760; Pane(W / 2 - w / 2, 136, w, 640); var c = Col(page!, tab == "Keys" ? 5 : 15); c.Position = new(W / 2 - w / 2 + 34, 162); void Slide(string n, float v, float high, Action<float> set) { var r = Row(c); In(r, Text(n, 18, null, false, 250)); var s = In(r, new HSlider { MinValue = 0, MaxValue = high, Step = .05, Value = v, CustomMinimumSize = new(340, 28) }); var l = In(r, Text($"{v * 100:0}%", 17, dim)); s.ValueChanged += x => { set((float)x); l.Text = $"{x * 100:0}%"; G.Save(); }; }
        void Pick<T>(string n, (string, T)[] what, T now, Action<T> set) { var r = Row(c, 8); In(r, Text(n, 18, null, false, 250)); foreach (var (t, v) in what) Lit(In(r, Do(t, () => { set(v); G.Save(); Again_(); }, (424 - 8 * (what.Length - 1)) / what.Length, 16)), Equals(v, now)); }
        switch (tab)
        {
            case "Sound and picture":
                Slide("Loudness", G.Loud, 1, G.Volume); Slide("Music", Soundscape.Music, 1, v => { Soundscape.Music = v; Soundscape.Level(); }); Slide("Voices", Game.Voices, 1.5f, v => Game.Voices = v); Line(c); Pick("Window", [("Full screen", true), ("Window", false)], G.IsFull, G.Full); Pick("Look", [("Sharp", false), ("PlayStation", true)], Game.Rough, v => { if (v != Game.Rough) G.SwitchLook(); }); Pick("Sharpness", [("Low", .67f), ("Normal", 1f), ("High", 1.4f)], Game.Sharpness, v => { Game.Sharpness = v; G.Refit(); }); Pick("Smooth edges", [("Off", 0), ("Some", 2), ("Best", 4)], Game.Smooth, v => { Game.Smooth = v; G.Refit(); }); Pick("Wait for the screen", [("On", true), ("Off", false)], Game.Steady, v => { Game.Steady = v; G.Refit(); }); break;
            case "The fight": Pick("Slow motion on big hits", [("On", true), ("Off", false)], Game.Slowly, v => Game.Slowly = v); Slide("Shaking", Game.Shaking, 1.5f, v => Game.Shaking = v); Line(c); In(c, Text("Usual rules of a duel", 19, head)); { var bill = Chosen; Pick("The computer", [("Easy", .45f), ("Normal", 1f), ("Hard", 1.6f)], bill.Skill, v => Chosen = Chosen with { Skill = v }); Pick("Rounds to win", [("One", 1), ("Two", 2), ("Three", 3)], bill.Goal, v => Chosen = Chosen with { Goal = v }); Pick("Seconds in a round", [("30", 30f), ("60", 60f), ("99", 99f), ("No limit", 0f)], bill.Long, v => Chosen = Chosen with { Long = v }); } break;
            default:
            {
                var h = Row(c, 8); In(h, Text("", 15, dim, false, 270)); foreach (string t in new[] { "First player", "Second player", "Controller" }) In(h, Text(t, 16, head, false, 206)); foreach (var (id, name) in Keys.Actions) { var r = Row(c, 8); In(r, Text(name, 17, ink, false, 270)); for (int p = 1; p <= 3; p++) { int player = p; string act = id; bool on = waits == (player, act), can = p < 3 || Keys.OnPad(id); var b = In(r, Do(on ? "Press it now" : p < 3 ? Keys.Name(p, id) : Keys.Pad(id), () => { waits = (player, act); Again_(); }, 206, 15, can)); Lit(b, on); if (on) first = b; } }
                In(c, Text("The left mouse button is always light, the right one guards, the middle one throws.", 14, dim)); In(c, Do("As they were at first", () => { Keys.Reset(); waits = null; Again_(); }, 270, 16)); break;
            }
        }
        In(page!, Do("Back", to, 260, 22)).Position = new(W / 2 - 130, 800); Aim(first);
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
