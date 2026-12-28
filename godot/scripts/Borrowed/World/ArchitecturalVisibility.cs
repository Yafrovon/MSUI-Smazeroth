using Godot;
using System.Text.Json;
using System.Diagnostics;

namespace Arpg.Client.World;

/// <summary>Isolated visibility laboratory. Source-derived ownership remains
/// separate from material batching and from the untouched collision meshes.</summary>
public sealed class ArchitecturalVisibility : IDisposable
{
    public sealed record Unit(int Id,int[] Groups,float[] Min,float[] Max,float[] Normal,float Area,string Kind,float[]? OrientedMin=null,float[]? OrientedMax=null);
    private static string? _root;
    private static Dictionary<string,string> _index=[];
    private static readonly Dictionary<string,Unit[]> Units=[];
    public static void InitializeExperiment(string root)
    {
        _root=Path.Combine(root,"_work/visibility-gauntlet/models");
        string path=Path.Combine(_root,"index.json");
        if(!File.Exists(path))throw new FileNotFoundException("The visibility experiment requires local MPQ-derived models. Run MenuAssets --visibility-models first.",path);
        Units.Clear();
        _index=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(path))??throw new InvalidDataException("Invalid visibility experiment index.");
    }
    public static string? ExperimentalModel(string asset)=>_root is not null&&_index.TryGetValue(asset,out var name)?Path.Combine(_root,name+".glb"):null;
    public static ArchitecturalVisibility? Attach(Node3D root)
    {
        string asset=root.GetMeta("source_asset","").AsString();
        if(_root is null||!_index.TryGetValue(asset,out var name))return null;
        if(!Units.TryGetValue(name,out var units))Units[name]=units=JsonSerializer.Deserialize<Unit[]>(File.ReadAllText(Path.Combine(_root,name+".json")))!;
        return new(root,units,asset.Contains("bridge",StringComparison.OrdinalIgnoreCase));
    }
    private readonly Node3D _owner;
    private readonly Unit[] _units;
    private readonly Aabb[] _bounds;
    private readonly Vector3[] _normals;
    private readonly Transform3D[] _toUnit;
    private readonly Aabb[] _orientedBounds;
    private readonly byte[] _pixels=new byte[256*256*4];
    private readonly bool[] _hidden;
    private readonly float[] _hold;
    private readonly ImageTexture _texture;
    private readonly bool _bridge;
    private sealed class Prop(Node3D node,Aabb bounds){public readonly Node3D Node=node;public readonly Aabb Bounds=bounds;public bool Hidden=!node.Visible;}
    private readonly List<Prop> _props=[];
    private readonly List<int> _active=[];
    private Vector3 _activeCentre=new(float.PositiveInfinity,0,0);
    public int HiddenCount{get;private set;}
    public int ChangedCount{get;private set;}
    public double UpdateTotalMs{get;private set;}
    public long UpdateCalls{get;private set;}
    public object Inspect(Vector3 point)=>new{asset=_owner.GetMeta("source_asset","").AsString(),transform=_owner.GlobalTransform.ToString(),units=_units.Where(u=>{var b=_bounds[u.Id].Grow(.25f);return point.X>=b.Position.X&&point.X<=b.End.X&&point.Z>=b.Position.Z&&point.Z<=b.End.Z;}).Select(u=>new{u.Id,u.Kind,u.Area,u.Groups,low=_bounds[u.Id].Position.ToString(),high=_bounds[u.Id].End.ToString(),normal=_normals[u.Id].ToString(),hidden=_hidden[u.Id]}).ToArray()};
    public ArchitecturalVisibility(Node3D owner,Unit[] units,bool bridge)
    {
        _owner=owner;_units=units;_bridge=bridge;_bounds=new Aabb[units.Length];_normals=new Vector3[units.Length];_hidden=new bool[units.Length];_hold=new float[units.Length];
        var transform=owner.GlobalTransform;var basis=owner.GlobalBasis;
        _toUnit=new Transform3D[units.Length];_orientedBounds=new Aabb[units.Length];
        for(int i=0;i<units.Length;i++)
        {
            var u=units[i];Vector3 P(float[] p)=>new(p[0],p[1],p[2]);
            _bounds[i]=transform*new Aabb(P(u.Min),P(u.Max)-P(u.Min));
            _normals[i]=(basis*P(u.Normal)).Normalized();
            var n=P(u.Normal);if(n.LengthSquared()<.5f)n=Vector3.Up;
            var tangent=(Math.Abs(n.Y)>.9f?Vector3.Right:Vector3.Up).Cross(n).Normalized();var bitangent=n.Cross(tangent).Normalized();
            _toUnit[i]=(transform*new Transform3D(new Basis(tangent,bitangent,n),Vector3.Zero)).AffineInverse();
            _orientedBounds[i]=u.OrientedMin is not null?new Aabb(P(u.OrientedMin),P(u.OrientedMax!)-P(u.OrientedMin)):_bounds[i];
            if(u.OrientedMin is null)_toUnit[i]=Transform3D.Identity;
        }
        using var image=Image.CreateFromData(256,256,false,Image.Format.Rgba8,_pixels);_texture=ImageTexture.CreateFromImage(image);
        foreach(var prop in PackGltf.FindNodes<Node3D>(owner).Where(n=>n!=owner&&n.HasMeta("source_asset")))
        {
            bool first=true;var bounds=new Aabb();
            foreach(var mesh in PackGltf.FindNodes<MeshInstance3D>(prop))if(mesh.Mesh is not null){var box=mesh.GlobalTransform*mesh.GetAabb();bounds=first?box:bounds.Merge(box);first=false;}
            if(!first)_props.Add(new(prop,bounds));
        }
        foreach(var mesh in PackGltf.FindNodes<MeshInstance3D>(owner))
            if(mesh.Mesh is not null&&mesh.Mesh.ResourceName.Contains("_va1"))
            {
                var local=transform.AffineInverse()*mesh.GlobalTransform;
                for(int s=0;s<mesh.Mesh.GetSurfaceCount();s++)
                {
                    using var arrays=mesh.Mesh.SurfaceGetArrays(s);var positions=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var uv=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                    for(int vertex=0;vertex<positions.Length;vertex+=Math.Max(1,positions.Length/100))
                    {
                        int id=(int)(uv[vertex].X*256)+(int)(uv[vertex].Y*256)*256;var p=local*positions[vertex];
                        if(id<0||id>=units.Length)throw new InvalidDataException("Visibility unit atlas coordinate corrupted by GLB import.");
                        var u=units[id];var box=new Aabb(new(u.Min[0],u.Min[1],u.Min[2]),new Vector3(u.Max[0]-u.Min[0],u.Max[1]-u.Min[1],u.Max[2]-u.Min[2]));
                        if(!box.Grow(.05f).HasPoint(p))throw new InvalidDataException($"Visibility unit {id} does not contain its imported vertex {p}; source bounds {box}; local {local}");
                    }
                }
                for(int s=0;s<mesh.Mesh.GetSurfaceCount();s++)if(mesh.GetActiveMaterial(s) is ShaderMaterial material)
                {material.SetShaderParameter("architecture_enabled",true);material.SetShaderParameter("architecture_state",_texture);}
            }
    }
    public void Update(Vector3 hero,Vector3 camera,int style,float dt,Func<Vector3,bool> support)
    {
        if(style==14)style=8;
        bool fade=style==16;
        bool roomRoofs=style is 15 or 16;
        if(roomRoofs)style=8;
        if(!GodotObject.IsInstanceValid(_owner)||!_owner.IsVisibleInTree())return;
        long stamp=Stopwatch.GetTimestamp();
        if(hero.DistanceSquaredTo(_activeCentre)>64)
        {
            _activeCentre=hero;_active.Clear();
            for(int i=0;i<_units.Length;i++)
            {
                var box=_bounds[i];float dx=Math.Max(box.Position.X-hero.X,Math.Max(0,hero.X-box.End.X)),dz=Math.Max(box.Position.Z-hero.Z,Math.Max(0,hero.Z-box.End.Z));
                if(dx*dx+dz*dz<80*80||_hidden[i])_active.Add(i);
            }
        }
        var forward=(hero-camera) with{Y=0};forward=forward.Normalized();var right=new Vector3(forward.Z,0,-forward.X);
        var targets=new List<Vector3>();
        targets.Add(hero+Vector3.Up*1.2f);
        foreach(float x in new[]{-9f,0,9f})foreach(float z in new[]{-6f,0,6f})
        {var floor=hero+right*x+forward*z;if(support(floor))targets.Add(floor+Vector3.Up*1.2f);}
        var activeGroups=new HashSet<int>();
        if(style==10)foreach(int i in _active)if(_bounds[i].Grow(.5f).HasPoint(hero+Vector3.Up*.05f)&&_units[i].Kind=="support")foreach(int group in _units[i].Groups)activeGroups.Add(group);
        bool changed=false;HiddenCount=0;
        foreach(int i in _active)
        {
            var b=_bounds[i];var centre=b.GetCenter();var size=b.Size;var u=_units[i];
            bool hide=false;
            if(!_bridge&&style is >=8 and <=12&&style!=11&&b.End.Y>hero.Y+1.8f)
            {
                var nearest=new Vector3(Math.Clamp(hero.X,b.Position.X,b.End.X),centre.Y,Math.Clamp(hero.Z,b.Position.Z,b.End.Z));
                float distance=new Vector2(nearest.X-hero.X,nearest.Z-hero.Z).Length();
                float planeY=centre.Y;
                if(Math.Abs(_normals[i].Y)>.4f)planeY=centre.Y-(_normals[i].X*(nearest.X-centre.X)+_normals[i].Z*(nearest.Z-centre.Z))/_normals[i].Y;
                bool floor=u.Kind=="support"&&(b.Position.Y<=hero.Y+1.2f||support(nearest with{Y=planeY}));
                if(!floor&&distance<60)
                {
                    foreach(var target in targets)if(SegmentIntersects(b,camera,target)&&SegmentIntersects(_orientedBounds[i],_toUnit[i]*camera,_toUnit[i]*target)){hide=true;break;}
                    if(style==9)hide|=distance<28&&(centre-hero).Dot(-forward)>1;
                    if(style==10&&activeGroups.Count>0)hide|=distance<50&&!u.Groups.Any(activeGroups.Contains);
                    if(roomRoofs&&distance<30&&b.Position.Y>hero.Y+2)hide=true;
                }
            }
            if(hide){_hold[i]=.4f;}
            else if(_hold[i]>0&&style is >=8 and <=12){_hold[i]-=dt;hide=true;}
            if(hide!=_hidden[i]){_hidden[i]=hide;ChangedCount++;changed=true;}
            byte targetValue=(byte)(hide?255:0);
            byte value=fade?(byte)Mathf.MoveToward(_pixels[i*4],targetValue,255*dt/.18f):targetValue;
            if(_pixels[i*4]!=value){_pixels[i*4]=value;changed=true;}
            if(hide)HiddenCount++;
        }
        if(changed){using var image=Image.CreateFromData(256,256,false,Image.Format.Rgba8,_pixels);_texture.Update(image);}
        foreach(var prop in _props)
        {
            bool hide=false;var b=prop.Bounds;
            if(roomRoofs&&!_bridge&&b.End.Y>hero.Y+2)
            {
                var centre=b.GetCenter();float distance=new Vector2(centre.X-hero.X,centre.Z-hero.Z).Length();
                hide=distance<30&&b.Position.Y>hero.Y+2;
                if(!hide)foreach(var target in targets)if(SegmentIntersects(b,camera,target)){hide=true;break;}
            }
            if(prop.Hidden!=hide){prop.Hidden=hide;prop.Node.Visible=!hide;}
        }
        UpdateTotalMs+=Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;UpdateCalls++;
    }
    private static bool SegmentIntersects(Aabb box,Vector3 a,Vector3 b)
    {
        var direction=b-a;float low=0,high=.995f;
        for(int axis=0;axis<3;axis++)
        {
            if(Math.Abs(direction[axis])<1e-5f){if(a[axis]<box.Position[axis]||a[axis]>box.End[axis])return false;continue;}
            float near=(box.Position[axis]-a[axis])/direction[axis],far=(box.End[axis]-a[axis])/direction[axis];
            if(near>far)(near,far)=(far,near);low=Math.Max(low,near);high=Math.Min(high,far);if(low>high)return false;
        }
        return true;
    }
    public void Dispose()=>_texture.Dispose();
}
