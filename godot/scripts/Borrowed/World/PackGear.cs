using Godot;
using System.Text.Json.Nodes;

namespace Arpg.Client.World;

/// <summary>Composes owned gear over the natural atlas and attaches real item meshes to animated sockets.</summary>
public sealed class PackGear
{
    private readonly RegionPack _pack;
    private readonly Dictionary<string, JsonObject> _items;
    private readonly string[] _defaultClothes;
    private readonly Dictionary<string, Node3D> _models = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ImageTexture> _atlases = new(StringComparer.Ordinal);
    private readonly Queue<string> _atlasOrder = new();
    private readonly Dictionary<string, Image> _layers = new(StringComparer.Ordinal);
    private PackGear(RegionPack pack)
    {
        _pack = pack;
        JsonObject data = pack.ReadJson("data/vanilla/equipment");
        if (data["schemaVersion"]?.GetValue<int>() != 1) throw new InvalidDataException("Unsupported equipment pack.");
        _defaultClothes = (data["defaultClothes"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToArray() ?? [];
        _items = ((JsonArray)data["items"]!).Select(x => (JsonObject)x!).ToDictionary(x => x["id"]!.GetValue<string>());
    }
    public static PackGear? Open(string path, out string? error)
    {
        RegionPack? pack = RegionPack.Open(path, out error, verifyOnRead:true);
        if (pack is null) return null;
        try { return new PackGear(pack); }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException) { error = ex.Message; return null; }
    }
    public bool HasItem(string id) => _items.ContainsKey(id);

    /// <summary>Reuse the original textured equipment mesh for floor loot where the
    /// client supplies a standalone model. Painted body armor has no such mesh.</summary>
    public string? FloorAsset(string id)
    {
        if(!_items.TryGetValue(id,out var item))return null;
        var binding=(item["models"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault();
        return binding?["assetId"]?.GetValue<string>();
    }

    /// <summary>Legends: a copy of an item's model, for hands that no outfit dresses.</summary>
    public Node3D Model(string asset){if(!_models.TryGetValue(asset,out var p))_models[asset]=p=PackGltf.LoadScene(_pack.PathOf(asset),_pack.Root);return (Node3D)p.Duplicate();}

    // The worker owns this detached instance. The shared GLB cache supplies
    // a private copy without touching the character dressing dictionaries.
    public Task<Node3D?> PrepareFloorItem(string asset)=>AssetPreparation.Resource(()=>
        PlaceOnFloor(PackGltf.LoadScene(_pack.PathOf(asset),_pack.Root),1.25f,true));
    public static Node3D? PlaceOnFloor(Node3D model,float extent,bool layDown)
    {
        foreach(var animation in PackGltf.FindNodes<AnimationPlayer>(model))animation.Stop();
        var holder=new Node3D();holder.AddChild(model);
        var meshes=PackGltf.FindNodes<MeshInstance3D>(model).ToArray();
        Aabb? bounds=null;
        foreach(var mesh in meshes){var t=mesh.Transform;var parent=mesh.GetParent();while(parent is Node3D n&&n!=holder){t=n.Transform*t;parent=n.GetParent();}var box=t*mesh.GetAabb();bounds=bounds is {} b?b.Merge(box):box;}
        if(bounds is not {} bb||bb.Size.Length()<.001f){holder.Free();return null;}
        // Standalone weapon meshes often point up. Lay that longest axis down.
        if(layDown&&bb.Size.Y>Math.Max(bb.Size.X,bb.Size.Z)){model.RotateX(Mathf.Pi/2);bb=new Transform3D(new Basis(Vector3.Right,Mathf.Pi/2),Vector3.Zero)*bb;}
        float scale=extent/Math.Max(bb.Size.X,Math.Max(bb.Size.Y,bb.Size.Z));
        model.Position-=new Vector3(bb.GetCenter().X,bb.Position.Y,bb.GetCenter().Z);
        holder.Scale=Vector3.One*scale;holder.Position=Vector3.Up*.06f;holder.RotationDegrees=new Vector3(0,28,0);
        return holder;
    }

    public void Apply(Node3D scene, RegionPack characterPack, PackAsset model, string element, IReadOnlyList<string> equipment, PackAppearance? appearances = null, Arpg.Core.AppearanceReference? appearance = null)
    {
        foreach(var previous in PackGltf.FindNodes<Node3D>(scene).Where(n=>n.HasMeta("gear_item")).ToArray())
        {previous.GetParent().RemoveChild(previous);previous.QueueFree();}
        string? race = model.Metadata?["race"]?.GetValue<string>(), sex = model.Metadata?["gender"]?.GetValue<string>();
        JsonObject[] items = equipment.Distinct().Where(_items.ContainsKey).Select(id => _items[id]).OrderBy(PaintOrder).ToArray();
        if (race is null && model.Metadata?["characterAppearance"] is JsonObject npc && appearances is not null)
        {
            appearance = appearances.Npc(npc); race = appearance?.Race; sex = appearance?.Sex;
        }
        if (race is null || sex is null)
        {
            Attach(scene, items.Where(x => x["slot"]?.GetValue<string>() is "MainHand" or "OffHand").ToArray(), null, null);
            return;
        }
        PackAsset? natural = characterPack.AssetsWithRole("natural-character-atlas").FirstOrDefault();
        if (natural is null && (appearances is null || appearance is null)) { Attach(scene, items, race, sex); return; }
        string key = model.Id + "/" + PackAppearance.Key(appearance) + "/" + element + "/" + string.Join(';', items.Select(x => x["id"]!.GetValue<string>()));
        if (!_atlases.TryGetValue(key, out ImageTexture? atlas))
        {
            using var image = appearances is not null && appearance is not null ? appearances.Compose(appearance) : new Image();
            if ((appearances is null || appearance is null) && image.LoadPngFromBuffer(characterPack.ReadBytes(natural!.Id)) != Error.Ok) throw new InvalidDataException("Invalid natural body atlas.");
            image.Convert(Image.Format.Rgba8);
            JsonObject[] clothes = _defaultClothes.Where(_items.ContainsKey).Select(x => _items[x]).Where(x => items.All(i => i["slot"]!.GetValue<string>() != x["slot"]!.GetValue<string>())).ToArray();
            foreach (JsonObject item in clothes.Concat(items).OrderBy(PaintOrder))
                if (item["layers"]?[sex + "/" + (clothes.Contains(item) ? "natural" : element)]?.GetValue<string>() is { } layerId)
                {
                    Image layer = Layer(layerId);
                    if (layer.GetSize() != image.GetSize()) { layer = (Image)layer.Duplicate(); layer.Resize(image.GetWidth(), image.GetHeight(), Image.Interpolation.Nearest); }
                    image.BlendRect(layer, new Rect2I(Vector2I.Zero, layer.GetSize()), Vector2I.Zero);
                }
            image.GenerateMipmaps(); atlas = ImageTexture.CreateFromImage(image); _atlases[key] = atlas; _atlasOrder.Enqueue(key);
            while (_atlasOrder.Count > 128) _atlases.Remove(_atlasOrder.Dequeue());
        }
        int bodySlot = model.Metadata?["bodyTextureSlot"]?.GetValue<int>() ?? model.Metadata?["characterAppearance"]?["bodyTextureSlot"]?.GetValue<int>() ?? 0;
        ReplaceTexture(scene, "mat_" + bodySlot, atlas);
        if (appearances is not null && appearance is not null) appearances.Bind(scene, appearance);
        HashSet<int> visible = appearances is not null && appearance is not null ? appearances.Visible(appearance) : model.Metadata?["visibleGeosets"] is JsonArray baseSets ? baseSets.Select(x => x!.GetValue<int>()).ToHashSet() : [0];
        var equippedGeosets=items.Select(x=>new Arpg.Core.GeosetEquipment(Enum.Parse<Arpg.Core.GearSlot>(x["slot"]!.GetValue<string>()),x["displayId"]?.GetValue<int>()??0,((JsonArray)x["geosetGroups"]!).Select(g=>g!.GetValue<int>()).ToArray())).ToArray();
        uint raceId=(uint)Arpg.Core.HeroIdentity.Number(race);
        visible=Arpg.Core.CharacterGeosetRules.Apply(visible,equippedGeosets,raceId,sex=="Female"?1u:0u);
        if(!visible.Any(x=>x is >=1500 and <1600))visible.Add(1501); // changed from the ARPG's copy: without a cape 1501 closes the neck and the upper back
        foreach (MeshInstance3D mesh in PackGltf.FindNodes<MeshInstance3D>(scene))
            if (Geoset(mesh, scene) is { } geoset) mesh.Visible = visible.Contains(geoset);
        foreach (JsonObject item in items)
            if (item["cloak"]?.GetValue<string>() is { } cloak && (model.Metadata?["capeTextureSlots"] as JsonArray ?? (appearance is null ? null : appearances?.CapeSlots(appearance))) is JsonArray capeSlots)
                foreach (JsonNode? slot in capeSlots) ReplaceTexture(scene, "mat_" + slot!.GetValue<int>(), _pack.LoadTexture(cloak));
        Attach(scene, items, race, sex);
    }
    /// <summary>Legends: one piece on a body that no outfit dresses, such as the helmet of a boss.</summary>
    public void Wear(Node3D scene, string id, string? race, string? sex) { if (_items.TryGetValue(id, out var item)) Attach(scene, [item], race, sex); }
    private void Attach(Node3D scene, JsonObject[] items, string? race, string? sex)
    {
        foreach (JsonObject item in items)
        {
            foreach (JsonObject binding in ((JsonArray)item["models"]!).OfType<JsonObject>())
            {
                if (binding["race"]?.GetValue<string>() is { } requiredRace && requiredRace != race || binding["sex"]?.GetValue<string>() is { } requiredSex && requiredSex != sex) continue;
                string id = binding["assetId"]!.GetValue<string>(); bool shield=item["inventoryType"]?.GetValue<int>()==14;
                bool bow=item["slot"]!.GetValue<string>()=="Ranged"&&item["inventoryType"]?.GetValue<int>()==15;
                int socketId = shield ? 0 : bow ? 2 : binding["socket"]!.GetValue<int>();
                Node? socket = scene.FindChild("Attachment_" + socketId, true, false);
                if (socket is null) continue;
                if (!_models.TryGetValue(id, out Node3D? prototype)) { prototype = PackGltf.LoadScene(_pack.PathOf(id), _pack.Root); _models[id] = prototype; }
                var attachment = (Node3D)prototype.Duplicate(); attachment.Name = "Equipped_" + item["id"]!.GetValue<string>() + "_" + socketId;
                attachment.SetMeta("gear_item",item["id"]!.GetValue<string>());
                attachment.SetMeta("gear_slot", item["slot"]!.GetValue<string>());
                socket.AddChild(attachment);
            }
        }
    }
    public void Dispose() { foreach (Node3D model in _models.Values) model.Free(); _models.Clear(); _atlases.Clear(); _layers.Clear(); }
    private Image Layer(string id)
    {
        if (_layers.TryGetValue(id, out Image? image)) return image;
        image = new Image(); if (image.LoadPngFromBuffer(_pack.ReadBytes(id)) != Error.Ok) throw new InvalidDataException("Invalid gear layer.");
        image.Convert(Image.Format.Rgba8); _layers[id] = image; return image;
    }
    private static int PaintOrder(JsonObject item) => item["slot"]?.GetValue<string>() switch
    { "Shirt" => 1, "Legs" => 2, "Chest" => 3, "Feet" => 4, "Wrist" => 5, "Waist" => 6, "Hands" => 7, "Tabard" => 8, "Back" => 9, _ => 10 };
    internal static void ReplaceTexture(Node3D scene, string target, Texture2D texture)
    {
        foreach (MeshInstance3D mesh in PackGltf.FindNodes<MeshInstance3D>(scene))
        {
            if (mesh.Mesh is null) continue;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
                if (mesh.GetActiveMaterial(i) is BaseMaterial3D material && (material.ResourceName == target || material.ResourceName.StartsWith(target + "__", StringComparison.Ordinal)))
                { var copy = (BaseMaterial3D)material.Duplicate(); copy.AlbedoTexture = texture;
                    if(copy.HasMeta("client_unbound")){copy.AlbedoColor=Colors.White;copy.RemoveMeta("client_unbound");}
                    copy.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic; mesh.SetSurfaceOverrideMaterial(i, copy); }
        }
    }
    private static int? Geoset(Node node, Node root)
    {
        // Godot imports unnamed skinned nodes as Mesh, Mesh2, etc. The GLB
        // mesh resource keeps the real per-surface geoset. Armature_HairGeoset
        // describes a hair choice and must never control the entire body.
        if (node is MeshInstance3D mesh && mesh.Mesh is not null &&
            Arpg.Core.CharacterGeosetNames.TryParse(mesh.Mesh.ResourceName, out int resourceId)) return resourceId;
        for (Node? current = node; current is not null && current != root; current = current.GetParent())
            if (Arpg.Core.CharacterGeosetNames.TryParse(current.Name.ToString(), out int id)) return id;
        return null;
    }
}
