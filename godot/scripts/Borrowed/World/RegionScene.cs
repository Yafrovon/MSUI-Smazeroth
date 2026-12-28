using System.Text.Json.Nodes;
using Godot;

namespace Arpg.Client.World;

/// <summary>
/// One vanilla world slice assembled from a region pack: terrain chunks with
/// splat materials and collision, buildings, and doodads, all in pack space
/// (Y-up yards, relative to the region origin).
/// </summary>
public partial class RegionScene : Node3D, IWorldGround
{
    public static string TerrainShaderPath { get; set; } = "res://shaders/terrain_splat.gdshader";

    private readonly Dictionary<string, Node3D> _prototypes = new(StringComparer.Ordinal);

    /// <summary>Model asset id -> collision asset id, from the region JSON.</summary>
    private readonly Dictionary<string, string> _collisionByModel = new(StringComparer.Ordinal);

    /// <summary>Collision asset id -> its shared trimesh shapes.</summary>
    private readonly Dictionary<string, ConcavePolygonShape3D[]> _collisionShapes = new(StringComparer.Ordinal);

    /// <summary>Texture asset id -> the loaded texture, shared across models.</summary>
    private readonly Dictionary<string, Texture2D?> _boundTextures = new(StringComparer.Ordinal);

    /// <summary>Must match StaticGlbWriter.ExternalTexturePrefix.</summary>
    private const string ExternalTexturePrefix = "tex:";
    private Shader? _splatShader;

    public RegionPack? Pack { get; private set; }
    public string RegionId { get; private set; } = string.Empty;
    public Vector3 Origin { get; private set; }
    public Aabb Bounds { get; private set; }
    public Node3D Terrain { get; private set; } = null!;
    public Node3D Buildings { get; private set; } = null!;
    public Node3D Doodads { get; private set; } = null!;
    public int ChunkCount { get; private set; }
    public int PlacementCount { get; private set; }

    /// <summary>The Godot collision layer used by terrain, for ground raycasts.</summary>
    public const uint TerrainLayer = 1u << 1;

    /// <summary>Buildings and doodads. Separate from terrain so a ground
    /// raycast keeps hitting the ground rather than a fence post.</summary>
    public const uint WorldLayer = 1u << 2;

    /// <summary>How many placements got a collision body, for diagnostics.</summary>
    public int CollisionBodyCount { get; private set; }

    /// <summary>How many material slots got an externalised texture bound.</summary>
    public int BoundTextureCount { get; private set; }
    public bool CollisionOnlyTerrain {get;set;}
    internal bool PhysicsSurvey {get;init;}
    internal bool StageGround {get;init;}
    private int _nextGround;
    private readonly Dictionary<ConcavePolygonShape3D,Vector3[]> _pendingShapes=new();
    private int GroundRemaining=>StageGround?SurfaceChunks.Count-_nextGround:0;

    public override void _Ready() => EnsureRoots();
    private void EnsureRoots()
    {
        if(Terrain is not null)return;
        Terrain = new Node3D { Name = "Terrain" };
        Buildings = new Node3D { Name = "Buildings" };
        Doodads = new Node3D { Name = "Doodads" };
        AddChild(Terrain);
        AddChild(Buildings);
        AddChild(Doodads);
    }

    /// <summary>Load a region by id from an opened pack. Throws on malformed data.</summary>
    private CancellationToken _loadCancellation;
    public void Load(RegionPack pack, string regionId,CancellationToken cancellation=default)
    {
        var region=LoadSurface(pack,regionId,cancellation);
        LoadObjects(pack,region);
    }

