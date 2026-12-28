using Godot;
using Legends.Core;
namespace Legends;

/// <summary>Somebody one can talk to, or who just goes about their day.</summary>
public partial class FolkBody : Node3D
{
    public readonly Spot Spot; public readonly Creature Who; public int Kind => Spot.Kind; public Rig? Rig; public float Tall = 2; static Game G => Game.It; int leg; float wait, yaw, back; readonly float home; Vector3[] path; bool settled; public Vector3 Top => GlobalPosition + Vector3.Up * (Tall + .35f);
    public string Name_ => Who.name; public FolkBody(Spot s) { Spot = s; Who = s.Who; path = s.Path; Position = s.At; home = yaw = s.Spawn.turn + Mathf.Pi; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On; }
    public override void _Ready() { if (Cast.Creature(Spot.Display, Who.held) is { } a) { Rig = new Rig(a) { Yaw = yaw }; AddChild(Rig); Tall = Rig.Tall; Rig.Go("Stand"); } ResetPhysicsInterpolation(); }
    /// <summary>What hangs over the head: `!` something new, `?` something done, `…` not yet.</summary>
    public string Sign { get { var l = G.Log; string best = ""; foreach (var q in G.Asks("creature", Kind)) { if (q.End && l.Has(q.Quest.Id)) { if (l.Ready(q.Quest)) return "?"; if (best == "") best = "…"; } else if (!q.End && l.Offered(q.Quest)) best = "!"; } return best; } }
    public bool Useful => Who.Vendor || Who.Flight || Who.Inn || G.Asks("creature", Kind).Any(q => q.End ? G.Log.Has(q.Quest.Id) : G.Log.Offered(q.Quest)) || G.Log.Seeks("creature", Kind) || Who.Smith && Who.Vendor;
    public override void _PhysicsProcess(double delta)
    {
        if (Rig is null || G.Paused) return; float dt = (float)delta; if (!settled && G.Floor(GlobalPosition + Vector3.Up * 2.2f, 7) is { } y) { settled = true; if (!Who.fly) Position = Position with { Y = y }; ResetPhysicsInterpolation(); } float far = GlobalPosition.DistanceTo(G.Me.GlobalPosition); if (far > 70) return;
        if (goal is not null) return; if (path.Length > 1 && back <= 0) { wait -= dt; if (wait > 0) { Rig.Go("Stand"); } else { var d = (path[leg] - GlobalPosition) with { Y = 0 }; if (d.Length() < .5f) { wait = Spot.Spawn.path[leg] is { Length: > 3 } p ? p[3] : 0; leg = (leg + 1) % path.Length; } else { yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.X, d.Z), 1 - MathF.Exp(-dt * 7)); var to = GlobalPosition + d.Normalized() * 2.5f * dt; if (Engine.GetPhysicsFrames() % 6 == (ulong)(Spot.Spawn.guid & 3) && G.Floor(to + Vector3.Up * 1.6f, 4) is { } h) height = h; to.Y = height is { } q ? Mathf.Lerp(GlobalPosition.Y, q, 1 - MathF.Exp(-dt * 12)) : GlobalPosition.Y; GlobalPosition = to; Rig.Go("Walk", 1); } } }
        else { back -= dt; if (far < 5 && Who.npc != 0) back = 1.5f; float want = back > 0 && Who.npc != 0 && path.Length < 2 ? Mathf.Atan2(G.Me.GlobalPosition.X - GlobalPosition.X, G.Me.GlobalPosition.Z - GlobalPosition.Z) : path.Length > 1 ? yaw : home; yaw = Mathf.LerpAngle(yaw, want, 1 - MathF.Exp(-dt * 4)); if (!Rig.Acting) Rig.Go("Stand"); } Rig.Yaw = yaw;
    }
    /// <summary>Walks along with the hero to a place. Says when it is there.</summary>
    Vector3? goal; public bool Helped; public void Lead(Vector3 to) { goal = to; path = []; } public void Stay() { goal = null; back = 0; }
    public bool Walk(float dt)
    {
        if (goal is not { } g || Rig is null) return false; if (new Vector2(g.X - GlobalPosition.X, g.Z - GlobalPosition.Z).Length() < 30) return true; var me = G.Me.GlobalPosition; var d = (me - GlobalPosition) with { Y = 0 }; float far = d.Length(); if (far > 60) { GlobalPosition = me - G.Me.Ahead * 3; ResetPhysicsInterpolation(); return false; } if (far < 3.2f) { Rig.Go("Stand"); return false; }
        yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.X, d.Z), 1 - MathF.Exp(-dt * 8)); var to = GlobalPosition + d.Normalized() * Math.Min(far * 1.5f, 9.5f) * dt; if (G.Floor(to + Vector3.Up * 1.8f, 5) is { } y) to.Y = y; GlobalPosition = to; Rig.Yaw = yaw; Rig.Go("Run", 1.1f); return false;
    }
    float? height; public void Greet() { if (!IsInstanceValid(this) || IsQueuedForDeletion()) return; back = 6; if (Rig is { } r && IsInstanceValid(r) && r.First(["EmoteTalk", "EmoteBow", "EmoteWave"]) is not null) r.Strike(["EmoteTalk", "EmoteBow", "EmoteWave"], .4f, 1.6f, true); if (!G.Heard.Says(Spot.Display, true, GlobalPosition)) Sounds.Play($"voice/{Spot.Display}/aggro", GlobalPosition, -14, talk: 4); }
}

