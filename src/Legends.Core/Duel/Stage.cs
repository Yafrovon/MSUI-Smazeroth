using System.Numerics;
namespace Legends.Duel;

/// <summary>
/// Where a fight takes place: the whole floor of an arena, up to its own walls, with the pillars that stand on it. Yards from the middle, as measured in the client's arena, half a yard in front of the stone, so that a body fits.
/// </summary>
public sealed class Stage
{
    const float Skin = .55f; public readonly Vector2[] Outline; public readonly (Vector2 At, float Radius)[] Pillars; readonly float clear; /// <summary>Where a boss stands at first, and where its challenger comes in. A boss that never moves may stand beyond the edge.</summary>
    public Vector2? Post, Door;
    public Stage(Vector2[] outline, (Vector2, float)[] pillars) { Outline = outline; Pillars = pillars; clear = 0; clear = Room(default, out _); }

    /// <summary>Nagrand Arena: four round pillars, the towers that stand in the wall, and the two gates, which close behind the fighters.</summary>
    public static readonly Stage Nagrand = new([.. Pairs(
        -27.8f, -50.8f, -22.8f, -49.8f, -19.8f, -46.2f, -8.8f, -49.2f, -8.2f, -46.8f, 1.8f, -41.2f, 12.8f, -44.2f, 13.8f, -46.2f, 15.2f, -46.8f, 29.8f, -39.2f, 34.8f, -33.8f, 34.2f, -32.2f, 36.2f, -29.2f, 44.8f, -14.8f, 44.8f, -12.8f,
        45.8f, -10.8f, 47.2f, -10.8f, 48.8f, -5.2f, 47.2f, 12.2f, 46.8f, 13.8f, 43.2f, 13.8f, 40.8f, 16.8f, 39.8f, 16.8f, 37.2f, 19.8f, 35.2f, 20.8f, 34.2f, 32.8f, 35.8f, 33.8f, 35.8f, 34.8f, 29.2f, 40.8f, 27.8f, 41.2f, 28.8f, 44.8f, 28.2f, 48.8f, 25.2f, 52.2f, 18.8f, 52.2f, 16.2f, 50.2f,
        15.8f, 48.8f, 4.2f, 51.2f, 2.8f, 48.2f, -1.2f, 46.8f, -6.2f, 43.2f, -17.2f, 46.2f, -18.8f, 48.8f, -19.8f, 48.8f, -34.8f, 41.2f, -39.8f, 35.8f, -39.2f, 33.8f, -40.8f, 31.8f, -42.2f, 31.8f, -49.2f, 16.8f,
        -50.2f, 13.2f, -51.8f, 13.2f, -53.2f, 8.2f, -51.8f, -11.2f, -47.8f, -11.8f, -44.8f, -15.2f, -43.8f, -15.2f, -41.2f, -18.2f, -40.2f, -18.2f, -39.2f, -24.8f, -39.2f, -31.2f, -40.2f, -31.8f, -40.2f, -32.8f, -33.8f, -38.8f, -32.2f, -39.2f, -33.2f, -42.2f, -32.8f, -46.8f, -30.2f, -49.8f)],
        [(new(13.9f, -25.5f), 5.8f), (new(-33.7f, -.8f), 5.75f), (new(28.9f, 1.7f), 5.8f), (new(-18.0f, 27.8f), 5.8f)]);
    static IEnumerable<Vector2> Pairs(params float[] v) { for (int i = 0; i < v.Length; i += 2) yield return new(v[i], v[i + 1]); }
    static readonly Dictionary<string, Stage> known = new() { ["nagrand"] = Nagrand };
    /// <summary>Where the boss of a room stands and where one comes in.</summary>
    static readonly Dictionary<string, (Vector2 Post, Vector2 Door)> posts = new() { ["monastery"] = (new(0, 9), new(0, -5)), ["stratholme"] = (new(22, 3), new(6, 3)), ["spire"] = (new(0, 8), new(0, 24)), ["moltencore"] = (new(1, 4), new(-4, -15)) };
    public static Stage Of(string realm) { lock (known) { if (known.TryGetValue(realm, out var s)) return s; if (!Rooms.All.TryGetValue(realm, out var r)) return Nagrand; s = new([.. Pairs(r.Line)], [.. r.Pillars.Select(p => (new Vector2(p.X, p.Z), p.R + Skin * .5f))]); if (posts.TryGetValue(realm, out var at)) { s.Post = at.Post; s.Door = at.Door; } return known[realm] = s; } }

