using System.Text.Json.Nodes;
using Godot;

namespace Arpg.Client.World;

/// <summary>
/// A character model pack (the vanilla Human Male proof) opened once and
/// instanced many times. Each instance applies the pack's visible geosets,
/// swaps the armor atlas to a wearer element, and exposes animation playback
/// with M2 global sequences kept looping beside the foreground clip.
/// </summary>
public sealed class PackCharacter
{
    private readonly RegionPack _pack;
    private readonly PackAsset _model;
    private readonly HashSet<int>? _visibleGeosets;
    private readonly Dictionary<string, ImageTexture> _elementTextures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _elementTargets = new(StringComparer.OrdinalIgnoreCase);
    private Node3D? _prototype;

    public string DefaultAnimation { get; }
    public float Scale { get; }
    public IReadOnlyCollection<string> Elements => _elementTextures.Keys;

    private PackCharacter(RegionPack pack, PackAsset model)
    {
        _pack = pack;
        _model = model;
        _visibleGeosets = ReadGeosets(model.Metadata);
        if (_visibleGeosets is not null && model.Metadata?["characterAppearance"] is JsonObject) Arpg.Core.CharacterGeosetRules.EnsureScalp(_visibleGeosets);
        DefaultAnimation = model.Metadata?["defaultAnimation"]?.GetValue<string>() ?? "Stand";
        Scale = ReadScale(model.Metadata);
        if (model.Metadata?["animations"] is JsonArray declaredClips)
        {
            DeclaredAnimations = declaredClips
                .Select(node => node?.GetValue<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToList();
        }

        // The shared creature pack contains the whole world. Resolve the
        // model's own dependencies using the pack index on each cache miss.
        foreach (string id in model.DependsOn)
        {
            var asset=pack.Find(id);
            if (asset is null || asset.MediaType != "image/png") continue;
            string? element = asset.Metadata?["element"]?.GetValue<string>();
            string? target = asset.Metadata?["targetMaterial"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(element) || string.IsNullOrWhiteSpace(target)) continue;
            _elementTextures[element] = pack.LoadTexture(asset.Id);
            _elementTargets[element] = target;
        }
    }

    public static PackCharacter? Open(string packRoot, out string? error)
    {
        RegionPack? pack = RegionPack.Open(packRoot, out error);
        if (pack is null) return null;
        PackAsset? model = pack.Manifest.Assets.FirstOrDefault(asset =>
            asset.Kind == "model" && asset.MediaType == "model/gltf-binary");
        if (model is null)
        {
            error = "The character pack contains no GLB model.";
            return null;
        }
        return new PackCharacter(pack, model);
    }

    public static PackCharacter FromPack(RegionPack pack, PackAsset model) => new(pack, model);

    internal static async Task<PackCharacter> PrepareCreature(RegionPack pack,PackAsset asset)
    {
        // The model queue already bounds pending jobs. Overlap hashing, file
        // checks and parsing with other imports, never scene construction.
        bool outfit=asset.Metadata?["characterAppearance"] is JsonObject&&asset.Metadata?["visibleGeosets"] is JsonArray;
        var probe=OS.GetCmdlineUserArgs().Contains("--native-creatures")?null:
            await AssetPreparation.Cpu(()=>PackGltfCache.Probe(pack.PathOf(asset.Id),outfit)).ConfigureAwait(false);
        return await AssetPreparation.Resource(()=>
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            var result=FromPack(pack,asset);
            result.Prepare(probe);
            if(OS.GetCmdlineUserArgs().Contains("--profile-import"))
                GD.Print($"[model-prep] {asset.Id} resource={System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2}ms");
            return result;
        }).ConfigureAwait(false);
    }

    public void Prepare()=>Prepare(null);
    private void Prepare(PackGltfCache.CreatureProbe? probe)
    {
        if(_prototype!=null)return;
        bool creature=_model.Id.StartsWith("models/vanilla/creature/",StringComparison.Ordinal);
        string path=_pack.PathOf(_model.Id);
        var root=creature&&probe!=null?PackGltf.LoadCreature(path,_pack.Root,probe):
            PackGltf.LoadScene(path,_pack.Root,creature:creature);
        try
        {
            // A baked citizen has a fixed outfit. The pack writer puts each
            // alternative on a leaf mesh, with animation on the skeleton.
            // Only trim this display's private copy. The shared cache and
            // dynamic player models must retain every selectable geoset.
            if(creature&&_visibleGeosets!=null&&_model.Metadata?["characterAppearance"] is JsonObject&&
                !OS.GetCmdlineUserArgs().Contains("--full-citizen-meshes"))
                TrimCitizen(root,_visibleGeosets);
            _prototype=root;
        }
        catch{root.Free();throw;}
    }

