using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The world side of the game: entering places, talking, opening, loot, experience and quests.</summary>
public partial class Game
{
    public Realm Realm = Realm.All["hellfire"]; public readonly List<FolkBody> Folk = []; public readonly List<ThingBody> Things = []; public readonly List<DropBody> Drops = []; public QuestLog Log = null!; public Life Life => Me.Rules.Life; public int Slot = 1; public Stage Stage = null!; readonly Random chance = new(); public static string SaveFolder => Main.Trying ? $"{Main.Work}saves/{Main.Value("--tag") ?? "test"}" : ProjectSettings.GlobalizePath("user://saves");
    public readonly record struct Ask(Quest Quest, bool End); Dictionary<(string, int), Ask[]> asks = []; public IEnumerable<Ask> Asks(string on, int id) => asks.GetValueOrDefault((on, id), []);
    /// <summary>While somebody talks or a curtain falls nothing may hurt the hero.</summary>
    /// <summary>The ring around the boss fight that is going on.</summary>
    public int Area => area; public Arena? Ring; bool calm; public bool Peace => !Ready || Menu.Open || Aloft || calm; public float Deep => Realm.Dungeon ? -120 : -230; Vector3 safe; float safeLeft, saveLeft = 60, lookLeft; public string Where { get; private set; } = ""; int area;
    void Learn(Life life)
    {
        Log = new(life, Data.Quests) { Changed = q => { if (Log.Ready(q)) { if (q.wants.Length > 0) { Hud.News($"{q.title}: ready to hand in", new(1, .86f, .4f)); Sounds.Play("ui/ready", null, -6); } } else for (int i = 0; i < q.wants.Length; i++) if (Log.Shown(q, i) && Log.Have(q, i) > 0) Hud.Step(q, i, Log.Line(q, i, NameOf)); } };
        IEnumerable<((string, int), Ask)> All() { foreach (var q in Log.All.Values) { foreach (var s in q.start) yield return ((((System.Text.Json.JsonElement)s[0]).GetString()!, ((System.Text.Json.JsonElement)s[1]).GetInt32()), new(q, false)); foreach (var e in q.end) yield return ((((System.Text.Json.JsonElement)e[0]).GetString()!, ((System.Text.Json.JsonElement)e[1]).GetInt32()), new(q, true)); } } asks = All().GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Select(x => x.Item2).ToArray()); life.Rose = Rose; if (life.Quests.Count == 0 && life.Done.Count == 0) foreach (int f in Errand.First) if (Log.All.TryGetValue(f, out var quest)) Log.Take(quest);
    }
    public string NameOf(string on, int id) => on switch { "item" => Goods.Name(id), "object" => Data.Things.TryGetValue(id, out var t) ? t.name : "#" + id, "event" => Log.All.TryGetValue(id, out var q) ? q.title : "", _ => Data.Kinds.TryGetValue(id, out var k) ? k.name : "#" + id };
    void Rose(int level) { Me.Rules.Fit(); Me.Rules.Health = Me.Rules.Most; Me.Rules.Power = Me.Rules.Rage ? Me.Rules.Power : Me.Rules.PowerMost; Hud.Rise(level); Sounds.Play("level", null, 2); Fx.Ring(Me.GlobalPosition, 7, new(1, .85f, .4f), .8f); Fx.Ring(Me.GlobalPosition, 4, new(1, .95f, .7f), .5f); FxLights.Add(Me.Chest, new(1, .85f, .5f), 4, 12, 1.2f, Me); }

    // ───────────── coming and going ─────────────
    /// <summary>Opens a world, or moves within the one that is open. The curtain is down all the while.</summary>
    public async Task Enter(string name, float x, float y, float z, float yaw, bool rise = false)
    {
        var next = Realm.All[name]; bool same = Land is not null && Realm == next && Place is not null; Ready = false; if (!same)
        {
            if (Land is { } old) { Stage?.End(); Place?.Clear(this); clutter.Clear(); await old.RetireWorld(); } Realm = next; Land = new() { LoadRadius = 0, PrioritizeSpawn = true, SpawnRadius = next.Near, FrameBudgetMs = 6 }; if (!Land.Open($"{Main.Work}world/{next.Folder}/world.json", out var error)) throw new InvalidDataException(error); Land.ViewDistance = next.View; if (next.Hold is { } far) Land.Hold(far.Col, far.Row, true); Land.SceneLoaded += clutter.Add; World.AddChild(Land); Eye.Far = next.View + 60;
            var at = Land.SetAnchorFromWorld(x, y); anchor = new(Land.MapCorner - y - at.X, Land.MapCorner - x - at.Z); Daylight(next); Place = new(next);
        }
        var here = Local(x, y, z); if (Me is null) throw new InvalidOperationException("no hero"); foreach (var d in Drops) if (IsInstanceValid(d)) d.QueueFree(); Drops.Clear(); Land!.PrioritizeSpawn = true; Me.Yaw = yaw; Me.Put(here); await Arrive(here); if (!same) { if (!next.Dungeon || Life.Map != name) { Life.Felled.Clear(); Life.Camp = null; } Place!.Fill(this); Stage = new Stage(this); Stage.Begin(); if (next.Dungeon) foreach (var s in Place.Spots) if (Life.Felled.Contains(s.Kind)) s.Back = 1e9; } if (rise) Me.Rise(); safe = Me.GlobalPosition; Life.Map = name; for (double most = Real + (same ? 1.6 : 3.5); Real < most && Place!.Missing(here, next.Dungeon ? 60 : 38) > 0;) { Place.Wake(this); await Frame(); } Look(1, true); Ready = true;
    }
    public async Task Travel(string name, float x, float y, float z, float yaw, string title) { if (!Ready) return; Ready = false; Locked = null; Hud.Boss = null; note.Text = title; await Fade(1, .35f); foreach (var f in Foes) f.Forget(); try { await Enter(name, x, y, z, yaw); } catch (Exception e) { GD.PrintErr(e.ToString()); note.Text = "This place could not be loaded.\n" + e.Message; if (Main.Trying) GetTree().Quit(1); return; } Keep(); await Sleep(.1); note.Text = ""; await Fade(0, .5f); }
    /// <summary>Out of a dungeon from anywhere in it, so that nobody has to walk all the way back. Not in the middle of a fight.</summary>
    public string? Leave() { if (!Realm.Dungeon) return "You are outside."; if (Foes.Any(f => f.Rules.Awake && !f.Rules.Dead)) return "Not while somebody is after you."; if (Data.Map.doors.FirstOrDefault(d => d.map == Realm.Map) is not { } d) return "There is no way out."; warm = true; var to = Realm.Of(d.to); _ = Travel(to.Name, d.land[0], d.land[1], d.land[2], d.turn + Mathf.Pi, to.Title); return null; }
    public (float X, float Y, float Z) Global(Vector3 p) => (Land!.MapCorner - p.Z - anchor.Y, Land.MapCorner - p.X - anchor.X, p.Y);
    public void Keep() { if (Slot == 0 || Match is not null || Me is null || !Ready || Main.Trying && !Main.Has("--save")) return; var (x, y, z) = Global(Me.IsOnFloor() ? Me.GlobalPosition : safe); Life.At = [x, y, z, Me.Yaw]; Saves.Keep(SaveFolder, Slot, Life); }
    /// <summary>Over the edge of the world: back to where there was ground, a little sorer.</summary>
    public void Fell() { Me.Put(safe + Vector3.Up * .3f); Me.Rules.Health = Math.Max(1, Me.Rules.Health - Me.Rules.Most * .15f); Hud.Hurt(.15f); Tell("You caught the edge", 1.6f); }

    // ───────────── inns ─────────────
    /// <summary>Where the hero wakes up after dying, and where resting is free.</summary>
    public static readonly (string Name, string Title, float X, float Y, float Z)[] Inns = [("portal", "The Stair of Destiny", -248, 940, 84.4f), ("honor", "Honor Hold", -707, 2712, 94.7f), ("thrallmar", "Thrallmar", 178, 2626, 87), ("telhamat", "Temple of Telhamat", 196, 4322, 116.4f), ("falcon", "Falcon Watch", -588, 4122, 87.4f), ("cenarion", "Cenarion Post", -318, 4715, 18.5f), ("spine", "Spinebreaker Post", -1317, 2365, 88.9f), ("expedition", "Expedition Point", -680, 1860, 67), ("maghar", "Mag'har Post", 520, 3885, 189), ("reaver", "Reaver's Fall", -29, 2140, 111.9f), ("shatter", "Shatter Point", 290, 1494, -14.6f), ("beach", "Forge Camp beach", 505, 2005, 112)];
    public (string Name, string Title, Vector3 At) Inn { get { var i = Inns.FirstOrDefault(i => i.Name == Life.Inn); if (i.Name is null) i = Inns[0]; return (i.Name, i.Title, Realm.Dungeon ? Local(Realm.Start[0], Realm.Start[1], Realm.Start[2]) : Local(i.X, i.Y, i.Z)); } }
    public bool AtRest => !Foes.Any(f => f.Rules.Awake && !f.Rules.Dead) && (Realm.Dungeon ? Me.GlobalPosition.DistanceTo(Local(Realm.Start[0], Realm.Start[1], Realm.Start[2])) < 9 || Stage.Rest is { } fire && fire.DistanceTo(Me.GlobalPosition) < 7 : Here is not null);
    (string Name, string Title, float X, float Y, float Z)? Here { get { foreach (var i in Inns) { var p = Local(i.X, i.Y, i.Z); if (new Vector2(p.X - Me.GlobalPosition.X, p.Z - Me.GlobalPosition.Z).Length() < 26) return i; } return null; } }
    public async void Rest(bool asked = false) { if (!AtRest && !asked || !Ready) return; if (!Realm.Dungeon && Here is { } h) Life.Inn = h.Name; Hud.Rested(); Ready = false; await Fade(1, .35f); Me.Rise(); Place.Reset(this); await Sleep(.25); Ready = true; Keep(); await Fade(0, .4f); Tell("You are rested. The enemies are back."); }
    public async void Fallen()
    {
        int lost = Me.Rules.Toll(); Freeze(.5f, .25f); Tell(lost > 0 ? $"You died. {Hud.Coins(lost)} are gone." : "You died.", 4); await Sleep(2.4); await Fade(1, .6f); note.Text = ""; Locked = null; Hud.Boss = null; Ready = false; if (Realm.Dungeon) { Place.Reset(this, true); if (Life.Camp is { } c) await Enter(Realm.Name, c[0], c[1], c[2] + .5f, Me.Yaw, true); else await Enter(Realm.Name, Realm.Start[0], Realm.Start[1], Realm.Start[2], Realm.Turn + Mathf.Pi, true); } else { var i = Inns.FirstOrDefault(i => i.Name == Life.Inn); if (i.Name is null) i = Inns[0]; foreach (var f in Foes) f.Forget(); await Enter("hellfire", i.X, i.Y, i.Z, 0, true); } Me.Rise(); Keep(); await Fade(0, .7f);
    }

    // ───────────── what one can do here ─────────────
    public sealed record Offer(string Text, Vector3 At, Action Do, bool Hold = false); public Offer? Near { get; private set; } float busy; string busyWith = ""; Action? busyDone; public (string What, float Share)? Busy => busy > 0 ? (busyWith, 1 - busy / busyLong) : null; float busyLong = 1; bool warm; FolkBody? walker; FoeBody? guest;
    /// <summary>Everything that belongs to the world happens here, once a frame.</summary>
    void Live(float dt)
    {
        if (Aloft) { Glide(dt); Life.Played += dt; Near = null; return; } Stage.Tick(dt); var me = Me.GlobalPosition; safeLeft -= dt; if (safeLeft <= 0 && Me.IsOnFloor() && Me.GlobalPosition.Y > Deep + 30) { safeLeft = 1; safe = me; } saveLeft -= dt; if (saveLeft <= 0) { saveLeft = 60; Keep(); } Life.Played += dt;
        if (busy > 0) { busy -= dt; if (Me.Moving.Length() > 2.5f && busyLong - busy > .35f || Me.Rules.Now is not Doing.Free || Me.Rules.Calm < .2f) { busy = 0; busyDone = null; Me.Rig.Stop(); } else if (busy <= 0) { var d = busyDone; busyDone = null; Me.Rig.Stop(); d?.Invoke(); } }
        if (Realm.Dungeon == false) { var (x, y, _) = Global(me); int a = Data.AreaAt(x, y); if (a != area && a != 0) { area = a; string n = Data.AreaName(a); if (n != Where) { Where = n; Hud.Place(n); } foreach (var h in Flights) if (Flat(h.X, h.Y) < 40 && Life.Flights.Add(h.Inn)) { Hud.News("New flight point: " + h.Title, new(.7f, .9f, 1)); Sounds.Play("ui/fly", null); } } } else if (Where != Realm.Title) { Where = Realm.Title; Hud.Place(Where); }
        foreach (var d in Data.Map.doors) if (d.map == Realm.Map && (d.to is 542 or 543 || Realm.Dungeon)) { var p = Local(d.at[0], d.at[1], d.at[2]); if (new Vector2(p.X - me.X, p.Z - me.Z).Length() < 3.2f && Math.Abs(p.Y - me.Y) < 6) { if (!warm) { warm = true; var to = Realm.Of(d.to); _ = Travel(to.Name, d.land[0], d.land[1], d.land[2], d.turn + Mathf.Pi, to.Title); } return; } } warm = false;
        Rite(); foreach (var e in Errand.All) if (e.How == "reach" && Log.Has(e.Quest) && Flat(e.X, e.Y) < e.Wide) Log.Happened(e.Quest); if (walker is { } w) { if (!IsInstanceValid(w) || !Log.Has(9375)) walker = null; else if (w.Walk(dt)) { walker = null; Log.Happened(9375); w.Stay(); } }
        lookLeft -= dt; if (lookLeft <= 0) { lookLeft = .1f; Near = Seek(); }
    }
    float Flat(float x, float y) { var p = Local(x, y, 0); return new Vector2(p.X - Me.GlobalPosition.X, p.Z - Me.GlobalPosition.Z).Length(); } bool Calm => !Foes.Any(f => f.Rules.Awake && !f.Rules.Dead && f.GlobalPosition.DistanceTo(Me.GlobalPosition) < 16);
    Offer? Seek()
    {
        if (!Ready || Me.Rules.Dead || Menu.Open || busy > 0) return null; var me = Me.GlobalPosition; bool calm = Calm; Offer? best = null; float least = 99; void Try(float far, float reach, Func<Offer> make) { if (far < reach && far < least) { least = far; best = make(); } }
        foreach (var e in Errand.All)
        {
            if (!Log.Has(e.Quest) || Log.Ready(Log.All[e.Quest])) continue; var q = Log.All[e.Quest]; if (e.How is "call" or "read" or "rite") { if (e.Who.Length > 0 && Foes.Any(f => !f.Rules.Dead && e.Who.Contains(f.Rules.Kind))) continue; Try(Flat(e.X, e.Y) <= e.Wide ? .6f : 99, 3.1f, () => new(e.Prompt, me + Vector3.Up * 2, () => Work(e.Prompt, 1.4f, () => Carry(e)))); }
            else if (e.How == "turn") foreach (var f in Foes) if (f.Rules.Kind == e.Who[0] && !f.Rules.Dead) Try(f.GlobalPosition.DistanceTo(me) * .3f, e.Wide * .3f, () => new(e.Prompt, f.Top, () => { var at = f.GlobalPosition; Fx.Burst("Renew", f.Chest, 1.4f); f.Gone = true; f.Undress(); Call(e.Who[1], at, 0); })); else { }
            else if (e.How == "sortie") { foreach (var f in Folk) if (e.Who.Contains(f.Kind)) Try(f.GlobalPosition.DistanceTo(me) * .2f, 1f, () => new(e.Prompt, f.Top, () => { f.Greet(); Sortie(e); })); }
            else if (e.How == "escort" && walker is null) foreach (var f in Folk) if (e.Who.Contains(f.Kind)) Try(f.GlobalPosition.DistanceTo(me) * .2f, .9f, () => new(e.Prompt, f.Top, () => { walker = f; f.Lead(Local(e.X, e.Y, e.Z)); Tell("She comes along. Keep her safe.", 3); }));
        }
        if (calm) foreach (var f in Folk) { if (f.Rig is null) continue; float far = f.GlobalPosition.DistanceTo(me); if (far > 5) continue; if (Log.Seeks("creature", f.Kind) && !f.Helped) Try(far * .4f, 1.6f, () => new(Log.Active.FirstOrDefault(q => q.wants.Any(w => w.on == "creature" && w.id == f.Kind)) is { gives: > 0 } give && Goods.All.ContainsKey(give.gives) ? $"Use {Goods.Name(give.gives)} on {f.Name_}" : $"Help {f.Name_}", f.Top, () => Work("Helping", 1.1f, () => { if (IsInstanceValid(f)) { f.Helped = true; f.Greet(); Fx.On(f.Rig!, "Renew", f.Rig!, 1); } Log.Used("creature", f.Kind); }))); else if (f.Useful) Try(far * (f.Sign is "?" or "!" ? .55f : 1), 4.4f, () => new($"Talk to {f.Name_}", f.Top, () => { f.Greet(); Menu.Talk(f); })); }
        foreach (var t in Things)
        {
            float far = t.GlobalPosition.DistanceTo(me); if (far > 6) continue; if (t.Kind == Stage.Lever) { if (Stage.CanPull) Try(far * .3f, 1.7f, () => new("Pull the lever", t.GlobalPosition + Vector3.Up * 2, () => Work("Pulling", .8f, Stage.Pull))); continue; } bool quest = t.Quest; if (Asks("object", t.Kind).Any(a => a.End ? Log.Has(a.Quest.Id) : Log.Offered(a.Quest))) { if (calm) Try(far, 4.5f, () => new($"Look at {t.What.name}", t.GlobalPosition + Vector3.Up * 1.6f, () => Menu.Talk(t))); }
            else if (Log.Seeks("object", t.Kind)) { if (!t.Empty) Try(far * .5f, 2.4f, () => new($"Use {t.What.name}", t.GlobalPosition + Vector3.Up * 1.4f, () => Work("Working", 1.2f, () => { Log.Used("object", t.Kind); Fx.Burst("Fireball", t.GlobalPosition + Vector3.Up, 1); Sounds.Play("coin", t.GlobalPosition); if (Data.Lying.Count(l => l.kind == t.Kind) > 1) t.Empty = true; }))); } else if (t.Wanted && t.What.type is 3 or 10) Try(far, 3.6f, () => new(t.What.type == 3 && !t.What.name.Contains("Chest") ? $"Take {t.What.name}" : $"Open {t.What.name}", t.GlobalPosition + Vector3.Up * 1.3f, () => Work("Opening", .9f, () => Opened(t))));
        }
        foreach (var m in marks) if (Log.Seeks("creature", m.Kind)) Try(m.At.DistanceTo(me) * .4f, 4.4f, () => new(MarkWord(m.Kind), m.At + Vector3.Up * 2, () => Work("Working", 1.4f, () => { Log.Used("creature", m.Kind); Fx.Blaze(m.At, 5); Fx.Burst("Fireball", m.At + Vector3.Up * 2, 2); Shake(.3f); })));
        return best;
    }
    (int Kind, Vector3 At)[] marks = []; string MarkWord(int kind) { var q = Log.Active.FirstOrDefault(q => q.wants.Any(w => w.on == "creature" && w.id == kind)); return q is { gives: > 0 } ? $"Use {Goods.Name(q.gives)}" : "Set it on fire"; }
    void FindMarks() => marks = [.. Data.Spawns.Where(s => s.map == Realm.Map && Data.Kinds.TryGetValue(s.kind, out var k) && k.side == "mark").Select(s => (s.kind, Local(s.at[0], s.at[1], s.at[2])))];
    void Work(string what, float time, Action done) { busy = busyLong = time; busyWith = what; busyDone = done; Me.Rig.Strike(["UseStandingLoop", "UseStandingStart", "Loot", "EmoteWork", "SpellCastOmni"], time * .5f, time + .2f, true); }
    (Errand What, List<FoeBody> Who)? rite; void Rite() { if (rite is not { } r || r.Who.Count < r.What.Count) return; if (r.Who.All(f => IsInstanceValid(f) && f.Rules.Dead || f.Rules.Dead)) { rite = null; Log.Used("creature", r.What.Gives); Fx.Ring(Me.GlobalPosition, 7, Fx.Colour(School.Holy), .8f); Fx.Burst("Renew", Me.Chest, 1.6f); } }
    void Carry(Errand e) { if (e.How is "call" or "rite") { List<FoeBody> who = []; if (e.How == "rite") rite = (e, who); for (int i = 0; i < e.Count; i++) Call(e.Who[0], Me.GlobalPosition + Me.Ahead.Rotated(Vector3.Up, (i - (e.Count - 1) / 2f) * .8f) * (e.How == "rite" ? 4 : 8), .5f + i * (e.How == "rite" ? .9f : 0), who); return; } if (e.Gives > 100000 || Goods.All.ContainsKey(e.Gives) && Log.Needs(e.Gives)) { Life.Add(e.Gives); Log.Got(e.Gives); Hud.Got(e.Gives, 1); } else Log.Used("creature", e.Gives); Fx.Ring(Me.GlobalPosition, 5, new(.8f, .9f, 1), .6f); }
    void Call(int kind, Vector3 at, float delay, List<FoeBody>? list = null) { at = Ground(at); Fx.Ring(at, 4, Fx.Colour(School.Shadow), .6f); Fx.Area("Rain of Fire", at, 1, false); GetTree().CreateTimer(delay + .05f, false).Timeout += () => { if (!Ready) return; var f = Place.Add(this, kind, at, Mathf.Atan2(Me.GlobalPosition.X - at.X, Me.GlobalPosition.Z - at.Z), (int)GD.Randi() & 0xffff, []); f.Dress(); f.Rules.Wake(); list?.Add(f); }; }
    /// <summary>A place with firm ground near a wanted one that the hero can see, or right beside the hero.</summary>
    public Vector3 Ground(Vector3 want) { var me = Me.GlobalPosition; for (int i = 0; i < 25; i++) { float r = i == 0 ? 0 : 1.5f + i * .28f, a = i * 2.4f; var at = want + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; at.Y = me.Y; if (Floor(at + Vector3.Up * 3, 8) is { } y && Math.Abs(y - me.Y) < 4.5f && Sees(Me.Eyes, new(at.X, y + 1.5f, at.Z))) return new(at.X, y, at.Z); } float b = GD.Randf() * Mathf.Tau; return me + new Vector3(Mathf.Cos(b), .3f, Mathf.Sin(b)) * .8f; }
    public void Interact() { if (Near is { } n && Ready && !Menu.Open) { Near = null; lookLeft = .25f; n.Do(); } }

    // ───────────── loot ─────────────
    static readonly Dictionary<string, (int, int)[]> brews = new() { ["Felweed"] = [(13446, 3)], ["Dreaming Glory"] = [(13444, 3), (13446, 1)], ["Dreamfoil"] = [(6149, 3)], ["Golden Sansam"] = [(3928, 4)], ["Mountain Silversage"] = [(3928, 2), (6149, 2)] };
    void Opened(ThingBody t)
    {
        t.Empty = true; var c = Life.Calling; bool any = false; foreach (int i in t.Inside().Distinct()) if (Log.Needs(i) && chance.NextSingle() * 100 < (Errand.Carried.FirstOrDefault(x => x.Item == i) is { Chance: > 0 } k ? k.Chance : 100)) { Gain(i, 1); any = true; }
        // Plants are not sold here: the hero brews them on the spot.
        if (brews.TryGetValue(t.What.name, out var b)) { foreach (var (id, n) in b) Gain(id, n); any = true; Sounds.Play("roll", t.GlobalPosition, -8); } if (t.What.name.Contains("Chest") || t.What.name.Contains("Cache") || t.What.name.Contains("Stash")) { int gold = 900 + chance.Next(1800); Me.Rules.Gold += gold; Hud.Loot(gold); Sounds.Play("coin", t.GlobalPosition); int id = Loot.Random(Life.Level, chance.NextSingle() < .3f ? 3 : 2, c, chance); if (id > 0) Fall(Forge.Make(id, chance, Forge.Tier(chance, .6f), c), t.GlobalPosition); Gain(22829, 2); any = true; if (Realm.Dungeon) Life.Opened.Add(t.Lying.Lies.guid); } if (!any) Hud.News("Nothing in it", new(.8f, .78f, .74f));
    }
    public void Gain(int id, int n) { int got = Life.Add(id, n); if (got > 0) { Hud.Got(id, got); Log.Got(id); } else Hud.News($"You cannot carry more {Goods.Name(id)}", new(1, .5f, .4f)); }
    void Fall(Item i, Vector3 at) { var d = new DropBody(i, at); Drops.Add(d); World.AddChild(d); }
    public void PickUp(Item i) { if (!Life.Add(i)) { Hud.News("Your bags are full", new(1, .5f, .4f)); return; } Hud.Got(i); Sounds.Play("coin", null, -4); }
    /// <summary>Quests that nobody gives: a letter or a shard in the pocket of a dead enemy begins them. The item with each of them.</summary>
    (Quest Quest, int Item)[]? letters; public (Quest Quest, int Item)[] Letters => letters ??= [.. Log.All.Values.SelectMany(q => q.start.Where(e => ((System.Text.Json.JsonElement)e[0]).GetString() == "item").Select(e => (q, ((System.Text.Json.JsonElement)e[1]).GetInt32())))];
    void Letter(int kind, int table)
    {
        foreach (var (q, item) in Letters) { if (!Log.Offered(q) || Life.Quests.Count >= QuestLog.Most) continue; float often = Errand.Carried.FirstOrDefault(x => x.Item == item && x.Living && x.From.Contains(kind)) is { Chance: > 0 } k ? k.Chance : Data.Loot.Creatures.TryGetValue(table, out var t) && t.FirstOrDefault(l => l.item == item) is { } l ? Data.Spawns.Count(s => s.kind == kind) < 4 ? 100 : Math.Max(28, l.chance) : 0; if (chance.NextSingle() * 100 >= often || Log.Take(q) is not null) continue; if (q.wants.Any(w => w.kind == "item" && w.id == item) && Life.Count(item) == 0) Gain(item, 1); Hud.News($"A new quest: {q.title}", new(1, .86f, .4f)); Tell($"{Goods.Name(item)}: it begins a new quest", 4); Sounds.Play("ui/quest", null, -4); }
    }
    /// <summary>What a dead enemy leaves: experience, money, things for quests and talents, and gear that lies there and shines.</summary>
    public void Reward(FoeBody f, bool brief)
    {
        var c = f.Kind; int kind = f.Rules.Kind; bool boss = f.Rules.Breed.Boss && !f.Rules.Breed.Small, elite = !boss && (c.rank > 0 || f.Rules.Breed.Small); Log.Killed(kind, Data.Credit.GetValueOrDefault(kind, [])); foreach (var x in Errand.Carried) if (x.Living && x.From.Contains(kind) && Log.Needs(x.Item) && chance.Next(100) < x.Chance) Gain(x.Item, 1); foreach (int i in Data.Loot.Wanted(c.loot, Log.Needs, chance).ToArray()) Gain(i, 1); Letter(kind, c.loot); if (brief) return;
        int xp = Life.ForFoe(f.Rules.Level, elite, boss); if (xp > 0 && Life.Level < Life.LastLevel) { Life.Learn(xp); Hud.Xp(xp); } if (c.type is not (1 or 10) || boss) { int gold = Loot.Coins(f.Rules.Level, elite, boss, chance); Me.Rules.Gold += gold; Hud.Loot(gold); Sounds.Play("coin", f.GlobalPosition, -8); }
        foreach (int i in Data.Loot.Stuff(c.loot, chance)) Gain(i, 1); if (boss || elite && chance.NextSingle() < .6f || chance.NextSingle() < .05f) Gain(Talents.Motes[2 + chance.Next(5)], boss ? 3 : 1); if (chance.NextSingle() < (boss ? 1 : elite ? .4f : .10f)) Gain(chance.NextSingle() < .7f || Me.Rules.Rage ? Life.Level < 62 ? 13446 : 22829 : 13444, boss ? 5 : 1);
        foreach (var i in Data.Loot.Gear(c.loot, f.Rules.Level, elite, boss, Life.Calling, Me.Rules.Style.Luck, chance)) Fall(i, f.GlobalPosition);
    }
    // ───────────── where to ─────────────
    readonly Dictionary<int, (string Key, (float X, float Y, float R)[] At)> goals = [];
    /// <summary>Who or what gives something that a quest asks for.</summary>
    public static List<(string On, int Id)> Sources(Want w)
    {
        var l = new List<(string, int)>(); if (w.kind == "kill" || w.kind is "use" or "object" && w.on != "object") { l.Add(("creature", w.id)); foreach (var (k, c) in Data.Credit) if (c.Contains(w.id)) l.Add(("creature", k)); foreach (var (k, o) in Errand.Same) if (o == w.id) l.Add(("creature", k)); return l; } if (w.kind is "use" or "object") { l.Add(("object", w.id)); return l; } if (w.kind != "item") return l;
        foreach (var c in Errand.Carried) if (c.Item == w.id) l.AddRange(c.From.Select(f => (c.Living ? "creature" : "object", f))); if (l.Count > 0) return l; foreach (var (k, c) in Data.Kinds) if (Data.Loot.Creatures.TryGetValue(c.loot, out var t) && t.Any(x => x.item == w.id)) l.Add(("creature", k)); foreach (var (k, t) in Data.Things) if (t.type == 3 && Data.Loot.Objects.TryGetValue(t.data[1], out var o) && o.Any(x => x.item == w.id)) l.Add(("object", k)); if (l.Count == 0) foreach (var (k, i) in Data.Shops) if (i.Contains(w.id)) l.Add(("shop", k)); return l;
    }
    /// <summary>Where something for a quest can be found: middle and width of up to six places, in the numbers of the map. What lies in a dungeon is at its door while the hero is outside.</summary>
    public IEnumerable<(float X, float Y, float R)> Goals(Quest q)
    {
        bool ready = Log.Ready(q); string key = Realm.Map + (ready ? "!" : string.Concat(Enumerable.Range(0, q.wants.Length).Select(i => Log.Met(q, i) ? '1' : '0'))); if (goals.TryGetValue(q.Id, out var had) && had.Key == key) return had.At; var at = new List<(int Map, float X, float Y)>(); void Who(int k) { foreach (var s in Data.Spawns) if (s.kind == k) at.Add((s.map, s.at[0], s.at[1])); foreach (var g in Errand.Guests) if (g.Kind == k) at.Add((530, g.X, g.Y)); } void What(int k) { foreach (var s in Data.Lying) if (s.kind == k) at.Add((s.map, s.at[0], s.at[1])); }
        if (ready) foreach (var e in q.end) { int n = ((System.Text.Json.JsonElement)e[1]).GetInt32(); if (((System.Text.Json.JsonElement)e[0]).GetString() == "object") What(n); else Who(n); }
        else
        {
            foreach (var e in Errand.All.Where(e => e.Quest == q.Id)) if (e.How is not ("turn" or "sortie")) at.Add((530, e.X, e.Y)); else Who(e.Who[0]);
            if (!Errand.All.Any(e => e.Quest == q.Id && e.How == "sortie")) for (int i = 0; i < q.wants.Length; i++) if (!Log.Met(q, i)) foreach (var (on, id) in Sources(q.wants[i])) if (on == "object") What(id); else Who(id);
        }
        // Somewhere else: the way leads to the door.
        for (int i = 0; i < at.Count; i++) if (at[i].Map != Realm.Map) { var d = Realm.Dungeon ? Data.Map.doors.FirstOrDefault(d => d.map == Realm.Map) : Data.Map.doors.FirstOrDefault(d => d.map == 530 && d.to == at[i].Map); if (d is not null) at[i] = (Realm.Map, d.at[0], d.at[1]); else { at.RemoveAt(i--); } }
        var made = new List<(float X, float Y, float R)>(); var left = at.Distinct().ToList(); const float wide = 130; while (left.Count > 0 && made.Count < 6) { var mid = left.Count > 300 ? left[left.Count / 2] : left.MaxBy(a => left.Count(b => MathF.Abs(a.X - b.X) + MathF.Abs(a.Y - b.Y) < wide)); var near = left.Where(b => MathF.Abs(mid.X - b.X) + MathF.Abs(mid.Y - b.Y) < wide).ToArray(); float x = near.Average(n => n.X), y = near.Average(n => n.Y); made.Add((x, y, near.Max(n => MathF.Sqrt((n.X - x) * (n.X - x) + (n.Y - y) * (n.Y - y))))); left.RemoveAll(near.Contains); }
        var got = made.ToArray(); goals[q.Id] = (key, got); return got;
    }
    /// <summary>A quest has been handed in: some of them change what is there.</summary>
    public void Finished(Quest q) { goals.Clear(); Me.Rules.Fit(); Keep(); }
    /// <summary>Flight points: who has been somewhere can fly there. Two of them float in the air, and one has to be sent there first.</summary>
    public static readonly (string Inn, string Title, float X, float Y, float Z, int[] Sent)[] Flights = [("portal", "The Stair of Destiny", -327, 1020, 54.3f, []), ("honor", "Honor Hold", -673, 2717, 94.4f, []), ("thrallmar", "Thrallmar", 228, 2633, 87.7f, []), ("telhamat", "Temple of Telhamat", 199, 4241, 121.8f, []), ("falcon", "Falcon Watch", -587, 4101, 91.5f, []), ("spine", "Spinebreaker Post", -1316, 2358, 89, []), ("reaver", "Reaver's Fall", -29, 2126, 111.5f, [10129, 10208]), ("shatter", "Shatter Point", 279, 1486, -15.1f, [10340]), ("beach", "Forge Camp beach", 509, 1989, 109.6f, [10382])];
    public bool CanFly(int i) => Life.Flights.Contains(Flights[i].Inn) || Flights[i].Sent.Any(q => Log.Has(q) || Log.Done(q));
}

