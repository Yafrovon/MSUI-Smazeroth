using Godot;
namespace Legends;

/// <summary>Somebody with a body, whoever moves it: a hero, an enemy, a fighter in the ring. It is what the pictures of the spells need to know about whoever is struck.</summary>
public abstract partial class Being : CharacterBody3D
{
    public float Wide = 1, Tall = 2; public int Display { get; protected set; } public abstract Vector3 Chest { get; } public virtual Vector3 Top => GlobalPosition + Vector3.Up * (Tall + .25f);
}
/// <summary>Somebody who swings and casts, and what the pictures need to know about them.</summary>
public abstract partial class Doer : Being
{
    public float Yaw; public Rig Rig { get; protected set; } = null!; public abstract string Class { get; } public Vector3 Ahead => new(Mathf.Sin(Yaw), 0, Mathf.Cos(Yaw)); /// <summary>For so many seconds something else stands in their place.</summary>
    public abstract void Hide_(float time);
}
/// <summary>A place where something comes down, whether or not anybody stands there.</summary>
public partial class Marked : Being { public Func<Vector3>? Where; public override Vector3 Chest => (Where?.Invoke() ?? GlobalPosition) + Vector3.Up * 1.1f; public override Vector3 Top => Chest + Vector3.Up * 1.2f; public Marked() => PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
