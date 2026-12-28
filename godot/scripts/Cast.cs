using System.Text.Json;
using Arpg.Client.World;
using Arpg.Core;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What a weapon or piece of armour looks like. Its model is in the gear pack under the same name.</summary>
public sealed record Look(int entry, string name, string slot, int kind, int sort, bool weapon);

/// <summary>Real models from the 2.4.3 client: heroes with what they wear, and creatures with what they hold.</summary>
public static class Cast
{
    static RegionPack heroes = null!, mounts = null!; static RegionPack[] creatures = []; static PackGear gear = null!; static PackAppearance looks = null!; static readonly Dictionary<string, PackCharacter> bodies = []; static readonly Queue<string> order = new(); public static Dictionary<string, Look> Items = []; static Task? reading;
    static T Need<T>(T? v, string? error) where T : class => v ?? throw new InvalidDataException(error);
    public static Task Prepare() => reading ??= Task.Run(() =>
    {
        RegionPack Open(string n) => Need(RegionPack.Open(Main.Work + "packs/" + n, out var e, verifyOnRead: false), e);
        heroes = Open("heroes");
        mounts = Open("mounts");
        string game = Main.Work + "game/";
        bool arena = File.Exists(game + "arena-items.json");
        creatures = arena ? [Open("spirits")] : [Open("hellfire-creatures"), Open("hellfire-creatures-2")];
        gear = Need(PackGear.Open(Main.Work + (arena ? "packs/arena-gear" : "packs/hellfire-gear"), out var e1), e1);
        looks = Need(PackAppearance.Open(Main.Work + "packs/heroes", out var e2), e2);
        if (File.Exists(game + "creation.json")) looks.LoadCreationOptions(game + "creation.json");
        CharacterGeosetRules.Helmets = JsonSerializer.Deserialize<Dictionary<int, uint[][]>>(File.ReadAllText(game + "helmets.json"))!;
        if (arena)
        {
            Goods.Fill(JsonSerializer.Deserialize<Dictionary<int, Base>>(File.ReadAllText(game + "arena-items.json"))!);
            Items = Goods.All.Values.Where(b => b.Gear).ToDictionary(b => $"item-{b.Id}",
                b => new Look(b.Id, b.name, Slots.Of(b.slot).ToString(), b.slot, b.sub, b.Weapon));
        }
        else
        {
            using var d = JsonDocument.Parse(File.ReadAllText(game + "items.json"));
            Items = d.RootElement.GetProperty("items").Deserialize<Dictionary<string, Look>>()!;
            Data.Read();
        }
    });
    // Cached prototypes never enter the scene tree, so Godot cannot free them on quit.
    public static void Release()
    {
        foreach (var model in things.Values) model?.Free();
        things.Clear();
        foreach (var body in bodies.Values) body.Dispose();
        bodies.Clear();
        foreach (var task in coming.Values) if (task.IsCompletedSuccessfully) task.Result.Dispose();
        coming.Clear();
        gear?.Dispose();
        PackGltfCache.Clear();
        AssetCache.Clear();
    }

