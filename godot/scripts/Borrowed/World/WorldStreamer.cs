using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;

namespace Arpg.Client.World;

/// <summary>Anything that can answer "how high is the ground here".</summary>
public interface IWorldGround
{
    float? GroundHeight(float x, float z);
}

/// <summary>
/// Streams a baked world of per-ADT-tile region packs: keeps the tiles near the
/// player loaded and drops the rest.
///
/// **Floating origin.** Pack space puts Azeroth between roughly 16,000 and
/// 26,000 units from zero, where float32 resolution is about 2mm and shadow
/// and depth precision start to suffer. The first tile loaded becomes the
/// anchor and every tile is placed relative to it, so the player stays near
/// engine zero regardless of where they are on the continent.
///
/// A single resource worker prepares disconnected tiles. The game thread
/// attaches and retires bounded batches; no travel path drains work synchronously.
/// </summary>
public partial class WorldStreamer : Node3D, IWorldGround
{
    public IEnumerable<(Vector3 A,Vector3 B,Vector3 C)> SurfaceTriangles(Vector3 center,float radius)
    {
        foreach(var scene in _loaded.Values){var local=center-scene.Position;foreach(var chunk in scene.SurfaceChunks){var b=chunk.Bounds;if(b.End.X<local.X-radius||b.Position.X>local.X+radius||b.End.Z<local.Z-radius||b.Position.Z>local.Z+radius)continue;var f=chunk.Faces;for(int i=0;i<f.Length;i+=3){var a=f[i]+scene.Position;var c=f[i+1]+scene.Position;var d=f[i+2]+scene.Position;if(Math.Max(a.X,Math.Max(c.X,d.X))<center.X-radius||Math.Min(a.X,Math.Min(c.X,d.X))>center.X+radius||Math.Max(a.Z,Math.Max(c.Z,d.Z))<center.Z-radius||Math.Min(a.Z,Math.Min(c.Z,d.Z))>center.Z+radius)continue;yield return(a,c,d);}}}
    }
    public const uint TerrainLayer = RegionScene.TerrainLayer;

    private sealed record TileEntry(string Id, int Col, int Row, string Directory, float OriginX, float OriginZ);

