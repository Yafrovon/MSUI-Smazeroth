using System.Collections.Concurrent;
using Legends.Duel;

// Plays fights without any picture. `duels [fights per pair] [skill]` prints who wins, how long a round takes and what hits. `duels supers` prints how long every big moment takes. `duels moves Warrior` prints what a class uses. `duels fit 1,2 [fights per class]` measures how hard the bosses of an act should strike.
string[] classes = Kit.Classes; if (args is ["fit", var acts, ..]) { foreach (string act in acts.Split(',')) Fit_(int.Parse(act), args.Length > 2 ? int.Parse(args[2]) : 8, 1); return; } if (args is ["boss", ..]) { Bosses_(args.Length > 1 ? args[1] : "all", args.Length > 2 ? int.Parse(args[2]) : 60, args.Length > 3 ? float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 1); return; } if (args is ["supers", ..]) { Supers_(); return; } if (args is ["trace", var tn]) { Trace(int.Parse(tn)); return; } if (args is ["find", ..]) { Find(args[1], args[2], args[3], args[4], args.Length > 5 ? int.Parse(args[5]) : 400); return; } if (args is ["parade", ..]) { Parade_(args[1], args[2], args.Length > 3 ? int.Parse(args[3]) : 400, args.Length > 4 ? float.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture) : 50); return; } if (args is ["skills"]) { Skills_(); return; } if (args is ["tune", ..]) { Tune_(args.Length > 1 ? int.Parse(args[1]) : 40); return; } int many = args.Length > 0 && int.TryParse(args[0], out int n) ? n : 60; float skill = args.Length > 1 ? float.Parse(args[1]) : 1.4f; string? look = args is [.., "moves", var who] ? who : null;
var wins = new ConcurrentDictionary<(string, string), int>(); var broken = new ConcurrentDictionary<(string, string), int>(); var pressed = new ConcurrentDictionary<(string, string, string), (int, float)>(); var rounds = new ConcurrentBag<float>(); var used = new ConcurrentDictionary<(string, string), (int Tried, int Met, float Damage)>(); int times = 0, stuck = 0; float idle = 0, all = 0, away = 0; int tried = 0, met = 0, warded = 0, dodged = 0; var best = new ConcurrentBag<(int N, float D)>(); var gate = new object();
var pairs = from a in classes from b in classes where string.CompareOrdinal(a, b) <= 0 from i in Enumerable.Range(0, many) select (a, b, i); Parallel.ForEach(pairs, p =>
{
    bool swap = p.i % 2 == 1; var (ca, cb) = swap ? (p.b, p.a) : (p.a, p.b); var mix = new Random(p.i * 31 + p.a.Length); Super[] Three(string c) { if (p.i % 3 == 0) return Supers.Chosen(c); var s = Supers.For(c); return [s.Where(x => x.Level == 1).OrderBy(_ => mix.Next()).First(), s.Where(x => x.Level <= 2).OrderBy(_ => mix.Next()).First(), s.Where(x => x.Level == 3).OrderBy(_ => mix.Next()).First()]; }
    var A = new Duelist(0, Kit.Of(ca), Three(ca)); var B = new Duelist(1, Kit.Of(cb), Three(cb)); var bout = new Bout(A, B) { IntroTime = .1f, FallenTime = .1f }; var ba = new Brain(A, skill, p.i * 7 + 1); var bb = new Brain(B, skill, p.i * 13 + 5); float began = 0; int here = 0; (int, float) most = default; float still = 0, total = 0, far = 0; bout.Heard = e => { if (e.What == What.Fight) began = bout.Total; if (e.What == What.Out) rounds.Add(bout.Total - began); if (e.What == What.Time) { Interlocked.Increment(ref times); rounds.Add(bout.Total - began); } if (e.What == What.Hits && e.Who.Combo > most.Item1) most = (e.Who.Combo, e.Who.ComboDamage); };
    bout.Heard += e => { if (e.What == What.Broken) broken.AddOrUpdate((e.Who.Class, e.Text), 1, (_, x) => x + 1); if (e.What == What.Great) { var q = e.Who.Supers.First(x => x.Name == e.Text); string k = e.Who.Run!.Hot ? "hot" : "cold"; pressed.AddOrUpdate((e.Who.Class, e.Text, k), (1, e.Who.Apart), (_, x) => (x.Item1 + 1, x.Item2 + e.Who.Apart)); } };
    while (bout.Phase != Phase.Over && here++ < 60 * 400) { ba.Tick(Bout.Step); bb.Tick(Bout.Step); bout.Tick(); total++; far += A.Apart; foreach (var d in new[] { A, B }) { if (d.Now == Act.Free && d.Moving.Length() < .5f) still++; if (float.IsNaN(d.Pos.X) || d.High > 14 || bout.Stage.Room(d.Pos, out _) < -.05f) throw new Exception($"{d.Class} is at {d.Pos} {d.High} while {d.Now}"); } }
    if (bout.Winner is not { } w) { Interlocked.Increment(ref stuck); return; } wins.AddOrUpdate((w.Class, w.Foe.Class), 1, (_, x) => x + 1); best.Add(most); lock (gate) { idle += still / 2; all += total; away += far; foreach (var d in new[] { A, B }) { tried += d.Tried; met += d.Met; warded += d.Warded; dodged += d.Dodged; foreach (var (k, v) in d.Used) used.AddOrUpdate((d.Class, k), v, (_, x) => (x.Tried + v.Tried, x.Met + v.Met, x.Damage + v.Damage)); } }
});
Console.WriteLine("wins of the row against the column, in percent"); Console.WriteLine("          " + string.Join(" ", classes.Select(c => c[..4].PadLeft(5))) + "   all"); foreach (var a in classes) { int W(string b) => wins.GetValueOrDefault((a, b)); int L(string b) => wins.GetValueOrDefault((b, a)); Console.WriteLine($"{a,-9} " + string.Join(" ", classes.Select(b => a == b ? "    ." : $"{100f * W(b) / Math.Max(1, W(b) + L(b)),5:0}")) + $" {100f * classes.Where(b => b != a).Sum(W) / Math.Max(1, classes.Where(b => b != a).Sum(b => W(b) + L(b))),5:0}"); }
var r = rounds.Order().ToArray(); Console.WriteLine($"round: middle {r[r.Length / 2]:0.0} s, a tenth under {r[r.Length / 10]:0.0}, a tenth over {r[r.Length * 9 / 10]:0.0}; {100f * times / r.Length:0.0}% end by time; {stuck} never ended"); Console.WriteLine($"blows {tried}, met {100f * met / tried:0}%, blocked {100f * warded / tried:0}%, dodged {100f * dodged / tried:0}%; stands still {100 * idle / all:0.0}% of the time; {away / all:0.0} yards apart on average"); Console.WriteLine($"longest string in a fight: middle {best.Select(b => b.N).Order().ElementAt(best.Count / 2)}, most {best.Max(b => b.N)}; most damage in one {best.Max(b => b.D):0}");
if (look is not null) foreach (var u in used.Where(u => u.Key.Item1 == look).OrderByDescending(u => u.Value.Damage)) Console.WriteLine($"  {u.Key.Item2,-24} tried {u.Value.Tried,5}  met {u.Value.Met,5}  damage {u.Value.Damage,7:0}");
else { Console.WriteLine("supers: tried, hits per try, damage per try, of what it could do; interrupted by a blow or by a dodge of one's own"); foreach (var s in Supers.All) if (used.TryGetValue((s.Class, s.Name), out var u) && u.Tried > 0) Console.WriteLine($"  {s.Number,2} {s.Class,-8} {s.Name,-22} L{s.Level} {u.Tried,5} {(float)u.Met / u.Tried,5:0.0} {u.Damage / u.Tried,5:0.0} {100 * u.Damage / u.Tried / s.Damage,4:0}%  interrupted {100 * broken.GetValueOrDefault((s.Class, s.Name)) / u.Tried,3}%  out of a string {100 * pressed.GetValueOrDefault((s.Class, s.Name, "hot")).Item1 / u.Tried,3}%"); }