    static PackCharacter Body(RegionPack pack, string id) { if (bodies.TryGetValue(id, out var b)) return b; return bodies[id] = PackCharacter.FromPack(pack, Need(pack.Find(id), "There is no " + id)); }
    public static PackAppearance Looks => looks;
    /// <summary>What of the hero's gear can be seen. Rings and the like have no look.</summary>
    public static string[] Worn(Life l) => [.. l.Worn.Where(w => w.Key is not (Slot.Ranged or Slot.Neck or Slot.Ring or Slot.Ring2 or Slot.Trinket or Slot.Trinket2)).Select(w => "item-" + w.Value.Id).Where(Items.ContainsKey)];
    static string Seen(string race) => race == "Undead" ? "Scourge" : race;
    /// <summary>The look as it can really be made for these people.</summary>
    public static AppearanceReference Reference(Life l) { AppearanceReference Ask(string race) => looks.Normalize(new() { Race = race, Sex = l.Sex, SkinId = l.Look[0], FaceId = l.Look[1], HairStyleId = l.Look[2], HairColorId = l.Look[3], FacialHairId = l.Look[4] }); try { return Ask(l.Race); } catch (KeyNotFoundException) { return Ask(Seen(l.Race)); } }
    public static CharacterInstance Hero(Life l) => Hero(l, Worn(l));
    public static CharacterInstance Hero(Life l, string[] worn)
    {
        AppearanceReference Ask(string race) => looks.Normalize(new() { Race = race, Sex = l.Sex, SkinId = l.Look[0], FaceId = l.Look[1], HairStyleId = l.Look[2], HairColorId = l.Look[3], FacialHairId = l.Look[4] }); var look = Ask(l.Race); string Id(string race) => $"models/heroes/{race.ToLowerInvariant().Replace(' ', '-')}-{l.Sex.ToLowerInvariant()}"; string id = Id(l.Race); if (heroes.Find(id) is null) { id = Id(Seen(l.Race)); look = Ask(Seen(l.Race)); }
        return Ready(Body(heroes, id).Instantiate("natural", gear, worn, looks, look, preview: true));
    }
    /// <summary>A weapon by itself, to lie on the ground.</summary>
    public static Node3D? Held(string id) { if (gear.FloorAsset(id) is not { } asset) return null; var n = gear.Model(asset); VanillaWorldMaterials.Apply(n, true); return n; }
    public static bool Known(int display) => creatures.Any(p => p.Find($"models/vanilla/creature/{display}") is not null);
    static readonly Dictionary<string, Task<PackCharacter>> coming = []; static readonly HashSet<string> broken = []; public static int Coming => coming.Count;
    /// <summary>Whether a body is ready to be put into the world. If not, it is made in the background, so that nobody who comes into view holds up the picture. At most `most` at once.</summary>
    public static bool Soon(int display, int most = 3)
    {
        // Whoever is done moves in, also when the hero has long gone elsewhere. Otherwise the finished ones would block the queue.
        foreach (var (n, t) in coming.Where(c => c.Value.IsCompleted).ToArray()) { coming.Remove(n); if (!t.IsCompletedSuccessfully) { GD.PushWarning($"{n}: {t.Exception?.InnerException?.Message}"); broken.Add(n); } else if (bodies.ContainsKey(n)) t.Result.Dispose(); else { Mind(n); bodies[n] = t.Result; } }
        string id = $"models/vanilla/creature/{display}"; if (bodies.ContainsKey(id) || broken.Contains(id)) return true; if (coming.ContainsKey(id) || coming.Count >= most) return false; if (creatures.FirstOrDefault(p => p.Find(id) is not null) is not { } pack) return true; coming[id] = PackCharacter.PrepareCreature(pack, pack.Find(id)!); return false;
    }
    /// <summary>The same question without asking for it; whoever is done in the background moves in.</summary>
    public static bool Ready_(int display) { string id = $"models/vanilla/creature/{display}"; if (coming.TryGetValue(id, out var t) && t.IsCompleted) Soon(display); return bodies.ContainsKey(id) || broken.Contains(id) || !Known(display); }
    static void Mind(string id) { order.Enqueue(id); if (order.Count > 80 && bodies.Remove(order.Dequeue(), out var old)) old.Dispose(); }
    public static CharacterInstance? Creature(int display, IReadOnlyList<string> held, float size = 1)
    {
        string id = $"models/vanilla/creature/{display}"; if (creatures.FirstOrDefault(p => p.Find(id) is not null) is not { } pack) return null; if (!bodies.ContainsKey(id)) Mind(id); var a = Body(pack, id).Instantiate("natural"); Ready(a); if (size > 0 && Math.Abs(size - 1) > .01f) a.Root.Scale *= size;
        for (int i = 0; i < held.Count; i++)
        {
            if (!Items.TryGetValue(held[i], out var item) || gear.FloorAsset(held[i]) is not { } asset) continue; bool bow = item.slot == "Ranged", shield = item.kind == 14; int socket = shield ? 0 : bow ? 2 : i == 0 ? 1 : 2; if (i > 0 && !bow && !shield && a.Root.FindChild("held2", true, false) is not null) continue;
            if (a.Root.FindChild("Attachment_" + socket, true, false) is not { } hand) continue; var n = gear.Model(asset); n.Name = "held" + socket; n.SetMeta("gear_slot", socket == 1 ? "MainHand" : "OffHand"); hand.AddChild(n); VanillaWorldMaterials.Apply(n, true);
        }
        return a;
    }
    /// <summary>Animals to ride and totems.</summary>
    public static CharacterInstance? Mount(int display) { string id = $"models/vanilla/creature/{display}"; return mounts.Find(id) is null ? null : Ready(Body(mounts, id).Instantiate("natural")); }
    static CharacterInstance Ready(CharacterInstance a) { VanillaWorldMaterials.Apply(a.Root, true); a.Root.Scale = Vector3.One * a.Scale; return a; }
    // ───────────── things that lie about ─────────────
    static readonly Dictionary<int, Node3D?> things = [];
    public static Node3D? Thing(int display)
    {
        if (!things.TryGetValue(display, out var n)) { string f = $"{Main.Work}game/things/{display}.glb"; if (File.Exists(f)) { using var doc = new GltfDocument(); using var state = new GltfState(); if (doc.AppendFromFile(f, state) == Error.Ok) { n = (Node3D)doc.GenerateScene(state); VanillaWorldMaterials.Apply(n, true); } } things[display] = n; } return n?.Duplicate() as Node3D;
    }
}

