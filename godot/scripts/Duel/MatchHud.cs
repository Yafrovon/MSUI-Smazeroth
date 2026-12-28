using Godot;
using Legends.Core;
using Legends.Duel;
namespace Legends;

/// <summary>What is written over a fight: health, rounds, time, the three sections of the meter, strings and big words. Drawn by hand like the rest.</summary>
public sealed partial class MatchHud : Control
{
    readonly Match ring; float k = 1, clock; readonly float[] lag = [1, 1], shown = [0, 0], since = [9, 9], comboLeft = [0, 0], flash = [0, 0]; readonly int[] hits = [0, 0]; readonly float[] taken = [0, 0]; readonly List<(string Text, float Wait, float Long, float Age)> said = []; readonly (string Text, float Left)[] word = [("", 0), ("", 0)]; readonly (Super? What, float Age)[] great = [(null, 9), (null, 9)];
    static readonly Color gold = new(1, .84f, .46f), pale = new(.96f, .93f, .87f), life = new(.96f, .74f, .22f), low = new(.96f, .30f, .16f); static Font F => Hud.Letters;
    public MatchHud(Match ring) { this.ring = ring; MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect); }
    static Color Tone(string cls) => cls switch { "Paladin" => new(1, .62f, .76f), "Shaman" => new(.30f, .58f, 1), "Mage" => new(.48f, .84f, 1), "Priest" => new(.96f, .96f, 1), _ => new(.86f, .66f, .44f) };
    public void Said(string text, float wait, float time) => said.Add((text, wait, time, 0)); public void Word(Fighter on, string text) => word[on.Rules.Side] = (text, 1.1f); public void Great(Fighter f, Super s) => great[f.Rules.Side] = (s, 0);
    public void Hit(Fighter on, bool armour) { int by = 1 - on.Rules.Side; if (armour) return; hits[by] = Math.Max(1, on.Rules.Combo); taken[by] = on.Rules.ComboDamage; comboLeft[by] = 1.6f; flash[on.Rules.Side] = 1; }
    public void Tick(float dt, float real)
    {
        clock += real; for (int i = 0; i < 2; i++) { var d = i == 0 ? ring.A.Rules : ring.B.Rules; float h = d.Health / 100; bool held = d.Now is Act.Hurt or Act.Flying or Act.Held; if (h > lag[i]) lag[i] = Mathf.MoveToward(lag[i], h, real * 2); else if (!held) lag[i] = Mathf.MoveToward(lag[i], h, real * .5f); shown[i] = Mathf.Lerp(shown[i], d.Meter, 1 - MathF.Exp(-real * 9)); flash[i] = Math.Max(0, flash[i] - real * 6); var on = i == 0 ? ring.B.Rules : ring.A.Rules; if (on.Now is not (Act.Hurt or Act.Flying or Act.Held)) comboLeft[i] -= real; word[i].Left -= real; great[i].Age += real; }
        for (int i = said.Count - 1; i >= 0; i--) { var s = said[i]; if (s.Wait > 0) s.Wait -= real; else s.Age += real; if (s.Age > s.Long) said.RemoveAt(i); else said[i] = s; } QueueRedraw();
    }
    void Write(Vector2 at, string t, float size, Color c, int align = 0, float edge = .22f) { int s = Math.Max(8, (int)(size * k)); if (align != 0) { float w = F.GetStringSize(t, HorizontalAlignment.Left, -1, s).X; at.X -= align == 1 ? w / 2 : w; } DrawStringOutline(F, at, t, HorizontalAlignment.Left, -1, s, Math.Max(2, (int)(s * edge)), new(0, 0, 0, c.A * .85f)); DrawString(F, at, t, HorizontalAlignment.Left, -1, s, c); }
    /// <summary>A slanted bar. It empties away from the middle of the screen.</summary>
    void Bar(float x, float y, float w, float h, float from, float to, Color c, bool left, float lean = .5f) { from = Math.Clamp(from, 0, 1); to = Math.Clamp(to, 0, 1); if (to - from < .001f) return; float s = h * lean; float X(float q) => left ? x + w * (1 - q) : x + w * q; float a = X(to), b = X(from); if (a > b) (a, b) = (b, a); float o = left ? s : -s; DrawColoredPolygon([new(a + (left ? 0 : 0), y), new(b, y), new(b + o, y + h), new(a + o, y + h)], c); }
    public override void _Draw()
    {
        var size = Size; k = size.Y / 900f; float mid = size.X / 2; if (ring.Bout.Phase == Phase.Over) return; bool intro = ring.Bout.Phase == Phase.Intro && ring.Bout.Round == 1 && ring.Bout.Clock < 2.1f && ring.Bout.IntroTime > 3; if (intro) { var f = ring.Bout.Clock < 1.05f ? ring.A : ring.B; float a = Math.Clamp((ring.Bout.Clock % 1.05f) * 8, 0, 1); bool l = f == ring.A; Write(new(l ? 90 * k : size.X - 90 * k, size.Y * .80f), f.Class, 74, gold with { A = a }, l ? 0 : 2, .16f); Write(new(l ? 94 * k : size.X - 94 * k, size.Y * .80f + 38 * k), f.Life.Race, 26, pale with { A = a }, l ? 0 : 2); return; }
        for (int i = 0; i < 2; i++) Side(i, i == 0 ? ring.A : ring.B, size, mid);
        // The time that is left, and which round it is.
        float left = ring.Bout.Left; Write(new(mid, 74 * k), $"{Math.Ceiling(left):0}", 50, left < 10 ? low.Lerp(Colors.White, .5f + .5f * MathF.Sin(clock * 9)) : pale, 1, .16f);
        foreach (var s in said) { if (s.Wait > 0) continue; float into = Math.Clamp(s.Age / .13f, 0, 1), outOf = Math.Clamp((s.Long - s.Age) / .22f, 0, 1), big = Mathf.Lerp(2.1f, 1, 1 - (1 - into) * (1 - into)) + (1 - outOf) * .25f; Write(new(mid, size.Y * .44f + 40 * k * (big - 1)), s.Text, 104 * big, gold with { A = into * outOf }, 1, .12f); }
        if (ring.Paused) Write(new(mid, size.Y * .5f), "", 60, pale, 1);
    }
    void Side(int i, Fighter f, Vector2 size, float mid)
    {
        var d = f.Rules; bool l = i == 0; float w = size.X * .385f, h = 27 * k, gap = 58 * k, x = l ? mid - gap - w : mid + gap, y = 42 * k, share = d.Health / 100; float E(float at) => l ? x + at : x + w - at; int al = l ? 0 : 2;
        Bar(x - 3 * k, y - 3 * k, w + 6 * k, h + 6 * k, 0, 1, new(0, 0, 0, .74f), l); Bar(x, y, w, h, 0, 1, new(.20f, .05f, .05f, .9f), l); Bar(x, y, w, h, share, lag[i], new(1, .93f, .80f, .9f), l); var c = share > .3f ? life : low.Lerp(life, .3f + .3f * MathF.Sin(clock * 8)); Bar(x, y, w, h, 0, share, c.Lerp(Colors.White, flash[i] * .6f), l); Bar(x + (l ? 0 : 0), y, w, h * .38f, 0, share, new(1, 1, 1, .20f), l);
        Bar(x + (l ? h * .5f : -h * .5f), y + h + 5 * k, w * .62f + 0, 5 * k, 0, 1, new(0, 0, 0, 0), l); float gy = y + h + 6 * k; var gc = d.Guard < 35 ? new Color(1, .35f, .25f) : new Color(.62f, .80f, 1); { float gw = w * .55f, gx = l ? x + w - gw : x; Bar(gx + (l ? h * .5f : -h * .5f), gy, gw, 6 * k, 0, 1, new(0, 0, 0, .6f), l); Bar(gx + (l ? h * .5f : -h * .5f), gy, gw, 6 * k, 0, d.Guard / 100, gc with { A = .95f }, l); }
        Write(new(E(2 * k) + (l ? 14 : -14) * k, y + h + 27 * k), f.Class, 24, Tone(f.Class), al); for (int n = 0; n < Feel.Wins; n++) { var at = new Vector2(l ? mid - gap - (16 + 28 * n) * k + h * .5f : mid + gap + (16 + 28 * n) * k - h * .5f, y + h + 27 * k); DrawCircle(at, 9.5f * k, new(0, 0, 0, .75f)); DrawCircle(at, 7 * k, d.Won > n ? gold : new(.26f, .22f, .20f, .9f)); if (d.Won > n) DrawCircle(at - new Vector2(2, 2) * k, 2.6f * k, new(1, 1, 1, .7f)); }
        // The meter: three sections, one for each great move.
        float mw = size.X * .27f, mh = 15 * k, mx = l ? 46 * k : size.X - 46 * k - mw, my = size.Y - 58 * k, one = (mw - 12 * k) / 3; for (int n = 0; n < 3; n++) { float sx = l ? mx + n * (one + 6 * k) : mx + mw - one - n * (one + 6 * k), part = Math.Clamp((shown[i] - 100 * n) / 100, 0, 1); bool full = part > .995f; var tone = n == 0 ? new Color(.34f, .72f, 1) : n == 1 ? new Color(.74f, .46f, 1) : new Color(1, .58f, .20f); Bar(sx - 2 * k, my - 2 * k, one + 4 * k, mh + 4 * k, 0, 1, new(0, 0, 0, .7f), !l, .4f); Bar(sx, my, one, mh, 0, part, full ? tone.Lerp(Colors.White, .18f + .18f * MathF.Sin(clock * 6 + n)) : tone with { A = .62f }, !l, .4f); if (full) Bar(sx, my, one, mh * .4f, 0, 1, new(1, 1, 1, .28f), !l, .4f); }
        int level = (int)(d.Meter / 100 + .001f); Write(new(l ? mx + mw + 16 * k : mx - 16 * k, my + 17 * k), $"{level}", 34, level == 3 ? gold : pale, al, .18f); for (int n = 0; n < Feel.Dodges; n++) { var at = new Vector2(l ? mx + (8 + 20 * n) * k : mx + mw - (8 + 20 * n) * k, my - 16 * k); float part = Math.Clamp(d.Dodges - n, 0, 1); DrawCircle(at, 7 * k, new(0, 0, 0, .7f)); DrawCircle(at, 5 * k * part, part >= 1 ? new Color(.66f, 1, .72f) : new Color(.4f, .55f, .44f)); }
        if (ring.Hands[i] is { } hand) for (int n = 0; n < 3; n++) { var s = d.Supers[n]; bool can = d.Meter >= s.Cost; float ty = my - (36 + 21 * (2 - n)) * k; Write(new(l ? mx + 2 * k : mx + mw - 2 * k, ty), l ? $"{hand.Key(n)}  {s.Name}" : $"{s.Name}  {hand.Key(n)}", 16, can ? gold : pale with { A = .42f }, al); }
        // A string of blows, counted on the side of whoever deals it.
        if (hits[i] > 1 && comboLeft[i] > 0) { float a = Math.Clamp(comboLeft[i] * 3, 0, 1), cy = size.Y * .30f, cx = l ? 58 * k : size.X - 58 * k, pop = 1 + .25f * Math.Clamp(comboLeft[i] - 1.5f, 0, .1f) * 10; Write(new(cx, cy), $"{hits[i]}", 66 * pop, gold with { A = a }, al, .14f); int s = (int)(66 * pop * k); float wide = F.GetStringSize($"{hits[i]}", HorizontalAlignment.Left, -1, s).X + 12 * k; Write(new(l ? cx + wide : cx - wide, cy), "hits", 26, pale with { A = a }, al); Write(new(cx, cy + 30 * k), $"{taken[i]:0} percent", 20, pale with { A = a * .85f }, al); }
        if (word[i].Left > 0) Write(new(l ? 58 * k : size.X - 58 * k, size.Y * .41f), word[i].Text, 27, new(.80f, .93f, 1, Math.Clamp(word[i].Left * 4, 0, 1)), al);
        if (great[i].What is { } g && great[i].Age < 1.7f) { float t = great[i].Age, a = Math.Clamp(t * 9, 0, 1) * Math.Clamp((1.7f - t) * 4, 0, 1), slide = (1 - Math.Clamp(t * 7, 0, 1)) * 160 * k; float gyy = size.Y * .745f; Write(new(l ? 60 * k - slide : size.X - 60 * k + slide, gyy), g.Name, 46, gold with { A = a }, al, .16f); }
    }
}
