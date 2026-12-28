namespace Legends.Core;

public enum School { Steel, Fire, Frost, Arcane, Shadow, Holy, Nature }
/// <summary>What became of a blow.</summary>
public enum Outcome { Missed, Dodged, Parried, Blocked, Hit, Dead, Reflected }
/// <summary>One blow. `Heavy` breaks through a weapon's block and always staggers, `Unblockable` has to be dodged.</summary>
public readonly record struct Blow(float Damage, School School = School.Steel, bool Heavy = false, bool Unblockable = false, float Stun = 0, float Push = 0, float Slow = 0, float SlowTime = 0, bool Crit = false, bool Quake = false, float Lift = 0, float Stagger = 1, bool Fear = false);
/// <summary>Something that lasts on a fighter: slow, stun, root, rage (more damage), shield (takes damage), burn (damage over time).</summary>
public sealed class Mark { public required string Name; public required string Kind; public float Amount, Left, Tick; }

/// <summary>Anybody who can be hurt.</summary>
public class Fighter
{
    public string Name = ""; public float Health = 1, Most = 1; public bool Dead => Health <= 0; public readonly List<Mark> Marks = []; public float Share => Health / Most;
    public float Sum(string kind) => Marks.Where(m => m.Kind == kind).Sum(m => m.Amount);
    public bool Has(string kind) => Marks.Any(m => m.Kind == kind);
    /// <summary>How fast somebody moves, from 0 to 1. The strongest slow counts.</summary>
    public float Pace => Has("root") || Has("stun") ? 0 : 1 - Marks.Where(m => m.Kind == "slow").Select(m => m.Amount).DefaultIfEmpty(0).Max();
    public float Strength => 1 + Sum("rage") - Sum("weak");
    public void Put(string name, string kind, float amount, float time)
    {
        var old = Marks.FirstOrDefault(m => m.Name == name && m.Kind == kind); if (old is null) Marks.Add(new Mark { Name = name, Kind = kind, Amount = amount, Left = time }); else { old.Amount = Math.Max(old.Amount, amount); old.Left = Math.Max(old.Left, time); }
    }
    public void Clear(string kind) => Marks.RemoveAll(m => m.Kind == kind);
    /// <summary>Damage after shields. Returns what the health lost.</summary>
    protected float Lose(float damage)
    {
        foreach (var s in Marks.Where(m => m.Kind == "shield").ToArray()) { float take = Math.Min(s.Amount, damage); s.Amount -= take; damage -= take; if (s.Amount <= 0) Marks.Remove(s); }
        float before = Health; Health = Math.Max(0, Health - damage); return before - Health;
    }
    public virtual void Tick(float dt)
    {
        foreach (var m in Marks.ToArray())
        {
            m.Left -= dt; if (m.Left <= 0) { Marks.Remove(m); continue; }
            if (m.Kind is "burn" or "mend") { m.Tick += dt; if (m.Tick >= 1) { m.Tick -= 1; if (m.Kind == "burn") Lose(m.Amount); else Health = Math.Min(Most, Health + m.Amount); } }
        }
    }
}