    internal JsonObject LoadSurface(RegionPack pack,string regionId,CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(pack);
        EnsureRoots();_loadCancellation=cancellation;
        Pack = pack;
        RegionId = regionId;

        string regionAssetId = $"data/vanilla/regions/{regionId}";
        JsonObject region = pack.ReadJson(regionAssetId);
        Origin = ReadVector3(region["origin"]);

        JsonObject bounds = region["bounds"]?.AsObject()
            ?? throw new InvalidDataException("Region JSON has no bounds.");
        float minX = ReadFloat(bounds["minX"]), minZ = ReadFloat(bounds["minZ"]);
        float maxX = ReadFloat(bounds["maxX"]), maxZ = ReadFloat(bounds["maxZ"]);
        float minY = ReadFloat(bounds["minY"]), maxY = ReadFloat(bounds["maxY"]);
        Bounds = new Aabb(new Vector3(minX, minY, minZ), new Vector3(maxX - minX, maxY - minY, maxZ - minZ));

        if (region["globalWmo"]?.GetValue<bool>() == true) return region;
        JsonObject terrain = region["terrain"]?.AsObject()
            ?? throw new InvalidDataException("Region JSON has no terrain block.");
        LoadTerrain(pack, terrain);
        return region;
    }

    // A city can be emitted in full in each adjacent ADT. The exact
    // placement, transform and attached population must agree before reuse.
    internal readonly record struct Landmark(long Id,string Asset,Vector3 Position,Quaternion Rotation,Vector3 Scale,int Props);
    internal HashSet<Landmark> Landmarks {get;}=[];
    internal HashSet<Landmark> Borrowed {get;}=[];
    private readonly HashSet<long> _sharedPlacements=[];
    private bool _streaming;
    internal void LoadObjects(RegionPack pack,JsonObject region,HashSet<Landmark>? resident=null)
    {
        _loadCancellation.ThrowIfCancellationRequested();

        if (region["collision"]?.AsObject() is { } collisionMap)
        {
            foreach (KeyValuePair<string, JsonNode?> entry in collisionMap)
            {
                if (entry.Value?.GetValue<string>() is { Length: > 0 } collisionAssetId)
                    _collisionByModel[entry.Key] = collisionAssetId;
            }
        }

        JsonArray placements = region["placements"]?.AsArray() ?? new JsonArray();
        _streaming=resident!=null;
        if(resident!=null&&placements.Count>512)
        {
            var counts=new Dictionary<long,int>();
            foreach(var node in placements)
                if(node?["parentUniqueId"]?.GetValue<long>() is long id)counts[id]=counts.GetValueOrDefault(id)+1;
            foreach(var node in placements)
            {
                if(node?["kind"]?.GetValue<string>()!="wmo"||node["uniqueId"]?.GetValue<long>() is not long id
                   ||counts.GetValueOrDefault(id)<512)continue;
                var key=new Landmark(id,node["assetId"]!.GetValue<string>(),Origin+ReadVector3(node["position"]),
                    ReadQuaternion(node["rotation"]),ReadVector3(node["scale"],Vector3.One),counts[id]);
                if(resident.Contains(key)){Borrowed.Add(key);_sharedPlacements.Add(id);}
                else Landmarks.Add(key);
            }
        }
        LoadPlacements(pack, placements);

        var arenas = new List<Arena>();
        foreach (JsonNode? node in region["arenas"]?.AsArray() ?? new JsonArray())
        {
            if (node is not JsonObject arena) continue;
            arenas.Add(new Arena(
                ReadVector3(arena["position"]),
                ReadFloat(arena["heightRange"]),
                ReadFloat(arena["nearestObstacle"]),
                ReadFloat(arena["score"]),
                arena["viewYawDegrees"] is not null,
                ReadFloat(arena["viewYawDegrees"]),
                (int)ReadFloat(arena["viewObstruction"])));
        }
        Arenas = arenas;
    }