/// <summary>A piece of gear that lies on the ground and shines in the colour of its worth. Whoever walks over it has it.</summary>
public partial class DropBody : Node3D
{
    readonly Item item; readonly Vector3 from; Vector3 to; readonly int row; float age; Label3D name = null!; static Game G => Game.It; public DropBody(Item i, Vector3 at) { item = i; from = at + Vector3.Up; Position = from; row = G.Drops.Count(d => IsInstanceValid(d) && d.from.DistanceTo(from) < 4); float a = row * 2.4f + GD.Randf() * .5f; to = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (1.4f + row * .28f + GD.Randf() * .4f); PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    public static Color Tone(int q) => q switch { 0 => new(.62f, .62f, .62f), 1 => new(.95f, .95f, .95f), 2 => new(.25f, .95f, .22f), 3 => new(.22f, .55f, 1), 4 => new(.72f, .32f, 1), _ => new(1, .55f, .12f) };
    public override void _Ready() { if (G.Floor(to + Vector3.Up * 2, 6) is { } y) to.Y = y; else to = from + Vector3.Down; int q = item.Quality; AddChild(Fx.Spark(Tone(q), q >= 4 ? 4.6f : q == 3 ? 3.2f : 2, q >= 4 ? .34f : .22f)); if (Cast.Items.TryGetValue("item-" + item.Id, out var look) && look.weapon && Cast.Held("item-" + item.Id) is { } n) { n.RotationDegrees = new(0, GD.Randf() * 360, 90); n.Position = Vector3.Up * .12f; AddChild(n); } AddChild(name = new Label3D { Text = item.Name, Font = Hud.Letters, FontSize = 44, OutlineSize = 12, PixelSize = .006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Tone(q), Position = Vector3.Up * (1 + row % 4 * .42f), NoDepthTest = true, Visible = false }); if (q >= 4) { Sounds.Play("level", GlobalPosition, -8); G.Freeze(.12f, .3f); } }
    public override void _Process(double delta) { age += (float)delta; float k = Math.Min(1, age / .45f); Position = from.Lerp(to, k) + Vector3.Up * MathF.Sin(k * Mathf.Pi) * 1.4f; if (k < 1) return; float far = GlobalPosition.DistanceTo(G.Me.GlobalPosition); name.Visible = far < 13; if (far < 2 && !G.Me.Rules.Dead && G.Ready && G.Life.Gear.Count < Life.Room) { G.PickUp(item); G.Drops.Remove(this); QueueFree(); } else if (age > 300) { G.Drops.Remove(this); QueueFree(); } }
}
