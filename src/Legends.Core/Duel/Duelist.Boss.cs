using System.Numerics;
using Legends.Core;
namespace Legends.Duel;

/// <summary>What a fighter needs to be a boss, or to stand up to one.</summary>
public sealed partial class Duelist
{
    public readonly Boss? Boss; /// <summary>How wide the body is, from its middle.</summary>
    public float Girth = Feel.Body; /// <summary>What a hero's armour adds to every blow. Only in the campaign.</summary>
    public float Force = 1; /// <summary>Which part of its fight a boss is in: 0, 1 or 2.</summary>
    public int Part; /// <summary>How much slower or faster a boss gets its blows out.</summary>
    public float Haste = 1; bool stormed; float quiet;
    /// <summary>From one middle to the other when the two bodies touch.</summary>
    public float Touch => Girth + Foe.Girth; public float Gap => Apart - Touch;
    public Duelist(int side, Boss boss, float might = 1, float haste = 1) : this(side, Kit.For(boss, might * boss.Might), []) { Boss = boss; Girth = boss.Girth; Haste = haste; Takes = 1 / boss.Bars; }

    /// <summary>A boss begins one of its moves. Where a blow will go is written on the floor for as long as it winds up.</summary>
    public void Unleash(Attack a)
    {
        float k = 1 / (Haste * (1 + .07f * Part)); a = a with { Lead = a.Lead * k, Rest = a.Rest * k, Ground = a.Ground is null ? null : [.. a.Ground.Select(p => p with { Warn = p.Warn * k })] };
        var d = Foe.Pos - Pos; if (d.Length() > .05f && a.Way != Way.Round) { float turn = MathF.IEEERemainder(MathF.Atan2(d.X, d.Y) - Yaw, MathF.Tau); Yaw += Math.Clamp(turn, -.7f, .7f); } if (a.Way == Way.Floor && a.Ground is { Length: > 0 } g) /* It does not walk off while its own floor still winds up. */ a = a with { Rest = MathF.Max(a.Rest, g.Min(p => p.After + p.Warn) + .35f) }; Begin(Act.Attack, a.Long + (a.Count - 1) * a.Gap); Blow = a; struck = 0; stormed = false; Tried++; var u = Used.GetValueOrDefault(a.Name); Used[a.Name] = (u.Tried + 1, u.Met, u.Damage); Bout.Tell(What.Begins, this, a);
        const float rad = MathF.PI / 180; Patch? mark = a.Way switch
        {
            Way.Swing or Way.Cone when a.Lead > .42f => new(Figure.Fan, a.Reach + Foe.Girth) { Wide = (a.Arc + 6) * rad, Warn = a.Lead },
            Way.Round => new(Figure.Disc, a.Reach + Foe.Girth) { Warn = a.Lead, Follows = a.Walks, Lasts = (a.Count - 1) * a.Gap }, Way.Rush => new(Figure.Lane, a.Reach + Girth) { Wide = Girth * 2 + .6f, Warn = a.Lead }, Way.Leap => new(Figure.Disc, a.Reach + Foe.Girth) { OnHero = true, Warn = a.Lead }, _ => null
        }; if (a.Way == Way.Leap) { from = Pos; aim = Bout.Stage.Keep(Foe.Pos, Girth * .8f); } else if (a.Glide > 0) { from = Pos; aim = Bout.Stage.Keep(Bout.Stage.Go(Pos, Pos + Ahead * a.Glide), Girth); } if (mark is not null) Bout.Lay(this, a, [mark], true);
    }
    Vector2 from, aim;
    /// <summary>A boss in the air: on its way down upon the hero, or so high that nobody reaches it.</summary>
    void Soar(float dt)
    {
        var a = Now == Act.Attack ? Blow : null; float want = 0; if (a is { Way: Way.Leap } && !landed)
        {
            const float jump = .55f; float left = a.Lead - Clock; if (a.Blinks) { if (left < .12f) Pos = aim; } else if (left < jump) { float k = 1 - Math.Clamp(left / jump, 0, 1); Pos = Vector2.Lerp(from, aim, k); want = 4 * k * (1 - k) * MathF.Min(6, 1.5f + Vector2.Distance(from, aim) * .35f); High = want; return; }
        }
        else if (a is { Aloft: > 0 }) { /* Up at once, down again in the last second, when one may strike it. */ float end = Length - Clock; want = a.Aloft * Math.Clamp(Clock / .5f, 0, 1) * Math.Clamp(end / .8f, 0, 1); if (a.Glide > 0 && landed) { float k = Math.Clamp((Clock - a.Lead - (a.Ground is { Length: > 0 } g ? g.Min(p => p.Warn) : 0)) / 1.1f, 0, 1); Pos = Vector2.Lerp(from, aim, k * k * (3 - 2 * k)); } }
        High += (want - High) * (1 - MathF.Exp(-dt * 12)); if (High < .05f) High = 0;
    }
    /// <summary>A boss runs: it looks where it will go, and then it goes there, whoever has moved out of the way.</summary>
    Vector2 Storm(Attack a, float far)
    {
        if (Clock < a.Lead) return default; bool there = far < Touch + .5f && Vector2.Dot(Vector2.Normalize(Foe.Pos - Pos), Ahead) > -.1f; if (there && !stormed && Foe.High < a.High) { stormed = true; Bout.Land(this, a with { Arc = 300, Reach = Touch + 1.2f }); }
        if (Clock > a.Lead + a.Reach / a.Speed || Bout.Stage.Room(Pos + Ahead * .4f, out _) < Girth * .6f) { landed = true; Clock = MathF.Max(Clock, a.Lead); Length = Clock + a.Rest; return default; } return Ahead * a.Speed;
    }
    /// <summary>Something large turns slowly, so that one can get behind it.</summary>
    void Swivel(Vector2 to, float dt) { if (to.LengthSquared() < .01f) return; float d = MathF.IEEERemainder(MathF.Atan2(to.X, to.Y) - Yaw, MathF.Tau); float most = (Boss!.Fixed ? 2.2f : 4.2f) * dt; Yaw += Math.Clamp(d * (1 - MathF.Exp(-dt * 9)), -most, most); }
    internal void Struck_() => quiet = 0;
    void Mend(float dt) { quiet += dt; if (quiet > 1.5f) { Combo = 0; ComboDamage = 0; } if (quiet > 2.5f && Now != Act.Dazed) Guard = MathF.Min(100, Guard + dt * 7); }
    /// <summary>Between two parts it stands there and roars. That is a moment to breathe for both.</summary>
    internal void Roar() { Begin(Act.Rising, 1.5f); slideLeft = 0; }
    internal void Collapse() { Begin(Act.Down, 1.2f); Going = default; slideLeft = 0; }
}