    private readonly Queue<(Node Parent,Node Child)> _adoption=new();
    public Dictionary<Node3D,List<ShaderMaterial>> BuildingMaterials {get;}=new();
    internal List<ShaderMaterial> SurfaceMaterials { get; } = [];
    private readonly Dictionary<ShaderMaterial, List<ShaderMaterial>> _cutOwners = [];
    private readonly HashSet<ShaderMaterial> _started = [];
    private bool _adoptedWithoutFade;
    private readonly Dictionary<ShaderMaterial, ShaderMaterial> _fadeBatch = [];
    internal Dictionary<Node3D,GuardTower> Towers {get;}=[];
    internal Dictionary<Node3D,RoomSections> Rooms {get;}=[];
    internal Dictionary<Node3D,Aabb> BuildingBounds {get;}=[];
    public void PrepareBuildingMaterials()
    {
        foreach (var root in Buildings.GetChildren().OfType<Node3D>())
        {
            var materials = BuildingMaterials[root] = [];
            // Off-tree global transforms are unavailable. Accumulate local
            // transforms while visiting the static meshes for their materials
            // so the first doorway never has to traverse a whole building.
            Aabb? bounds=null;
            void Visit(Node node,Transform3D local)
            {
                if(node is MeshInstance3D mesh&&mesh.Mesh is {} geometry)
                {
                    var box=local*mesh.GetAabb();
                    bounds=bounds?.Merge(box)??box;
                    for(int i=0;i<geometry.GetSurfaceCount();i++)
                        if(mesh.GetActiveMaterial(i) is ShaderMaterial material)
                        {
                            if(Rooms.ContainsKey(root))material.SetShaderParameter("room_managed",true);
                            materials.Add(material);
                            _cutOwners[material]=materials;
                        }
                }
                foreach(Node child in node.GetChildren())
                    Visit(child,child is Node3D spatial?local*spatial.Transform:local);
            }
            Visit(root,Transform3D.Identity);
            if(bounds.HasValue)BuildingBounds[root]=bounds.Value;
        }
    }