    private readonly Dictionary<(int Col, int Row), TileEntry> _catalogue = new();
    private readonly Dictionary<(int Col, int Row), RegionScene> _loaded = new();
    private readonly Queue<(int Col, int Row)> _pending = new();
    private readonly HashSet<(int Col,int Row)> _wanted=new();
    private readonly HashSet<(int Col,int Row)> _required=new();
    private readonly HashSet<(int Col,int Row)> _persistentSources=new();
    // A city-sized WMO can extend several tiles beyond its owning ADT. Its
    // owner must remain resident even when only a distant room is on screen.
    public void RequireModelSource(string assetId)
    {
        foreach(var pair in _catalogue)
        {
            using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(pair.Value.Directory,"manifest.json")));
            if(!manifest.RootElement.GetProperty("assets").EnumerateArray().Any(a=>a.GetProperty("id").GetString()==assetId))continue;
            _persistentSources.Add(pair.Key);return;
        }
        throw new InvalidDataException("Missing required world model: "+assetId);
    }
    /// <summary>Pocket: keep the tile that owns a city-sized building.</summary>
    public void Hold(int col,int row,bool on){if(on)_persistentSources.Add((col,row));else _persistentSources.Remove((col,row));}
    public bool PrioritizeSpawn {get;set;}
    public float SpawnRadius {get;set;}=110;
    public float EntryTerrainRadius {get;set;}
    public bool SpawnReady=>_required.Count>0&&_required.All(_loaded.ContainsKey);
    private readonly Dictionary<(int Col,int Row),string> _failures=new();
    private Task<RegionScene>? _preparing;
    private CancellationTokenSource? _jobCancel;
    private readonly Queue<RegionScene> _retiring=new();
    private (int Col,int Row) _preparingKey;
    private RegionScene? _adopting;
    private (int Col,int Row) _adoptingKey;
    private readonly CancellationTokenSource _cancel=new();
    private Vector3 _lastPosition;
    private (float Distance,int Radius,float Spawn,bool Priority,int Persistent)? _lastRequest;
    public bool FadeNewObjects {get;set;}
    public bool CollisionOnlyTerrain {get;set;}
    internal bool PhysicsSurvey {get;init;}
    public double FrameBudgetMs {get;set;}=3;
    public double LastAdoptionMs {get;private set;}
    private volatile string _workStage="";
    private long _workStarted;
    // Timing samples are taken on the main thread while preparation runs.
    internal string WorkStage=>_preparing!=null?_workStage:_adopting!=null?"adopt":"";
    internal double WorkMs=>_preparing==null?0:System.Diagnostics.Stopwatch.GetElapsedTime(_workStarted).TotalMilliseconds;
    public int StaleResults {get;private set;}
    public string? FailureAt(Vector3 p)=>_failures.GetValueOrDefault(TileAt(p))
        ??_required.Select(key=>_failures.GetValueOrDefault(key)).FirstOrDefault(message=>message is not null);
    // A single persistent building can span several grid cells. Its pack
    // owns collision and actors on both sides of the nominal tile boundary.
    internal Arpg.Core.ExteriorBuilding[] Exteriors {get;set;}=[];
    private bool InExterior(Arpg.Core.ExteriorBuilding building,Vector3 p,float margin)=>
        building.Covers(MapCorner-p.Z-Anchor.Row*TileSize,MapCorner-p.X-Anchor.Col*TileSize,margin);
    public bool IsReady(Vector3 p)
    {
        if(_wholeBuilding)return _loaded.Count==1;
        if(!_loaded.ContainsKey(TileAt(p)))return false;
        foreach(var building in Exteriors)
            if(InExterior(building,p,2)&&!_loaded.ContainsKey((building.Col,building.Row)))return false;
        return true;
    }
    private readonly HashSet<(int Col, int Row)> _queued = new();

    private string _worldRoot = string.Empty;

    public float TileSize { get; private set; } = 533.33333f;
    public string Map { get; private set; } = string.Empty;
    // These dungeon packs use WMO geometry for the playable world. The ADT
    // support sheet remains available to physics, but is not a visible floor.
    public bool ArchitecturalDungeon => _wholeBuilding || Map is "Stratholme" or "DeadminesInstance";
    private bool _wholeBuilding;
    public void ShowTerrain(bool visible)
    {
        foreach(var scene in _loaded.Values)scene.Terrain.Visible=visible;
    }
    public int CatalogueCount => _catalogue.Count;
    public int LoadedCount => _loaded.Count;

    /// <summary>Collision bodies across every resident tile.</summary>
    public int CollisionBodyCount => _loaded.Values.Sum(scene => scene.CollisionBodyCount);
    public int PendingCount => _pending.Count+(_preparing is null?0:1)+(_adopting is null?0:1);
    public Action<RegionScene>? SceneLoaded { get; set; }

    /// <summary>Tiles within this Chebyshev radius of the player stay loaded.</summary>
    public int LoadRadius { get; set; } = 1;
    public float ViewDistance {get;set;}

    /// <summary>Anchor tile: its pack-space origin is engine zero.</summary>
    public (int Col, int Row) Anchor { get; private set; }
    private bool _anchored;

    public bool Open(string worldIndexPath, out string? error)
    {
        error = null;
        try
        {
            _worldRoot = Path.GetDirectoryName(Path.GetFullPath(worldIndexPath))!;
            JsonNode? root = JsonNode.Parse(File.ReadAllText(worldIndexPath));
            JsonObject index = root?.AsObject() ?? throw new InvalidDataException("world.json is not an object.");

            Map = index["map"]?.GetValue<string>() ?? "Azeroth";
            if (index["tileSize"] is { } ts) TileSize = ts.GetValue<float>();
            if (index["mapCorner"] is { } mc) MapCorner = mc.GetValue<float>();

            JsonArray tiles = index["tiles"]?.AsArray()
                ?? throw new InvalidDataException("world.json has no tiles array.");
            foreach (JsonNode? node in tiles)
            {
                if (node is not JsonObject t) continue;
                int col = t["col"]!.GetValue<int>();
                int row = t["row"]!.GetValue<int>();
                _catalogue[(col, row)] = new TileEntry(
                    t["id"]!.GetValue<string>(), col, row,
                    Path.Combine(_worldRoot, t["packDirectory"]!.GetValue<string>()),
                    t["originPackX"]!.GetValue<float>(),
                    t["originPackZ"]!.GetValue<float>());
            }
            _wholeBuilding = index["globalWmo"]?.GetValue<bool>() == true;
            if (_wholeBuilding)
            {
                if (_catalogue.Count != 1) throw new InvalidDataException("A global WMO needs exactly one persistent pack.");
                _persistentSources.UnionWith(_catalogue.Keys);
            }
            return _catalogue.Count > 0;
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException or NullReferenceException)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Choose the anchor: a tile that exists, preferring the requested one.</summary>
    public void SetAnchor(int col, int row)
    {
        if (!_catalogue.ContainsKey((col, row)))
        {
            (int Col, int Row) nearest = _catalogue.Keys
                .OrderBy(k => Math.Abs(k.Col - col) + Math.Abs(k.Row - row))
                .First();
            GD.Print($"[stream] tile {col},{row} not baked; anchoring on {nearest.Col},{nearest.Row}");
            (col, row) = nearest;
        }
        Anchor = (col, row);
        _anchored = true;
    }

    /// <summary>
    /// Anchor on the tile holding a WoW world coordinate and return that exact
    /// point in engine space. Spawning by world coordinate rather than by tile
    /// centre matters: a tile centre lands wherever it lands, which in Elwynn is
    /// usually inside a tree.
    /// </summary>
    public Vector3 SetAnchorFromWorld(float worldX, float worldY)
    {
        float packX = MapCorner - worldY;
        float packZ = MapCorner - worldX;
        SetAnchor((int)Mathf.Floor(packX / TileSize), (int)Mathf.Floor(packZ / TileSize));

        TileEntry anchor = _catalogue[Anchor];
        return new Vector3(packX - anchor.OriginX, 0f, packZ - anchor.OriginZ);
    }

    /// <summary>Pack-space distance from map corner to origin, matching the bake.</summary>
    public float MapCorner { get; private set; } = 32f * 533.33333f;

    /// <summary>Engine position of a tile's local origin, relative to the anchor.</summary>
    private Vector3 EnginePosition(TileEntry tile)
    {
        TileEntry anchor = _catalogue[Anchor];
        return new Vector3(tile.OriginX - anchor.OriginX, 0f, tile.OriginZ - anchor.OriginZ);
    }

    /// <summary>The tile containing an engine-space point.</summary>
    public (int Col, int Row) TileAt(Vector3 enginePosition) => (
        Anchor.Col + (int)Mathf.Floor(enginePosition.X / TileSize),
        Anchor.Row + (int)Mathf.Floor(enginePosition.Z / TileSize));

    /// <summary>Legacy callers now request work; this never drains or waits on the game thread.</summary>
    public void DrainPending() => Pump();
    public override void _Process(double delta) => Pump();
    private bool _closing;
    public async Task Shutdown()
    {
        _closing=true;_cancel.Cancel();var task=_preparing;_preparing=null;
        if(task is not null)try{var prepared=await task;prepared.DiscardPrepared();}catch(OperationCanceledException){}catch(Exception ex){GD.PrintErr(ex.Message);}
        // StageAdoption detaches nodes. They cannot be freed by the scene
        // tree on quit if shutdown happens halfway through a streamed tile.
        if(_adopting is {} adopting){RemoveChild(adopting);adopting.DiscardPrepared();_adopting=null;}
    }
    public async Task RetireWorld()
    {
        Hide();await Shutdown();
        foreach(var scene in _loaded.Values)Retire(scene);
        _loaded.Clear();
        while(_retiring.Count!=0)
        {
            RetireBatch(System.Diagnostics.Stopwatch.StartNew(),256,4);
            if(_retiring.Count!=0)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        QueueFree();
    }
    private void Retire(RegionScene scene)
    {
        scene.BeginRetirement();
        _retiring.Enqueue(scene);
    }
    private void RetireBatch(System.Diagnostics.Stopwatch clock,int limit,double budget)
    {
        while(_retiring.TryPeek(out var scene)&&limit-- > 0&&clock.Elapsed.TotalMilliseconds<budget)
        {
            if(!scene.Retirement.TryPop(out var node)){_retiring.Dequeue();continue;}
            if(GodotObject.IsInstanceValid(node)&&!node.IsQueuedForDeletion())node.QueueFree();
        }
    }
    private void Pump()
    {
        if(_closing)return;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        RetireBatch(clock,PrioritizeSpawn?256:48,FrameBudgetMs*.5);
        if(_preparing is {IsCompleted:true})
        {
            var task=_preparing;_preparing=null;_jobCancel?.Dispose();_jobCancel=null;
            try{
                var scene=task.GetAwaiter().GetResult();
                if(!_wanted.Contains(_preparingKey)){scene.DiscardPrepared();StaleResults++;}
                else{_adopting=scene;_adoptingKey=_preparingKey;AddChild(scene);}
            }catch(OperationCanceledException){
                StaleResults++;
                // A rapid turn can put the same tile back into range before
                // cancellation completes. Requeue even if the player is idle.
                if(_wanted.Contains(_preparingKey)&&_queued.Add(_preparingKey))_pending.Enqueue(_preparingKey);
            }catch(Exception ex){_failures[_preparingKey]=ex.Message;GD.PrintErr("[stream] "+ex.Message);}
        }
        if(_adopting is {} active)
        {
            active.Adopt(FrameBudgetMs,FadeNewObjects);
            if(active.AdoptionRemaining==0&&active.Borrowed.Count>0)
                GD.Print($"[stream] {active.RegionId} reused {active.Borrowed.Count} buildings with {active.Borrowed.Sum(b=>b.Props)} props");
            if(active.AdoptionRemaining==0){_loaded[_adoptingKey]=active;_adopting=null;SceneLoaded?.Invoke(active);VariantHits+=active.Pack!.VariantHits;PngLoads+=active.Pack.PngLoads;}
        }
        if(_preparing is null&&_adopting is null)
        while(_pending.TryDequeue(out var key))
        {
            _queued.Remove(key);
            if(PrioritizeSpawn&&!_required.Contains(key))continue;
            if(!_wanted.Contains(key)||_loaded.ContainsKey(key)||_failures.ContainsKey(key))continue;
            var entry=_catalogue[key];var position=EnginePosition(entry);var root=_worldRoot;
            _preparingKey=key;_jobCancel=CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token);var token=_jobCancel.Token;
            var resident=_loaded.Values.SelectMany(s=>s.Landmarks).ToHashSet();
            // File validation needs no engine objects. Let nearby actors use
            // the resource lane during validation and between the two large
            // halves of a tile. Keep ownership serial until the scene is ready.
            async Task<RegionScene> Prepare()
            {
                _workStarted=System.Diagnostics.Stopwatch.GetTimestamp();_workStage="manifest";
                var timer=System.Diagnostics.Stopwatch.StartNew();
                var pack=await AssetPreparation.Cpu(()=>
                    RegionPack.Open(entry.Directory,out var error,objectRoot:root,verifyHashes:false)
                        ??throw new InvalidDataException(error),critical:true,cancel:token).ConfigureAwait(false);
                long manifestMs=timer.ElapsedMilliseconds;
                var (scene,region)=await AssetPreparation.Resource(()=>{
                    _workStage="surface";
                    var tile=new RegionScene{Name=entry.Id,Position=position,StageGround=!PhysicsSurvey&&!CollisionOnlyTerrain,CollisionOnlyTerrain=CollisionOnlyTerrain||PhysicsSurvey,PhysicsSurvey=PhysicsSurvey};
                    try{return (tile,tile.LoadSurface(pack,entry.Id,token));}
                    catch{tile.DiscardPrepared();throw;}
                },token).ConfigureAwait(false);
                long surfaceMs=timer.ElapsedMilliseconds;
                // Always enter this last stage for cleanup on cancellation.
                return await AssetPreparation.Resource(()=>{
                  try{
                    _workStage="placements";
                    scene.LoadObjects(pack,region,resident);
                    _workStage="materials";
                    long loadMs=timer.ElapsedMilliseconds;
                    // The index names the ADT grid corner. A region's baked
                    // origin may start a terrain chunk earlier, so its local
                    // vertices cannot be positioned at that grid corner.
                    scene.Position=position+scene.Origin-new Vector3(entry.OriginX,0,entry.OriginZ);
                    if(!PhysicsSurvey)
                    {
                        VanillaWorldMaterials.Apply(scene);
                        if(OS.GetCmdlineUserArgs().Contains("--check-bindings"))TerrainMeshes.CheckBindings(scene);
                        scene.PrepareBuildingMaterials();
                    }
                    long materialMs=timer.ElapsedMilliseconds;
                    _workStage="stage";
                    scene.StageAdoption();
                    if(!PhysicsSurvey&&OS.GetCmdlineUserArgs().Contains("--alpha-qa"))
                        GD.Print($"[tile] {entry.Id} manifest={manifestMs} load={loadMs-manifestMs} surface={surfaceMs-manifestMs} placements={loadMs-surfaceMs} materials={materialMs-loadMs} stage={timer.ElapsedMilliseconds-materialMs} edges={scene.AdoptionRemaining}");
                    return scene;
                  }catch{scene.DiscardPrepared();throw;}
                }).ConfigureAwait(false);
            }
            _preparing=Prepare();
            break;
        }
        LastAdoptionMs=clock.Elapsed.TotalMilliseconds;
    }
    public override void _ExitTree()
    {
        _cancel.Cancel();
        if(_preparing is {} task)_=task.ContinueWith(t=>{if(t.Status==TaskStatus.RanToCompletion)t.Result.DiscardPrepared();else _=t.Exception;},TaskScheduler.Default);
        if(_adopting is {} scene){RemoveChild(scene);scene.DiscardPrepared();_adopting=null;}
    }

    /// <summary>Queue tiles near the player, retire tiles that have fallen outside the ring.</summary>
    public void UpdateAround(Vector3 enginePosition)
    {
        if (!_anchored) return;
        (int col, int row) = TileAt(enginePosition);
        float entryRadius=PrioritizeSpawn?Math.Max(SpawnRadius,EntryTerrainRadius):SpawnRadius;
        var request=(ViewDistance,LoadRadius,entryRadius,PrioritizeSpawn,_persistentSources.Count);
        // Physics runs more often than residency changes. The acquisition
        // lead is tens of yards. Invalidate on a seam or setting change, and
        // always retry if an in-flight cancellation has left a gap.
        if(_lastRequest==request&&TileAt(_lastPosition)==(col,row)
            &&Math.Abs(enginePosition.X-_lastPosition.X)<1&&Math.Abs(enginePosition.Z-_lastPosition.Z)<1
            &&(_preparing!=null||_adopting!=null||_pending.Count>0||_wanted.All(_loaded.ContainsKey)))return;
        _lastRequest=request;

        float withinX=enginePosition.X+Anchor.Col*TileSize-col*TileSize;
        float withinZ=enginePosition.Z+Anchor.Row*TileSize-row*TileSize;
        // Retain already loaded neighbours longer than the acquisition radius.
        // Reserve ten percent ahead of the fog edge, up to the usual forty yards.
        float requestDistance=ViewDistance+Math.Min(40,ViewDistance*.1f);
        var wanted=(ViewDistance>0?Arpg.Core.StreamingPolicy.Visible(enginePosition.X+Anchor.Col*TileSize,enginePosition.Z+Anchor.Row*TileSize,TileSize,requestDistance):Arpg.Core.StreamingPolicy.Wanted(col,row,withinX,withinZ,TileSize,LoadRadius)).Concat(_persistentSources).Distinct().ToArray();
        _required.Clear();foreach(var key in Arpg.Core.StreamingPolicy.Wanted(col,row,withinX,withinZ,TileSize,LoadRadius,PrioritizeSpawn?Math.Min(75,SpawnRadius):75))if(_catalogue.ContainsKey(key))_required.Add(key);
        // Finish the nearby play space under the curtain. A longer view can
        // continue streaming in the background without blocking travel.
        if(PrioritizeSpawn&&ViewDistance>0)
            foreach(var key in Arpg.Core.StreamingPolicy.Visible(enginePosition.X+Anchor.Col*TileSize,enginePosition.Z+Anchor.Row*TileSize,TileSize,Math.Min(entryRadius,requestDistance)))
                if(_catalogue.ContainsKey(key))_required.Add(key);
        _required.UnionWith(_persistentSources);
        // A passage can outlive every reference in the current ADT. Queue
        // the owner before the threshold, and hold it across the entire hall.
        foreach(var building in Exteriors)
        {
            if(!InExterior(building,enginePosition,Arpg.Core.StreamingPolicy.Lead))continue;
            var source=(building.Col,building.Row);
            if(!_catalogue.ContainsKey(source))
                throw new InvalidDataException($"Missing exterior tile {source} on {Map}");
            if(InExterior(building,enginePosition,SpawnRadius))_required.Add(source);
            if(!wanted.Contains(source))wanted=[source,..wanted];
        }
        _lastPosition=enginePosition;_wanted.Clear();foreach(var tile in wanted)if(_catalogue.ContainsKey(tile))_wanted.Add(tile);
        if(_preparing is not null&&!_wanted.Contains(_preparingKey))_jobCancel?.Cancel();
        // Rebuild relevance order so teleports never wait behind obsolete FIFO entries.
        _pending.Clear();_queued.Clear();
        foreach(var tile in wanted)
        {
            int c=tile.Col,r=tile.Row;var key = (c, r);
            if (_loaded.ContainsKey(key) || _queued.Contains(key) || !_catalogue.ContainsKey(key)||_failures.ContainsKey(key)||(_preparing is not null&&key==_preparingKey)||(_adopting is not null&&key==_adoptingKey)) continue;
            _pending.Enqueue(key);
            _queued.Add(key);
        }

        // One tile of hysteresis, so walking a boundary does not thrash.
        var retained=ViewDistance>0?Arpg.Core.StreamingPolicy.Visible(enginePosition.X+Anchor.Col*TileSize,enginePosition.Z+Anchor.Row*TileSize,TileSize,ViewDistance+120).ToHashSet():null;
        var drop = _loaded.Keys
            .Where(k=>!_persistentSources.Contains(k)&&!Exteriors.Any(b=>k==(b.Col,b.Row)&&
                InExterior(b,enginePosition,Arpg.Core.StreamingPolicy.Retain)))
            .Where(k => retained is not null ? !retained.Contains(k) : LoadRadius==0 ? Arpg.Core.StreamingPolicy.Retire(k.Col,k.Row,enginePosition.X+Anchor.Col*TileSize,enginePosition.Z+Anchor.Row*TileSize,TileSize) : Math.Abs(k.Col-col)>LoadRadius+1||Math.Abs(k.Row-row)>LoadRadius+1)
            .ToList();
        // Keep the single owner while the neighbouring ADT still needs its
        // visuals and collision, including the worker snapshot and adoption.
        // Only large shared buildings qualify, never ordinary terrain tiles.
        if(drop.Count>0&&drop.Any(k=>_loaded[k].Landmarks.Count!=0))
        {
            var keep=_loaded.Keys.Except(drop).ToHashSet();
            if(_preparing!=null||_adopting!=null)
                foreach(var k in drop)if(_loaded[k].Landmarks.Count!=0)keep.Add(k);
            bool changed;
            do
            {
                changed=false;
                foreach(var k in drop)
                    if(!keep.Contains(k)&&_loaded[k].Landmarks.Count!=0&&keep.Any(t=>_loaded[t].Borrowed.Overlaps(_loaded[k].Landmarks)))
                        changed|=keep.Add(k);
            }while(changed);
            drop.RemoveAll(keep.Contains);
        }
        foreach ((int Col, int Row) key in drop)
        {
            var retiredScene=_loaded[key];retiredScene.Hide();retiredScene.ProcessMode=ProcessModeEnum.Disabled;
            Retire(retiredScene);
            _loaded.Remove(key);
        }
    }

    /// <summary>Textures served from a compressed variant across every tile loaded.</summary>
    public int VariantHits { get; private set; }

    /// <summary>Textures that fell back to the canonical PNG.</summary>
    public int PngLoads { get; private set; }

    /// <summary>
    /// Ground height from the terrain collision of whichever tile is under the
    /// point. The ray spans the full vanilla height range rather than a tile's
    /// own bounds, so it works across a seam between tiles of different height.
    /// </summary>
    public float? GroundHeight(float x, float z)
    {
        PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
        using var query = PhysicsRayQueryParameters3D.Create(
            new Vector3(x, 2000f, z),
            new Vector3(x, -600f, z),
            TerrainLayer);
        using var hit = space.IntersectRay(query);
        return hit.Count == 0 ? null : ((Vector3)hit["position"]).Y;
    }
}
