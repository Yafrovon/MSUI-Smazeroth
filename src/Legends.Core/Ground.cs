using System.Numerics;
namespace Legends.Core;

/// <summary>The shapes that the floor can take in a boss fight. Every one asks for a different answer: step aside, go in, go out, walk along, jump, change the tile, find the dry place.</summary>
public enum Figure { Disc, /* safe close in */ Ring, Lane, Fan, /* arms that turn */ Spokes, /* a ring that runs outward */ Wave, /* every second tile */ Tiles, /* everywhere but in a few places */ Haven }

/// <summary>
/// One piece of dangerous floor. It is drawn and struck by the same rule, so what one sees is what hurts. Lengths are yards, angles radians, z is where the boss looks.
/// First it warns for `Warn` seconds, then it strikes, and then it stays for `Lasts` seconds. `After` is how much later than the first piece it begins.
/// </summary>
public sealed record Patch(Figure Figure, float Reach)
{
    /// <summary>`Wide`: of a lane, an arm, a wave or a tile, and the whole angle of a fan. `Inner`: where a ring begins or a wave starts. `Turn`: where it points. `Spin`: how fast arms turn once they burn. `Gap`: how wide the hole in a wave is, `GapAt` where.</summary>
    public float Wide = 2, Inner, Turn, Spin, Speed = 8, After, Warn = 1.3f, Lasts, Gap, GapAt, Hole = 2.8f; public int Arms = 3, Odd; /// <summary>It lies where the hero stands and not where the boss does. A high wave cannot be jumped.</summary>
    public bool OnHero, High, /* it goes where the boss goes */ Follows; /// <summary>How fast it draws everybody on it towards its middle, from the first warning on. Below nought it pushes them away.</summary>
    public float Pull; public Vector2 Off; public Vector2[] Holes = [];
    /// <summary>How long it is dangerous after it has struck.</summary>
    public float Life => Figure == Figure.Wave ? (Reach - Inner) / Speed : Lasts; public float Front(float t) => Inner + Speed * Math.Max(0, t);
    static float Round(float a) { a %= MathF.Tau; return a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a; }
    /// <summary>How far a place is from being struck, `t` seconds after the strike: below nought is inside.</summary>
    public float Depth(Vector2 p, float t = 0)
    {
        p -= Off; float r = p.Length(), a = MathF.Atan2(p.X, p.Y) - Turn;
        switch (Figure)
        {
            case Figure.Ring: return Math.Max(r - Reach, Inner - r);
            case Figure.Lane: { float x = p.X * MathF.Cos(Turn) - p.Y * MathF.Sin(Turn), z = p.X * MathF.Sin(Turn) + p.Y * MathF.Cos(Turn); return Math.Max(Math.Abs(x) - Wide / 2, Math.Max(-z, z - Reach)); }
            case Figure.Fan: return Math.Max(r - Reach, (Math.Abs(Round(a)) - Wide / 2) * r);
            case Figure.Spokes: { float k = MathF.Tau / Arms, b = a - Spin * Math.Max(0, t); b -= MathF.Round(b / k) * k; return Math.Max(Math.Max(r - Reach, Inner - r), MathF.Cos(b) > 0 ? Math.Abs(MathF.Sin(b)) * r - Wide / 2 : r); }
            case Figure.Wave: { float d = Math.Abs(r - Front(t)) - Wide / 2; return Gap > 0 ? Math.Max(d, (Gap / 2 - Math.Abs(Round(a - GapAt))) * r) : d; }
            case Figure.Tiles: { var q = p / Wide; var f = new Vector2(q.X - MathF.Floor(q.X) - .5f, q.Y - MathF.Floor(q.Y) - .5f); float box = (Math.Max(Math.Abs(f.X), Math.Abs(f.Y)) - .5f) * Wide; bool mine = (((int)MathF.Floor(q.X) + (int)MathF.Floor(q.Y)) & 1) == Odd; return Math.Max(r - Reach, mine ? box : -box); }
            case Figure.Haven: { float d = r - Reach; foreach (var h in Holes) d = Math.Max(d, Hole - (p - h).Length()); return d; }
            default: return r - Reach;
        }
    }
    public bool Covers(Vector2 p, float t = 0) => Depth(p, t) < 0;
    /// <summary>Fits it to where the hero stands as it begins. The hole in a high wall is counted from there. And it chooses the dry places: one of them can always be reached from where the hero stands now, the others lie further away.</summary>
    public Patch Filled(Random dice, Vector2 hero, Func<Vector2, bool>? fits = null)
    {
        if (Gap > 0) return this with { GapAt = GapAt + MathF.Atan2(hero.X - Off.X, hero.Y - Off.Y) - Turn }; if (Figure != Figure.Haven || Holes.Length > 0) return this; var l = new List<Vector2>(); hero -= Off; if (hero.Length() > Reach - Hole - 1) hero *= (Reach - Hole - 1) / hero.Length();
        for (int i = 0, tries = 0; i < Arms && tries < 200; tries++) { float a = dice.NextSingle() * MathF.Tau, far = i == 0 ? 4.5f + 2.5f * dice.NextSingle() : 7 + 8 * dice.NextSingle(); var p = hero + new Vector2(MathF.Sin(a), MathF.Cos(a)) * far; if (p.Length() > Reach - Hole * .8f || p.Length() < Hole + 1.5f || l.Any(o => (o - p).Length() < Hole * 2.4f) || fits?.Invoke(p + Off) == false) continue; l.Add(p); i++; } return this with { Holes = [.. l] };
    }
}