    // A tile can enter the tree over several frames. Only new surfaces
    // should fade in. Leave materials already on screen untouched.
    private void FadeSurfaces(MeshInstance3D mesh)
    {
        if (mesh.Mesh is null) return;
        for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
        {
            if (mesh.GetActiveMaterial(i) is not ShaderMaterial original || original.Shader == _splatShader) continue;
            if (!_fadeBatch.TryGetValue(original, out var copy))
            {
                copy = original;
                if (_adoptedWithoutFade || !_started.Add(original))
                {
                    copy = VanillaWorldMaterials.CopyForFade(original);
                    SurfaceMaterials.Add(copy);
                    if (_cutOwners.TryGetValue(original, out var building)) building.Add(copy);
                }
                copy.SetShaderParameter("stream_start", Time.GetTicksMsec()/1000f);
                _fadeBatch.Add(original, copy);
            }
            if (copy != original) mesh.SetSurfaceOverrideMaterial(i, copy);
        }
    }
    // A staged tile is a static tree. Record the reverse adoption order on
    // the worker so walking one yard across a seam never has to enumerate
    // thousands of descendants on the engine thread to schedule disposal.
    internal Stack<Node> Retirement {get;}=new();
    // The streamer dismantles this scene leaf-first over many frames.
    // Notify cutaway owners while all floor and tower nodes still exist.
    internal event Action? Retiring;
    internal void BeginRetirement()
    {
        var release=Retiring;
        Retiring=null;
        release?.Invoke();
    }
    public int AdoptionRemaining=>_adoption.Count+GroundRemaining*2;
    /// <summary>Prepare disconnected edges off-thread; activation adds small batches on the game thread.</summary>
    public void StageAdoption()
    {
        void Split(Node parent)
        {
            Retirement.Push(parent);
            foreach(Node child in parent.GetChildren())
            {
                parent.RemoveChild(child);
                _adoption.Enqueue((parent,child));
                Split(child);
            }
        }
        foreach(var node in PackGltf.FindNodes<Node>(this))node.Owner=null;
        Split(this);
        foreach(var prototype in _prototypes.Values)prototype.Free();_prototypes.Clear();
    }
    public int Adopt(double budgetMs,bool fade=false)
    {
        var clock=System.Diagnostics.Stopwatch.StartNew();int count=0;
        while(AdoptionRemaining>0&&count<(budgetMs>=6?512:96)&&(count==0||clock.Elapsed.TotalMilliseconds<budgetMs)){
            // Build physics shapes on the engine thread inside the adoption
            // budget. Finish the floor before adding the visible meshes.
            if(GroundRemaining>0&&Terrain.GetParent()==this)
            {
                AttachGround(SurfaceChunks[_nextGround++].Faces);
                count+=2;
                continue;
            }
            var edge=_adoption.Dequeue();
            if(edge.Child is CollisionShape3D { Shape:ConcavePolygonShape3D prepared }&&
                _pendingShapes.Remove(prepared,out var faces))
                prepared.SetFaces(faces);
            if (fade && edge.Child is MeshInstance3D mesh) FadeSurfaces(mesh);
            edge.Parent.AddChild(edge.Child);count++;
        }
        _fadeBatch.Clear();
        if (!fade && count > 0) _adoptedWithoutFade = true;
        if (AdoptionRemaining==0)
        {
            _cutOwners.Clear();_started.Clear();
            if(_pendingShapes.Count!=0)throw new InvalidDataException("Unattached collision in "+RegionId);
            if(StageGround&&OS.GetCmdlineUserArgs().Contains("--check-terrain"))
            {
                foreach(var (asset,shapes) in _collisionShapes)
                    if(shapes.Length>1)
                    {
                        var expected=CollisionMeshReader.Read(Pack!.PathOf(asset));
                        if(!shapes.SelectMany(shape=>shape.Data).SequenceEqual(expected))
                            throw new InvalidDataException("Changed collision faces in "+asset);
                        GD.Print($"[collision-batches] {asset} shapes={shapes.Length} triangles={expected.Length/3}");
                    }
                int index=0;
                foreach(var body in Terrain.GetChildren().OfType<StaticBody3D>())
                {
                    if(index>=SurfaceChunks.Count||body.CollisionLayer!=TerrainLayer||body.CollisionMask!=0||
                        !body.IsInsideTree()||body.GetChildCount()!=1||
                        body.GetChild(0) is not CollisionShape3D {Disabled:false,Shape:ConcavePolygonShape3D shape}||
                        !shape.Data.AsSpan().SequenceEqual(SurfaceChunks[index].Faces))
                        throw new InvalidDataException($"Incorrect ground body in {RegionId} at {index}");
                    index++;
                }
                if(index!=SurfaceChunks.Count)throw new InvalidDataException("Missing ground bodies in "+RegionId);
                GD.Print($"[ground-bodies] {RegionId} checked={index}");
            }
        }
        return count;
    }
    public void DiscardPrepared()
    {
        // Every remaining child is detached, so free it independently before freeing the adopted tree.
        Retirement.Clear();
        foreach(var edge in _adoption)edge.Child.Free();_adoption.Clear();
        foreach(var prototype in _prototypes.Values)prototype.Free();_prototypes.Clear();Free();
    }

    /// <summary>A surveyed open spot in scene space; see the pack builder's arena survey.</summary>
    public sealed record Arena(
        Vector3 Position,
        float HeightRange,
        float NearestObstacle,
        float Score,
        bool HasViewYaw,
        float ViewYawDegrees,
        int ViewObstruction);

    public IReadOnlyList<Arena> Arenas { get; private set; } = Array.Empty<Arena>();

    /// <summary>WoW world coordinates (X north, Y west, Z up) to this scene's local space.</summary>
    public Vector3 WorldToLocal(float worldX, float worldY, float worldZ)
    {
        const float mapCorner = 32f * 533.33333f;
        return new Vector3(mapCorner - worldY - Origin.X, worldZ - Origin.Y, mapCorner - worldX - Origin.Z);
    }