static void Supers_() { Console.WriteLine("seconds from the button to: the place is fixed, the first strike, the last strike, free again; and the first strike as it was filmed"); foreach (var s in Supers.All) { float first = s.Strokes.Min(x => x.T); Console.WriteLine($"{s.Number,2} {s.Class,-8} {s.Name,-22} L{s.Level} {s.Fit,-7} {s.Until(s.Commit),5:0.00} {s.Until(first),5:0.00} {s.Until(s.Strokes.Max(x => x.End)),5:0.00} {s.Until(s.Over),5:0.00}   {first:0.00}"); } }

static void Trace(int nr) { var s = Supers.All.First(x => x.Number == nr); var x = new Duelist(0, Kit.Of(s.Class), [s, s, s]); var y = new Duelist(1, Kit.Of("Warrior")); var b = new Bout(x, y) { IntroTime = 0 }; b.Tick(); b.Tick(); x.Pos = new(0, -1); y.Pos = new(0, 1); x.Meter = 300; b.Heard = e => Console.WriteLine($"{b.Total:0.00} {(e.Who == x ? "me " : "foe")} {e.What} {e.Blow?.Name} {e.Text} {e.Amount:0.0}   clock {x.Run?.Clock:0.00}; me {x.Now} {x.Pos.Y:0.0} {x.High:0.0}, foe {y.Now} {y.Pos.Y:0.0} {y.High:0.0} left {y.Length - y.Clock:0.00}"); var q = new Brain(y, 2, nr); x.Press("L"); bool asked = false; for (int i = 0; i < 300; i++) { if (y.Now == Act.Hurt && !asked) { x.Press("1"); asked = x.Now == Act.Super; } q.Tick(Bout.Step); b.Tick(); } }

