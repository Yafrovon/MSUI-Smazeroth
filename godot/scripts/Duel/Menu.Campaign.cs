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
    public void Campaign()
    {
        string cls = Roads.Last; var road = Roads.Of(cls); titled = true; back = Front; Fresh("Campaign", Campaign, Colors.Black); if (act == 0) act = Enumerable.Range(1, Bosses.Acts.Length).LastOrDefault(road.Open, 1); if (!road.Open(act)) act = 1; var all = Bosses.In(act).ToArray(); var aim = all.FirstOrDefault(b => b.Key == aimed && b.Ready) ?? all.FirstOrDefault(b => road.Open(b) && !road.Down.ContainsKey(b.Key)) ?? all.First(b => b.Ready); aimed = aim.Key; Backdrop(.60f, Scene(aim.Realm)); float tall = Math.Min(62, 640f / all.Length - 7); Big("Campaign", 42, 16);
        // Left: the acts, and who goes.
        var l = Col(Pane(30, 92, 400, 770), 7); In(l, Text("Who goes", 18, head)); var g = In(l, new GridContainer { Columns = 3 }); foreach (string k in Folk) { string c = k; Lit(In(g, Do(k, () => { Roads.Last = c; act = 0; aimed = null; Campaign(); }, 117, 16)), k == cls); } var (tier, pieces) = road.Wears; In(l, Text(tier < 0 ? "In plain armour. Every act gives a whole set." : $"{Wardrobe.Of(cls, tier).Name}, {pieces} of {Wardrobe.Pieces}. Blows {(road.Force - 1) * 100:0}% harder, {(1 - road.Takes) * 100:0}% less harm.", 14, dim, true, 364)); Line(l); In(l, Text("Acts", 18, head));
        for (int i = 1; i <= Bosses.Acts.Length; i++) { int n = i; var made = Road.Act(n); bool open = road.Open(n); var b = In(l, Do("", () => { act = n; aimed = null; Campaign(); }, 364, 17, open)); b.CustomMinimumSize = new(364, 62); Lit(b, n == act); var v = Col(b, 0); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(14, 7); In(v, Text($"{n}.  {Bosses.Acts[n - 1].Name}", 18, open ? n == act ? head : ink : dim)); In(v, Text(made.Length == 0 ? "Still being built" : open ? $"{made.Count(x => road.Down.ContainsKey(x.Key))} of {made.Length} beaten" : "Beat the act before it", 13, dim)); b.SetMeta("name", Bosses.Acts[n - 1].Name); }
        // The middle: the bosses of the act.
        Button? first = null; var m = Col(Pane(448, 92, 420, 770), 7); In(m, Text(Bosses.Acts[act - 1].Name, 24, head)); In(m, Text(Bosses.Acts[act - 1].Text, 15, dim, true, 384));
        foreach (var x in all.OrderBy(b => b.Ready ? 0 : 1)) { var boss = x; bool open = road.Open(x); var b = In(m, Do("", () => { aimed = boss.Key; Campaign(); }, 384, 17, open)); b.CustomMinimumSize = new(384, x.Ready ? tall : 40); Lit(b, x == aim); if (x == aim) first = b; var v = Col(b, 0); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(14, x.Ready ? (tall - 48) / 2 : 8); string state = !x.Ready ? "" : road.Down.TryGetValue(x.Key, out int how) ? $"Beaten, {Rank(how)}" + (road.Best.TryGetValue(x.Key, out float t_) ? $", in {t_:0} seconds" : "") : open ? x.Place : "Beat the one before"; In(v, Text(x.Name, x.Ready ? 19 : 16, road.Down.ContainsKey(x.Key) ? good : open ? x == aim ? head : ink : dim)); if (x.Ready) In(v, Text(state, 13, dim)); b.SetMeta("name", x.Name); }
        // Right: who waits there.
        Pane(886, 92, W - 916, 770); float rw = W - 916; Big(aim.Name, 38, 104, head, 886, rw); Big($"{aim.Title}{(aim.Title == "" ? "" : ", ")}{aim.Place}", 17, 154, dim, 886, rw); if (Cast.Lord(aim) is { } body) Giant(body, 910, 186, rw - 48, 400, aim.Sheds.Length > 0 ? 2.6f : 1); int t = act - 1, from = road.Pieces(t), to = road.Down.ContainsKey(aim.Key) ? from : Math.Min(Wardrobe.Pieces, (Road.Act(act).Count(b => road.Down.ContainsKey(b.Key)) + 1) * Wardrobe.Pieces / Road.Act(act).Length); var r = Col(page!, 8); r.Position = new(916, 600); In(r, Text(to > from ? $"You win from {Wardrobe.Of(cls, t).Name}: {string.Join(", ", Wardrobe.Places[from..to])}" : road.Owns(t) ? $"{Wardrobe.Of(cls, t).Name} is yours already." : "This one has given you its share.", 17, new(.76f, .56f, 1), true, rw - 60)); if (aim.Fixed) In(r, Text("It never leaves its place. Watch the ground and move around what it does.", 15, dim, true, rw - 60));
        var hard = Row(r, 8); foreach (var (name, v) in new[] { ("Easy", .45f), ("Normal", 1f), ("Hard", 1.6f) }) Lit(In(hard, Do(name, () => { Roads.Skill = v; Campaign(); }, (rw - 76) / 3, 17)), Math.Abs(Roads.Skill - v) < .05f); var low = Row(r, 10); In(low, Do("Back", Front, 170, 22)).CustomMinimumSize = new(170, 66); var go = In(low, Do("Fight", () => _ = Start(Against(cls, aim)), rw - 240, 32, road.Open(aim))); go.CustomMinimumSize = new(rw - 240, 66); Aim(go.Disabled ? first : go);
    }
    /// <summary>How many figures on this page are drawn in another pose than their bones have. Should be none.</summary>
    public async Task<int> Still()
    {
        await G.Frame(); await G.Frame(); int bad = 0; foreach (var k in page!.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>()) { if (k.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault(m => m.Skin is not null && m.GetSkinReference() is not null) is not { } m) continue; var id = m.GetSkinReference().GetSkeleton(); int wrong = 0; for (int i = 0; i < m.Skin.GetBindCount(); i++) { int b = m.Skin.GetBindBone(i); if (b < 0) b = k.FindBone(m.Skin.GetBindName(i)); if (b >= 0 && (k.GetBoneGlobalPose(b) * m.Skin.GetBindPose(i)).Origin.DistanceTo(RenderingServer.SkeletonBoneGetTransform(id, i).Origin) > .15f) wrong++; } if (wrong > 0) bad++; } return bad;
    }
    /// <summary>For trying things out: many bosses at once, five in a row.</summary>
    public void Clothes(string cls, string sex)
    {
        titled = true; back = null; Fresh("Clothes", () => Clothes(cls, sex), new(.16f, .15f, .17f)); float w = W / 4, h = 440; for (int i = 0; i < Wardrobe.Tiers + 1; i++) { float x = i % 4 * w, y = i / 4 * h; Doll(Cast.Hero(Wearing.Of(cls, new(Calling.Peoples[cls][i % Calling.Peoples[cls].Length], sex, [1, 2, 3, 2, 1], i - 1))), x, y, w, h - 34, page!, .4f); Big($"{cls}: {Wardrobe.Of(cls, i - 1).Name}", 17, y + h - 34, ink, x, w); }
    }
    public void Gallery(Boss[] who)
    {
        titled = true; back = null; Fresh("Gallery", () => Gallery(who), new(.16f, .15f, .17f)); float w = W / 5, h = 440; for (int i = 0; i < who.Length; i++) { float x = i % 5 * w, y = i / 5 * h; if (Cast.Lord(who[i]) is { } body) Giant(body, x, y, w, h - 34, who[i].Sheds.Length > 0 ? 2.6f : 1); var t = Big(who[i].Name, 18, y + h - 36, ink, x, w); }
    }
    /// <summary>A figure that may be of any size, fitted into its frame.</summary>
    void Giant(Arpg.Client.World.CharacterInstance who, float x, float y, float w, float h, /* the bones of what was left out are still there */ float more = 1) { float top = Cast.Height(who), broad = Cast.Broad(who); who.Root.Scale *= Math.Min(2.2f / top, 2.2f * w / h * 1.05f / broad); /* What glows is light that is added to the picture behind it, so there has to be one. */ In(page!, new ColorRect { Color = new(.36f, .28f, .20f), Position = new(x - 1, y - 1), Size = new(w + 2, h + 2), MouseFilter = MouseFilterEnum.Ignore }); Doll(who, x, y, w, h, page!, .35f, 2.1f, new(.045f, .036f, .042f)); Fills(who, w / h, more); }
    /// <summary>Wings that are raised in the client's drawing lie folded once somebody stands there. So it is measured again as it stands, and brought to the size of its frame.</summary>
    async void Fills(Arpg.Client.World.CharacterInstance who, float shape, float more)
    {
        await G.Frame(); await G.Frame(); await G.Frame(); if (!GodotObject.IsInstanceValid(who.Root) || !who.Root.IsInsideTree()) return; List<float> up = [], out_ = []; foreach (var s in Arpg.Client.World.PackGltf.FindNodes<Skeleton3D>(who.Root)) { var at = s.GlobalTransform; for (int i = 0; i < s.GetBoneCount(); i++) { var o = at * s.GetBoneGlobalPose(i).Origin; up.Add(o.Y); out_.Add(Math.Abs(o.X)); } }
        if (up.Count == 0) return; up.Sort(); out_.Sort(); float Most(List<float> l) => Math.Max(.2f, l[Math.Min(l.Count - 1, (int)(l.Count * .97f))]); who.Root.Scale *= Math.Clamp(Math.Min(2.05f / Most(up), 1.12f * shape / Most(out_)) * more, .5f, 5);
    }

    /// <summary>After a fight with a boss: what was won, or another try.</summary>
    void Reckon(Match m)
    {
        titled = true; back = null; void Again_() => Reckon(m); var boss = m.Boss!; string cls = m.Bill.A; var road = Roads.Of(cls); bool won = m.Bout.Winner == m.A.Rules; if (reckoned != m) { reckoned = m; road.Tries++; prize = won ? road.Beat(boss, How(m.Bill.Skill), m.Bout.Total) : null; Roads.Save(); } Fresh("After", Again_, new(.02f, .015f, .02f, .52f));
        Big(won ? $"{boss.Name} is slain" : $"{boss.Name} has won", 60, 70, won ? null : new(1, .45f, .34f)); Big(won ? $"{m.Bout.Total:0} seconds. {m.A.Rules.Health:0} percent of your health left.{(Bosses.All.All(b => road.Down.ContainsKey(b.Key)) ? " Nobody is left who could stand up to you." : "")}" : $"{m.B.Rules.Health:0} percent of its health was left.", 22, 154, ink); Button? first; var c = Row(page!, 16);
        if (won && prize is { } p && p.To > p.From)
        {
            float w = 560; Pane(W / 2 - w / 2, 206, w, 540); var (tier, pieces) = road.Wears; Big($"{Wardrobe.Of(cls, p.Tier).Name}", 26, 220, new(.76f, .56f, 1)); Big(string.Join(", ", Wardrobe.Places[p.From..p.To]), 18, 256, ink); Doll(Cast.Hero(Wearing.Of(cls, (m.Bill.LookA ?? Usually(cls, false)) with { Tier = tier, Pieces = pieces })), W / 2 - 200, 284, 400, 410, page!, .3f); Big(p.To >= Wardrobe.Pieces ? "The set is whole. You can wear it in duels as well." : $"{p.To} of {Wardrobe.Pieces} pieces", 17, 700, dim); Sounds.Play("level", null, 0);
        }
        var next = Bosses.All.FirstOrDefault(b => road.Open(b) && !road.Down.ContainsKey(b.Key)); void Leave_() { Shut(); _ = G.Leave_(); } if (won && next is not null) first = In(c, Do($"On to {next.Name}", () => { act = next.Act; aimed = next.Key; _ = Start(Against(cls, next)); }, 420, 24)); else first = In(c, Do(won ? "Fight it again" : "Try again", () => _ = Start(Against(cls, boss)), 420, 24)); In(c, Do("To the campaign", () => { act = 0; aimed = null; Leave_(); }, 300, 24)); c.Position = new(W / 2 - 368, 780); Aim(first);
    }
    Match? reckoned; (int Tier, int From, int To)? prize;
}
