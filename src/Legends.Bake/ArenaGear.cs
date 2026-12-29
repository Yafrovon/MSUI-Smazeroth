using System.Text.Json;
using Arpg.Formats;
using Legends.Core;

/// <summary>Only the appearance and weapon grip matter in duels. The RPG item database is optional.</summary>
static class ArenaGear
{
    // Weapons and shields summoned by the choreographed moves, plus the starting bags.
    static readonly int[] props = [13505, 17066, 17075, 17104, 17193, 18822, 18825, 18869, 19321, 19323, 19364,
                                   21401, 22691, 22802, 22813, 22815, 23043, 3928, 6149, 21877, 34334, 32837, 28772, 18816];
    public static void Write(MpqMount client, string work) => Write(client, work, Calling.Begins.Values.SelectMany(ids => ids).Concat(props), "game/arena-items.json", "game/helmets.json", "recipes/gear.json");
    /// <summary>The sets of the campaign, in files of their own, so that they can lie beside whatever is there already.</summary>
    public static void Campaign(MpqMount client, string work) => Write(client, work, Legends.Duel.Wardrobe.Everything, "game/campaign-items.json", "game/campaign-helmets.json", "recipes/campaign/gear.json", Legends.Duel.Bosses.All.Select(b => b.Look));
    static void Write(MpqMount client, string work, IEnumerable<int> entries, string itemsFile, string helmetsFile, string recipeFile, IEnumerable<int>? wearers = null)
    {
        Dictionary<int, int[]> Table(string name)
        {
            var t = DbcFile.Parse(client.ReadFile($@"DBFilesClient\{name}.dbc") ?? throw new FileNotFoundException(name), name);
            return Enumerable.Range(0, t.RecordCount).ToDictionary(r => (int)t.GetUInt(r, 0),
                r => Enumerable.Range(0, t.FieldCount).Select(c => (int)t.GetUInt(r, c)).ToArray());
        }

        var items = Table("Item");
        var displays = Table("ItemDisplayInfo");
        var masks = Table("HelmetGeosetVisData");
        uint[] Mask(int id) => masks.TryGetValue(id, out var row) ? [.. row[1..6].Select(x => (uint)x)] : new uint[5];
        var helmets = new Dictionary<int, uint[][]>();
        var goods = new Dictionary<int, Base>();
        var recipes = new List<object>();
        foreach (int entry in entries.Distinct().Order())
        {
            var row = items[entry];
            int display = row[1], kind = row[2];
            string id = $"item-{entry}";
            bool weapon = kind is 13 or 17 or 21 or 22;
            int sub = entry switch { 18842 or 22335 => 10, 19104 or 20666 => 4, 18867 or 18531 => 5,
                18348 => 7, 17076 => 8, _ => kind == 14 ? 6 : Legends.Duel.Wardrobe.Sort(entry) };
            goods[entry] = new Base(id, weapon ? 2 : kind == 0 ? 0 : 4, sub, display, 0, kind,
                60, 0, 0, 1, 0, kind == 0 ? 100 : 1, -1, -1, 0, [], 0, 0, 0, 0, 0, [], 0, null, 0);
            if (kind == 0) continue;
            if (kind == 1)
            {
                var hat = displays[display];
                helmets[display] = [Mask(hat[13]), Mask(hat[14])];
            }
            string slot = Slots.Of(kind) switch
            {
                Slot.Main => "MainHand", Slot.Off => "OffHand", Slot.None => throw new InvalidDataException(id),
                var other => other.ToString()
            };
            recipes.Add(new { id, displayName = id, slot, visual = new { displayId = display, sourceEra = "vanilla",
                armorClass = kind == 14 ? "Shield" : null, inventoryType = kind } });
        }
        // Some bosses are people in clothes. The client paints most of it onto their skin, but helmet and shoulders are pieces of their own, named by look and not by item.
        if (wearers is not null)
        {
            var bodies = Table("CreatureDisplayInfo"); var clothes = Table("CreatureDisplayInfoExtra"); var names = DbcFile.Parse(client.ReadFile(@"DBFilesClient\ItemDisplayInfo.dbc")!, "ItemDisplayInfo");
            var shapes = Enumerable.Range(0, names.RecordCount).ToDictionary(r => (int)names.GetUInt(r, 0), r => names.GetString(r, 1) + names.GetString(r, 2));
            foreach (int display in wearers.Where(w => bodies.TryGetValue(w, out var b) && clothes.ContainsKey(b[3])).SelectMany(w => { var c = clothes[bodies[w][3]]; return new[] { (c[8], 1), (c[9], 3) }; }).Distinct().Where(x => x.Item1 > 0 && shapes.GetValueOrDefault(x.Item1) is { Length: > 0 }).Select(x => x.Item1 * 10 + x.Item2).Order())
            {
                int look = display / 10, kind = display % 10; if (kind == 1) helmets[look] = [Mask(displays[look][13]), Mask(displays[look][14])];
                recipes.Add(new { id = $"look-{look}", displayName = $"look-{look}", slot = Slots.Of(kind).ToString(), visual = new { displayId = look, sourceEra = "vanilla", armorClass = (string?)null, inventoryType = kind } });
            }
        }
        void Save(string path, object value)
        {
            string file = Path.Combine(work, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, JsonSerializer.Serialize(value));
        }
        Save(itemsFile, goods);
        Save(helmetsFile, helmets);
        Save(recipeFile, new { items = recipes });
    }
}