// Looks for the seeds of fights worth a film: three rounds, all six great moves, and most of them meet. The same seed plays the same fight in the game.
static void Find(string a, string c, string ga, string gc, int many)
{
    Super[] Three(string cls, string l) => [.. l.Split(',').Select(n => Supers.Of(cls, int.Parse(n))).OrderBy(s => s.Level)]; var good = new ConcurrentBag<(float Worth, string Line)>();
    Parallel.For(1, many + 1, new ParallelOptions { MaxDegreeOfParallelism = 16 }, seed =>
    {
        var x = new Duelist(0, Kit.Of(a), Three(a, ga)); var y = new Duelist(1, Kit.Of(c), Three(c, gc)); var b = new Bout(x, y); var bx = new Brain(x, 1.4f, seed); var by = new Brain(y, 1.4f, seed + 1); var used = new List<string>(); int broken = 0; b.Heard += e => { if (e.What == What.Great) used.Add(e.Text); if (e.What == What.Broken) broken++; }; int n = 0;
        while (b.Phase != Phase.Over && n++ < 60 * 300) { bx.Tick(Bout.Step); by.Tick(Bout.Step); b.Tick(); } int met = x.Supers.Count(s => x.Used.GetValueOrDefault(s.Name).Damage > 9) + y.Supers.Count(s => y.Used.GetValueOrDefault(s.Name).Damage > 9);
        good.Add((met * 2.5f + used.Distinct().Count() - (used.Count - used.Distinct().Count()) * .55f - broken * .7f + (x.Won + y.Won == 3 ? 2 : 0) - MathF.Abs(n / 60f - 85) * .03f, $"seed {seed,4}: {x.Won}:{y.Won} in {n / 60f:0} s, met {met} of 6, broken {broken}: {string.Join(", ", used)}"));
    });
    foreach (var (_, line) in good.OrderByDescending(g => g.Worth).Take(6)) Console.WriteLine(line);
}
// Looks for fights in which all twenty great moves are seen and strike.
static void Parade_(string a, string c, int many, float power)
{
    var good = new ConcurrentBag<(float Worth, string Line)>(); int full = 0; double all = 0; Parallel.For(1, many + 1, new ParallelOptions { MaxDegreeOfParallelism = 16 }, seed =>
    {
        var x = new Duelist(0, Kit.Of(a)); var y = new Duelist(1, Kit.Of(c)); var b = new Bout(x, y) { FallenTime = 3.4f, IntroTime = 3.4f }; var bx = new Brain(x, 1.4f, seed); var by = new Brain(y, 1.4f, seed + 1); var used = new List<string>(); var ends = new List<float>(); float began = 0; b.Heard += e => { if (e.What == What.Great) used.Add($"{e.Text} {b.Total:0}"); if (e.What == What.Fight) began = b.Total; if (e.What is What.Out or What.Time) ends.Add(e.What == What.Time ? 99 : b.Total - began); };
        var p = new Parade(b, seed, power); int n = 0, on = 0, tight = 0, corner = 0; while (b.Phase != Phase.Over && n++ < 60 * 400) { if (b.Phase == Phase.Intro && b.Round > 1) b.IntroTime = 1.5f; bx.Tick(Bout.Step); by.Tick(Bout.Step); p.Tick(); b.Tick(); if (b.Phase == Phase.Fight && b.Stage.Room((x.Pos + y.Pos) / 2, out _) < 8) corner++; if (b.Runs.Count > 0) { /* A wide view needs an open floor around the two. */ on++; if (b.Stage.Room((x.Pos + y.Pos) / 2, out _) < 11) tight++; } } float close = 100f * tight / Math.Max(1, on), dark = 100f * corner / Math.Max(1, n);
        if (p.Seen == 20) { Interlocked.Increment(ref full); lock (good) all += b.Total; } good.Add((p.Seen * 5 - close * .12f - dark * .4f - (p.Tries - 20) * 2 - MathF.Max(0, b.Total - 150) * .1f - ends.Count(e => e > 90) * 6, $"seed {seed,4}: {x.Won}:{y.Won} in {b.Total:0} s, seen {p.Seen}, tries {p.Tries}, close to stone {close:0}%, in a corner {dark:0}%, rounds {string.Join(" ", ends.Select(e => $"{e:0}"))}{(p.Seen < 20 ? ", missing " + string.Join(", ", p.Missing) : "")}: {string.Join(", ", used)}"));
    }); Console.WriteLine($"{a} and {c}: all twenty in {full} of {many} fights, {all / Math.Max(1, full):0} s on average"); foreach (var (_, line) in good.OrderByDescending(g => g.Worth).Take(4)) Console.WriteLine(line);
}
// Looks for how hard each class has to strike and how much it has to bear so that all of them win about as often. Prints what belongs into Kit.cs.
static void Tune_(int many)
{
    var all = Kit.Classes; var last = new Dictionary<string, float>(); var sums = all.ToDictionary(c => c, _ => (M: 0f, T: 0f, W: 0f, N: 0)); for (int turn = 0; turn < 16; turn++)
    {
        var won = new ConcurrentDictionary<string, int>(); var fought = new ConcurrentDictionary<string, int>(); Parallel.ForEach(from a in all from b in all where string.CompareOrdinal(a, b) < 0 from i in Enumerable.Range(0, many) select (a, b, i), p =>
        {
            var (ca, cb) = p.i % 2 == 1 ? (p.b, p.a) : (p.a, p.b); var mix = new Random(p.i * 31 + p.a.Length + turn * 977); Super[] Three(string c) { if (p.i % 3 == 0) return Supers.Chosen(c); var s = Supers.For(c); return [s.Where(x => x.Level == 1).OrderBy(_ => mix.Next()).First(), s.Where(x => x.Level <= 2).OrderBy(_ => mix.Next()).First(), s.Where(x => x.Level == 3).OrderBy(_ => mix.Next()).First()]; }
            float skill = p.i % 2 == 0 ? 1 : 1.5f; var A = new Duelist(0, Kit.Of(ca), Three(ca)); var B = new Duelist(1, Kit.Of(cb), Three(cb)); var bout = new Bout(A, B) { IntroTime = .1f, FallenTime = .1f }; var ba = new Brain(A, skill, p.i * 7 + 1 + turn * 1009); var bb = new Brain(B, skill, p.i * 13 + 5 + turn * 1013); int n = 0; while (bout.Phase != Phase.Over && n++ < 60 * 400) { ba.Tick(Bout.Step); bb.Tick(Bout.Step); bout.Tick(); } if (bout.Winner is not { } w) return; won.AddOrUpdate(w.Class, 1, (_, x) => x + 1); foreach (string c in new[] { ca, cb }) fought.AddOrUpdate(c, 1, (_, x) => x + 1);
        });
        foreach (string c in all) last[c] = 100f * won.GetValueOrDefault(c) / Math.Max(1, fought.GetValueOrDefault(c)); Console.WriteLine($"{turn,2}: " + string.Join("  ", all.Select(c => $"{c[..4]} {last[c]:0}"))); if (turn >= 8) foreach (string c in all) { var k = Kit.Of(c); var s = sums[c]; sums[c] = (s.M + k.Might, s.T + k.Tough, s.W + last[c], s.N + 1); } float step = turn < 6 ? .0045f : .0022f; foreach (string c in all) { var k = Kit.Of(c); float f = MathF.Exp((50 - last[c]) * step); k.Might *= f; k.Tough *= f; }
    }
    foreach (string c in all) Console.WriteLine($"{c,-8} Might {sums[c].M / sums[c].N:0.000}  Tough {sums[c].T / sums[c].N:0.000}  wins {sums[c].W / sums[c].N:0}%");
}
// Does a harder computer beat an easier one?
static void Skills_()
{
    foreach (var (low, high) in new[] { (.45f, 1f), (1f, 1.6f), (.45f, 1.6f) }) { int won = 0, all = 0; Parallel.For(0, 400, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i => { string a = Kit.Classes[i % Kit.Classes.Length], c = Kit.Classes[i / Kit.Classes.Length % Kit.Classes.Length]; var x = new Duelist(0, Kit.Of(a)); var y = new Duelist(1, Kit.Of(c)); var b = new Bout(x, y) { IntroTime = .1f, FallenTime = .1f }; var bx = new Brain(x, low, i * 3 + 1); var by = new Brain(y, high, i * 5 + 2); int n = 0; while (b.Phase != Phase.Over && n++ < 60 * 400) { bx.Tick(Bout.Step); by.Tick(Bout.Step); b.Tick(); } if (b.Winner is null) return; Interlocked.Increment(ref all); if (b.Winner == y) Interlocked.Increment(ref won); }); Console.WriteLine($"skill {high} against {low}: wins {100f * won / all:0}% of {all}"); }
}

