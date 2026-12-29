using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
using Legends.Duel;
using Way = Legends.Duel.Way;
namespace Legends;

public static partial class Fx
{
    /// <summary>One of the big moments, made anew: each can only be shown once.</summary>
    public static Moment Moment(string cls, int nr) => (cls switch { "Warrior" => Warriors(), "Paladin" => Paladins(), "Shaman" => Shamans(), "Priest" => Priests(), "Rogue" => Rogues(), "Hunter" => Hunters(), "Warlock" => Warlocks(), "Druid" => Druids(), _ => Mages() }).ElementAt(nr - 1);
    /// <summary>A weapon that is thrown in a fight: it turns as it flies.</summary>
    internal static Node3D? Tossed(string spell)
    {
        bool shield = spell == "Avenger's Shield", knife = spell == "Deadly Throw"; if (Relic(shield ? Aegis : knife ? Fang : "18348", shield ? Silver : knife ? Blade : Ember_, shield ? 1.8f : knife ? 1.5f : 2.0f, out var paint, 2.0f, true) is not { } w) return null; paint.Set(.3f); var spin = new Node3D(); spin.AddChild(w); w.RotationDegrees = shield ? new(90, 0, 0) : new(0, 0, 0); var axis = shield ? Vector3.Up : Vector3.Forward; spin.AddChild(new Watch { While = () => { spin.RotateObjectLocal(axis, (float)spin.GetProcessDeltaTime() * 25); return true; }, Over = () => { } }); return spin;
    }
    internal static void Trailing(Node3D on, bool shield) { var n = Node(on.GlobalPosition); n.Persistent = true; n.Rotation = Vector3.Zero; n.Update = (x, _) => { if (GodotObject.IsInstanceValid(on) && on.IsInsideTree()) x.GlobalPosition = on.GlobalPosition; else x.Release(.2f); }; var p = shield ? Silver : Ember_; VfxBuild.Ribbon(n, p, Vector3.Zero, .8f, .26f, 1.6f); VfxBuild.Ribbon(n, shield ? Justice : Gold, Vector3.Zero, 1.5f, .18f, .7f); }
    /// <summary>A great move was broken off: what had gathered goes up in smoke.</summary>
    internal static void Fizzle(Vector3 at, Color c) { var n = Free(at); Star(n, Pal(c), default, 2.2f); Streaks(n, Pal(c), default, Vector3.Up, 170, 26, 9, .5f, .4f, 5); Mist(n, new(.30f, .28f, .32f, .45f), default, Vector3.Up, 120, 14, 3, 1.4f, .9f); }
    /// <summary>The light in which somebody begins a great move.</summary>
    internal static void Kindle(Doer me, Color c, int level) { var p = Pal(c); var n = With(me); Star(n, p, Vector3.Up * 1.2f, 3.4f + level); Dome(n, p, 1.6f + .5f * level, 0, .34f, 1.4f, from: 1.3f); Floor(n, 0, p, 2.6f + level, 0, .45f, 1.5f); Post(n, p, .5f + .2f * level, 7 + 2 * level, 0, .4f, 1.1f); Motes(n, p, 1.4f, 18 + 10 * level, .9f, 4.5f, .12f, 0); FxLights.Add(me.Chest, c, 3 + level, 7 + 2 * level, .5f); Ripple(me.Chest, 2.6f + .8f * level, .06f, .4f); }
    /// <summary>Somebody is thrown against a wall or a pillar: dust and chips of stone fly back out of it.</summary>
    internal static void Dashed(Vector3 at, Vector3 free) { var n = Free(at + Vector3.Up * 1.1f - free * .4f); var tan = new Color(.62f, .50f, .40f); Star(n, Steel, default, 3.4f); Mist(n, new(.52f, .43f, .35f, .6f), default, free, 70, 26, 6, 1.9f, 1.1f); Shards(n, Pal(tan), default, free + Vector3.Up * .3f, 60, 34, 10, .16f, .9f, 14); Streaks(n, Steel, default, free, 70, 26, 15, .8f, .3f, 8); var g = Free(at - free * .2f); Mist(g, new(.52f, .43f, .35f, .5f), Vector3.Up * .1f, Vector3.Up, 85, 16, 4, 1.8f, 1.2f, .05f); Boulders(g, Pal(tan), 7, .9f, 1.6f, .16f, 0, 1.0f, 0); FxLights.Add(at + Vector3.Up, new(1, .85f, .65f), 2.2f, 7, .3f); Ripple(at + Vector3.Up, 2.8f, .07f, .4f); }
}

