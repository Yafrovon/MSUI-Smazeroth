using Godot;
namespace Arpg.Client.World;

/// <summary>Draws on the actual terrain triangles, preserving their inner vertices and winding.</summary>
public partial class ConformingGround:MeshInstance3D
{
    public WorldStreamer? World;
    public float Radius=4;
    /// <summary>For effects that travel with an actor: the projected ground stays put while the pattern slides over it
    /// (fx_surface <c>slide</c>), so the disc neither steps nor sinks into a slope between projections.</summary>
    public bool Glide;
    /// <summary>Lie flat on building floors instead of sampling them with a grid of rays.</summary>
    public bool FlatOnFloors;
    private const float GlideMargin=.8f;
    private Vector3 _offset;
    private bool _flat;
    public int ProjectedTriangles {get;private set;}
    private Vector3 _last=new(float.PositiveInfinity,0,0);
    private double _clock;
    public override void _Ready(){CastShadow=ShadowCastingSetting.Off;if(Glide){_offset=Position;TopLevel=true;}Reproject();}
    public override void _Process(double delta)
    {
        if(Glide&&GetParentOrNull<Node3D>() is {} owner)
        {
            var center=owner.ToGlobal(_offset);
            if(center.DistanceSquaredTo(_last)>GlideMargin*GlideMargin*.6f){GlobalPosition=center;Slide(Vector2.Zero);Reproject();}
            else if(_flat)GlobalPosition=center;
            else Slide(new Vector2(_last.X-center.X,_last.Z-center.Z)/(2*Radius));
            return;
        }
        _clock+=delta;if(_clock>=.12&&GlobalPosition.DistanceSquaredTo(_last)>.0625f){_clock=0;Reproject();}
    }
    private void Slide(Vector2 by)=>(MaterialOverride as ShaderMaterial)?.SetShaderParameter("slide",by);
    public void Reproject()
    {
        if(World is null||!IsInsideTree())return;var center=GlobalPosition;var vertices=new List<Vector3>();var uv=new List<Vector2>();
        void V(Vector3 v){vertices.Add(ToLocal(v+Vector3.Up*.035f));uv.Add(new Vector2((v.X-center.X)/(2*Radius)+.5f,(v.Z-center.Z)/(2*Radius)+.5f));}
        using var floorRay=PhysicsRayQueryParameters3D.Create(center+Vector3.Up*.5f,center-Vector3.Up*.7f,RegionScene.WorldLayer);
        floorRay.HitBackFaces=true;using var floor=GetWorld3D().DirectSpaceState.IntersectRay(floorRay);
        bool onBuildingFloor=floor.Count>0&&floor["normal"].AsVector3().Y>.4f;
        float reach=Radius+(Glide?GlideMargin:0);_flat=onBuildingFloor&&FlatOnFloors;
        if(_flat)
        {
            Vector3 a=center+new Vector3(-Radius,0,-Radius),b=center+new Vector3(Radius,0,-Radius),c=center+new Vector3(-Radius,0,Radius),d=center+new Vector3(Radius,0,Radius);
            V(a);V(b);V(c);V(b);V(d);V(c);
        }
        foreach(var t in onBuildingFloor?Enumerable.Empty<(Vector3 A,Vector3 B,Vector3 C)>():World.SurfaceTriangles(center,reach)){
            // Upper floors must not project their effects through to the terrain beneath them.
            if(Math.Max(t.A.Y,Math.Max(t.B.Y,t.C.Y))<center.Y-3||Math.Min(t.A.Y,Math.Min(t.B.Y,t.C.Y))>center.Y+Radius)continue;
            V(t.A);V(t.B);V(t.C);
        }
        if(vertices.Count==0){
            int cells=Math.Clamp((int)Math.Ceiling(Radius*2),4,20);var points=new Vector3[(cells+1)*(cells+1)];
            using var ray=new PhysicsRayQueryParameters3D{CollisionMask=RegionScene.WorldLayer|RegionScene.TerrainLayer,HitBackFaces=true};
            for(int z=0;z<=cells;z++)for(int x=0;x<=cells;x++){var p=center+new Vector3((x/(float)cells-.5f)*Radius*2,0,(z/(float)cells-.5f)*Radius*2);ray.From=p+Vector3.Up*2;ray.To=p-Vector3.Up*4;using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);points[z*(cells+1)+x]=hit.Count>0?hit["position"].AsVector3():p;}
            for(int z=0;z<cells;z++)for(int x=0;x<cells;x++){int a=z*(cells+1)+x,b=a+1,c=a+cells+1,d=c+1;V(points[a]);V(points[b]);V(points[c]);V(points[b]);V(points[d]);V(points[c]);}
        }
        using var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);Mesh=mesh;ProjectedTriangles=vertices.Count/3;_last=center;
    }
    private static Shader? _ringShader;
    public static ShaderMaterial RingMaterial(Color tint,bool filled=false,bool warning=false)
    {
        _ringShader??=GD.Load<Shader>("res://shaders/vfx/ground_trace.gdshader");
        var material=new ShaderMaterial{Shader=_ringShader};
        material.SetShaderParameter("tint",tint);
        material.SetShaderParameter("filled",filled);
        material.SetShaderParameter("warning",warning);
        return material;
    }
}
