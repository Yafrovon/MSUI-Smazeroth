using System.Text.Json.Nodes;
using Godot;

namespace Arpg.Client.World;

/// <summary>
/// A validated PackBuilder output opened for reading by asset id. The whole
/// manifest is checked through <see cref="PackValidator"/>. Large catalogues can opt into validation
/// on first read. Other packs validate files at open time.
/// </summary>
public sealed class RegionPack
{
    private readonly Dictionary<string, PackAsset> _byId;
    private HashSet<string>? _verifiedOnRead;

    public string Root { get; }

    /// <summary>
    /// Where <c>objects/sha256/...</c> resolves: the pack root for a standalone
    /// pack, the world root for a tile sharing a consolidated object store.
    /// </summary>
    public string ObjectRoot { get; }

    public PackManifest Manifest { get; }

    private RegionPack(string root, string objectRoot, PackManifest manifest)
    {
        Root = root;
        ObjectRoot = objectRoot;
        Manifest = manifest;
        _byId = manifest.Assets.ToDictionary(asset => asset.Id, StringComparer.Ordinal);
    }

    /// <summary>
    /// Open a pack for reading. <paramref name="objectRoot"/> points at a shared
    /// object store when this pack is a consolidated world tile.
    ///
    /// <paramref name="verifyHashes"/> re-hashes every object, which the bake
    /// already did. Streaming leaves it off: re-hashing ~20 MB per tile on every
    /// load is a cost the phone budget will not carry, and structure, path and
    /// size are still checked either way.
    /// </summary>
    public static RegionPack? Open(
        string packRoot,
        out string? error,
        string? objectRoot = null,
        bool verifyHashes = true,
        bool verifyOnRead = false)
    {
        PackValidationResult result = PackValidator.Validate(
            packRoot,
            assetId: null,
            verifyHashes: verifyHashes,
            requireModel: false,
            objectRoot: objectRoot, deferFileChecks: verifyOnRead||Legends.Phone.On); // Pocket: the phone package holds only the files that are used
        if (result.Errors.Count > 0 || result.Manifest is null)
        {
            error = result.Errors.Count > 0 ? string.Join("\n", result.Errors) : "The pack manifest could not be read.";
            return null;
        }
        error = null;
        var pack=new RegionPack(result.PackRoot, result.ObjectRoot ?? result.PackRoot, result.Manifest);
        if(verifyOnRead)pack._verifiedOnRead=new(StringComparer.Ordinal);
        return pack;
    }

    public bool Has(string assetId) => _byId.ContainsKey(assetId);

    public PackAsset? Find(string assetId) => _byId.GetValueOrDefault(assetId);

    public IEnumerable<PackAsset> AssetsWithRole(string role) =>
        Manifest.Assets.Where(asset => asset.Metadata?["role"]?.GetValue<string>() == role);

    /// <summary>Pocket: every file asked for, while the phone package is being put together.</summary>
    public static HashSet<string>? Used;
    public string PathOf(string assetId)
    {
        PackAsset asset = Find(assetId)
            ?? throw new InvalidDataException($"Pack asset '{assetId}' is not in the manifest.");
        string path=System.IO.Path.GetFullPath(System.IO.Path.Combine(ObjectRoot, asset.ObjectPath.Replace('/', System.IO.Path.DirectorySeparatorChar)));
        if(Used is {} used)lock(used)used.Add(path);
        // For large catalogues, validate each file on its first access, before
        // passing the path to a decoder. The compiler still verifies the whole pack.
        if(_verifiedOnRead is {} verified)
        {
            lock(verified)
            {
                if(!verified.Contains(path))
                {
                    var errors=new List<string>();
                    PackValidator.CheckObject(ObjectRoot,asset,path,true,errors);
                    if(errors.Count>0)throw new InvalidDataException(string.Join("\n",errors));
                    verified.Add(path);
                }
            }
        }
        return path;
    }

    public byte[] ReadBytes(string assetId) => File.ReadAllBytes(PathOf(assetId));

    public JsonObject ReadJson(string assetId)
    {
        JsonNode? node = JsonNode.Parse(File.ReadAllText(PathOf(assetId)));
        return node as JsonObject ?? throw new InvalidDataException($"Pack asset '{assetId}' is not a JSON object.");
    }