/// <summary>Something that lies about: a chest, a plant, a poster, the goal of a quest.</summary>
public partial class ThingBody : Node3D
{
    public readonly Lying Lying; public Data.Thing What => Lying.What; public int Kind => Lying.Lies.kind; public bool Empty; static Game G => Game.It; bool settled; Node3D? glow; public ThingBody(Lying l) { Lying = l; Position = l.At; Rotation = new(0, l.Lies.turn + Mathf.Pi / 2, 0); }
    /// <summary>Kinds of WoW: 2 asks and answers, 3 can be opened, 5 stands there, 8 a place for something, 10 can be used.</summary>
    public static bool Matters(Data.Thing t) => t.type is 1 or 2 or 3 or 5 or 8 or 10 or 19 or 29 or 30 && File.Exists($"{Main.Work}game/things/{t.display}.glb") || t.type is 10 or 2; static readonly string[] herbs = ["Felweed", "Dreamfoil", "Golden Sansam", "Mountain Silversage", "Dreaming Glory"];
    public override void _Ready() { if (Cast.Thing(What.display) is { } n) { n.Scale *= What.size; AddChild(n); } }
    public override void _Process(double delta) { if (!settled && G.Floor(GlobalPosition + Vector3.Up * 1.2f, 3) is { } y) { settled = true; if (What.type is 3 or 10) Position = Position with { Y = y }; } bool want = Wanted; if (want && glow is null) AddChild(glow = Fx.Spark(What.type == 3 && !Quest ? new(.95f, .85f, .5f) : new(1, .8f, .3f))); else if (!want && glow is not null) { glow.QueueFree(); glow = null; } }
    /// <summary>Whether a quest needs what is in it or what happens with it.</summary>
    public bool Quest => G.Log.Seeks("object", Kind) || Inside().Any(i => G.Log.Needs(i)) || G.Asks("object", Kind).Any(q => q.End ? G.Log.Ready(q.Quest) : G.Log.Offered(q.Quest)); public bool Wanted => Quest || What.type == 3 && (herbs.Contains(What.name) || What.name.Contains("Chest") || What.name.Contains("Stash") || What.name.Contains("Cache"));
    public IEnumerable<int> Inside() { foreach (var c in Errand.Carried) if (!c.Living && c.From.Contains(Kind)) yield return c.Item; if (What.type == 3 && Data.Loot.Objects.TryGetValue(What.data[1], out var l)) foreach (var x in l) if (x.item > 0) yield return x.item; }
}