    /// <summary>Ground height under (x, z) from the terrain collision, or null outside the slice.</summary>
    public float? GroundHeight(float x, float z)
    {
        PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
        using var query = PhysicsRayQueryParameters3D.Create(
            new Vector3(x, Bounds.End.Y + 200f, z),
            new Vector3(x, Bounds.Position.Y - 200f, z),
            TerrainLayer);
        using var hit = space.IntersectRay(query);
        if (hit.Count == 0) return null;
        return ((Vector3)hit["position"]).Y;
    }

    public List<(Aabb Bounds,Vector3[] Faces)> SurfaceChunks {get;}=[];
    private void AttachGround(Vector3[] faces)
    {
        var body=new StaticBody3D{CollisionLayer=TerrainLayer,CollisionMask=0};
        var shape=new CollisionShape3D{Shape=new ConcavePolygonShape3D{Data=faces}};
        body.AddChild(shape);
        Terrain.AddChild(body);
        // Deferred bodies weren't present when StageAdoption recorded the tree.
        if(StageGround){Retirement.Push(body);Retirement.Push(shape);}
    }
    private void LoadTerrain(RegionPack pack, JsonObject terrain)
    {
        string terrainAssetId = terrain["assetId"]?.GetValue<string>()
            ?? throw new InvalidDataException("Terrain block has no assetId.");
        // Never read back uploaded mesh buffers for terrain collision.
        // Physics-only surveys and non-flat models retain the general reader.
        string path=pack.PathOf(terrainAssetId);
        var timer=System.Diagnostics.Stopwatch.StartNew();
        long collisionTicks=0;
        void AddCollision(Vector3[] faces)
        {
            long before=timer.ElapsedTicks;
            _loadCancellation.ThrowIfCancellationRequested();
            var bounds=new Aabb(faces[0],Vector3.Zero);
            foreach(var v in faces)bounds=bounds.Expand(v);
            SurfaceChunks.Add((bounds,faces));
            if(!StageGround)AttachGround(faces);
            ChunkCount++;
            collisionTicks+=timer.ElapsedTicks-before;
        }
        if(CollisionOnlyTerrain){CollisionMeshReader.Read(path,AddCollision);return;}
        var splats=(terrain["materials"]?.AsArray()??new JsonArray()).Select(m=>m!["name"]!.GetValue<string>()).ToHashSet();
        var direct=TerrainMeshes.Read(path,splats,_loadCancellation,AddCollision);
        if(direct==null)CollisionMeshReader.Read(path,AddCollision);
        long collision=collisionTicks*1000/System.Diagnostics.Stopwatch.Frequency;
        Node3D terrainScene=direct??PackGltf.LoadScene(path,pack.Root,cache:false);
        long graphics=timer.ElapsedMilliseconds;
        Terrain.AddChild(terrainScene);
        if(OS.GetCmdlineUserArgs().Contains("--check-terrain"))
        {
            if(direct==null)throw new InvalidDataException("Unexpected terrain layout at "+RegionId);
            TerrainMeshes.Compare(direct,path,RegionId);
        }

        _splatShader ??= GD.Load<Shader>(TerrainShaderPath)
            ?? throw new InvalidDataException($"Missing splat shader at {TerrainShaderPath}.");

        JsonObject alphaAtlas = terrain["alphaAtlas"]?.AsObject()
            ?? throw new InvalidDataException("Terrain block has no alphaAtlas.");
        string alphaAssetId = alphaAtlas["assetId"]?.GetValue<string>()
            ?? throw new InvalidDataException("alphaAtlas has no assetId.");
        ImageTexture alphaTexture = pack.LoadTexture(alphaAssetId, mipmaps: false);

        long atlas=timer.ElapsedMilliseconds;
        var tilesetTextures = new Dictionary<string, ImageTexture>(StringComparer.Ordinal);
        ImageTexture Tileset(string assetId)
        {
            if (!tilesetTextures.TryGetValue(assetId, out ImageTexture? texture))
            {
                texture = pack.LoadTexture(assetId);
                tilesetTextures[assetId] = texture;
            }
            return texture;
        }

        var materials = new Dictionary<string, ShaderMaterial>(StringComparer.Ordinal);
        foreach (JsonNode? node in terrain["materials"]?.AsArray() ?? new JsonArray())
        {
            _loadCancellation.ThrowIfCancellationRequested();
            if (node is not JsonObject materialNode) continue;
            string name = materialNode["name"]?.GetValue<string>() ?? string.Empty;
            var layers = (materialNode["layers"]?.AsArray() ?? new JsonArray())
                .Select(layer => layer?.GetValue<string>())
                .ToList();

            // Apply skips existing ShaderMaterials. Include each terrain
            // binding in the same main-thread retirement as props and WMOs.
            var material = VanillaWorldMaterials.Bind(_splatShader);
            SurfaceMaterials.Add(material);
            int layerCount = 0;
            for (int i = 0; i < 4; i++)
            {
                string? assetId = i < layers.Count ? layers[i] : null;
                if (assetId is null) continue;
                material.SetShaderParameter($"layer{i}", Tileset(assetId));
                layerCount = i + 1;
            }
            material.SetShaderParameter("layer_count", Math.Max(layerCount, 1));
            material.SetShaderParameter("alpha_atlas", alphaTexture);
            materials[name] = material;
        }

        long layersMs=timer.ElapsedMilliseconds;
        foreach (MeshInstance3D meshInstance in PackGltf.FindNodes<MeshInstance3D>(terrainScene))
        {
            Mesh? mesh = meshInstance.Mesh;
            if (mesh is null) continue;
            for (int surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                string materialName = TerrainMeshes.Source(mesh,surface)?.ResourceName ?? string.Empty;
                if (materials.TryGetValue(materialName, out ShaderMaterial? splat))
                    meshInstance.SetSurfaceOverrideMaterial(surface, splat);
            }
        }
        if(OS.GetCmdlineUserArgs().Contains("--profile-import"))
            GD.Print($"[terrain] {RegionId} collision={collision} mesh={graphics-collision} alpha={atlas-graphics} layers={layersMs-atlas} apply={timer.ElapsedMilliseconds-layersMs}");
    }

