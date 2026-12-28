using Godot;
using Arpg.Core;
using System.Text.Json;
namespace Arpg.Client.World;

/// <summary>Streams authored ADT and WMO liquids independently of opaque terrain, with bounded main-thread mesh adoption.</summary>
public partial class LiquidWorld:Node3D
{
    public sealed class Surface{public int Kind{get;set;}public float[] Vertices{get;set;}=[];public float[] Depth{get;set;}=[];}
    public sealed class Tile{public int Col{get;set;}public int Row{get;set;}public string File{get;set;}="";}
    public sealed class TextureInfo{public int Kind{get;set;}public string File{get;set;}="";public int Frames{get;set;}}
    public sealed class Index{public Tile[] Tiles{get;set;}=[];public TextureInfo[] Textures{get;set;}=[];public int AdtQuads{get;set;}public int WmoQuads{get;set;}}
    public WorldStreamer World=null!;
    public Func<Vector3>? Focus;
    public float ViewDistance=400;
    private bool _prepared;
    private string _root="";
    private readonly Dictionary<(int,int),Tile> _catalog=[];
    private readonly Dictionary<(int,int),Node3D> _loaded=[];
    private sealed record LoadedTile(Surface[] Meshes,WaterSurface Water);
    private readonly Dictionary<(int,int),Task<LoadedTile>> _jobs=[];
    private readonly Dictionary<(int,int),WaterSurface> _water=[];

    private static LoadedTile ReadTile(string path)
    {
        var meshes=JsonSerializer.Deserialize<Surface[]>(File.ReadAllText(path))??[];
        var water=new WaterSurface();
        foreach(var mesh in meshes)water.Add(mesh.Kind,mesh.Vertices);
        return new(meshes,water);
    }

    public float? WaterLevel(Vector3 feet,bool aboveOnly=false)
    {
        if(!_prepared)return null;
        float x=feet.X+World.Anchor.Col*World.TileSize,z=feet.Z+World.Anchor.Row*World.TileSize;
        // A building pool can span the tile boundary of its placement.
        float? best=null;
        foreach(var water in _water.Values)
            if(water.Level(x,z,feet.Y,aboveOnly) is {} level&&
               (best==null||Math.Abs(level-feet.Y)<Math.Abs(best.Value-feet.Y)))best=level;
        return best;
    }
    private readonly Queue<((int,int) Key,Node3D Owner,Surface Surface,int Start,int Count)> _adoption=[];
    private readonly ShaderMaterial[] _materials=new ShaderMaterial[4];
    public int SurfaceCount {get;private set;}
    public int QuadCount {get;private set;}
    public int SourceTerrainQuads {get;private set;}
    public int SourceBuildingQuads {get;private set;}
    public async Task Prepare(string directory)
    {
        VanillaWorldMaterials.Initialize();_prepared=false;_root=directory;var index=await AssetPreparation.Cpu(()=>JsonSerializer.Deserialize<Index>(File.ReadAllText(Path.Combine(directory,"index.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new InvalidDataException("Missing liquid index"));
        foreach(var t in index.Tiles)_catalog[(t.Col,t.Row)]=t;SourceTerrainQuads=index.AdtQuads;SourceBuildingQuads=index.WmoQuads;
        var shader=GD.Load<Shader>("res://shaders/liquid.gdshader");
        foreach(var info in index.Textures){var image=await AssetPreparation.Cpu(()=>{var i=new Image();if(i.LoadPngFromBuffer(File.ReadAllBytes(Path.Combine(_root,info.File)))!=Error.Ok)throw new InvalidDataException("Invalid liquid animation");return i;});var texture=ImageTexture.CreateFromImage(image);image.Dispose();var material=new ShaderMaterial{Shader=shader};material.SetShaderParameter("frames",info.Frames);material.SetShaderParameter("kind",info.Kind);material.SetShaderParameter("animation_atlas",texture);_materials[info.Kind]=material;}
        if(_materials.Any(m=>m is null))throw new InvalidDataException("Missing liquid material");_prepared=true;
    }
    public override void _Process(double delta)
    {
        if(!_prepared||World is null||Focus is null||_catalog.Count==0)return;var at=World.TileAt(Focus());var wanted=new HashSet<(int,int)>();
        foreach(var key in Arpg.Core.StreamingPolicy.Visible(Focus().X+World.Anchor.Col*World.TileSize,Focus().Z+World.Anchor.Row*World.TileSize,World.TileSize,ViewDistance+40)){if(!_catalog.ContainsKey(key))continue;wanted.Add(key);if(!_loaded.ContainsKey(key)&&!_jobs.ContainsKey(key)&&_jobs.Count<2){string path=Path.Combine(_root,_catalog[key].File);_jobs[key]=AssetPreparation.Cpu(()=>ReadTile(path));}}
        foreach(var old in _loaded.Keys.Where(k=>!wanted.Contains(k)).ToArray()){_loaded[old].QueueFree();_loaded.Remove(old);_water.Remove(old);}
        foreach(var pair in _jobs.Where(p=>p.Value.IsCompleted).ToArray()){
            _jobs.Remove(pair.Key);var tile=pair.Value.GetAwaiter().GetResult();if(!wanted.Contains(pair.Key))continue;
            _water[pair.Key]=tile.Water;var surfaces=tile.Meshes;var node=new Node3D();AddChild(node);_loaded[pair.Key]=node;
            foreach(var surface in surfaces)for(int first=0;first<surface.Depth.Length/4;first+=1024)_adoption.Enqueue((pair.Key,node,surface,first,Math.Min(1024,surface.Depth.Length/4-first)));
        }
        while(_adoption.TryDequeue(out var batch)){
            if(!_loaded.TryGetValue(batch.Key,out var parent)||parent!=batch.Owner)continue;
            var surface=batch.Surface;int count=batch.Count*4;var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var depth=new Vector2[count];var indices=new int[batch.Count*6];
            var anchor=new Vector3(World.Anchor.Col*World.TileSize,0,World.Anchor.Row*World.TileSize);
            for(int i=0;i<count;i++){int v=batch.Start*4+i;var p=new Vector3(surface.Vertices[v*3],surface.Vertices[v*3+1],surface.Vertices[v*3+2]);vertices[i]=p-anchor;normals[i]=Vector3.Up;uv[i]=new Vector2(p.X,p.Z)/12;depth[i]=new Vector2(surface.Depth[v],0);}
            for(int q=0;q<batch.Count;q++){int v=q*4,k=q*6;indices[k]=v;indices[k+1]=v+1;indices[k+2]=v+2;indices[k+3]=v;indices[k+4]=v+2;indices[k+5]=v+3;}
            var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.Normal]=normals;arrays[(int)Mesh.ArrayType.TexUV]=uv;arrays[(int)Mesh.ArrayType.TexUV2]=depth;arrays[(int)Mesh.ArrayType.Index]=indices;var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            parent.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=_materials[surface.Kind],CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});SurfaceCount++;QuadCount+=batch.Count;break;
        }
    }
}
