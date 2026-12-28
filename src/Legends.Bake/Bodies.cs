using System.Text.Json.Nodes;
using Arpg.Formats;
using Arpg.PackBuilder.Packaging;

/// <summary>Bodies and looks of the ten races, in one pack. Follows pocket's tools/races.cs, which did it for blood elves and draenei.</summary>
static class Bodies
{
    static readonly (string Name, uint Id, string Folder)[] races =
        [("Human", 1, "Human"), ("Orc", 2, "Orc"), ("Dwarf", 3, "Dwarf"), ("Night Elf", 4, "NightElf"), ("Undead", 5, "Scourge"), ("Tauren", 6, "Tauren"), ("Gnome", 7, "Gnome"), ("Troll", 8, "Troll"), ("Blood Elf", 10, "BloodElf"), ("Draenei", 11, "Draenei")];
    static JsonArray Numbers(IEnumerable<int> v) => new([.. v.Distinct().Order().Select(x => (JsonNode)x)]);

    public static async Task Bake(MpqMount client, string output, string[] only)
    {
        byte[] Need(string name) => client.ReadFile(name) ?? throw new FileNotFoundException(name);
        string temp = output + "-new"; if (Directory.Exists(temp)) Directory.Delete(temp, true); Directory.CreateDirectory(temp);
        var assets = new List<RecipeAsset>(); var pictures = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase); var characters = new JsonArray();
        void Add(string id, string kind, string file, string type, JsonObject? about = null, string[]? needs = null) => assets.Add(new() { Id = id, Kind = kind, Source = file, MediaType = type, Metadata = about, DependsOn = needs ?? [] });
        var sections = CharSectionsTable.Parse(Need(CharSectionsTable.MpqPath)); var hair = CharHairGeosetsTable.Parse(Need(CharHairGeosetsTable.MpqPath)); var facial = CharacterFacialHairTable.Parse(Need(CharacterFacialHairTable.MpqPath));
        string? Picture(string path)
        {
            // The tables name many pictures that were never drawn; the client leaves them out too.
            if (path.Length == 0) return null;
            if (pictures.TryGetValue(path, out var known)) return known;
            if (client.ReadFile(path) is not { } blp) return pictures[path] = null;
            string file = $"look{pictures.Count}.png", id = "textures/looks/" + Path.GetFileNameWithoutExtension(path.Replace('\\', '/')).ToLowerInvariant() + $"-{pictures.Count}";
            File.WriteAllBytes(Path.Combine(temp, file), TextureDecoding.TryDecodePng(blp) ?? throw new InvalidDataException(path)); Add(id, "texture", file, MediaTypes.Png); return pictures[path] = id;
        }
        foreach (var (race, number, folder) in races.Where(r => only.Length == 0 || only.Contains(r.Name)))
            for (uint s = 0; s < 2; s++)
            {
                string sex = s == 0 ? "Male" : "Female", slug = race.ToLowerInvariant().Replace(' ', '-') + "-" + sex.ToLowerInvariant();
                var m = M2Reader.Parse(Need($@"Character\{folder}\{sex}\{folder}{sex}.m2")) ?? throw new InvalidDataException(slug);
                int[] Slots(int type) => [.. m.Textures.Select((t, i) => (t, i)).Where(x => x.t.Type == type).Select(x => x.i)];
                KeepHalvesApart(m);
                var rows = sections.Rows(number, s).Where(r => r.BaseSection <= CharSectionsTable.SectionUnderwear && r.Flags == 0).ToArray(); // other flags mark people of the story
                var styles = hair.Styles(number, s).Where(h => rows.Any(r => r.BaseSection == CharSectionsTable.SectionHair && r.VariationIndex == h)).Order().ToArray();
                var faces = facial.Styles(number, s).Order().DefaultIfEmpty(0).ToArray();
                var skin = rows.First(r => r.BaseSection == CharSectionsTable.SectionSkin); var first = rows.First(r => r.BaseSection == CharSectionsTable.SectionHair && r.VariationIndex == styles[0]);
                // Every slot needs some picture, or it has no name under which the game can put in the right one. The first hair style is often the bald one.
                byte[]? Some(uint section) => rows.Where(r => r.BaseSection == section && !string.IsNullOrEmpty(r.Texture1)).Select(r => client.ReadFile(r.Texture1)).FirstOrDefault(b => b is not null);
                var bound = new Dictionary<int, byte[]>();
                foreach (var (t, i) in m.Textures.Select((t, i) => (t, i)))
                    if ((t.Type switch { 0 => client.ReadFile(t.Filename), 1 => Need(skin.Texture1), 6 => Some(CharSectionsTable.SectionHair), 7 => Some(CharSectionsTable.SectionHair), 8 => client.ReadFile(skin.Texture2) ?? Need(skin.Texture1), 2 => Need(skin.Texture1), _ => null }) is { } b) bound[i] = b;
                m.DefaultHairGeosetId = hair.Find(number, s, styles[0]);
                int[] moves = [.. SkinnedGlbWriter.FightAnimations.Append(91).Where(a => m.TryFindSequenceIndexByAnimationId(a) is >= 0 and var q && m.Sequences[q].DurationMs > 0)];
                if (!SkinnedGlbWriter.SaveSkinnedGlb(m, bound, Path.Combine(temp, slug + ".glb"), moves)) throw new InvalidDataException("could not write " + slug);
                var parts = m.Submeshes.Where(p => p.IndexCount >= 3).Select(p => (int)p.Id).ToHashSet(); var shown = CharacterAppearanceRules.VisibleNakedGeosets(number, s, styles[0], faces[0], hair, facial).Where(parts.Contains);
                Add("models/heroes/" + slug, "model", slug + ".glb", MediaTypes.GltfBinary, new() { ["race"] = race, ["gender"] = sex, ["defaultAnimation"] = "Stand", ["scale"] = 1.0, ["visibleGeosets"] = Numbers(shown), ["bodyTextureSlot"] = Slots(1).First(), ["capeTextureSlots"] = Numbers(Slots(2)) });
                var hairs = new JsonObject(); foreach (int h in styles) hairs[h.ToString()] = hair.Find(number, s, h);
                var extras = new JsonObject(); foreach (int f in faces) extras[f.ToString()] = Numbers(CharacterAppearanceRules.VisibleNakedGeosets(number, s, styles[0], f, hair, facial));
                characters.Add(new JsonObject
                {
                    ["race"] = race, ["sex"] = sex, ["hairGeosets"] = hairs, ["facialGeosets"] = extras, ["hairSlots"] = Numbers(Slots(6)), ["extraSkinSlots"] = Numbers(Slots(8)), ["facialSlots"] = Numbers(Slots(7)), ["capeSlots"] = Numbers(Slots(2)),
                    ["rows"] = new JsonArray([.. rows.Select(r => (JsonNode)new JsonObject { ["section"] = r.BaseSection, ["variation"] = r.VariationIndex, ["color"] = r.ColorIndex, ["texture1"] = Picture(r.Texture1), ["texture2"] = Picture(r.Texture2), ["texture3"] = Picture(r.Texture3) })]),
                });
                Console.WriteLine($"{slug}: {moves.Length} moves, {rows.Count(r => r.BaseSection == 0)} skins, {styles.Length} hair styles, {new FileInfo(Path.Combine(temp, slug + ".glb")).Length / 1048576} MB");
            }
        File.WriteAllText(Path.Combine(temp, "appearance.json"), new JsonObject { ["schemaVersion"] = 1, ["characters"] = characters }.ToJsonString());
        Add("data/vanilla/appearance", "data", "appearance.json", MediaTypes.Json, needs: [.. assets.Where(a => a.Kind == "texture").Select(a => a.Id)]);
        await new PackCompiler().BuildAsync(new PackRecipe { SchemaVersion = PackSchema.RecipeVersion, PackVersion = "heroes-1", Source = new() { Client = "world-of-warcraft", Era = "tbc", Build = "2.4.3" }, Assets = assets }, temp, output, true); Directory.Delete(temp, true);
    }
    /// <summary>The skin picture holds arms and face on the left and body and legs on the right. Points right on the line between them would show a thread of the other half.</summary>
    static void KeepHalvesApart(M2Model m)
    {
        const float edge = 1.5f / 256;
        foreach (var part in m.Batches.Where(b => m.Textures[m.TextureLookup[b.TextureIndex]].Type == 1).Select(b => m.Submeshes[b.SubmeshIndex]).Distinct())
            for (int i = part.IndexStart; i + 2 < part.IndexStart + part.IndexCount; i += 3)
            {
                int[] corners = [m.Indices[i], m.Indices[i + 1], m.Indices[i + 2]]; float low = corners.Average(c => m.Vertices[c].TexU) < .5f ? 0 : .5f;
                foreach (int c in corners) { var v = m.Vertices[c]; if (v.TexU < low - edge || v.TexU > low + .5f + edge) continue; v.TexU = Math.Clamp(v.TexU, low + edge, low + .5f - edge); m.Vertices[c] = v; }
            }
    }
}