    private void LoadPlacements(RegionPack pack, JsonArray placements)
    {
        int placed = 0;
        bool profile=OS.GetCmdlineUserArgs().Contains("--profile-import");
        long models=0,collision=0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach (JsonNode? node in placements)
        {
            _loadCancellation.ThrowIfCancellationRequested();
            if (node is not JsonObject placement) continue;
            string kind = placement["kind"]?.GetValue<string>() ?? "doodad";
            string assetId = placement["assetId"]?.GetValue<string>() ?? string.Empty;
            if (assetId.Length == 0 || !pack.Has(assetId)) continue;

            if(_sharedPlacements.Count>0&&(kind=="wmo"?placement["uniqueId"]:placement["parentUniqueId"])?.GetValue<long>() is long id
                &&_sharedPlacements.Contains(id))continue;
            if(PhysicsSurvey&&!_collisionByModel.ContainsKey(assetId))continue;
            long before=timer.ElapsedTicks;
            Node3D instance = PhysicsSurvey?new Node3D():Instantiate(pack, assetId);
            models+=timer.ElapsedTicks-before;
            Vector3 position = ReadVector3(placement["position"]);
            Quaternion rotation = ReadQuaternion(placement["rotation"]);
            Vector3 scale = ReadVector3(placement["scale"], Vector3.One);
            instance.Transform = new Transform3D(new Basis(rotation).Scaled(scale), position);
            instance.Name = $"{kind}_{placement["uniqueId"]?.GetValue<long>() ?? placed}";
            instance.SetMeta("source_asset",assetId);
            if(placement["parentUniqueId"] is not null)instance.SetMeta("source_parent", "wmo_"+placement["parentUniqueId"]!.GetValue<long>());
            before=timer.ElapsedTicks;
            AttachCollision(pack, instance, assetId);
            collision+=timer.ElapsedTicks-before;
            (kind == "wmo" ? Buildings : Doodads).AddChild(instance);
            placed++;
        }
        // Embedded WMO props belong to the complete building, including its horizontal cut.
        var buildings=Buildings.GetChildren().OfType<Node3D>().ToDictionary(n=>n.Name.ToString());
        foreach(var prop in Doodads.GetChildren().OfType<Node3D>().Where(n=>n.HasMeta("source_parent")).ToArray())
        {
            if(!buildings.TryGetValue(prop.GetMeta("source_parent").AsString(),out var owner))continue;
            var local=owner.Transform.AffineInverse()*prop.Transform;
            Doodads.RemoveChild(prop);owner.AddChild(prop);prop.Transform=local;
        }
        if(!PhysicsSurvey&&!OS.GetCmdlineUserArgs().Contains("--legacy-tower"))
            foreach(var owner in buildings.Values)
                if(GuardTower.Prepare(owner) is {} tower)Towers[owner]=tower;
                else if(!OS.GetCmdlineUserArgs().Contains("--legacy-rooms")&&RoomSections.Prepare(owner) is {} rooms)Rooms[owner]=rooms;
        PlacementCount = placed;
        if(profile)
        {
            double k=1000d/System.Diagnostics.Stopwatch.Frequency;
            GD.Print($"[placement] {RegionId} count={placed} types={_prototypes.Count} models={models*k:F0} collision={collision*k:F0} other={(timer.ElapsedTicks-models-collision)*k:F0} png={pack.PngLoads} cached={pack.VariantHits}");
        }
    }