    private void TrimCitizen(Node3D root,HashSet<int> visible)
    {
        bool check=OS.GetCmdlineUserArgs().Contains("--check-creatures");
        bool Hidden(MeshInstance3D mesh)=>TryReadGeosetId(mesh,root,out int id)&&!visible.Contains(id);
        var meshes=PackGltf.FindNodes<MeshInstance3D>(root).ToArray();
        var omitted=meshes.Where(m=>m.GetChildCount()==0&&Hidden(m)).ToArray();
        if(omitted.Length==0)return;
        // In comparison mode include node paths and surface overrides. A
        // material swap can preserve all mesh names while changing a face.
        string[] Signature(Node3D scene)=>PackGltf.FindNodes<MeshInstance3D>(scene)
            .Where(m=>!TryReadGeosetId(m,scene,out int id)||visible.Contains(id))
            .Select(m=>$"{scene.GetPathTo(m)} {m.Mesh.GetInstanceId()} {m.Skin?.GetInstanceId()} {m.Transform} "+
                string.Join(",",Enumerable.Range(0,m.Mesh.GetSurfaceCount()).Select(i=>CreatureVariant.Source(m,i)?.GetInstanceId())))
            .ToArray();
        var expected=check?Signature(root):null;
        foreach(var mesh in omitted)mesh.Free();
        if(!check)return;
        var copy=(Node3D)root.Duplicate();
        try
        {
            if(!Signature(copy).SequenceEqual(expected!))throw new InvalidDataException("Citizen mesh mismatch "+AssetId);
            GD.Print($"[citizen-mesh] {AssetId} visible={expected!.Length} omitted={omitted.Length}");
        }
        finally{copy.Free();}
    }
    public string AssetId => _model.Id;

    /// <summary>Clip names the pack declares for this model, when its metadata lists them.</summary>
    public IReadOnlyList<string> DeclaredAnimations { get; private set; } = Array.Empty<string>();

    /// <summary>Release the cached prototype scene; instances already handed out are unaffected.</summary>
    public void Dispose()
    {
        _prototype?.Free();
        _prototype = null;
    }

    public CharacterInstance Instantiate(string? element, PackGear? gear = null, IReadOnlyList<string>? equipped = null, PackAppearance? appearances = null, Arpg.Core.AppearanceReference? appearance = null, bool preview = false,bool deferAnimation=false)
    {
        Prepare();
        if(_prototype==null)throw new InvalidOperationException("Missing prototype "+AssetId);
        var scene = (Node3D)_prototype.Duplicate();
        if((preview||gear!=null||!string.IsNullOrEmpty(element))&&scene.HasMeta("creature_outfit"))
            CreatureVariant.BindPreview(scene);

        if (_visibleGeosets is not null)
        {
            foreach (MeshInstance3D mesh in PackGltf.FindNodes<MeshInstance3D>(scene))
            {
                if (TryReadGeosetId(mesh, scene, out int id)) mesh.Visible = _visibleGeosets.Contains(id);
            }
        }

        if (!string.IsNullOrWhiteSpace(element) &&
            _elementTextures.TryGetValue(element, out ImageTexture? texture) &&
            _elementTargets.TryGetValue(element, out string? target))
        {
            foreach (MeshInstance3D meshInstance in PackGltf.FindNodes<MeshInstance3D>(scene))
            {
                if (meshInstance.Mesh is null) continue;
                for (int surface = 0; surface < meshInstance.Mesh.GetSurfaceCount(); surface++)
                {
                    Material? material = meshInstance.GetActiveMaterial(surface);
                    if (material is not BaseMaterial3D baseMaterial || !MatchesMaterialFamily(material.ResourceName, target)) continue;
                    var copy = (BaseMaterial3D)baseMaterial.Duplicate();
                    copy.AlbedoTexture = texture;
                    copy.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
                    meshInstance.SetSurfaceOverrideMaterial(surface, copy);
                }
            }
        }

        gear?.Apply(scene, _pack, _model, element ?? "natural", equipped ?? [], appearances, appearance);

        if (!preview) VanillaWorldMaterials.Apply(scene,actor:true);
        var instance = new CharacterInstance(scene, Scale,deferAnimation);
        if(!deferAnimation)instance.Play(DefaultAnimation);
        return instance;
    }

    private static HashSet<int>? ReadGeosets(JsonObject? metadata)
    {
        if (metadata?["visibleGeosets"] is not JsonArray array) return null;
        var visible = new HashSet<int>();
        foreach (JsonNode? value in array)
        {
            try { if (value is not null) visible.Add(value.GetValue<int>()); }
            catch (InvalidOperationException) { }
        }
        return visible.Count == 0 ? null : visible;
    }