    /// <summary>
    /// Compressed variants this hardware can actually sample, best first.
    ///
    /// **Only formats the GPU supports.** Handing Godot an ETC2 image on a
    /// desktop GPU does not fail - it silently decompresses to RGBA8, which
    /// costs the full uncompressed VRAM *and* loses quality to a round trip
    /// through a lossy format. That is strictly worse than just loading the
    /// PNG, so an unsupported variant must be ignored, not merely tolerated.
    /// Observed on an NVIDIA RTX A2000: "Image format ETC2_RGBA8 not supported
    /// by hardware, converting to RGBA8."
    ///
    /// The variant store is therefore an overlay for the platforms that want
    /// it, and desktop simply keeps using the canonical PNG.
    /// </summary>
    private static readonly Lazy<string[]> VariantModes = new(() =>
    {
        var modes = new List<string>();
        if (OS.HasFeature("astc")) modes.Add("astc");
        if (OS.HasFeature("etc2")) modes.Add("etc2");
        if (modes.Count == 0) GD.Print("[pack] no GPU-compressed texture format supported; using PNG");
        else GD.Print($"[pack] compressed texture formats available: {string.Join(", ", modes)}");
        return modes.ToArray();
    });

    /// <summary>
    /// A compressed variant for an asset, or null. Costs one File.Exists per
    /// distinct texture, and textures are cached by the caller.
    /// </summary>
    private string? FindVariant(string assetId)
    {
        PackAsset? asset = Find(assetId);
        if (asset is null || asset.Sha256.Length != 64) return null;
        foreach (string mode in VariantModes.Value)
        {
            string candidate = System.IO.Path.Combine(ObjectRoot, "textures", mode, asset.Sha256 + ".atex");
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    /// <summary>
    /// Read an .atex container written by the bake-time transcoder: magic,
    /// format, dimensions, mip flag, then raw compressed blocks that go straight
    /// into an Image with no decode step.
    /// </summary>
    private static ImageTexture? TryLoadVariant(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            if (reader.ReadByte() != (byte)'A' || reader.ReadByte() != (byte)'T'
                || reader.ReadByte() != (byte)'X' || reader.ReadByte() != (byte)'1') return null;

            var format = (Image.Format)reader.ReadInt32();
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();
            bool mipmaps = reader.ReadBoolean();
            int length = reader.ReadInt32();
            if (width <= 0 || height <= 0 || length <= 0) return null;

            byte[] payload = reader.ReadBytes(length);
            if (payload.Length != length) return null;

            Image image = Image.CreateFromData(width, height, mipmaps, format, payload);
            return ImageTexture.CreateFromImage(image);
        }
        catch (Exception ex) when (ex is IOException or EndOfStreamException or ArgumentException)
        {
            GD.PrintErr($"[pack] unusable texture variant {path}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Load a texture asset, preferring a bake-time GPU-compressed variant when
    /// one exists and falling back to the canonical PNG.
    ///
    /// The variant costs the same on disk but a quarter to an eighth as much in
    /// VRAM, which is the constraint that actually decides how many tiles a
    /// phone can hold resident.
    /// </summary>
    public ImageTexture LoadTexture(string assetId, bool mipmaps = true)
        => AssetCache.Texture(ObjectRoot+"/"+Find(assetId)?.Sha256+"/"+mipmaps,()=>LoadTextureUncached(assetId,mipmaps));
    private ImageTexture LoadTextureUncached(string assetId,bool mipmaps)
    {
        if(_verifiedOnRead!=null)PathOf(assetId);
        if (FindVariant(assetId) is { } variantPath && TryLoadVariant(variantPath) is { } variant)
        {
            VariantHits++;
            return variant;
        }

        var image = new Image();
        Error error = image.LoadPngFromBuffer(ReadBytes(assetId));
        if (error != Error.Ok)
            throw new InvalidDataException($"Pack asset '{assetId}' is not a readable PNG ({error}).");
        if (mipmaps && !image.HasMipmaps()) image.GenerateMipmaps();
        PngLoads++;
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Textures served from a compressed variant, for diagnostics.</summary>
    public int VariantHits { get; private set; }

    /// <summary>Textures that fell back to the canonical PNG.</summary>
    public int PngLoads { get; private set; }
}

/// <summary>Runtime GLB import with the fixes a WoW-derived model needs in Godot.</summary>
public static class PackGltf
{
    public static Node3D LoadScene(string glbPath, string baseDirectory,bool cache=true,bool streamedPlacement=false,bool creature=false)
        => cache?PackGltfCache.Load(glbPath,baseDirectory,()=>ImportScene(glbPath,baseDirectory,streamedPlacement),creature,streamedPlacement):ImportScene(glbPath,baseDirectory,streamedPlacement);

    internal static Node3D LoadCreature(string path,string directory,PackGltfCache.CreatureProbe probe)
        =>PackGltfCache.LoadPrepared(path,()=>ImportScene(path,directory,false),true,probe);

    // Engine thread only. Measure work inside a callback separately from
    // the time a background decoder spent waiting for that callback.
    internal static double SurfaceBindingMs {get; private set;}
    internal static double SceneConstructionMs {get; private set;}
    internal static string SlowestScene {get; private set;}="";
    internal static double SlowestSceneMs {get; private set;}
    internal static void ResetSceneSample()
    {
        SlowestScene="";
        SlowestSceneMs=0;
    }

    // Crossroads travel repeatedly wedged the native GLTF node factory on
    // the resource worker during scene retirement. Decode on the worker,
    // then construct the node tree on the engine thread. Only the worker
    // waits. The streamer polls completion and shutdown awaits asynchronously.
    internal static T OnEngineThread<T>(Func<T> build)
    {
        if(OS.GetThreadCallerId()==OS.GetMainThreadId())return build();
        var result=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Callable.From(()=>{
            try{result.SetResult(build());}
            catch(Exception e){result.SetException(e);}
        }).CallDeferred();
        return result.Task.GetAwaiter().GetResult();
    }

    private static Node3D ImportScene(string glbPath,string baseDirectory,bool streamedPlacement,bool native=false)
    {
        if(streamedPlacement&&!native&&!OS.GetCmdlineUserArgs().Contains("--native-placement")&&
            TerrainMeshes.ReadFlat(glbPath,null,default) is {} flat)
        {
            if(OS.GetCmdlineUserArgs().Contains("--check-placement")){
                try{
                    var reference=ImportScene(glbPath,baseDirectory,true,true);
                    try{StaticPlacement.Compare(flat,reference,glbPath);}
                    finally{reference.Free();}
                }catch{flat.Free();throw;}
            }
            return flat;
        }
        // The generated scene owns its resources. Release the temporary
        // importer and decoded state now, not on a later gameplay GC.
        using var document = new GltfDocument();
        using var state = new GltfState();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        Error error = document.AppendFromFile(glbPath, state, 0, baseDirectory);
        long read=timer.ElapsedMilliseconds;
        if (error != Error.Ok)
            throw new InvalidDataException($"GLB import failed ({error}): {glbPath}");
        // Older packs named unfilled cape materials "unbound_transparent".
        // Recover their source slot from GLB extras before binding owned gear.
        var images=new Dictionary<ulong,byte[]>();
        using(var input=File.OpenRead(glbPath))
        using(var reader=new BinaryReader(input))
        {
            input.Position=12;int count=reader.ReadInt32();reader.ReadInt32();
            using var json=System.Text.Json.JsonDocument.Parse(reader.ReadBytes(count));
            if(json.RootElement.TryGetProperty("materials",out var entries))
            {
                var materials=state.GetMaterials();int index=0;
                foreach(var entry in entries.EnumerateArray())
                {
                    var material=materials[index++];
                    IndexAlbedo(json.RootElement,entry,material,reader,count,images);
                    // External texture IDs replace M2 material names. Preserve the original
                    // blend equation even when the GLB only describes it as BLEND.
                    if(material.ResourceName.StartsWith("tex:",StringComparison.Ordinal)
                        &&entry.TryGetProperty("extras",out var properties)
                        &&properties.TryGetProperty("wowBlendMode",out var mode)
                        &&mode.TryGetInt32(out int blend)&&blend is >=0 and <=6)
                        material.SetMeta("wow_blend",blend);
                    if(entry.TryGetProperty("name",out var name)&&name.GetString() is {} label&&label.StartsWith("unbound_transparent__")&&entry.TryGetProperty("extras",out var extras)&&extras.TryGetProperty("wowTextureIndex",out var slot))
                    {material.ResourceName="mat_"+slot.GetInt32()+label[label.IndexOf("__",StringComparison.Ordinal)..];material.SetMeta("client_unbound",true);}
                }
            }
        }
        long metadata=timer.ElapsedMilliseconds;
        // Allocate the renderer handles for imported surfaces on the engine
        // thread. Building skeletons and animation tracks can take a full
        // frame per rig, so keep those on the resource worker.
        if(!streamedPlacement&&OS.GetThreadCallerId()!=OS.GetMainThreadId())
        {
            var surfaces=state.GetMaterials();
            // GetRid builds the shader for the current material key. Bind
            // with the final sampler now, or every new actor can compile
            // a temporary shader that is discarded by EnsureMipmaps.
            foreach(var surface in surfaces)
                if(surface is StandardMaterial3D material)
                    material.TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
            if(surfaces.Count>0)OnEngineThread(()=>{
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                foreach(var surface in surfaces)surface?.GetRid();
                SurfaceBindingMs+=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                return true;
            });
        }
        Node? generated = streamedPlacement?OnEngineThread(()=>{
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            var tree=document.GenerateScene(state);
            double elapsed=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            SceneConstructionMs+=elapsed;
            if(elapsed>SlowestSceneMs)
            {
                SlowestSceneMs=elapsed;
                SlowestScene=System.IO.Path.GetFileName(glbPath);
            }
            return tree;
        }):document.GenerateScene(state);
        if (generated is not Node3D scene)
            throw new InvalidDataException($"GLB produced no 3D scene: {glbPath}");
        long nodes=timer.ElapsedMilliseconds;
        try{EnsureMipmaps(scene,images);}
        catch{scene.Free();throw;}
        if(timer.ElapsedMilliseconds>=20&&OS.GetCmdlineUserArgs().Contains("--profile-import"))
            GD.Print($"[import] {Path.GetFileName(glbPath)} read={read} metadata={metadata-read} nodes={nodes-metadata} mip={timer.ElapsedMilliseconds-nodes} placement={streamedPlacement}");
        return scene;
    }

    internal static void ApplySourceBlend(StandardMaterial3D material,int? source)
    {
        if (source is {} blend)
        {
            // Same M2 equations as MSUIClient AttachedItemRenderer.ApplyBlendMode.
            // glTF alphaMode cannot represent the additive shine pass on a blade.
            material.BlendMode=blend is 3 or 4?BaseMaterial3D.BlendModeEnum.Add:blend is 5 or 6?BaseMaterial3D.BlendModeEnum.Mul:BaseMaterial3D.BlendModeEnum.Mix;
            material.Transparency=blend==0?BaseMaterial3D.TransparencyEnum.Disabled:blend==1?BaseMaterial3D.TransparencyEnum.AlphaScissor:BaseMaterial3D.TransparencyEnum.Alpha;
            if(blend==1)material.AlphaScissorThreshold=.5f;
            // Modulate2x is applied after fogging in VanillaWorldMaterials.
        }
        material.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
    }

    internal static int? SourceBlend(StandardMaterial3D material,Mesh mesh)=>
        material.HasMeta("wow_blend")?material.GetMeta("wow_blend").AsInt32()
            :Arpg.Core.M2MaterialRules.BlendMode(material.ResourceName,mesh.ResourceName);

    /// <summary>
    /// Runtime-imported textures arrive without mipmaps and with nearest
    /// filtering on some paths; WoW textures tile at distance and shimmer
    /// badly without them.
    /// </summary>
    private static void EnsureMipmaps(Node root,Dictionary<ulong,byte[]> images)
    {
        var seen = new HashSet<ulong>();
        var prepared=new Dictionary<ulong,ImageTexture>();
        bool check=OS.GetCmdlineUserArgs().Contains("--check-albedo");
        foreach (MeshInstance3D meshInstance in FindNodes<MeshInstance3D>(root))
        {
            if (meshInstance.Mesh is null) continue;
            int surfaces = meshInstance.Mesh.GetSurfaceCount();
            for (int i = 0; i < surfaces; i++)
            {
                if (meshInstance.Mesh.SurfaceGetMaterial(i) is not StandardMaterial3D material) continue;
                if (!seen.Add(material.GetInstanceId())) continue;
                ApplySourceBlend(material,SourceBlend(material,meshInstance.Mesh));
                if (material.AlbedoTexture is ImageTexture texture)
                {
                    ulong id=texture.GetInstanceId();
                    if(images.TryGetValue(id,out var png))
                    {
                        if(!prepared.TryGetValue(id,out var ready))
                            prepared[id]=ready=FromAlbedo(texture,png,check);
                        material.AlbedoTexture=ready;
                        continue;
                    }
                    using Image? image = texture.GetImage();
                    if (image is not null && !image.HasMipmaps())
                    {
                        image.GenerateMipmaps();
                        material.AlbedoTexture = ImageTexture.CreateFromImage(image);
                    }
                }
            }
        }
        if(check&&prepared.Count>0)GD.Print($"[albedo] compared={prepared.Count}");
    }

    // A texture readback waits on the rendering server. The pack writer embeds
    // the original PNG in the GLB. Read it once per albedo texture while the
    // file is open and keep the imported sampler and material properties.
    private static void IndexAlbedo(System.Text.Json.JsonElement root,System.Text.Json.JsonElement entry,
        Material material,BinaryReader reader,int jsonLength,Dictionary<ulong,byte[]> images)
    {
        if(material is not StandardMaterial3D{AlbedoTexture:ImageTexture texture}||
            !entry.TryGetProperty("pbrMetallicRoughness",out var pbr)||
            !pbr.TryGetProperty("baseColorTexture",out var albedo)||
            !albedo.TryGetProperty("index",out var index))return;
        ulong id=texture.GetInstanceId();
        if(images.ContainsKey(id)||!root.GetProperty("textures")[index.GetInt32()].TryGetProperty("source",out var source))return;
        var image=root.GetProperty("images")[source.GetInt32()];
        if(!image.TryGetProperty("bufferView",out var viewIndex)||
            !image.TryGetProperty("mimeType",out var mime)||mime.GetString()!="image/png")return;
        var view=root.GetProperty("bufferViews")[viewIndex.GetInt32()];
        if(view.GetProperty("buffer").GetInt32()!=0||root.GetProperty("buffers")[0].TryGetProperty("uri",out _))return;
        long offset=view.TryGetProperty("byteOffset",out var start)?start.GetInt32():0;
        int length=view.GetProperty("byteLength").GetInt32();
        long at=28L+jsonLength+offset;
        if(offset<0||length<=0||at>reader.BaseStream.Length-length)return;
        reader.BaseStream.Position=at;
        images[id]=reader.ReadBytes(length);
    }

    private static ImageTexture FromAlbedo(ImageTexture original,byte[] png,bool check)
    {
        using var image=new Image();
        if(image.LoadPngFromBuffer(png)!=Error.Ok||image.GetWidth()!=original.GetWidth()||image.GetHeight()!=original.GetHeight())
            throw new InvalidDataException("Inconsistent embedded albedo.");
        if(image.GenerateMipmaps()!=Error.Ok)throw new InvalidDataException("Cannot generate albedo mipmaps.");
        if(check)
        {
            using var baseline=original.GetImage();
            if(!baseline.HasMipmaps())baseline.GenerateMipmaps();
            if(baseline.GetFormat()!=image.GetFormat())baseline.Convert(image.GetFormat());
            if(!image.GetData().AsSpan().SequenceEqual(baseline.GetData()))
                throw new InvalidDataException($"Albedo changed at {image.GetSize()}");
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static IEnumerable<T> FindNodes<T>(Node root) where T : Node
    {
        if (root is T match) yield return match;
        foreach (Node child in root.GetChildren())
        {
            foreach (T descendant in FindNodes<T>(child)) yield return descendant;
        }
    }
}
