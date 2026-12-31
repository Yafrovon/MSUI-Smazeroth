using Godot;
using Legends.Core;
using Legends.Duel;
namespace Legends;

/// <summary>The campaign: seven acts, the bosses in them, what one has won and what comes next.</summary>
public partial class Menu
{
    int act = 0; string? aimed;
    static string Rank(int how) => how switch { 0 => "easy", 1 => "normal", _ => "hard" }; static int How(float skill) => skill < .8f ? 0 : skill > 1.3f ? 2 : 1;
    /// <summary>The bill for a fight with a boss: the hero in what has been won, and as strong as that makes them.</summary>
    static Bill Against(string cls, Boss b) { var road = Roads.Of(cls); var (tier, pieces) = road.Wears; return new Bill(cls, cls, b.Realm, 1, 0, Roads.Skill, Chosen.A == cls ? Chosen.GreatA : null, Boss: b.Key, LookA: (Chosen.A == cls ? Chosen.LookA ?? Usually(cls, false) : Usually(cls, false)) with { Tier = tier, Pieces = pieces }, Force: road.Force, Takes: road.Takes); }
    static readonly (string Say, float Is)[] skills = [("Easy", .45f), ("Normal", 1f), ("Hard", 1.6f)];
    /// <summary>One list: the bosses of an act. Whoever the cursor is on stands there large, and one press begins the fight. The acts are turned with the shoulder buttons, hero and difficulty have a button each.</summary>
    public void Campaign()
    {
        string cls = Roads.Last; var road = Roads.Of(cls); titled = true; back = Front; Fresh("Campaign", Campaign, Colors.Black); int last = Bosses.Acts.Length; if (act == 0) act = Enumerable.Range(1, last).LastOrDefault(road.Open, 1); if (!road.Open(act)) act = 1; var all = Bosses.In(act).ToArray(); var aim = all.FirstOrDefault(b => b.Key == aimed && b.Ready) ?? all.FirstOrDefault(b => road.Open(b) && !road.Down.ContainsKey(b.Key)) ?? all.First(b => b.Ready); aimed = aim.Key; Backdrop(.55f, Scene(aim.Realm)); Big("Campaign", 42, 14, null, 40, 330, 0);
        void Turn(int n) { if (n < 1 || n > last) return; if (!road.Open(n)) { Say($"Beat act {n - 1} first"); return; } act = n; aimed = null; Campaign(); } string[] roman = ["I", "II", "III", "IV", "V", "VI", "VII"]; Tabs(290, 20, [.. Bosses.Acts.Select((a, i) => (a.Name, roman[i], road.Open(i + 1)))], act - 1, 58, n => Turn(n + 1)); across = by => Turn(act + by); Big(Bosses.Acts[act - 1].Name, 27, 6, head, 850, W - 890, 0); if (W > 1380) Big(Bosses.Acts[act - 1].Text, 18, 42, soft, 850, W - 890, 0);
        // Left the bosses, right the hero, and between them whoever waits.
        float list = Math.Min(450, W * .28f), hero = Math.Min(370, W * .23f), fx = 40 + list + 16, fw = W - fx - 16 - hero - 40, rx = W - 40 - hero; var stage = In(page!, new Control { MouseFilter = MouseFilterEnum.Ignore }); var rows = new List<(Boss Is, Button B)>(); void Go() => _ = Start(Against(cls, Bosses.Of(aimed!)));
        void Meet(Boss b)
        {
            aimed = b.Key; Painted(Scene(b.Realm)); foreach (var (x, row) in rows) Lit(row, x == b); Empty(stage); into = stage; try
            {
                Pane(fx, 84, fw, 752, new(.05f, .038f, .036f, .84f)); Big(b.Name, fw > 560 ? 42 : 30, 96, head, fx, fw); Big($"{b.Title}{(b.Title == "" ? "" : ", ")}{b.Place}", fw > 560 ? 18 : 16, 150, soft, fx, fw); var spot = In(stage, new Control { MouseFilter = MouseFilterEnum.Ignore }); In(spot, new ColorRect { Color = new(.045f, .036f, .042f), Position = new(fx + 24, 188), Size = new(fw - 48, 520), MouseFilter = MouseFilterEnum.Ignore }); Comes(spot, () => Cast.Soon(b), () => { var was = into; into = spot; try { if (Cast.Lord(b) is { } body) Giant(body, fx + 24, 188, fw - 48, 520, b.Sheds.Length > 0 ? 2.6f : 1); } finally { into = was; } /* whoever stands beside this one in the list is likely to be next */ int i = Array.IndexOf(all, b); foreach (int k in new[] { i + 1, i - 1 }) if (k >= 0 && k < all.Length && road.Open(all[k])) { Cast.Soon(all[k]); Paint(Scene(all[k].Realm)); } });
                int t = act - 1, from = road.Pieces(t), to = road.Down.ContainsKey(b.Key) ? from : Math.Min(Wardrobe.Pieces, (Road.Act(act).Count(x => road.Down.ContainsKey(x.Key)) + 1) * Wardrobe.Pieces / Road.Act(act).Length); var r = Col(stage, 6); r.Position = new(fx + 24, 724); In(r, Text(to > from ? $"You win from {Wardrobe.Of(cls, t).Name}: {string.Join(", ", Wardrobe.Places[from..to])}" : road.Owns(t) ? $"{Wardrobe.Of(cls, t).Name} is yours already." : "This one has given you its share.", 19, new(.80f, .62f, 1), true, fw - 48)); if (b.Fixed) In(r, Text("It never leaves its place. Watch the ground and move around what it does.", 17, dim, true, fw - 48));
            }
            finally { into = null; }
        }
        var m = Col(Pane(40, 84, list, 752), 7); float tall = Math.Min(86, (720 - (all.Length - 1) * 7f) / all.Length); foreach (var x in all.OrderBy(b => b.Ready ? 0 : 1))
        {
            var boss = x; bool open = road.Open(x), down = road.Down.TryGetValue(x.Key, out int how); string state = !x.Ready ? "Still being built" : down ? $"Beaten, {Rank(how)}" + (road.Best.TryGetValue(x.Key, out float t_) ? $", in {t_:0} seconds" : "") : open ? x.Place : "Beat the one before";
            var b = Card(m, x.Name, state, () => { if (Mousing) Meet(boss); else { aimed = boss.Key; Go(); } }, list - 32, tall, open, 23, down ? good : null); b.FocusEntered += () => { if (!Mousing && aimed != boss.Key) { aimed = boss.Key; Soon(() => Meet(boss)); } }; rows.Add((x, b));
        }
        // Who goes, in what has been won.
        Pane(rx, 84, hero, 752); var (tier, pieces) = road.Wears; Big(cls, 32, 96, ink, rx, hero); var life = Wearing.Of(cls, Against(cls, aim).LookA!); var place = In(page!, new Control { MouseFilter = MouseFilterEnum.Ignore }); Comes(place, () => Cast.Soon(life), () => Doll(Cast.Hero(life), rx + 16, 142, hero - 32, 330, place, -.35f)); var l = Col(page!, 9); l.Position = new(rx + 16, 482); var worn = In(l, Text(tier < 0 ? "In plain armour. Every act gives a whole set." : $"{Wardrobe.Of(cls, tier).Name}, {pieces} of {Wardrobe.Pieces}. Blows {(road.Force - 1) * 100:0}% harder, {(1 - road.Takes) * 100:0}% less harm.", 17, dim, true, hero - 32)); worn.CustomMinimumSize = new(hero - 32, 70); worn.HorizontalAlignment = HorizontalAlignment.Center;
        string Hard() => $"Difficulty: {skills.MinBy(s => Math.Abs(s.Is - Roads.Skill)).Say}"; Button hard = null!; void Harder() { int i = Array.FindIndex(skills, s => Math.Abs(s.Is - Roads.Skill) < .05f); Roads.Skill = skills[(i + 1) % skills.Length].Is; hard.Text = Hard(); } int size = hero < 330 ? 16 : 20; Keyed(l, "X", "Change hero", "Change hero", Heroes, hero - 32, 56, size); hard = Keyed(l, "Y", "Difficulty", Hard(), Harder, hero - 32, 56, size); Keyed(l, "", "Fight", "Fight", Go, hero - 32, 124, 44);
        Meet(aim); Foot(new("A", "Fight", Go), new("X", "Change hero", Heroes), new("Y", "Difficulty", Harder), new("LBRB", "Acts", () => Turn(act + 1), () => Turn(act - 1)), new("B", "Back", Front)); Aim(rows.FirstOrDefault(r => r.Is == aim).B);
    }
    /// <summary>All the classes, and how far each of them has come.</summary>
    void Heroes()
    {
        titled = true; back = Campaign; Fresh("Heroes", Heroes, Colors.Black); Backdrop(.66f, Usual); Big("Who goes?", 42, 14); Big("Everybody goes their own way and wins their own armour.", 18, 66, dim); var g = In(page!, new GridContainer { Columns = 3, Position = new(40, 108) }); g.AddThemeConstantOverride("h_separation", 16); g.AddThemeConstantOverride("v_separation", 16); float w = (W - 112) / 3; Button? first = null; int all = Bosses.All.Count(b => b.Ready); foreach (string k in Folk)
        {
            string c = k; var road = Roads.Of(k); var (tier, n) = road.Wears; var b = In(g, Do("", () => { Roads.Last = c; act = 0; aimed = null; Campaign(); }, w)); b.CustomMinimumSize = new(w, 230); b.SetMeta("name", k); Lit(b, k == Roads.Last); if (k == Roads.Last) first = b; In(b, new TextureRect { Texture = Hud.Icon(Kit.Of(k).Strings["LLL"].Spell ?? ""), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Position = new(24, 22), Size = new(84, 84), MouseFilter = MouseFilterEnum.Ignore });
            var v = Col(b, 2); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(128, 20); In(v, Text(k, 30, k == Roads.Last ? head : ink)); In(v, Text(road.Count == 0 ? "Has not set out yet" : $"{road.Count} of {all} bosses beaten", 18, road.Count == 0 ? soft : good)); if (tier >= 0) In(v, Text($"{Wardrobe.Of(k, tier).Name}, {n} of {Wardrobe.Pieces}", 16, new(.80f, .62f, 1))); var t = In(b, Text(What(k), 18, soft, true, w - 48)); t.Position = new(24, 132); t.Size = new(w - 48, 80);
        }
        Foot(new("A", "Choose"), new("B", "Back", Campaign)); Aim(first);
    }
    /// <summary>How many figures on this page are drawn in another pose than their bones have. Should be none.</summary>
    public async Task<int> Still()
    {
        await G.Frame(); await G.Frame(); int bad = 0; foreach (var k in page!.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>()) { if (k.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault(m => m.Skin is not null && m.GetSkinReference() is not null) is not { } m) continue; var id = m.GetSkinReference().GetSkeleton(); int wrong = 0; for (int i = 0; i < m.Skin.GetBindCount(); i++) { int b = m.Skin.GetBindBone(i); if (b < 0) b = k.FindBone(m.Skin.GetBindName(i)); if (b >= 0 && (k.GetBoneGlobalPose(b) * m.Skin.GetBindPose(i)).Origin.DistanceTo(RenderingServer.SkeletonBoneGetTransform(id, i).Origin) > .15f) wrong++; } if (wrong > 0) bad++; } return bad;
    }
    /// <summary>For trying things out: many bosses at once, five in a row.</summary>
    public void Clothes(string cls, string sex)
    {
        titled = true; back = null; Fresh("Clothes", () => Clothes(cls, sex), new(.16f, .15f, .17f)); float w = W / 4, h = 440; for (int i = 0; i < Wardrobe.Tiers + 1; i++) { float x = i % 4 * w, y = i / 4 * h; Doll(Cast.Hero(Wearing.Of(cls, new(Calling.Peoples[cls][i % Calling.Peoples[cls].Length], sex, [1, 2, 3, 2, 1], i - 1))), x, y, w, h - 34, page!, /* from behind, with everything on the back */ Main.Has("--stowed") ? 2.7f : .4f); if (Main.Has("--stowed")) foreach (var r in page!.FindChildren("*", "Node3D", true, false).OfType<Rig>()) r.Stow(true); Big($"{cls}: {Wardrobe.Of(cls, i - 1).Name}", 17, y + h - 34, ink, x, w); }
    }
    public void Gallery(Boss[] who)
    {
        titled = true; back = null; Fresh("Gallery", () => Gallery(who), new(.16f, .15f, .17f)); float w = W / 5, h = 440; for (int i = 0; i < who.Length; i++) { float x = i % 5 * w, y = i / 5 * h; if (Cast.Lord(who[i]) is { } body) Giant(body, x, y, w, h - 34, who[i].Sheds.Length > 0 ? 2.6f : 1); var t = Big(who[i].Name, 18, y + h - 36, ink, x, w); }
    }
    /// <summary>A figure that may be of any size, fitted into its frame.</summary>
    void Giant(Arpg.Client.World.CharacterInstance who, float x, float y, float w, float h, /* the bones of what was left out are still there */ float more = 1) { float top = Cast.Height(who), broad = Cast.Broad(who); who.Root.Scale *= Math.Min(2.2f / top, 2.2f * w / h * 1.05f / broad); /* What glows is light that is added to the picture behind it, so there has to be one. */ In(Ground, new ColorRect { Color = new(.36f, .28f, .20f), Position = new(x - 1, y - 1), Size = new(w + 2, h + 2), MouseFilter = MouseFilterEnum.Ignore }); Doll(who, x, y, w, h, Ground, .35f, 2.1f, new(.045f, .036f, .042f)); Fills(who, w / h, more); }
    /// <summary>Wings that are raised in the client's drawing lie folded once somebody stands there. So it is measured again as it stands, and brought to the size of its frame.</summary>
    async void Fills(Arpg.Client.World.CharacterInstance who, float shape, float more)
    {
        await G.Frame(); await G.Frame(); await G.Frame(); if (!GodotObject.IsInstanceValid(who.Root) || !who.Root.IsInsideTree()) return; List<float> up = [], out_ = []; foreach (var s in Arpg.Client.World.PackGltf.FindNodes<Skeleton3D>(who.Root)) { var at = s.GlobalTransform; for (int i = 0; i < s.GetBoneCount(); i++) { var o = at * s.GetBoneGlobalPose(i).Origin; up.Add(o.Y); out_.Add(Math.Abs(o.X)); } }
        if (up.Count == 0) return; up.Sort(); out_.Sort(); float Most(List<float> l) => Math.Max(.2f, l[Math.Min(l.Count - 1, (int)(l.Count * .97f))]); who.Root.Scale *= Math.Clamp(Math.Min(2.05f / Most(up), 1.12f * shape / Most(out_)) * more, .5f, 5);
    }