/// <summary>Something that flies in a fight. The rules know where it is; this only shows it.</summary>
public sealed partial class Dart : Node3D
{
    readonly Shot shot; readonly Match ring; readonly string look; readonly School school; readonly float size; WowFx? fx; VfxNode? comet; static Game G => Game.It; bool over; public int Id => shot.Id; readonly Fighter by;
    public Dart(Match ring, Fighter by, Shot shot) { this.ring = ring; this.shot = shot; this.by = by; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; look = shot.What.Spell ?? by.Class switch { "Mage" => "Firebolt", "Hunter" => "Arrow", "Warlock" => "Shadow Bolt", _ => "Smite" }; school = by.Boss is not null ? shot.What.School : Skills.Find(by.Class, look)?.School ?? by.Class switch { "Mage" => School.Fire, "Priest" => School.Holy, "Warlock" => School.Shadow, _ => School.Steel }; size = shot.What.End ? shot.What.Damage > 8 ? 1.7f : 1.25f : .62f; if (by.Boss is not null) size *= 1.35f; }
    bool Thrown => look is "Avenger's Shield" or "Heroic Throw" or "Deadly Throw";
    public override void _Ready() { Put(0); Fx.Juice = shot.What.End ? 1 : 0; if (Thrown && Fx.Tossed(look) is { } thing) { AddChild(thing); Fx.Trailing(this, look != "Heroic Throw"); } else if (Fx.Feathered(this, by.Boss is not null && look == "Multi-Shot" ? "Hunter" : by.Class, look, shot.What.End ? size : .3f)) { if (!shot.What.End) Sounds.Play("shoot", GlobalPosition, -9); } else { fx = Fx.Missile(look, this, (shot.What.End ? 1.3f : .9f)); comet = Fx.Comet(this, school, look, size, !shot.What.End); } Fx.Juice = 0; Sounds.Play($"spell/{look}/fly", GlobalPosition, -8); }
    public void Put(float k) { if (over) return; var p = shot.Pos + shot.Way * (k * Bout.Step); GlobalPosition = ring.At(p, shot.High); var x = new Vector3(shot.Way.X, -shot.Fall, shot.Way.Y).Normalized(); var z = x.Cross(Vector3.Up).Normalized(); GlobalBasis = new Basis(x, z.Cross(x), z); if (shot.What.End && Engine.GetProcessFrames() % 3 == 0) FxLights.Add(GlobalPosition, Fx.Tone(school, look), 1.2f, 6, .14f); }
    public void End(bool met)
    {
        if (over) return; over = true; fx?.End(); if (comet is { } c && IsInstanceValid(c)) c.Release(.15f); var at = GlobalPosition; if (look == "Chain Lightning") Fx.Jump(by.Rig.Hand, met ? by.Foe.Chest : at); if (Thrown) Fx.Clang(at, by.Yaw); else if (shot.What.End) { Fx.Arrive(look, at, shot.What.Damage > 8 ? 2.8f : 2); Fx.Ripple(at, 2.2f, .04f, .4f); ring.Shake(.25f); } else Fx.Burst_(at, school, look, .7f, true);
        if (shot.What.End || met) Sounds.Play($"spell/{(shot.What.End ? look : "Arcane Explosion")}/hit", at, shot.What.End ? 0 : -8); QueueFree();
    }
}
