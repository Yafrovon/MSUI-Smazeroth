using System.Text.Json;
using System.Text.Json.Nodes;
using Arpg.Formats;

/// <summary>Takes the sounds of the spells, weapons and creatures a slice needs. data/sounds.json says which; the client's tables say what they sound like.</summary>
static class Sounds
{
    public static void Bake(MpqMount client, string wanted, string into)
    {
        DbcFile Table(string n) => DbcFile.Parse(client.ReadFile($@"DBFilesClient\{n}.dbc") ?? throw new FileNotFoundException(n), n);
        static Dictionary<uint, int> Index(DbcFile t) { var d = new Dictionary<uint, int>(); for (int r = 0; r < t.RecordCount; r++) d.TryAdd(t.GetUInt(r, 0), r); return d; }
        var entries = Table("SoundEntries"); var entry = Index(entries); var names = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase); foreach (var (id, r) in entry) names.TryAdd(entries.GetString(r, 2), id);
        var visuals = Table("SpellVisual"); var visual = Index(visuals); var kits = Table("SpellVisualKit"); var kit = Index(kits); var spells = Table("Spell"); var spell = Index(spells);
        var displays = Table("CreatureDisplayInfo"); var display = Index(displays); var bodies = Table("CreatureModelData"); var body = Index(bodies); var voices = Table("CreatureSoundData"); var voice = Index(voices); var steps = Table("FootstepTerrainLookup");
        var want = JsonNode.Parse(File.ReadAllText(wanted))!; Directory.CreateDirectory(into); var done = new Dictionary<uint, JsonObject?>(); var all = new JsonObject(); int files = 0;
        if (want["find"] is JsonArray find) foreach (var f in find) Console.WriteLine($"{f}: " + string.Join(", ", names.Keys.Where(k => k.Contains((string)f!, StringComparison.OrdinalIgnoreCase)).Order().Take(60)));
        JsonObject? Take(uint id)
        {
            if (id == 0 || !entry.TryGetValue(id, out int r)) return null;
            if (done.TryGetValue(id, out var known)) return (JsonObject?)known?.DeepClone();
            var list = new JsonArray(); string folder = entries.GetString(r, 23);
            for (int k = 0; k < 10; k++)
            {
                string file = entries.GetString(r, 3 + k); if (file.Length == 0) continue; string path = folder.TrimEnd('\\') + "\\" + file; if (client.ReadFile(path) is not { } bytes) continue;
                string own = $"{id}-{k}" + Path.GetExtension(file).ToLowerInvariant(); File.WriteAllBytes(Path.Combine(into, own), bytes); list.Add((JsonNode)own); files++;
            }
            var made = list.Count == 0 ? null : new JsonObject { ["name"] = entries.GetString(r, 2), ["files"] = list, ["volume"] = Math.Round(BitConverter.UInt32BitsToSingle(entries.GetUInt(r, 24)), 3) }; done[id] = made; return (JsonObject?)made?.DeepClone();
        }
        void Put(string key, uint id) { if (Take(id) is { } s) all[key] = s; }
        foreach (var (name, id) in want["spells"]!.AsObject())
        {
            if (!spell.TryGetValue(id!.GetValue<uint>(), out int r) || !visual.TryGetValue(spells.GetUInt(r, 122), out int v)) { Console.WriteLine($"no look for {name}"); continue; }
            uint Kit(int field) => kit.TryGetValue(visuals.GetUInt(v, field), out int k) ? kits.GetUInt(k, 15) : 0;
            Put($"spell/{name}/pre", Kit(1)); Put($"spell/{name}/cast", Kit(2)); Put($"spell/{name}/hit", Kit(3)); Put($"spell/{name}/state", Kit(4)); Put($"spell/{name}/channel", Kit(5)); Put($"spell/{name}/fly", visuals.GetUInt(v, 10));
        }
        foreach (var (key, name) in want["named"]!.AsObject()) if (names.TryGetValue((string)name!, out uint id)) Put(key, id); else Console.WriteLine($"no sound called {name}");
        foreach (var (who, id) in want["voices"]!.AsObject())
        {
            if (!display.TryGetValue(id!.GetValue<uint>(), out int r)) { Console.WriteLine($"no display {id}"); continue; }
            uint set = displays.GetUInt(r, 2); if (!voice.ContainsKey(set) && body.TryGetValue(displays.GetUInt(r, 1), out int b)) set = bodies.GetUInt(b, 13);
            if (!voice.TryGetValue(set, out int q)) { Console.WriteLine($"no voice for {who}"); continue; }
            foreach (var (what, field) in new[] { ("attack", 1), ("strong", 2), ("hurt", 3), ("wound", 4), ("death", 6), ("aggro", 10), ("wing", 11) }) Put($"voice/{who}/{what}", voices.GetUInt(q, field));
            // Field 9 is no sound: it says which steps somebody has, and another table says how those sound on which ground. 3 is stone.
            for (int k = 0; k < steps.RecordCount; k++) if (steps.GetUInt(k, 1) == voices.GetUInt(q, 9) && steps.GetUInt(k, 2) == 3) Put($"voice/{who}/step", steps.GetUInt(k, 3));
        }
        // What people call out: "emotes" names a key of ours and the emotes whose voices belong to it. The client keeps one for each race and sex.
        if (want["emotes"] is JsonObject calls)
        {
            string[] races = ["", "human", "orc", "dwarf", "night-elf", "undead", "tauren", "gnome", "troll", "", "blood-elf", "draenei"]; var words = Table("EmotesText"); var word = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase); for (int r = 0; r < words.RecordCount; r++) word.TryAdd(words.GetString(r, 1), words.GetUInt(r, 0)); var said = Table("EmotesTextSound");
            if (want["tell"] is not null) foreach (var (name, id) in word.OrderBy(w => w.Key)) { var who = Enumerable.Range(0, said.RecordCount).Where(r => said.GetUInt(r, 1) == id).ToArray(); if (who.Length > 0) Console.WriteLine($"{name}: {who.Length} voices, for example {(entry.TryGetValue(said.GetUInt(who[0], 4), out int e) ? entries.GetString(e, 2) : "?")}"); }
            foreach (var (key, list) in calls) for (int race = 1; race < races.Length; race++) for (uint sex = 0; sex < 2 && races[race].Length > 0; sex++)
            {
                var made = new JsonArray(); double loud = 1; foreach (var name in list!.AsArray()) if (word.TryGetValue((string)name!, out uint id)) for (int r = 0; r < said.RecordCount; r++) if (said.GetUInt(r, 1) == id && said.GetUInt(r, 2) == race && said.GetUInt(r, 3) == sex && Take(said.GetUInt(r, 4)) is { } one) { foreach (var f in one["files"]!.AsArray()) made.Add((JsonNode)(string)f!); loud = one["volume"]!.GetValue<double>(); }
                if (made.Count > 0) all[$"voice/{races[race]}-{(sex == 0 ? "male" : "female")}/{key}"] = new JsonObject { ["name"] = key, ["files"] = made, ["volume"] = loud };
            }
        }
        // A swing by weight (0 light, 1 medium, 2 heavy) and what a weapon sounds like on flesh, chain, plate and shields.
        var swings = Table("WeaponSwingSounds2"); for (int r = 0; r < swings.RecordCount; r++) if (swings.GetUInt(r, 2) == 0) Put($"swing/{swings.GetUInt(r, 1)}", swings.GetUInt(r, 3));
        var impacts = Table("WeaponImpactSounds"); for (int r = 0; r < impacts.RecordCount; r++) foreach (var (what, k) in new[] { ("flesh", 0), ("chain", 1), ("plate", 2), ("shield", 3) }) { Put($"hit/{impacts.GetUInt(r, 1)}/{what}", impacts.GetUInt(r, 3 + k)); Put($"crit/{impacts.GetUInt(r, 1)}/{what}", impacts.GetUInt(r, 13 + k)); }
        File.WriteAllText(Path.Combine(into, "sounds.json"), all.ToJsonString(new JsonSerializerOptions { WriteIndented = true })); Console.WriteLine($"{all.Count} sounds, {files} files");
    }
}