    private static float ReadScale(JsonObject? metadata)
    {
        try
        {
            float value = metadata?["scale"]?.GetValue<float>() ?? 1f;
            return float.IsFinite(value) && value > 0 && value <= 100 ? value : 1f;
        }
        catch (InvalidOperationException) { return 1f; }
    }

    private static bool TryReadGeosetId(MeshInstance3D mesh, Node traversalRoot, out int id)
    {
        if (TryParseGeosetName(mesh.Name.ToString(), out id)) return true;
        if (mesh.Mesh is not null && TryParseGeosetName(mesh.Mesh.ResourceName, out id)) return true;
        Node? ancestor = mesh.GetParent();
        while (ancestor is not null)
        {
            if (TryParseGeosetName(ancestor.Name.ToString(), out id)) return true;
            if (ancestor == traversalRoot) break;
            ancestor = ancestor.GetParent();
        }
        id = 0;
        return false;
    }

    private static bool TryParseGeosetName(string name, out int id) => Arpg.Core.CharacterGeosetNames.TryParse(name, out id);

    private static bool MatchesMaterialFamily(string actualName, string targetName) =>
        string.Equals(actualName, targetName, StringComparison.Ordinal) ||
        actualName.StartsWith(targetName + "__", StringComparison.Ordinal);
}

/// <summary>An instanced character with its animation players wired up.</summary>
public sealed partial class CharacterInstance
{
    private readonly AnimationPlayer[] _players;
    private readonly List<AnimationPlayer> _globalLoops = new();
    private string? _current;

    public Node3D Root { get; }
    public float Scale { get; }

    private bool _active;
    internal CharacterInstance(Node3D root, float scale,bool deferAnimation=false)
    {
        Root = root;
        Scale = scale;
        _players = PackGltf.FindNodes<AnimationPlayer>(root).ToArray();
        if(!deferAnimation)Activate();
    }

    public void Activate(){if(_active)return;_active=true;StartGlobalLoops();}
    public string? Current => _current;

    public IReadOnlyList<string> Animations => _players.SelectMany(x => x.GetAnimationList()).Select(x => x.ToString()).Distinct().ToArray();
    public double Duration(string animation) => _players.FirstOrDefault(x => x.HasAnimation(animation))?.GetAnimation(animation).Length ?? .6;

    public bool Has(string animation) => _players.Any(player => player.HasAnimation(animation));

    /// <summary>Play a clip by name; locomotion clips loop, others hold their last frame.</summary>
    public bool Play(string animation, float speed = 1, bool restart = false)
    {
        if (_current == animation && !restart) return true;
        foreach (AnimationPlayer player in _players)
        {
            if (!player.HasAnimation(animation)) continue;
            Animation clip = player.GetAnimation(animation);
            var looping=IsLooping(animation)?Animation.LoopModeEnum.Linear:Animation.LoopModeEnum.None;if(clip.LoopMode!=looping)clip.LoopMode=looping;
            player.SpeedScale = speed;
            if (restart) player.Stop();
            player.Play(animation, customBlend: 0.08 / Math.Max(.1f, speed));
            _current = animation;
            return true;
        }
        return false;
    }

    private void StartGlobalLoops()
    {
        foreach (AnimationPlayer source in _players)
        {
            foreach (StringName candidate in source.GetAnimationList())
            {
                if (!candidate.ToString().StartsWith("GlobalSequence_", StringComparison.Ordinal)) continue;
                if (source.GetParent() is not null)
                    _globalLoops.Add(PlayGlobal(source, candidate));
            }
        }
    }

    // Duplicating the whole player also imports the other clips' tracks
    // into its mixer. A scale-only global loop then resets the animated
    // hand position to the bind pose. Give each loop only its own tracks.
    internal static AnimationPlayer PlayGlobal(AnimationPlayer source, StringName name)
    {
        var clip = source.GetAnimation(name);
        if (clip.LoopMode != Animation.LoopModeEnum.Linear) clip.LoopMode = Animation.LoopModeEnum.Linear;
        var library = new AnimationLibrary();
        library.AddAnimation(name, clip);
        var loop = new AnimationPlayer { RootNode = source.RootNode, SpeedScale = source.SpeedScale };
        loop.AddAnimationLibrary("", library);
        source.GetParent().AddChild(loop);
        loop.Play(name);
        return loop;
    }

    private static bool IsLooping(string name) =>
        name is "Stand" or "Walk" or "Run" or "Walkbackwards" or "Jump" or "Fall" or "Swim" or "SwimIdle" or "Mount" ||
        name.StartsWith("Ready", StringComparison.Ordinal);
}
