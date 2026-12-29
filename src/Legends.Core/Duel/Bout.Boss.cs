using System.Numerics;
using Legends.Core;
namespace Legends.Duel;

/// <summary>A piece of dangerous floor in a fight. It is drawn and struck by the same rule, so what one sees is what hurts.</summary>
public sealed class Blaze
{
    public int Id; public required Duelist By; public required Attack What; public required Patch Patch; public Vector2 At; public float Yaw, Clock, Sore; public bool Laid, Struck, Passed;
    /// <summary>Only shows where a blow will go. The blow itself is an ordinary one.</summary>
    public bool Harmless;
    /// <summary>Seconds since it has struck, below nought while it warns.</summary>
    public float Since => Clock - Patch.Warn;
    /// <summary>A place in the arena as the patch sees it: from its middle, with z where the boss looked.</summary>
    public Vector2 Here(Vector2 p) { var d = p - At; float c = MathF.Cos(Yaw), s = MathF.Sin(Yaw); return new(d.X * c - d.Y * s, d.X * s + d.Y * c); }
    /// <summary>Whether a place is or will be struck within so many seconds.</summary>
    public bool Bad(Vector2 p, float soon)
    {
        if (Harmless && Patch.Lasts <= 0 && Since > 0 || Passed || Patch.Pull != 0) return false; if (Since + soon < 0) return false; var q = Here(p); bool runs = Patch.Figure == Figure.Wave;
        for (float s = 0; s <= soon; s += .1f) { float t = Since + s; if (t < 0 && runs || t > Patch.Life + .02f) continue; if (Patch.Depth(q, MathF.Max(0, t)) < .55f) return true; } return false;
    }
}

public sealed partial class Bout
{
    public readonly List<Blaze> Floors = []; readonly Random fate = new(11);
    /// <summary>What a hero gets back when a boss goes into its next part.</summary>
    public float Relief = 24;
    /// <summary>A boss and its challenger begin where the boss wants it.</summary>
    void Settle(Boss boss)
    {
        B.Pos = Stage.Post ?? (boss.Fixed ? new(0, 12) : new(0, 6)); A.Pos = Stage.Door ?? new(0, -7); var d = A.Pos - B.Pos; B.Yaw = MathF.Atan2(d.X, d.Y); A.Yaw = B.Yaw + MathF.PI; if (!boss.Fixed) B.Pos = Stage.Keep(B.Pos, B.Girth); A.Pos = Stage.Keep(A.Pos, .5f);
    }
    /// <summary>Whether one can strike at the other from here. Over lava there is nothing in the way.</summary>
    bool Eyes(Duelist by, Duelist v) => by.Boss is { Fixed: true } || v.Boss is { Fixed: true } || Stage.Sees(by.Pos, v.Pos);
    internal void Lay(Duelist by, Attack a, Patch[] ground, bool harmless)
    {
        var v = by.Foe; foreach (var p in ground)
        {
            var b = new Blaze { Id = ++ids, By = by, What = a, Patch = p, At = p.OnHero ? v.Pos : by.Pos, Yaw = by.Yaw, Clock = -p.After, Harmless = harmless };
            // Dry places and holes are chosen from where the hero stands, and never where a wall is.
            if (p.Figure == Figure.Haven || p.Gap > 0) { float c = MathF.Cos(b.Yaw), s = MathF.Sin(b.Yaw); b.Patch = p.Filled(fate, b.Here(v.Pos), q => Stage.Room(b.At + new Vector2(q.X * c + q.Y * s, -q.X * s + q.Y * c), out _) > p.Hole * .5f); } Floors.Add(b);
        }
    }
    void Burn(float dt)
    {
        foreach (var f in Floors.ToArray())
        {
            f.Clock += dt; if (f.Clock < 0) continue; var p = f.Patch; var v = f.By.Foe; if (p.Pull != 0 && f.Since < .1f && v.Now is Act.Free or Act.Attack or Act.Guarded) { var to = f.By.Pos - v.Pos; float far = to.Length(); if (far > f.By.Girth + 1.4f && far < p.Hole) v.Pos = Stage.Go(v.Pos, v.Pos + to / far * p.Pull * MathF.Min(1, f.Clock * 2) * dt); } if (!f.Laid) { f.Laid = true; if (p.OnHero && p.After > 0) f.At = Stage.Keep(v.Pos + v.Moving * .15f); else if (!p.OnHero) f.At = f.By.Pos; Tell(What.Lays, f.By, f.What, at: f.At, id: f.Id); } if (p.Follows) f.At = f.By.Pos; float t = f.Since; if (t < 0) continue;
            bool first = !f.Struck, runs = p.Figure == Figure.Wave; if (first) { f.Struck = true; Tell(What.Burns, f.By, f.What, at: f.At, id: f.Id); } f.Sore -= dt;
            if (!f.Harmless && p.Pull == 0 && !f.Passed && f.Sore <= 0 && (first || t <= p.Life) && v.High < (p.High ? 3 : .45f) && p.Covers(f.Here(v.Pos), t))
            {
                bool full = first || runs; var way = v.Pos - f.At; f.Sore = .5f; if (runs) f.Passed = true; var a = f.What; float hard = full ? 1 : .28f;
                Meet(f.By, v, new Harm(a.Damage * f.By.Kit.Might * hard, full ? a.Stun : .12f, full ? a.Push : 0, full ? a.Up : 0, full ? a.Away : 0, 0, 0, 99, full, a.Spell, Floor: true), a, way);
            }
            if (t > p.Life) { Floors.Remove(f); Tell(What.Cools, f.By, f.What, at: f.At, id: f.Id); }
        }
    }
    /// <summary>
    /// A boss is struck. It never reels from an ordinary blow, so there is always something to watch for. But everything shakes it, a parry most of all, and once it has had enough it stands there open, takes half as much again, and what it was about to do is lost.
    /// </summary>
    bool Batter(Duelist by, Duelist v, in Harm h, Attack? a, Vector2 way)
    {
        bool open = v.Now == Act.Dazed; float dealt = h.Damage * by.Force * by.Kit.Siege * (open ? 1.5f : 1) / v.Kit.Tough; if (dealt <= 0) { by.Touched = true; return true; } v.Combo++; Hurt(by, v, dealt, h, a); by.Touched = true; by.Met++; by.Stop = h.Shot || h.Super ? 0 : h.Heavy ? .06f : .03f; v.Struck_(); Tell(What.Hits, v, a, dealt, h.Spell ?? "", heavy: h.Heavy);
        if (v.Beaten) { v.Collapse(); Beat(by, v); return true; } int part = v.Health < 100 / 3f ? 2 : v.Health < 200 / 3f ? 1 : 0; if (part > v.Part) { v.Part = part; by.Health = MathF.Min(100, by.Health + Relief); by.Meter = MathF.Min(Feel.Meter, by.Meter + 60); Floors.RemoveAll(f => f.By == v && !f.Struck); v.Roar(); Tell(What.Rages, v, amount: part); return true; }
        if (!open) Shaken(v, (h.Super ? 20 + h.Crush * .15f : h.Crush * .30f) * MathF.Sqrt(by.Kit.Siege)); return true;
    }
    /// <summary>Takes something out of a boss's footing.</summary>
    internal void Shaken(Duelist v, float by) { if (v.Now is Act.Dazed or Act.Down or Act.Out) return; v.Guard -= by; if (v.Guard > 0) return; v.Guard = 100; Floors.RemoveAll(f => f.By == v && !f.Struck); v.Daze(2.8f); Tell(What.Cracks, v); }
}