    /// <summary>
    /// Give a placement a static body from its model's baked collision mesh, if
    /// it has one. Most doodads do not, and that is correct: vanilla lets the
    /// player walk through trees, grass and most clutter.
    ///
    /// The shape rides the instance transform, so a rotated or scaled placement
    /// collides where it is drawn.
    /// </summary>
    private void AttachCollision(RegionPack pack, Node3D instance, string assetId)
    {
        if (!_collisionByModel.TryGetValue(assetId, out string? collisionAssetId)) return;

        if (!_collisionShapes.TryGetValue(collisionAssetId, out var shapes))
        {
            shapes = BuildCollisionShapes(pack, collisionAssetId);
            _collisionShapes[collisionAssetId] = shapes;
        }
        if (shapes.Length == 0) return;

        var body = new StaticBody3D { Name = "Collision", CollisionLayer = WorldLayer, CollisionMask = 0 };
        foreach(var shape in shapes)body.AddChild(new CollisionShape3D { Shape = shape });
        instance.AddChild(body);
        CollisionBodyCount++;
    }

    // One large city can have over 300,000 triangles. Bound each individual
    // physics-server upload while retaining a single body, the original face
    // sequence and the placement transform. Reuse shapes across placements.
    private static readonly Dictionary<string,WeakReference<ConcavePolygonShape3D[]>> SharedShapes=new();
    private ConcavePolygonShape3D[] BuildCollisionShapes(RegionPack pack, string collisionAssetId)
    {
        if (!pack.Has(collisionAssetId)) return [];

        string key=pack.ObjectRoot+"/"+pack.Find(collisionAssetId)!.Sha256;
        if(SharedShapes.TryGetValue(key,out var reference)&&reference.TryGetTarget(out var cached)
            &&cached.All(GodotObject.IsInstanceValid))return cached;
        string path=pack.PathOf(collisionAssetId);
        // The physics server can stall a movement query until all consecutive
        // uploads finish. Let large models share the per-frame ground budget.
        bool staged=StageGround&&pack.Find(collisionAssetId)!.Size>=1_000_000;
        var shapes=new List<ConcavePolygonShape3D>();
        void Add(Vector3[] faces)
        {
            _loadCancellation.ThrowIfCancellationRequested();
            var shape=new ConcavePolygonShape3D();
            if(staged)_pendingShapes.Add(shape,faces);
            else shape.SetFaces(faces);
            shapes.Add(shape);
        }
        CollisionMeshReader.Read(path,Add,4096);
        var result=shapes.ToArray();
        if(staged)return result; // A cancelled tile must not publish uninitialized shapes.
        SharedShapes[key]=new(result);
        if(SharedShapes.Count>256)foreach(var old in SharedShapes.Where(p=>!p.Value.TryGetTarget(out _)).Select(p=>p.Key).ToArray())SharedShapes.Remove(old);
        return result;
    }

