using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

public partial class Game
{
    // Pocket's camera: 13 yards back, 17 degrees down, 46 degrees wide, never closer than 3.2 under the open sky. The player turns it. Walls push it closer at once and it drifts back slowly, as in MSUI-TBC-Client; nothing is ever cut away for it.
    const float Wide = 46, Back = 13, Down = 17, Closest = 3.2f; float aside, lift, asideTo, liftTo, looked, turn = float.NaN, pitch = Mathf.DegToRad(Down), wish = Back, reach = Back, trauma, calmStick; Vector3 focus; readonly Clutter clutter = new(); public float Turned => turn + aside; public FoeBody? Locked;
    public void Shake(float a) => trauma = Math.Min(1, trauma + a);
    void Look(float dt, bool jump = false)
    {
        if (Staged) return;
        if (float.IsNaN(turn) || jump && !Ready) turn = Me.Yaw + Mathf.Pi; var stick = new Vector2(Stick(JoyAxis.RightX), Stick(JoyAxis.RightY)); if (!Paused) { turn -= stick.X * dt * 3.1f + mouse.X * .0032f; pitch = Math.Clamp(pitch + stick.Y * dt * 1.5f + mouse.Y * .0026f, Mathf.DegToRad(-8), Mathf.DegToRad(62)); } calmStick = stick != default || mouse != default ? 0 : calmStick + dt; mouse = default;
        if (Locked is { } l && (!IsInstanceValid(l) || l.Rules.Dead || l.GlobalPosition.DistanceTo(Me.GlobalPosition) > 42)) Locked = null; var feet = Me.GetGlobalTransformInterpolated().Origin;
        if (Locked is { } on && !filming) { var d = on.GlobalPosition - feet; turn = Mathf.LerpAngle(turn, Mathf.Atan2(-d.X, -d.Z), 1 - MathF.Exp(-dt * 5)); }
        else if (filming && eyed is { } e && IsInstanceValid(e)) { var d = e.GlobalPosition - feet; float off = d.Length() < 1.2f ? 0 : Mathf.AngleDifference(turn, Mathf.Atan2(-d.X, -d.Z)); hand = Mathf.Lerp(hand, Math.Abs(off) < .38f ? 0 : Math.Clamp(off * 2.1f, -2.7f, 2.7f), 1 - MathF.Exp(-dt * 5)); turn += hand * dt; }
        // With a pad and nobody to fight, the camera slowly comes round behind the hero.
        else if (pad && calmStick > .7f && Me.Moving is var m && m.Length() > .5f) { float off = Mathf.AngleDifference(turn, Me.Yaw + Mathf.Pi); if (Math.Abs(off) < 2.4f) turn += off * dt * .85f; }
        var want = feet + Vector3.Up * 1.5f; if (Locked is { } b) want += ((b.GlobalPosition - feet) with { Y = 0 }).LimitLength(14) * .22f; focus = jump ? want : focus.Lerp(want, 1 - MathF.Exp(-dt * 16)); if (focus.DistanceTo(want) > 6) focus = want; var near = focus.Lerp((focus + GrandAt) / 2, .7f * Grandly);
        Relieve(dt, jump); float yaw = turn + aside, down = Math.Clamp(pitch + lift, -.15f, 1.25f); var back = Behind(yaw, down); float free = wish; if (Ray(focus, focus + back * (wish + .5f)) is { } wall) free = Math.Clamp(wall.At.DistanceTo(focus) - .45f, Closest, wish); foreach (var side in new[] { -.35f, .35f }) { var s = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)) * side; if (Ray(focus + s, focus + s + back * (wish + .3f)) is { } w) free = Math.Min(free, Math.Max(Closest, w.At.DistanceTo(focus + s) - .3f)); }
        reach = jump ? free : free < reach ? Mathf.Lerp(reach, free, 1 - MathF.Exp(-dt * 26)) : Mathf.Lerp(reach, free, 1 - MathF.Exp(-dt * 2.6f)); trauma = Math.Max(0, trauma - dt * 2.1f); float q = trauma * trauma, t = (Main.Now / 1000) / 1000f; var off3 = new Vector3(Mathf.Sin(t * 71), Mathf.Sin(t * 83 + 1), 0) * q * .42f;
        Eye.Fov = Wide - 9 * Grandly; float at = Math.Max(Math.Min(reach, Closest), reach * (1 - .24f * Grandly)); Eye.LookAtFromPosition(near + back * at, near + Vector3.Up * .7f * Math.Min(1, reach / 6)); Eye.Position += Eye.Basis * off3; Me.Near(reach); foreach (var f in Foes) f.Near(Eye.GlobalPosition); RenderingServer.GlobalShaderParameterSet("wow_cut_camera", Eye.GlobalPosition); RenderingServer.GlobalShaderParameterSet("wow_cut_feet", new Vector4(feet.X, feet.Y, feet.Z, -1));
    }
    static Vector3 Behind(float yaw, float down) => new(Mathf.Sin(yaw) * Mathf.Cos(down), Mathf.Sin(down), Mathf.Cos(yaw) * Mathf.Cos(down));
    /// <summary>With a wall close behind, the camera first looks for a better place: a little higher, or a little to the side. Only when there is none does it come close.</summary>
    void Relieve(float dt, bool jump)
    {
        looked -= dt; if (calmStick < .3f && Locked is null) { asideTo = 0; liftTo = 0; turn += aside; aside = 0; }
        else if (looked <= 0) { looked = .15f; clutter.Around(focus); float Free(float a, float l) => Ray(focus, focus + Behind(turn + a, Math.Min(pitch + l, 1.25f)) * (wish + .5f)) is { } w ? Math.Min(wish, w.At.DistanceTo(focus)) : wish; bool Hidden(float a, float l, float far) => clutter.Hides(focus, focus + Behind(turn + a, Math.Clamp(pitch + l, -.1f, 1.25f)) * Math.Max(Closest, far - .5f)); float plain = Free(0, 0), best = plain + .01f; asideTo = liftTo = 0; bool hidden = Hidden(0, 0, plain); if (hidden) best -= 7; if (hidden || plain < wish * .75f) foreach (float l in new[] { 0, -.2f, .22f, .45f, .72f }) foreach (float a in new[] { 0f, .4f, -.4f, .85f, -.85f }) { float v = Free(a, l) - Math.Abs(a) * 2.2f - Math.Abs(l) * 2.4f - Math.Abs(a - aside) * .8f; if (v > best && Hidden(a, l, Free(a, l))) v -= 7; if (v > best) { best = v; asideTo = a; liftTo = l; } } }
        float k = jump ? 1 : 1 - MathF.Exp(-dt * 4); aside = Mathf.Lerp(aside, asideTo, k); lift = Mathf.Lerp(lift, liftTo, k);
    }
    public void Lock()
    {
        if (Locked is not null) { Locked = null; return; } var ahead = -Eye.GlobalBasis.Z; Locked = Foes.Where(f => !f.Rules.Dead && f.Shown && f.GlobalPosition.DistanceTo(Me.GlobalPosition) < 34).Select(f => (f, d: f.Chest - Me.GlobalPosition)).Where(x => x.d.Normalized().Dot(ahead) > .3f && Sees(Me.Eyes, x.f.Eyes)).OrderBy(x => x.d.Length() * (2 - x.d.Normalized().Dot(ahead))).Select(x => x.f).FirstOrDefault(); if (Locked is null) turn = Me.Yaw + Mathf.Pi;
    }
    /// <summary>Whom a blow or spell is meant for: the one locked on, or whoever is nearest to where the hero is pressed. Nobody is chosen behind the hero's back.</summary>
    public FoeBody? Aim(Vector3 way, float range, float wide)
    {
        if (Locked is { } l && l.GlobalPosition.DistanceTo(Me.GlobalPosition) < range + 4) return l; way = (way with { Y = 0 }).Normalized(); FoeBody? best = null; float least = float.MaxValue;
        foreach (var f in Foes) { if (f.Rules.Dead || !f.Shown) continue; var d = f.GlobalPosition - Me.GlobalPosition; float far = (d with { Y = 0 }).Length() - f.Wide * .5f; if (far > range || Math.Abs(d.Y) > 9) continue; float off = Mathf.RadToDeg(((d with { Y = 0 }).Normalized()).AngleTo(way)); if (off > wide && far > 1.2f) continue; float cost = far + off * .11f; if (cost < least && Sees(Me.Eyes, f.Eyes)) { least = cost; best = f; } } return best;
    }
}