/// <summary>What the floor does in the fights with bosses. The names and schools are WoW's, the figures are ours.</summary>
public static class Grounds
{
    const float Deg = MathF.PI / 180;
    /// <summary>Gargolmar's foot comes down: jump over it, or roll through.</summary>
    public static Patch[] Shock(int waves, float reach = 18) => [.. Enumerable.Range(0, waves).Select(i => new Patch(Figure.Wave, reach) { Inner = 1.5f, Speed = 8.5f, Wide = 1.7f, Warn = .45f, After = i * .85f })];
    /// <summary>The ground splits in three directions and glows for a while. Between the cracks it is safe.</summary>
    public static Patch[] Split(int cracks = 3, float apart = 34) => [.. Enumerable.Range(0, cracks).Select(i => new Patch(Figure.Lane, 21) { Wide = 3.2f, Turn = (i - (cracks - 1) / 2f) * apart * Deg, Warn = 1.15f, After = Math.Abs(i - (cracks - 1) / 2f) * .16f, Lasts = 3 })];
    /// <summary>Omor's wheel: arms of shadow that turn. Walk with them. Close to him it is only a few steps round, but the arms are thick there.</summary>
    public static Patch[] Wheel(int arms, float spin, float lasts) => [new Patch(Figure.Spokes, 18) { Follows = true, Arms = arms, Wide = 2.3f, Turn = MathF.PI / arms, Spin = spin, Warn = 1.6f, Lasts = lasts }];
    /// <summary>One blow after the other under the hero's feet. Whoever keeps running is always just out of it, whoever stands gets all of them.</summary>
    public static Patch[] Heels(int blows, float r = 3.4f, float every = .5f, float lasts = 0) => [.. Enumerable.Range(0, blows).Select(i => new Patch(Figure.Disc, r) { OnHero = true, After = i * every, Warn = .95f, Lasts = lasts })];
    /// <summary>Nazan: first the far ground burns, then the near.</summary>
    public static Patch[] InAndOut(bool nearFirst = false) => nearFirst ? [new Patch(Figure.Disc, 8) { Warn = 1.5f, Lasts = .9f }, new Patch(Figure.Ring, 19) { Inner = 7, After = 2, Warn = 1.5f, Lasts = 1.2f }] : [new Patch(Figure.Ring, 19) { Inner = 6.5f, Warn = 1.7f, Lasts = 1.1f }, new Patch(Figure.Disc, 8) { After = 2.1f, Warn = 1.5f, Lasts = 1.4f }];
    /// <summary>The Maker's floor: every second plate, then the others.</summary>
    public static Patch[] Plates(int turns = 2) => [.. Enumerable.Range(0, turns).Select(i => new Patch(Figure.Tiles, 17) { Wide = 4.4f, Odd = i % 2, After = i * 2.2f, Warn = 1.6f, Lasts = 1.1f })];
    /// <summary>Broggok: the slime rises everywhere but on a few dry places.</summary>
    public static Patch[] Tide(int dry) => [new Patch(Figure.Haven, 22) { Arms = dry, Hole = 3, Warn = 2.3f, Lasts = 2.6f }];
    /// <summary>Keli'dan: walls of fire run outward, too high to jump. Each has one hole, the first not far from the hero, the next always a good way on.</summary>
    public static Patch[] Walls(int walls, float turn = 105) => [.. Enumerable.Range(0, walls).Select(i => new Patch(Figure.Wave, 20) { Inner = 2.5f, Speed = 6.2f, Wide = 1.5f, High = true, Gap = 76 * Deg, GapAt = Math.Sign(turn) * (i * Math.Abs(turn) + 55) * Deg, Warn = 1.15f, After = i * 2.3f })];
    // ───── more of them, for the campaign ─────
    static Vector2 At(float degrees, float far) => new(MathF.Sin(degrees * Deg) * far, MathF.Cos(degrees * Deg) * far);
    /// <summary>Many small ones around the boss, one after the other, spread as evenly as the seeds of a sunflower.</summary>
    public static Patch[] Hail(int many, float r = 2.6f, float far = 17, float every = .14f, float lasts = 0) => [.. Enumerable.Range(0, many).Select(i => new Patch(Figure.Disc, r) { Off = At(i * 137.5f + 20, 3.5f + (far - 3.5f) * MathF.Sqrt((i * 7 % many + .5f) / many)), After = i * every, Warn = 1.15f, Lasts = lasts })];
    /// <summary>A ring closes around the hero: one stays inside. Then the middle goes up as well, and one has to be out again.</summary>
    public static Patch[] Cage(float inner = 3, float reach = 11, float then = 1.25f) => [new Patch(Figure.Ring, reach) { OnHero = true, Inner = inner, Warn = 1.25f, Lasts = .35f }, new Patch(Figure.Disc, inner + 1.4f) { OnHero = true, After = .01f, Warn = 1.25f + then }];
    /// <summary>A breath that wanders from one side to the other. Behind it there is room again.</summary>
    public static Patch[] Sweep(int parts = 5, float all = 200, float reach = 16, float every = .34f, bool back = false) => [.. Enumerable.Range(0, parts).Select(i => new Patch(Figure.Fan, reach) { Wide = all / parts * 1.12f * Deg, Turn = (back ? -1 : 1) * (-all / 2 + all / parts * (i + .5f)) * Deg, After = i * every, Warn = 1.0f, Lasts = .5f })];
    /// <summary>First one half of the room, then the other.</summary>
    public static Patch[] Halves(int turns = 2, float reach = 24, float every = 2.0f) => [.. Enumerable.Range(0, turns).Select(i => new Patch(Figure.Fan, reach) { Wide = 180 * Deg, Turn = (i % 2 == 0 ? 90 : -90) * Deg, After = i * every, Warn = 1.5f, Lasts = .8f })];
    /// <summary>Lanes beside each other, every second one first.</summary>
    public static Patch[] Rows(int rows = 5, float wide = 4, float reach = 44, float every = 0, bool other = false) => [.. Enumerable.Range(0, rows).Select(i => new Patch(Figure.Lane, reach) { Wide = wide, Off = new((i - (rows - 1) / 2f) * wide * 2 + (other ? wide : 0), -reach / 2), After = i * every, Warn = 1.35f, Lasts = .7f })];
    /// <summary>Steps outward: the middle, a ring around it, one around that. Or the other way.</summary>
    public static Patch[] Steps(int steps = 3, float each = 5.5f, float every = .95f, bool inward = false) => [.. Enumerable.Range(0, steps).Select(i => (inward ? steps - 1 - i : i) is var k && k == 0 ? new Patch(Figure.Disc, each) { After = i * every, Warn = 1.2f, Lasts = .45f } : new Patch(Figure.Ring, each * (k + 1)) { Inner = each * k, After = i * every, Warn = 1.2f, Lasts = .45f })];
    /// <summary>Beams that stand still like a star, and then once more between them.</summary>
    public static Patch[] Star(int arms = 6, float reach = 22, int turns = 2) => [.. Enumerable.Range(0, turns).Select(i => new Patch(Figure.Spokes, reach) { Arms = arms, Wide = 2.6f, Turn = i * MathF.PI / arms, After = i * 1.5f, Warn = 1.3f, Lasts = .6f })];
    /// <summary>A beam or two that go around for a long time. One walks along with them.</summary>
    public static Patch[] Beam(int arms, float spin, float lasts, float reach = 40, float wide = 3) => [new Patch(Figure.Spokes, reach) { Arms = arms, Wide = wide, Spin = spin * Deg, Turn = 180f / arms * Deg, Warn = 1.7f, Lasts = lasts }];
    /// <summary>It draws everybody to its middle, and then the middle goes off.</summary>
    public static Patch[] Maw(float reach = 17, float pull = 3.4f, float r = 6.5f) => [new Patch(Figure.Disc, r) { Warn = 2.4f, Lasts = .5f }, new Patch(Figure.Disc, .1f) { Pull = pull, Hole = reach, Warn = 2.3f }];
    /// <summary>A trail under the hero's feet that goes on burning: one must not come back to where one has been.</summary>
    public static Patch[] Trail(int blows, float r = 2.6f, float every = .42f, float lasts = 4) => Heels(blows, r, every, lasts);
    /// <summary>A line of fire from above along which a dragon flies.</summary>
    public static Patch Strafe => new(Figure.Lane, 44) { Wide = 5, Warn = 1.35f, Lasts = 3.6f };
}