    internal Node3D Instantiate(RegionPack pack, string assetId) // pocket: the sprite maker uses it too
    {
        if (!_prototypes.TryGetValue(assetId, out Node3D? prototype))
        {
            prototype = PackGltf.LoadScene(ArchitecturalVisibility.ExperimentalModel(assetId)??pack.PathOf(assetId), pack.ObjectRoot,streamedPlacement:_streaming);
            BindExternalTextures(pack, prototype);
            _prototypes[assetId] = prototype;
        }
        return (Node3D)prototype.Duplicate();
    }

    /// <summary>
    /// Bind textures the bake pulled out of the GLB. A material named
    /// <c>tex:&lt;assetId&gt;</c> gets that pack texture as its albedo.
    ///
    /// Textures live outside the model so the shared object store can
    /// deduplicate them and so they can be transcoded for mobile - see
    /// TextureExternalizer. Binding happens once per prototype, then every
    /// placement of that model shares it.
    /// </summary>
    private void BindExternalTextures(RegionPack pack, Node3D root)
    {
        foreach (MeshInstance3D meshInstance in PackGltf.FindNodes<MeshInstance3D>(root))
        {
            if (meshInstance.Mesh is not Mesh mesh) continue;
            for (int surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if (TerrainMeshes.Source(mesh,surface) is not BaseMaterial3D material) continue;

                string name = material.ResourceName ?? string.Empty;
                if (!name.StartsWith(ExternalTexturePrefix, StringComparison.Ordinal)) continue;

                string textureAssetId = name[ExternalTexturePrefix.Length..];
                if (!_boundTextures.TryGetValue(textureAssetId, out Texture2D? texture))
                {
                    texture = pack.Has(textureAssetId) ? pack.LoadTexture(textureAssetId) : null;
                    _boundTextures[textureAssetId] = texture;
                    if (texture is null)
                        GD.PrintErr($"[region] material wants missing texture '{textureAssetId}'");
                }
                if (texture is null) continue;

                material.AlbedoTexture = texture;
                BoundTextureCount++;
            }
        }
    }

    public override void _ExitTree()
    {
        BeginRetirement();
        // Prototypes never enter the tree, so nothing frees them for us.
        foreach (Node3D prototype in _prototypes.Values) prototype.Free();
        _prototypes.Clear();
    }

    private static Vector3 ReadVector3(JsonNode? node, Vector3? fallback = null)
    {
        if (node is JsonArray { Count: >= 3 } array)
            return new Vector3(ReadFloat(array[0]), ReadFloat(array[1]), ReadFloat(array[2]));
        return fallback ?? throw new InvalidDataException("Expected a three-component vector.");
    }

    private static Quaternion ReadQuaternion(JsonNode? node)
    {
        if (node is JsonArray { Count: >= 4 } array)
            return new Quaternion(ReadFloat(array[0]), ReadFloat(array[1]), ReadFloat(array[2]), ReadFloat(array[3])).Normalized();
        return Quaternion.Identity;
    }

    private static float ReadFloat(JsonNode? node) => node is null ? 0f : (float)node.GetValue<double>();
}
