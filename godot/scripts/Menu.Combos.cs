using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The page of the strings: every string with its buttons, and which skill it ends in. The player chooses with one press, at any time.</summary>
public partial class Menu
{
    string way = "LLL", seen = "";
    void Combos_()
    {
        var life = G.Life; var me = G.Me.Rules; var all = me.Tricks; var now = all.FirstOrDefault(t => t.Path == way) ?? all[0]; if (!now.Ends.Contains(seen)) seen = me.Pick(now); Button? first = null; const float left = 930;
        var p = Pane(40, 76, left, 780); var c = Col(p, 3); In(c, Text("Your strings, and what they end in", 21, head)); In(c, Text("The weapon lights up when the skill is in the blow. Without the rage or the mana for it, the same blow comes without the skill.".Replace("the rage or the mana", me.Rage ? "the rage" : "the mana"), 14, dim)); bool own = false;
        foreach (var t in all)
        {
            if (!own && t.Path is "M") { own = true; Line(c); In(c, Text("Keys of their own", 16, head)); } string pick = me.Pick(t); var r = Row(c, 12); r.CustomMinimumSize = new(0, 58); if (t.Path == way) { var veil = In(r, new ColorRect { Color = head with { A = .85f }, CustomMinimumSize = new(3, 50), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }); } else In(r, new Control { CustomMinimumSize = new(3, 50) });
            var hold = In(r, new Control { CustomMinimumSize = new(238, 50), SizeFlagsVertical = SizeFlags.ShrinkCenter }); In(hold, new Caps(t.Path, 31) { Position = new(0, 10) }); var what = Col(r, 0); what.CustomMinimumSize = new(216, 0); what.SizeFlagsVertical = SizeFlags.ShrinkCenter; In(what, Text(t.Name, 17, ink)); In(what, Text(pick, 15, head));
            foreach (string e in t.Ends)
            {
                var s = Skills.Find(life.Class, e)!; bool on = pick == e, can = !s.Shield || me.Shield; var b = In(r, Square(Hud.Icon(e), on ? head : new(.33f, .28f, .24f), "", 50, () => { if (!can) { Say("Needs a shield"); return; } way = t.Path; seen = e; if (life.Ends.GetValueOrDefault(t.Path) != e) { life.Ends[t.Path] = e; me.Fit(); Sounds.Play("ui/talent", null, -4); } Show("Combos"); }, !on)); icons[(t.Path, e)] = b; b.SizeFlagsVertical = SizeFlags.ShrinkCenter; if (on) b.AddThemeStyleboxOverride("normal", Box(new(.3f, .2f, .1f), head, 3, 4, 0));
                void Look() { if (way == t.Path && seen == e) return; way = t.Path; seen = e; About_(); } b.MouseEntered += Look; b.FocusEntered += Look; if (t.Path == way && e == seen) first = b;
            }
        }
        beside = Pane(40 + left + 14, 76, W - 80 - left - 14, 780); About_(); Aim(first);
    }
    readonly Dictionary<(string, string), Button> icons = []; /// <summary>Where the picture of an ending is on the screen. For tests.</summary>
    public Vector2? Icon(string path, string end) => icons.TryGetValue((path, end), out var b) && IsInstanceValid(b) ? b.GetGlobalRect().GetCenter() : null;
    PanelContainer? beside;
    /// <summary>What the skill under the hand does at the end of this string, and which talents work on it.</summary>
    void About_()
    {
        var life = G.Life; var me = G.Me.Rules; var t = me.TrickOf(way)!; var s = me.Ending(t, seen); float wide = W - 80 - 930 - 14 - 34; foreach (var x in beside!.GetChildren()) { beside.RemoveChild(x); x.QueueFree(); } var c = Col(beside, 9); var top = Row(c, 14); In(top, Square(Hud.Icon(seen), head, "", 72, null)); var n = Col(top, 2); In(n, Text(seen, 23, head)); In(n, new Caps(t.Path, 28));
        In(c, Text(s.Text, 17, ink, true, wide)); Line(c); void Fact(string k, string v) { var r = Row(c); In(r, Text(k, 16, dim, false, 170)); In(r, Text(v, 16, ink)); }
        Fact("Costs", s.Cost > 0 ? $"{s.Cost:0} {(me.Rage ? "rage" : "mana")}" : "Nothing"); if (s.Cooldown >= .5f) Fact("Ready again", $"after {s.Cooldown:0.#} s"); if (s.Power > 0) Fact("Damage", $"about {s.Power * me.Hit * Math.Max(1, s.Count):0}{(s.Single || s.Form is Form.Strike ? " to one enemy" : s.Form is Form.Sweep or Form.Around or Form.Cone or Form.Ground ? " to each" : "")}"); if (s.Stun > 0) Fact("Stuns", $"{s.Stun:0.#} s"); if (s.Lift > 0) Fact("Throws up", "light enemies"); if (s.Heals > 0) Fact("Heals", $"{me.Most * s.Heals:0}"); if (s.Lasts > 0) Fact("Lasts", $"{s.Lasts:0.#} s");
        if (s.Below < 1) In(c, Text($"Works on enemies below {s.Below * 100:0} percent of their health. Before that, the plain blow comes.", 15, dim, true, wide)); if (t.Text != "") { Line(c); In(c, Text(t.Text, 16, dim, true, wide)); }
        var help = Talents.Board(life.Class).Where(b => b.Gives.Any(g => g.Key.StartsWith(seen + ":"))).ToArray(); if (help.Length > 0) { Line(c); In(c, Text("Talents that work on it", 16, head)); foreach (var b in help) { bool has = life.Talents.ContainsKey(b.Id); In(c, Text($"{(has ? "✓ " : "")}{b.Name}: {b.Text}", 15, has ? good : dim, true, wide)); } }
        Line(c); In(c, Text($"What your {(me.Weapon is { } w ? Kind(w).ToLowerInvariant() : "fists")} does by itself", 16, head)); foreach (string k in new[] { "HH", "aLLL", "aH" }) if (me.Strings.TryGetValue(k, out var st)) { var r = Row(c, 10); var h = In(r, new Control { CustomMinimumSize = new(214, 26) }); In(h, new Caps(k, 24)); In(r, Text(st.Name, 15, dim)); }
    }
}
