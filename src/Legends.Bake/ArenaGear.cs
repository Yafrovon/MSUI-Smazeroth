using System.Text.Json;
using Arpg.Formats;
using Legends.Core;

/// <summary>Only the appearance and weapon grip matter in duels. The RPG item database is optional.</summary>
static class ArenaGear
{
    public static void Write(MpqMount client, string work)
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
        // Weapons and shields summoned by the choreographed moves, plus the starting bags.
        int[] props = [13505, 17066, 17075, 17104, 17193, 18822, 18825, 18869, 19321, 19323, 19364,
                       21401, 22691, 22802, 22813, 22815, 23043, 3928, 6149, 21877];
        foreach (int entry in Calling.Begins.Values.SelectMany(ids => ids).Concat(props).Distinct().Order())
        {
            var row = items[entry];
            int display = row[1], kind = row[2];
            string id = $"item-{entry}";
            bool weapon = kind is 13 or 17 or 21 or 22;
            int sub = entry switch { 18842 or 22335 => 10, 19104 or 20666 => 4, 18867 or 18531 => 5,
                18348 => 7, 17076 => 8, _ => kind == 14 ? 6 : 0 };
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
        void Save(string path, object value)
        {
            string file = Path.Combine(work, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, JsonSerializer.Serialize(value));
        }
        Save("game/arena-items.json", goods);
        Save("game/helmets.json", helmets);
        Save("recipes/gear.json", new { items = recipes });
    }
}