    /// <summary>How much room there is around a place, and the way from the nearest stone. Less than nothing inside of it.</summary>
    public float Room(Vector2 p, out Vector2 inward)
    {
        float from = p.Length(); if (clear > 0 && from < clear - 6) { inward = from < .01f ? Vector2.UnitY : -p / from; return clear - from; }
        float best = 1e9f; Vector2 near = default; bool inside = false; for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++)
        {
            Vector2 a = Outline[j], b = Outline[i], ab = b - a; float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1); var q = a + ab * t; float d = Vector2.DistanceSquared(p, q); if (d < best) { best = d; near = q; }
            if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
        }
        best = MathF.Sqrt(best); inward = best < .0001f ? (from < .01f ? Vector2.UnitY : -p / from) : inside ? (p - near) / best : (near - p) / best; if (!inside) best = -best;
        foreach (var (at, r) in Pillars) { var off = p - at; float d = off.Length(); if (d - r < best) { best = d - r; inward = d < .01f ? -Vector2.Normalize(at) : off / d; } } return best;
    }
    /// <summary>The nearest place where somebody can stand.</summary>
    public Vector2 Keep(Vector2 p, float room = 0) { for (int i = 0; i < 5; i++) { float r = Room(p, out var way); if (r >= room) break; p += way * (room - r + .002f); } return p; }
    /// <summary>Whether nothing stands between two places. `wide` is how much room what passes needs besides the line itself.</summary>
    public bool Sees(Vector2 a, Vector2 b, float wide = 0) => Reach(a, b, wide) >= 1;
    /// <summary>How far one comes from one place towards another before there is stone, from 0 to 1.</summary>
    public float Reach(Vector2 a, Vector2 b, float wide = 0)
    {
        var d = b - a; float best = 1, dd = d.LengthSquared(); if (dd < .0001f) return 1; if (a.Length() < clear - 3 && b.Length() < clear - 3) return 1;
        foreach (var (at, full) in Pillars) { float r = full - Skin + wide; var o = a - at; float h = Vector2.Dot(o, d), c = o.LengthSquared() - r * r; if (c <= 0) { if (h < 0) return 0; continue; } float q = h * h - dd * c; if (q <= 0) continue; float t = (-h - MathF.Sqrt(q)) / dd; if (t >= 0 && t < best) best = t; }
        for (int i = 0, j = Outline.Length - 1; i < Outline.Length; j = i++) { var p = Outline[j]; var e = Outline[i] - p; float x = d.X * e.Y - d.Y * e.X; if (MathF.Abs(x) < 1e-6f) continue; var w = p - a; float t = (w.X * e.Y - w.Y * e.X) / x, u = (w.X * d.Y - w.Y * d.X) / x; if (u is >= 0 and <= 1 && t >= 0 && t < best && x * Turn > 0) best = t; }
        return best;
    }
    /// <summary>From one place to another, as far as the stone lets a body.</summary>
    public Vector2 Go(Vector2 a, Vector2 b) { a = Keep(a, .012f); float t = Reach(a, b, Skin - .02f); return Keep(t >= 1 ? b : a + (b - a) * MathF.Max(0, t - .002f)); }
    /// <summary>Which way round the outline runs: only who goes out through it is stopped, not who stands on it and comes in.</summary>
    float Turn => turn ??= MathF.Sign(Enumerable.Range(0, Outline.Length).Sum(i => { var a = Outline[i]; var b = Outline[(i + 1) % Outline.Length]; return a.X * b.Y - a.Y * b.X; })); float? turn;
}