/// <summary>Everything the game knows from the server's database, read once behind the curtain.</summary>
public static class Data
{
    public sealed record Spawn(int guid, int kind, int map, float[] at, float turn, int area, float roam, float[][] path); public sealed record Thing(string name, int type, int display, float size, int[] data, int flags); public sealed record Lies(int guid, int kind, int map, float[] at, float turn); sealed record Objects(Dictionary<int, Thing> kinds, Lies[] spawns);
    public sealed record Area(string name, float[] at); public sealed record Flight(int id, string name, float[] at); public sealed record Door(int map, float[] at, int to, float[] land, float turn); public sealed record Places(float[] bounds, Dictionary<int, Area> areas, Flight[] flights, Door[] doors, float[][] graves, int[][] cells); sealed record Tables(Dictionary<int, Loot.Line[]> creatures, Dictionary<int, Loot.Line[]> objects, Dictionary<int, Loot.Line[]> shared);
    public static Dictionary<int, Creature> Kinds = []; public static Spawn[] Spawns = []; public static Dictionary<int, Thing> Things = []; public static Lies[] Lying = []; public static Dictionary<int, int[]> Shops = []; public static Places Map = new([], [], [], [], [], []); public static Loot Loot = null!; public static Dictionary<int, Quest> Quests = []; public static Dictionary<int, string> Icons = []; public static Dictionary<int, int[]> Credit = [];
    static T Load<T>(string n) => JsonSerializer.Deserialize<T>(File.ReadAllText($"{Main.Work}game/hellfire/{n}.json"))!;
    public static void Read()
    {
        Parallel.Invoke(() => { Goods.Fill(Load<Dictionary<int, Base>>("items")); Icons = Load<Dictionary<int, string>>("icons"); }, () => Kinds = Load<Dictionary<int, Creature>>("kinds"), () => Spawns = Load<Spawn[]>("spawns"), () => { var o = Load<Objects>("objects"); Things = o.kinds; Lying = o.spawns; }, () => Shops = Load<Dictionary<int, int[]>>("shops"), () => Map = Load<Places>("places"), () => { var t = Load<Tables>("loot"); Loot = new(t.creatures, t.objects, t.shared); }, () => Quests = Load<Dictionary<int, Quest>>("quests"), () => { using var d = JsonDocument.Parse(File.ReadAllText($"{Main.Work}game/hellfire/kinds.json")); Credit = d.RootElement.EnumerateObject().Where(k => k.Value.GetProperty("credit").GetArrayLength() > 0).ToDictionary(k => int.Parse(k.Name), k => k.Value.GetProperty("credit").EnumerateArray().Select(x => x.GetInt32()).ToArray()); });
        // Some goals say "kill" and mean people or places on which something is used.
        foreach (int g in new[] { 20235, 20236, 19409, 19401 }) if (Kinds.TryGetValue(g, out var rider)) Kinds[g] = rider with { npc = rider.npc | 8192 }; foreach (int g in new[] { 19291, 19292, 18729, 22389 }) if (Kinds.TryGetValue(g, out var gate)) Kinds[g] = gate with { side = "mark" }; var there = Spawns.Select(s => s.kind).ToHashSet(); foreach (var (k, q) in Quests.ToArray()) if (q.wants.Any(w => w.kind == "kill" && there.Contains(w.id) && Kinds.TryGetValue(w.id, out var c) && c.side != "foe")) Quests[k] = q with { wants = [.. q.wants.Select(w => w.kind == "kill" && there.Contains(w.id) && Kinds.TryGetValue(w.id, out var c) && c.side != "foe" ? w with { kind = "use", on = "creature" } : w)] };
        foreach (var (k, q) in Quests.ToArray()) Quests[k] = q with { goal = QuestLog.Worded(q.goal, q), details = QuestLog.Worded(q.details, q), waiting = QuestLog.Worded(q.waiting, q) };
        // The same story from both sides has the same name twice.
        foreach (var g in Quests.GroupBy(q => q.Value.title).Where(g => g.Count() > 1 && g.Select(q => q.Value.side).Distinct().Count() > 1).ToArray()) foreach (var (k, q) in g.ToArray()) if (q.side is "alliance" or "horde") Quests[k] = q with { title = q.title + (q.side == "horde" ? " (Horde)" : " (Alliance)") };
        foreach (var (who, item) in Errand.Sold) Shops[who] = [.. Shops.GetValueOrDefault(who, []), item];
    }
    /// <summary>What piece of the map somebody stands on. World axes: x to the north, y to the west.</summary>
    public static int AreaAt(float x, float y) { int r = (int)((1500 - x) / 33.3333f), c = (int)((5700 - y) / 33.3333f); return r < 0 || c < 0 || r >= Map.cells.Length || c >= Map.cells[0].Length ? 0 : Map.cells[r][c]; } public static string AreaName(int a) => Map.areas.TryGetValue(a, out var n) ? n.name : "Hellfire Peninsula";
}