    /// <summary>After a fight with a boss: what was won, or another try.</summary>
    void Reckon(Match m)
    {
        if (!Open) deaf = Time.GetTicksMsec() + 350; titled = true; void Again_() => Reckon(m); var boss = m.Boss!; string cls = m.Bill.A; var road = Roads.Of(cls); bool won = m.Bout.Winner == m.A.Rules; if (reckoned != m) { reckoned = m; road.Tries++; prize = won ? road.Beat(boss, How(m.Bill.Skill), m.Bout.Total) : null; Roads.Save(); } void Leave_() { act = 0; aimed = won ? null : boss.Key; Shut(); _ = G.Leave_(); } back = Leave_; Fresh("After", Again_, new(.02f, .015f, .02f, .52f));
        Big(won ? $"{boss.Name} is slain" : $"{boss.Name} has won", 62, 56, won ? null : new(1, .45f, .34f)); Big(won ? $"{m.Bout.Total:0} seconds. {m.A.Rules.Health:0} percent of your health left.{(Bosses.All.All(b => road.Down.ContainsKey(b.Key)) ? " Nobody is left who could stand up to you." : "")}" : $"{m.B.Rules.Health:0} percent of its health was left.", 22, 140, ink);
        if (won && prize is { } p && p.To > p.From)
        {
            float w = 560; Pane(W / 2 - w / 2, 188, w, 540); var (tier, pieces) = road.Wears; Big($"{Wardrobe.Of(cls, p.Tier).Name}", 28, 200, new(.80f, .62f, 1)); Big(string.Join(", ", Wardrobe.Places[p.From..p.To]), 19, 238, ink); Doll(Cast.Hero(Wearing.Of(cls, (m.Bill.LookA ?? Usually(cls, false)) with { Tier = tier, Pieces = pieces })), W / 2 - 200, 268, 400, 410, page!, .3f); Big(p.To >= Wardrobe.Pieces ? "The set is whole. You can wear it in duels as well." : $"{p.To} of {Wardrobe.Pieces} pieces", 18, 684, dim); if (heard != m) { heard = m; Sounds.Play("level", null, 0); }
        }
        var next = Bosses.All.FirstOrDefault(b => road.Open(b) && !road.Down.ContainsKey(b.Key)); var c = Row(page!, 18); c.Position = new(W / 2 - 409, 750); bool on = won && next is not null; var first = In(c, Do(on ? $"On to {next!.Name}" : won ? "Fight it again" : "Try again", () => { if (on) { act = next!.Act; aimed = next.Key; } _ = Start(Against(cls, on ? next! : boss)); }, 480, 27)); var other = In(c, Do("To the campaign", Leave_, 320, 27)); first.CustomMinimumSize = new(480, 76); other.CustomMinimumSize = new(320, 76); Foot(new("A", "Choose"), new("B", "To the campaign", Leave_)); Aim(first);
    }
    Match? reckoned, heard; (int Tier, int From, int To)? prize;
}
