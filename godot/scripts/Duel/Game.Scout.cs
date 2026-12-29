using Godot;
namespace Legends;

public partial class Game
{
    /// <summary>Measures one room after the other, with two pictures of each. `--try=scout --rooms=vancleef,arugal`.</summary>
    async Task TryRooms(string[] names)
    {
        string? open = null; foreach (string name in names)
        {
            var r = Realm.All[name]; if (!System.IO.File.Exists($"{Main.Work}/world/{r.Folder}/world.json")) { GD.Print($"[rooms] {name}: not there"); continue; } ulong t = Time.GetTicksMsec(); Me.ProcessMode = ProcessModeEnum.Inherit; /* Rooms in one and the same building are all there once it is loaded. */ if (Realm?.Name != name && !(open == r.Folder && Floor(Local(r.Start[0], r.Start[1], r.Start[2]) + Vector3.Up * 3, 12) is not null)) await Enter(name, r.Start[0], r.Start[1], r.Start[2], 0); open = r.Folder; note.Text = ""; await Lift(.05f); Me.Visible = false; Me.Rig.Visible = false; Hud.Visible = false; Staged = true; foreach (var f in Foes.ToArray()) { f.Gone = true; f.Undress(); }
            var mid = Local(r.Start[0], r.Start[1], r.Start[2]); if (Floor(mid + Vector3.Up * 3, 12) is { } y) { GD.Print(FormattableString.Invariant($"[rooms] {name}: floor {y - mid.Y:0.0} from where it was looked for")); mid.Y = y; } else if (Floor(mid + Vector3.Up * 40, 100) is { } low) { mid.Y = low; GD.Print(FormattableString.Invariant($"[rooms] {name}: FLOOR AT {low:0.0}")); } else GD.Print($"[rooms] {name}: NO FLOOR"); await Measure(mid, r); for (int i = 0; i < 4; i++) { float a = i * Mathf.Pi / 2 + .4f, d = Mathf.DegToRad(24); var see = mid + Vector3.Up * 3; var way = new Vector3(Mathf.Sin(a) * Mathf.Cos(d), Mathf.Sin(d), Mathf.Cos(a) * Mathf.Cos(d)); float far = Ray(see, see + way * 27) is { } w ? w.At.DistanceTo(see) - .8f : 26; Eye.Fov = 62; Eye.LookAtFromPosition(see + way * far, see); for (int n = 0; n < 5; n++) await Frame(); if (i % 2 == 0) await Shot($"room-{name}-{i / 2}"); } GD.Print($"[rooms] {name}: done in {(Time.GetTicksMsec() - t) / 1000f:0.0} s");
        }
    }
    async Task Measure(Vector3 mid, Realm r)
    {
        const float cell = .5f; int n = (int)(Main.Number("--half", 48) / cell); var text = new System.Text.StringBuilder(); Vector3[] ways = [.. Enumerable.Range(0, 8).Select(i => new Vector3(MathF.Sin(i * Mathf.Pi / 4), 0, MathF.Cos(i * Mathf.Pi / 4)))];
        for (int z = -n; z <= n; z++) { for (int x = -n; x <= n; x++) { var p = mid + new Vector3(x * cell, 0, z * cell); float? y = Floor(p + Vector3.Up * r.Rise, r.Rise + r.Drop); if (y is not { } h) { text.Append("x "); continue; } var foot = p with { Y = h }; int shut = 0; foreach (float up in new[] { .7f, 1.5f }) foreach (var w in ways) if (Ray(foot + Vector3.Up * up, foot + Vector3.Up * up + w * .55f) is not null) { shut++; break; } text.Append(FormattableString.Invariant($"{h - mid.Y:0.00}{(shut > 0 ? "w" : "")} ")); } text.Append('\n'); if (z % 20 == 0) await Frame(); }
        System.IO.File.WriteAllText($"{Main.Work}/world/{r.Folder}/floor-{r.Name}.txt", text.ToString()); GD.Print("[scout] floor written");
    }
    /// <summary>Looks at an arena before anybody fights in it: how flat its floor is, what stands on it, and what one sees from the side. `--try=scout --realm=nagrand`.</summary>
    async Task TryScout()
    {
        if (Main.Value("--rooms") is { } list) { await TryRooms(list.Split(',')); return; }
        Me.Visible = false; Me.Rig.Visible = false; Hud.Visible = false; Staged = true; var mid = Me.GlobalPosition; if (Main.Value("--mid") is { } m) { var v = m.Split(',').Select(float.Parse).ToArray(); mid += new Vector3(v[0], 0, v[1]); if (Floor(mid + Vector3.Up * 3, 12) is { } y0) mid.Y = y0; }
        GD.Print($"[scout] {Realm.Title}, middle at {mid}"); int r = (int)Main.Number("--r", 44), step = (int)Main.Number("--step", 2);
        for (int z = -r; z <= r; z += step) { var line = new System.Text.StringBuilder(); for (int x = -r; x <= r; x += step) { var p = mid + new Vector3(x, 0, z); float? y = Floor(p + Vector3.Up * 2.2f, 8); line.Append(x == 0 && z == 0 ? '+' : y is not { } h ? ' ' : Math.Abs(h - mid.Y) < .25f ? '.' : h - mid.Y is > 0 and < 1.2f ? 'o' : h > mid.Y ? '#' : h > mid.Y - 1.2f ? '-' : '_'); } GD.Print("[map] " + line); }
        // With `--fine` it writes down the whole floor, twice a yard: how high it is, and where something stands in the way of a body.
        if (Main.Has("--fine"))
        {
            await Measure(mid, Realm); if (!Main.Has("--look")) return;
        }
        await Sleep(2); foreach (var (name, round, down, far, high) in new[] { ("side0", 0f, 8f, 11f, 1.4f), ("side90", 90f, 8f, 11f, 1.4f), ("side180", 180f, 8f, 11f, 1.4f), ("side270", 270f, 8f, 11f, 1.4f), ("wide", 30f, 18f, 40f, 2f), ("top", 0f, 80f, 90f, 0f) })
        { float a = Mathf.DegToRad(round), d = Mathf.DegToRad(down); var see = mid + Vector3.Up * high; Eye.Fov = 46; Eye.LookAtFromPosition(see + new Vector3(Mathf.Sin(a) * Mathf.Cos(d), Mathf.Sin(d), Mathf.Cos(a) * Mathf.Cos(d)) * far, see); for (int i = 0; i < 6; i++) await Frame(); await Shot($"scout-{Realm.Name}-{name}"); }
    }
    /// <summary>Runs every moment of a class without drawing it and writes down when it strikes whom, where, and how they fly. `--try=probe --hero=Warrior`.</summary>
    async Task TryProbe()
    {
        Me.Visible = false; Me.Rig.Visible = false; Staged = true; var all = Fx.Moments().Where(m => m.Class == Life.Class).ToArray(); int nr = 0; var at = Me.GlobalPosition; string F(Vector3 v) => FormattableString.Invariant($"{v.X:0.0} {v.Y:0.0} {v.Z:0.0}");
        foreach (var m in all) { nr++; m.Begin(at, 0); Vector3 Seen(Vector3 v) => new(v.Dot(m.Right), v.Y, v.Dot(m.Ahead)); GD.Print($"[probe] == {nr} {m.Name}, {m.Long:0.0} s, {m.Foes.Count} foes"); Victim.Heard = (v, what, d) => GD.Print($"[probe] {m.Clock:0.00} #{m.Foes.IndexOf(v)} {what} {(what.StartsWith("led") ? F(Seen(d - at)) : what == "fling" ? F(Seen(d)) : "")} at {F(Seen(v.At - at))}"); float far = 0; while (m.Tick(1 / 60f)) { if (Math.Abs(m.Now.Go.Z - far) > .9f) { far = m.Now.Go.Z; GD.Print($"[probe] {m.Clock:0.00} goes {F(m.Now.Go)}"); } } Victim.Heard = null; m.End(); await Frame(); await Frame(); }
    }
}
