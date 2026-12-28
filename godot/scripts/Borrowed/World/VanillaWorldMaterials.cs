using Godot;
using System.Text.Json;
using Arpg.Core;
namespace Arpg.Client.World;

public static class VanillaWorldMaterials
{
    private static bool _initialized;
    private static ImageTexture? _emptyCutFloor;
    private static readonly Dictionary<string, Shader> Shaders = new();
    // Read on the main thread while a worker prepares the next model.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Shader,bool> ActorShaders = new();
    // Keep the C# wrappers alive for as long as their native surfaces can
    // draw. A prepared scene can be off-tree for many frames. Only retire
    // batches once the owning scene has actually been freed.
    private static readonly System.Collections.Concurrent.ConcurrentQueue<(Node Owner,List<ShaderMaterial> Materials)> Retained = new();
    private static readonly Queue<List<ShaderMaterial>> Retiring = new();
    private static int _released;

    // Called on the main thread. Limit both owner checks and native disposals
    // per frame, including when a whole region leaves the streaming radius.
    public static void CollectRetired(int checks = 16, int budget = 128)
    {
        int count = Math.Min(checks, Retained.Count);
        for (int i=0; i<count && Retained.TryDequeue(out var batch); i++)
        {
            if (GodotObject.IsInstanceValid(batch.Owner)) Retained.Enqueue(batch);
            else Retiring.Enqueue(batch.Materials);
        }
        while (budget-- > 0 && Retiring.TryPeek(out var materials))
        {
            var material = materials[^1];
            materials.RemoveAt(materials.Count - 1);
            if (materials.Count == 0) Retiring.Dequeue();
            // Detach while the material still has a valid RID. The worker
            // preparing the next tile can be binding the same shader.
            lock (Shaders) material.Shader = null;
            material.Dispose();
            _released++;
        }
    }

    public static void ReleaseCaches()
    {
        CollectRetired(int.MaxValue,int.MaxValue);
        GD.Print($"[materials] released={_released} liveScenes={Retained.Count}");
    }
    // Allocate an unbound RID before assigning a shared shader. In Godot
    // 4.6 the lazy create-from-shader path can update shader ownership on
    // the worker while the render thread frees materials on a previous tile.
    // Setting the shader on an allocated material uses the server queue.
    internal static ShaderMaterial Bind(Shader shader)
    {
        lock (Shaders)
        {
            var material = new ShaderMaterial();
            _ = material.GetRid();
            material.Shader = shader;
            return material;
        }
    }

    internal static ShaderMaterial CopyForFade(ShaderMaterial source)
    {
        lock (Shaders) return (ShaderMaterial)source.Duplicate();
    }