// Every class against a boss, moved by the same test player as in the duels: how often it wins, how long it takes, and what the boss strikes with. `duels boss herod 60 1`.
// How hard each boss of an act has to strike so that a hero in the armour of that act wins as often as they should: often at first, less often later, least against whoever closes the act.
static void Fit_(int act, int many, float skill)
{
    float[] wanted = [.92f, .89f, .86f, .83f, .80f, .77f, .73f]; var all = Bosses.In(act).ToArray(); foreach (var it in all)
    {
        float want = wanted[act - 1] - (it == all[^1] ? .07f : 0); var boss = it; for (int turn = 0; ; turn++)
        {
            float by = 1, step = 1.4f, won = 0, time = 0, least = 1; for (int round = 0; round < 8; round++)
            {
                var strong = boss with { Might = boss.Might * by }; int wins = 0; float sum = 0; var each = new int[Kit.Classes.Length]; object gate = new(); Parallel.For(0, many * Kit.Classes.Length, i => { int c = i % Kit.Classes.Length; var (w, t) = One_(strong, Kit.Classes[c], skill, i / Kit.Classes.Length + 100 * round); lock (gate) { if (w) { wins++; each[c]++; } sum += t; } });
                won = wins / (float)(many * Kit.Classes.Length); time = sum / (many * Kit.Classes.Length); least = each.Min() / (float)many; if (MathF.Abs(won - want) < .03f) break; if (round < 7) by *= won > want ? step : 1 / step; step = MathF.Pow(step, .75f);
            }
            float might = boss.Might * by; /* Nobody should fall to two blows, and nobody should be stroked to death: then it rests less or more, and has a little more to lose. */ if (turn < 3 && might > 1.45f) { boss = boss with { Might = 1.2f, Haste = MathF.Min(1.9f, boss.Haste * 1.28f), Bars = boss.Bars * 1.08f }; continue; } if (turn < 3 && might < .72f) { boss = boss with { Might = .85f, Haste = boss.Haste * .78f }; continue; }
            Console.WriteLine(FormattableString.Invariant($"{it.Key,-12} wants {want * 100:0}%  has {won * 100:0}% (worst class {least * 100:0}%)  {time:0} s  = {might:0.00} {boss.Haste:0.00} {boss.Bars:0.0}")); break;
        }
    }
}
static (bool Won, float Time) One_(Boss boss, string cls, float skill, int seed)
{
    var a = new Duelist(0, Kit.Of(cls)); a.Force = 1 + .10f * (boss.Act - 1); a.Takes = 1 / (1 + .055f * (boss.Act - 1)); var b = new Duelist(1, boss); var bout = new Bout(a, b, Stage.Of(boss.Realm)) { Goal = 1, Endless = true, IntroTime = .1f, FallenTime = .1f }; var me = new Brain(a, skill, seed * 7 + 1); var it = new Overlord(b, 1, seed * 13 + 5); int n = 0; while (bout.Phase != Phase.Over && n++ < 60 * 300) { me.Tick(Bout.Step); it.Tick(Bout.Step); bout.Tick(); } return (bout.Winner == a, n / 60f);
}
static void Bosses_(string key, int many, float skill)
{
    foreach (var boss in Bosses.All.Where(b => b.Ready && (key == "all" || b.Key == key)))
    {
        Console.WriteLine($"== {boss.Name}, {boss.Bars:0.0} bars"); var struck = new ConcurrentDictionary<string, (int Tried, int Met, float Damage)>(); foreach (string cls in Kit.Classes)
        {
            var times = new ConcurrentBag<float>(); int won = 0, stuck = 0, broken = 0; float left = 0, still = 0, all = 0; object gate = new();
            Parallel.For(0, many, seed =>
            {
                var a = new Duelist(0, Kit.Of(cls)); /* in the armour one has by then */ a.Force = 1 + .10f * (boss.Act - 1); a.Takes = 1 / (1 + .055f * (boss.Act - 1)); var b = new Duelist(1, boss); var bout = new Bout(a, b, Stage.Of(boss.Realm)) { Goal = 1, Endless = true, IntroTime = .1f, FallenTime = .1f }; var me = new Brain(a, skill, seed * 7 + 1); var it = new Overlord(b, 1, seed * 13 + 5); int crack = 0; bout.Heard = e => { if (e.What == What.Cracks && e.Who == b) crack++; }; int n = 0;
                while (bout.Phase != Phase.Over && n++ < 60 * 420) { me.Tick(Bout.Step); it.Tick(Bout.Step); bout.Tick(); if (float.IsNaN(a.Pos.X) || float.IsNaN(b.Pos.X)) throw new Exception($"{boss.Name} against {cls}, seed {seed}: somebody is nowhere"); lock (gate) { all++; if (b.Now == Act.Free) still++; } }
                if (bout.Winner is null) { Interlocked.Increment(ref stuck); return; } times.Add(n / 60f); lock (gate) { broken += crack; if (bout.Winner == a) { won++; left += a.Health; } } foreach (var (k, u) in b.Used) struck.AddOrUpdate(k, u, (_, x) => (x.Tried + u.Tried, x.Met + u.Met, x.Damage + u.Damage));
            });
            var t = times.Order().ToArray(); Console.WriteLine($"  {cls,-8} wins {100f * won / many,4:0}%  middle {(t.Length > 0 ? t[t.Length / 2] : 0),5:0} s  health left {(won > 0 ? left / won : 0),3:0}  broken {(float)broken / many:0.0} times  boss idle {100 * still / all:0}%{(stuck > 0 ? $"  {stuck} without end" : "")}");
        }
        foreach (var (k, u) in struck.OrderByDescending(x => x.Value.Damage)) Console.WriteLine($"     {k,-30} used {u.Tried,5}  struck {100f * u.Met / Math.Max(1, u.Tried),4:0}%  damage each {u.Damage / Math.Max(1, u.Tried),4:0.0}");
    }
}
