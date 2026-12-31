using System.Text.Json;
using System.Text.Json.Nodes;
using Arpg.Client.World;
using Arpg.Core;
using Godot;
using Legends.Core;
using Boss = Legends.Duel.Boss;
using PackAsset = Arpg.Client.PackAsset;
namespace Legends;

/// <summary>What a weapon or piece of armour looks like. Its model is in the gear pack under the same name.</summary>
public sealed record Look(int entry, string name, string slot, int kind, int sort, bool weapon);

/// <summary>Real models from the 2.4.3 client: heroes with what they wear, and creatures with what they hold.</summary>
public static class Cast
{
    static RegionPack heroes = null!, mounts = null!; static RegionPack[] creatures = []; static PackGear gear = null!; static PackGear? sets; /// <summary>Whether the armour and the bosses of the campaign have been taken out of the client.</summary>
    public static bool Campaign => sets is not null && Directory.Exists(Main.Work + "packs/bosses");
    static PackGear From(string id) => sets?.HasItem(id) == true && !gear.HasItem(id) ? sets : gear; static PackAppearance looks = null!; static readonly Dictionary<string, PackCharacter> bodies = []; static readonly Queue<string> order = new(); public static Dictionary<string, Look> Items = []; static Task? reading;
    static T Need<T>(T? v, string? error) where T : class => v ?? throw new InvalidDataException(error);
    public static Task Prepare() => reading ??= Task.Run(() =>
    {
        RegionPack Open(string n) => Need(RegionPack.Open(Main.Work + "packs/" + n, out var e, verifyOnRead: false), e);
        heroes = Open("heroes");
        mounts = Open("mounts");
        string game = Main.Work + "game/";
        bool arena = File.Exists(game + "arena-items.json");
        creatures = arena ? [Open("spirits")] : [Open("hellfire-creatures"), Open("hellfire-creatures-2")]; foreach (string more in new[] { "bosses", "friends" }) if (Directory.Exists(Main.Work + "packs/" + more)) creatures = [.. creatures, Open(more)];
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
        if (Directory.Exists(Main.Work + "packs/campaign-gear") && File.Exists(game + "campaign-items.json"))
        {
            sets = Need(PackGear.Open(Main.Work + "packs/campaign-gear", out var e3), e3); foreach (var (id, b) in JsonSerializer.Deserialize<Dictionary<int, Base>>(File.ReadAllText(game + "campaign-items.json"))!) { b.Id = id; Goods.All.TryAdd(id, b); Items.TryAdd($"item-{id}", new Look(id, b.name, Slots.Of(b.slot).ToString(), b.slot, b.sub, b.Weapon)); }
            foreach (var (id, hat) in JsonSerializer.Deserialize<Dictionary<int, uint[][]>>(File.ReadAllText(game + "campaign-helmets.json"))!) CharacterGeosetRules.Helmets.TryAdd(id, hat);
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
        gear?.Dispose(); sets?.Dispose();
        PackGltfCache.Clear();
        AssetCache.Clear();
    }

    static PackCharacter Body(RegionPack pack, string id) { if (bodies.TryGetValue(id, out var b)) return b; return bodies[id] = PackCharacter.FromPack(pack, Need(pack.Find(id), "There is no " + id)); }
    public static PackAppearance Looks => looks;
    /// <summary>What of the hero's gear can be seen. Rings and the like have no look.</summary>
    public static string[] Worn(Life l) => [.. l.Worn.Where(w => (w.Key != Slot.Ranged || w.Value.Base.slot == 15) && w.Key is not (Slot.Neck or Slot.Ring or Slot.Ring2 or Slot.Trinket or Slot.Trinket2)).Select(w => "item-" + w.Value.Id).Where(Items.ContainsKey)];
    static string Seen(string race) => race == "Undead" ? "Scourge" : race;
    /// <summary>The look as it can really be made for these people.</summary>
    public static AppearanceReference Reference(Life l) { AppearanceReference Ask(string race) => looks.Normalize(new() { Race = race, Sex = l.Sex, SkinId = l.Look[0], FaceId = l.Look[1], HairStyleId = l.Look[2], HairColorId = l.Look[3], FacialHairId = l.Look[4] }); try { return Ask(l.Race); } catch (KeyNotFoundException) { return Ask(Seen(l.Race)); } }
    public static CharacterInstance Hero(Life l) => Hero(l, Worn(l));
    public static CharacterInstance Hero(Life l, string[] worn)
    {
        AppearanceReference Ask(string race) => looks.Normalize(new() { Race = race, Sex = l.Sex, SkinId = l.Look[0], FaceId = l.Look[1], HairStyleId = l.Look[2], HairColorId = l.Look[3], FacialHairId = l.Look[4] }); var look = Ask(l.Race); string Id(string race) => $"models/heroes/{race.ToLowerInvariant().Replace(' ', '-')}-{l.Sex.ToLowerInvariant()}"; string id = Id(l.Race); if (heroes.Find(id) is null) { id = Id(Seen(l.Race)); look = Ask(Seen(l.Race)); }
        /* One body is dressed out of one chest: the sets of the campaign are all in theirs. */ var chest = sets is { } s && worn.Count(s.HasItem) > worn.Count(gear.HasItem) ? s : gear; /* Two weapons that both belong into the right hand: the second one goes into the left. */ string? left = l.Worn.TryGetValue(Slot.Off, out var o) && o.Base.Weapon && Slots.Of(o.Base.slot) == Slot.Main ? "item-" + o.Id : null; var made = Body(heroes, id).Instantiate("natural", chest, [.. worn.Where(w => chest.HasItem(w) && w != left)], looks, look, preview: true); if (left is not null && From(left) is { } from && from.FloorAsset(left) is { } blade && made.Root.FindChild("Attachment_2", true, false) is { } hand) { var n = from.Model(blade); n.Name = "held2"; n.SetMeta("gear_slot", "OffHand"); hand.AddChild(n); VanillaWorldMaterials.Apply(n, true); } return Ready(made);
    }
    /// <summary>A weapon by itself, to lie on the ground.</summary>
    public static Node3D? Held(string id) { if (From(id) is not { } chest || chest.FloorAsset(id) is not { } asset) return null; var n = chest.Model(asset); VanillaWorldMaterials.Apply(n, true); return n; }
    public static bool Known(int display) => creatures.Any(p => p.Find($"models/vanilla/creature/{display}") is not null);
    static readonly Dictionary<string, Task<PackCharacter>> coming = []; static readonly HashSet<string> broken = []; public static int Coming => coming.Count;
    /// <summary>Whether a body is ready to be put into the world. If not, it is made in the background, so that nobody who comes into view holds up the picture. At most `most` at once.</summary>
    public static bool Soon(int display, int most = 3)
    {
        // Whoever is done moves in, also when the hero has long gone elsewhere. Otherwise the finished ones would block the queue.
        foreach (var (n, t) in coming.Where(c => c.Value.IsCompleted).ToArray()) { coming.Remove(n); if (!t.IsCompletedSuccessfully) { GD.PushWarning($"{n}: {t.Exception?.InnerException?.Message}"); broken.Add(n); } else if (bodies.ContainsKey(n)) t.Result.Dispose(); else { if (!n.StartsWith(People_)) Mind(n); bodies[n] = t.Result; } }
        string id = $"models/vanilla/creature/{display}"; if (bodies.ContainsKey(id) || broken.Contains(id)) return true; if (coming.ContainsKey(id) || coming.Count >= most) return false; if (creatures.FirstOrDefault(p => p.Find(id) is not null) is not { } pack) return true; coming[id] = PackCharacter.PrepareCreature(pack, pack.Find(id)!); return false;
    }
    /// <summary>The same for a boss, who has to be without the hair under the helmet, and for the body of a hero.</summary>
    public static bool Soon(Boss b) { string id = $"models/vanilla/creature/{b.Look}"; if (!bodies.ContainsKey(id) && !coming.ContainsKey(id) && creatures.FirstOrDefault(p => p.Find(id) is not null) is { } pack) Bare(pack.Find(id)!); return Soon(b.Look); }
    public static bool Soon(Life l)
    {
        string Id(string race) => $"{People_}{race.ToLowerInvariant().Replace(' ', '-')}-{l.Sex.ToLowerInvariant()}"; string id = heroes.Find(Id(l.Race)) is null ? Id(Seen(l.Race)) : Id(l.Race); if (coming.TryGetValue(id, out var t) && t.IsCompleted) Soon(-1, 0); if (bodies.ContainsKey(id) || broken.Contains(id) || heroes.Find(id) is not { } body) return true; if (!coming.ContainsKey(id) && coming.Count < 3) coming[id] = AssetPreparation.Resource(() => { var made = PackCharacter.FromPack(heroes, body); made.Prepare(); return made; }); return false;
    }
    const string People_ = "models/heroes/";
    /// <summary>The same question without asking for it; whoever is done in the background moves in.</summary>
    public static bool Ready_(int display) { string id = $"models/vanilla/creature/{display}"; if (coming.TryGetValue(id, out var t) && t.IsCompleted) Soon(display); return bodies.ContainsKey(id) || broken.Contains(id) || !Known(display); }
    static void Mind(string id) { order.Enqueue(id); if (order.Count > 80 && bodies.Remove(order.Dequeue(), out var old)) old.Dispose(); }
    /// <summary>What a creature wears as pieces of their own, on its head and shoulders. The client names them by look.</summary>
    static IEnumerable<(string Slot, int Look)> Pieces(PackAsset body) => body.Metadata?["equipment"] is JsonArray l ? l.OfType<JsonObject>().Select(e => (e["slot"]!.GetValue<string>(), e["displayId"]!.GetValue<int>())).Where(e => e.Item1 is "Head" or "Shoulder") : [];
    static (string? Race, string? Sex) People(PackAsset body) => body.Metadata?["characterAppearance"] is JsonObject c ? (c["raceId"]!.GetValue<int>() switch { 1 => "Human", 2 => "Orc", 3 => "Dwarf", 4 => "Night Elf", 5 => "Undead", 6 => "Tauren", 7 => "Gnome", 8 => "Troll", 10 => "Blood Elf", 11 => "Draenei", _ => null }, c["sexId"]!.GetValue<int>() == 1 ? "Female" : "Male") : (null, null);
    /// <summary>Hair, beard and ears that a helmet covers are taken off before the body is made. Only for bodies whose helmet is really there.</summary>
    static void Bare(PackAsset body)
    {
        if (sets is null || body.Metadata?["visibleGeosets"] is not JsonArray seen || body.Metadata["characterAppearance"] is not JsonObject c) return; foreach (var (slot, look) in Pieces(body)) if (slot == "Head" && sets.HasItem($"look-{look}") && CharacterGeosetRules.Helmets.TryGetValue(look, out var masks)) { var left = seen.Select(x => x!.GetValue<int>()).ToHashSet(); CharacterGeosetRules.ApplyHelmet(left, masks[c["sexId"]!.GetValue<int>() == 1 ? 1 : 0], (uint)c["raceId"]!.GetValue<int>()); body.Metadata["visibleGeosets"] = new JsonArray([.. left.Order().Select(x => (JsonNode)x)]); }
    }
    static void Dress(CharacterInstance a, PackAsset body) { if (sets is null) return; var (race, sex) = People(body); foreach (var (_, look) in Pieces(body)) sets.Wear(a.Root, $"look-{look}", race, sex); }
    /// <summary>Looks that are named in the client but have no shape there: Grand Widow Faerlina's helmet.</summary>
    static readonly int[] shapeless = [17731];
    /// <summary>What a boss should have on it and does not: helmet, shoulders and weapons. Empty is good.</summary>
    public static string[] Lacks(Boss b)
    {
        string id = $"models/vanilla/creature/{b.Look}"; if (creatures.FirstOrDefault(p => p.Find(id) is not null)?.Find(id) is not { } body || Lord(b) is not { } a) return ["the body"]; var on = PackGltf.FindNodes<Node3D>(a.Root).Where(n => n.HasMeta("gear_item")).Select(n => n.GetMeta("gear_item").AsString()).ToHashSet(); int hands = PackGltf.FindNodes<Node3D>(a.Root).Count(n => n.Name.ToString().StartsWith("held")); string[] all = [.. Pieces(body).Where(p => !on.Contains($"look-{p.Look}") && !shapeless.Contains(p.Look)).Select(p => $"{p.Slot} {p.Look}"), .. hands < b.Held.Length ? new[] { $"{b.Held.Length - hands} of {b.Held.Length} weapons" } : []]; a.Root.Free(); return all;
    }
    public static CharacterInstance? Creature(int display, IReadOnlyList<string> held, float size = 1)
    {
        string id = $"models/vanilla/creature/{display}"; if (creatures.FirstOrDefault(p => p.Find(id) is not null) is not { } pack) return null; if (!bodies.ContainsKey(id)) { Mind(id); Bare(pack.Find(id)!); } var a = Body(pack, id).Instantiate("natural"); Dress(a, pack.Find(id)!); Ready(a); if (size > 0 && Math.Abs(size - 1) > .01f) a.Root.Scale *= size;
        for (int i = 0; i < held.Count; i++)
        {
            if (!Items.TryGetValue(held[i], out var item) || From(held[i]) is not { } chest || chest.FloorAsset(held[i]) is not { } asset) continue; bool bow = item.slot == "Ranged", shield = item.kind == 14; int socket = shield ? 0 : bow ? 2 : i == 0 ? 1 : 2; if (i > 0 && !bow && !shield && a.Root.FindChild("held2", true, false) is not null) continue;
            if (a.Root.FindChild("Attachment_" + socket, true, false) is not { } hand) continue; var n = chest.Model(asset); n.Name = "held" + socket; n.SetMeta("gear_slot", socket == 1 ? "MainHand" : "OffHand"); hand.AddChild(n); VanillaWorldMaterials.Apply(n, true);
        }
        return a;
    }
    /// <summary>A boss with all it wears and holds, and without what only surrounds it in the client's model.</summary>
    public static CharacterInstance? Lord(Boss b)
    {
        if (Creature(b.Look, [.. b.Held.Select(i => $"item-{i}")]) is not { } a) return null; if (b.Sheds.Length > 0) foreach (var m in PackGltf.FindNodes<MeshInstance3D>(a.Root)) if (b.Sheds.Any(s => m.Name.ToString().Contains($"_{s}_") || (m.Mesh?.ResourceName ?? "").Contains($"_{s}_"))) { m.GetParent().RemoveChild(m); m.QueueFree(); }
        return a;
    }
    /// <summary>How high a body stands as the client makes it: up to its highest bone.</summary>
    public static float Height(CharacterInstance a) { float top = .5f; foreach (var s in PackGltf.FindNodes<Skeleton3D>(a.Root)) for (int i = 0; i < s.GetBoneCount(); i++) top = Math.Max(top, s.GetBoneGlobalRest(i).Origin.Y); return top * a.Root.Scale.Y; }
    /// <summary>How far it reaches to the side, from one end to the other.</summary>
    public static float Broad(CharacterInstance a) { float most = .3f; foreach (var s in PackGltf.FindNodes<Skeleton3D>(a.Root)) for (int i = 0; i < s.GetBoneCount(); i++) { var o = s.GetBoneGlobalRest(i).Origin; most = Math.Max(most, Math.Max(Math.Abs(o.X), Math.Abs(o.Z) * .8f)); } return most * 2 * a.Root.Scale.X; }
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