    public static void Initialize()
    {
        if (_initialized) return; _initialized = true;
        Vfx.VfxQuality.Detect(); Vfx.FxLights.Register();
        foreach (string name in new[] { "wow_ambient", "wow_diffuse", "wow_sun", "wow_fog" })
            RenderingServer.GlobalShaderParameterAdd(name, RenderingServer.GlobalShaderParameterType.Vec3, new Vector3(.5f,.5f,.5f));
        RenderingServer.GlobalShaderParameterAdd("wow_stream_time",RenderingServer.GlobalShaderParameterType.Float,0f);
        RenderingServer.GlobalShaderParameterAdd("wow_room_floor",RenderingServer.GlobalShaderParameterType.Bool,false);
        RenderingServer.GlobalShaderParameterAdd("wow_room_local",RenderingServer.GlobalShaderParameterType.Bool,false);
        RenderingServer.GlobalShaderParameterAdd("wow_room_focus",RenderingServer.GlobalShaderParameterType.Float,-100000f);
        RenderingServer.GlobalShaderParameterAdd("wow_dungeon_light",RenderingServer.GlobalShaderParameterType.Float,0f);
        RenderingServer.GlobalShaderParameterAdd("wow_room_soft",RenderingServer.GlobalShaderParameterType.Float,0f);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_encounter",RenderingServer.GlobalShaderParameterType.Vec4,Vector4.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_feet",RenderingServer.GlobalShaderParameterType.Vec4,new Vector4(0,0,0,-1));
        RenderingServer.GlobalShaderParameterAdd("wow_cut_floor",RenderingServer.GlobalShaderParameterType.Vec4,new Vector4(0,1,0,0));
        using(var empty=Image.CreateEmpty(1,1,false,Image.Format.Rgbaf))_emptyCutFloor=ImageTexture.CreateFromImage(empty);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_floor_map",RenderingServer.GlobalShaderParameterType.Sampler2D,_emptyCutFloor);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_reveal_map",RenderingServer.GlobalShaderParameterType.Sampler2D,_emptyCutFloor);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_floor_grid",RenderingServer.GlobalShaderParameterType.Vec4,Vector4.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_view",RenderingServer.GlobalShaderParameterType.Vec4,Vector4.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_camera",RenderingServer.GlobalShaderParameterType.Vec3,Vector3.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_height",RenderingServer.GlobalShaderParameterType.Float,1.9f);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_to_local",RenderingServer.GlobalShaderParameterType.Transform,Transform3D.Identity);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_min",RenderingServer.GlobalShaderParameterType.Vec3,Vector3.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_max",RenderingServer.GlobalShaderParameterType.Vec3,Vector3.Zero);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_debug",RenderingServer.GlobalShaderParameterType.Bool,false);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_bypass",RenderingServer.GlobalShaderParameterType.Bool,false);
        RenderingServer.GlobalShaderParameterAdd("wow_cut_style",RenderingServer.GlobalShaderParameterType.Int,6);
        RenderingServer.GlobalShaderParameterAdd("wow_fog_start", RenderingServer.GlobalShaderParameterType.Float, 350f);
        RenderingServer.GlobalShaderParameterAdd("wow_fog_end", RenderingServer.GlobalShaderParameterType.Float, 777f);
    }
    /// <summary>The materials on this mesh that carry combat feedback. Each belongs to one live actor.</summary>
    internal static IEnumerable<ShaderMaterial> ActorMaterials(MeshInstance3D mesh)
    {
        for(int i=0;i<mesh.GetSurfaceOverrideMaterialCount();i++)
            if(mesh.GetSurfaceOverrideMaterial(i) is ShaderMaterial {Shader:{} shader} material&&ActorShaders.ContainsKey(shader))
                yield return material;
    }
    /// <param name="actor">Character materials: compiles the combat feedback uniforms (FX_ACTOR).</param>
    public static void Apply(Node root,bool actor=false)
    {
        Initialize();
        var tile = root as RegionScene;
        bool outfit=actor&&root.HasMeta("creature_outfit");
        bool checkOutfit=outfit&&OS.GetCmdlineUserArgs().Contains("--check-creatures");
        List<ShaderMaterial> materials = tile?.SurfaceMaterials ?? [];
        // The cut volume belongs to one building. Repeated props within
        // it can share a binding, as can free-standing props on this tile.
        Dictionary<(Node? Building, StandardMaterial3D Source, int Blend, int Batch, bool Bridge), ShaderMaterial> bindings = [];
        foreach (var mesh in PackGltf.FindNodes<MeshInstance3D>(root))
        {
            if (mesh.Mesh is null) continue;
            bool bridge=false;
            Node? building = null;
            for (Node? owner = mesh; owner is not null; owner = owner.GetParent())
            {
                if (owner.HasMeta("source_asset") && owner.GetMeta("source_asset").AsString().Contains("bridge", StringComparison.OrdinalIgnoreCase))
                    bridge = true;
                if (tile is not null && owner.GetParent() == tile.Buildings) { building = owner; break; }
            }
            // These shaders resolve vanilla lighting themselves and never sample
            // Godot's shadow map. Rendering them into that map only adds draws.
            mesh.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                var active=outfit?CreatureVariant.Source(mesh,i):mesh.GetActiveMaterial(i);
                if(active==null&&tile!=null)active=TerrainMeshes.Source(mesh.Mesh,i);
                if(active is not StandardMaterial3D source)continue;
                // Preserve source additive effects; the post pass blooms them too.
                int blend=PackGltf.SourceBlend(source,mesh.Mesh)??(source.BlendMode==BaseMaterial3D.BlendModeEnum.Add?4:source.BlendMode==BaseMaterial3D.BlendModeEnum.Mul?5:source.Transparency==BaseMaterial3D.TransparencyEnum.Alpha?2:0);
                var batch = System.Text.RegularExpressions.Regex.Match(source.ResourceName+" "+mesh.Mesh.ResourceName,@"_wt([123])");
                int batchId = batch.Success ? int.Parse(batch.Groups[1].Value) : 0;
                var binding = (building, source, blend, batchId, bridge);
                if (tile is not null && bindings.TryGetValue(binding, out var shared))
                {
                    mesh.SetSurfaceOverrideMaterial(i, shared);
                    continue;
                }
                var flagMatch=System.Text.RegularExpressions.Regex.Match(source.ResourceName,@"_f(\d+)");int flags=flagMatch.Success?int.Parse(flagMatch.Groups[1].Value):0;
                bool additive=blend is 3 or 4;bool multiply=blend is 5 or 6;
                bool alpha = additive || multiply || source.Transparency == BaseMaterial3D.TransparencyEnum.Alpha;
                bool cutout = source.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor;
                string mode = (source.CullMode == BaseMaterial3D.CullModeEnum.Disabled ? "cull_disabled" : "cull_back") + (alpha||(flags&16)!=0 ? ", depth_draw_never" : ", depth_draw_opaque");
                if(additive)mode+=", blend_add";else if(multiply)mode+=", blend_mul";
                string key = mode + alpha + cutout + blend + actor;
                ShaderMaterial material;
                lock (Shaders){
                if (!Shaders.TryGetValue(key, out var shader))
                {
                    shader = new Shader { Code = "shader_type spatial;\nrender_mode unshaded, fog_disabled, " + mode + ";\n" + (actor ? "#define FX_ACTOR\n" : "") +
                        Godot.FileAccess.GetFileAsString("res://shaders/vanilla_model.gdshaderinc") +
                        (cutout ? "if (texel.a < cutoff) discard;\n" : "") + (alpha ? (blend is 3 or 5 or 6?"ALPHA = 1.0;\n":"ALPHA = texel.a;\n") : "") + "}\n" };
                    Shaders[key] = shader;
                    if(actor)ActorShaders[shader]=true;
                }
                material = Bind(shader);
                material.ResourceName = source.ResourceName;
                }
                material.SetShaderParameter("world_object",root is RegionScene);
                material.SetShaderParameter("section_bridge",bridge);
                if (tile is not null && building is null && !bridge)
                    material.SetShaderParameter("outdoor_prop",true);
                if (source.AlbedoTexture is not null) material.SetShaderParameter("albedo_texture", source.AlbedoTexture);
                material.SetShaderParameter("tint", source.AlbedoColor);
                material.SetShaderParameter("use_vertex_color", source.VertexColorUseAsAlbedo);
                material.SetShaderParameter("wmo_batch",batchId);
                if (tile is not null) bindings.Add(binding, material);
                material.SetShaderParameter("fog_policy",M2FogRules.Policy(blend));material.SetShaderParameter("unfogged",(flags&2)!=0);
                material.SetShaderParameter("modulate2x",blend==6);
                material.SetShaderParameter("unlit", source.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded);
                material.SetShaderParameter("cutoff", source.AlphaScissorThreshold);
                mesh.SetSurfaceOverrideMaterial(i, material);
                if(checkOutfit&&(mesh.GetActiveMaterial(i)!=material||
                    source.AlbedoTexture!=null&&material.GetShaderParameter("albedo_texture").AsGodotObject()!=source.AlbedoTexture))
                    throw new InvalidDataException("Incorrect citizen texture "+source.ResourceName);
                materials.Add(material);
            }
        }
        if (materials.Count > 0) Retained.Enqueue((root,materials));
    }
}
