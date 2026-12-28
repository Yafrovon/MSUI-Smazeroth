using Arpg.Formats;

// What the borrowed compiler does not do for The Burning Crusade.
//   bodies <client Data> <output pack> [race ...]     the ten races, with every movement of a fight and every look a player can choose
//   files  <client Data> <output folder> <list>       single files; pictures come out as .png
//   sounds <client Data> <data/sounds.json> <output>  the sounds of spells, weapons and creatures
if (args.Length < 3) { Console.WriteLine("arena | bodies | files | sounds | gear"); return 1; }
//   gear   <client Data> <folder with the item list> <output pack>   what everything looks like when it is worn or held
if (args[0] == "gear") { await new Arpg.PackBuilder.Vanilla.VanillaGearPackCompiler { Tolerant = true }.BuildAsync(args[1], args[2], args[3], true); return 0; }
using var client = new MpqMount(args[1]);
switch (args[0])
{
    case "arena": ArenaGear.Write(client, args[2]); break;
    case "campaign": ArenaGear.Campaign(client, args[2]); break;
    case "bodies": await Bodies.Bake(client, Path.GetFullPath(args[2]), args[3..]); break;
    case "files":
        Directory.CreateDirectory(args[2]); int found = 0; var missing = new List<string>();
        foreach (string name in File.ReadAllLines(args[3]).Where(l => l.Length > 0))
        {
            if (client.ReadFile(name) is not { } bytes) { missing.Add(name); continue; }
            string file = Path.Combine(args[2], name[(name.LastIndexOf('\\') + 1)..]);
            if (file.EndsWith(".blp", StringComparison.OrdinalIgnoreCase)) { file = file[..^4] + ".png"; bytes = BlpDecoder.DecodePng(bytes); }
            File.WriteAllBytes(file, bytes); found++;
        }
        Console.WriteLine($"{found} files, {missing.Count} missing {string.Join(", ", missing.Take(8))}"); break;
    // objects <client Data> <output folder> <list of number|model>   things that can be opened, picked or read, still, with their pictures inside
    case "objects":
        Directory.CreateDirectory(args[2]); int made = 0; var gaps = new List<string>(); foreach (string line in File.ReadAllLines(args[3]).Where(l => l.Contains('|')))
        {
            string id = line[..line.IndexOf('|')], path = System.Text.RegularExpressions.Regex.Replace(line[(id.Length + 1)..], @"\.md[xl]$", ".m2", System.Text.RegularExpressions.RegexOptions.IgnoreCase); if (path.EndsWith(".wmo", StringComparison.OrdinalIgnoreCase)) { gaps.Add(id + " is a building"); continue; }
            try { var m = client.ReadFile(path) is { } raw ? M2Reader.Parse(raw) : null; var parts = m is null ? null : M2StaticMeshBuilder.Build(m, client.ReadFile); if (parts is not { Count: > 0 }) { gaps.Add(id + (m is null ? " missing " : " empty ") + path); continue; } StaticGlbWriter.Save(parts, Path.Combine(args[2], id + ".glb"), "thing"); made++; } catch (Exception e) when (e is InvalidDataException or ArgumentException or IndexOutOfRangeException) { gaps.Add(id + " " + e.Message); }
        }
        Console.WriteLine($"{made} models; not made: {gaps.Count} {string.Join("; ", gaps.Take(12))}"); break;
    case "sounds": Sounds.Bake(client, args[2], args[3]); break;
    default: Console.WriteLine("arena | bodies | files | sounds"); return 1;
}
return 0;
