namespace Legends.Duel;

/// <summary>
/// A fight in which both show all ten of their great moves, to be watched and filmed. It is a real fight with the same blows, dodges and rounds. Only power comes faster, one great move waits for the other, those that were not seen yet are offered first,
/// and nobody goes down before as many of them have struck as belong into the round. Whatever misses gets another try.
/// </summary>
public sealed class Parade
{
    /// <summary>How many of the twenty have been seen when a round may end.</summary>
    static readonly int[] Due = [7, 14, 20];
    readonly Bout bout; readonly Duelist[] two; readonly List<Super>[] left; readonly Dictionary<string, int> tries = []; readonly float power; Duelist? by; Super? now; float had, rest;
    public int Seen => 20 - left[0].Count - left[1].Count; public int Tries => tries.Values.Sum(); public int Most => tries.Count == 0 ? 0 : tries.Values.Max(); public IEnumerable<string> Missing => left.SelectMany(l => l).Select(s => s.Name);

    public Parade(Bout bout, int seed, float power = 50)
    {
        this.bout = bout; this.power = power; two = [bout.A, bout.B]; var dice = new Random(seed * 17 + 3); left = [.. two.Select(d => Supers.For(d.Class).OrderBy(_ => dice.Next()).ToList())];
        foreach (int i in new[] { 0, 1 }) Offer(i); bout.Heard += e => { if (e.What == What.Great) { by = e.Who; now = e.Who.Run!.What; had = Dealt(); tries[now.Key] = tries.GetValueOrDefault(now.Key) + 1; } };
    }
    float Dealt() => by!.Used.GetValueOrDefault(now!.Name).Damage;
    /// <summary>The next three that are still missing. When fewer are left, the same one stands in several places.</summary>
    void Offer(int i) { var l = left[i]; if (l.Count == 0) return; two[i].Supers = [.. Enumerable.Range(0, 3).Select(n => l[Math.Min(n, l.Count - 1)]).OrderBy(s => s.Level)]; }

    /// <summary>Before every step of the fight.</summary>
    public void Tick()
    {
        const float dt = Bout.Step; if (now is { } s && by is { } who && !bout.Runs.Any(r => r.By == who && r.Run.What == s) && who.Run is null)
        {
            // It is over. Whether it was worth its place is a matter of what it did.
            int i = who.Side; if (Dealt() - had >= s.Damage * .4f) left[i].Remove(s); else if (left[i].Remove(s)) left[i].Add(s); Offer(i); now = null; by = null; rest = 0;
        }
        rest += dt; bool free = now is null && rest > 1.5f && bout.Phase == Phase.Fight; int due = Due[Math.Min(bout.Round, 3) - 1], from = bout.Round < 2 ? 0 : Due[Math.Min(bout.Round, 3) - 2]; bool enough = Seen >= due; float come = Math.Clamp((Seen - from) / (float)Math.Max(1, due - from), 0, 1);
        foreach (int i in new[] { 0, 1 })
        {
            // Health goes down with what has been seen, so that a round ends when its moves are through.
            var d = two[i]; d.Waits = !free || enough && bout.Round < 3; d.Spared = enough ? 0 : 4; float aim = 10 + 82 * (1 - come); d.Takes = enough ? 1 : Math.Clamp((d.Health - aim) / 30 + .12f, .06f, .6f);
            if (free && d.Run is null && left[i].Count > 0 && !enough) d.Meter = Math.Min(Feel.Meter, d.Meter + power * dt);
        }
    }
}
