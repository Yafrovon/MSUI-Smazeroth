using Godot;
namespace Arpg.Client.Vfx;

/// <summary>Particle burst description (GPU on PC, converted to CPU particles on the phone tier).</summary>
public sealed record Burst
{
    public int Amount=24;
    public float Lifetime=.6f;
    public float Explosiveness=1;
    public Vector3 Direction=Vector3.Up;
    public float Spread=180;
    public float VelocityMin=2,VelocityMax=6;
    public float Gravity;
    public float Damping;
    public float Size=.25f,SizeEnd=0;
    public int Shape;            // fx_particle shape; Fire draws with fx_fire
    public const int Fire=6;
    public float Soot;           // Fire: how much smoke each sprite leaves
    public float Turbulence;     // curling drift (GPU particles only)
    public bool AlignVelocity;
    public float EmitRadius;     // sphere radius, or ring radius when Ring
    public bool Ring;
    public float RingInner;
    public float BoxHeight;      // >0: emit from a ground disc/box of this height
    public float Energy=2.5f;
    public bool Local;           // follow the emitter (trails use world space)
    public float Hot=.2f;        // fraction of life at the hot colour
    public bool OneShot=true;
    public float Orbit;          // tangential velocity around the emitter
    public float Radial;         // radial (outward) acceleration
    /// <summary>Alpha-blended body (smoke, dust, dense flame) instead of additive light.</summary>
    public bool Mix;
}

/// <summary>Builders for the analytic VFX parts. Local -Z is "forward" for every node.</summary>
public static class VfxBuild
{
    private static Shader? _surface,_particle,_solid,_particleMix;
    private static Shader ParticleMix=>_particleMix??=GD.Load<Shader>("res://shaders/vfx/fx_particle_mix.gdshader");
    /// <summary>Global additive brightness: tuned so stacked layers keep their colour under bloom.</summary>
    public const float Exposure=.62f;
    private static Shader Surface=>_surface??=GD.Load<Shader>("res://shaders/vfx/fx_surface.gdshader");
    private static Shader? _surfaceTop;
    private static Shader SurfaceTop=>_surfaceTop??=GD.Load<Shader>("res://shaders/vfx/fx_surface_top.gdshader");
    private static Shader? _surfaceGround;
    private static Shader SurfaceGround=>_surfaceGround??=GD.Load<Shader>("res://shaders/vfx/fx_surface_ground.gdshader");
    private static Shader ParticleShader=>_particle??=GD.Load<Shader>("res://shaders/vfx/fx_particle.gdshader");
    private static Shader? _fire,_tongue,_spirit;
    private static Shader FireShader=>_fire??=GD.Load<Shader>("res://shaders/vfx/fx_fire.gdshader");
    private static Shader TongueShader=>_tongue??=GD.Load<Shader>("res://shaders/vfx/fx_tongue.gdshader");
    private static ShaderMaterial FireMaterial(Shader shader,VfxPalette pal,float energy,float soot=0)
    {
        var m=new ShaderMaterial{Shader=shader};
        m.SetShaderParameter("hot",pal.Hot);m.SetShaderParameter("mid",pal.Mid);m.SetShaderParameter("cool",pal.Cool);
        m.SetShaderParameter("energy",energy);m.SetShaderParameter("soot",soot);return m;
    }
    private static Shader Solid=>_solid??=GD.Load<Shader>("res://shaders/vfx/fx_solid.gdshader");
    private static readonly Dictionary<string,Mesh> Meshes=[];
    private static readonly Dictionary<float,CurveTexture> ScaleCurves=[];
    private static readonly Dictionary<(VfxPalette Palette,float Hot,bool Mix),GradientTexture1D> ParticleRamps=[];
    private static readonly Dictionary<(bool Aligned,float Size),Mesh> ParticleMeshes=[];

    // A burst's scale is relative to its starting size. Equal ratios use
    // the same immutable texture, including after a quality switch.
    private static CurveTexture ScaleCurve(float end)
    {
        lock(ScaleCurves)
        {
            if(ScaleCurves.TryGetValue(end,out var texture))return texture;
            var curve=new Curve();
            curve.AddPoint(new Vector2(0,1));
            curve.AddPoint(new Vector2(1,end));
            texture=new CurveTexture{Curve=curve};
            if(ScaleCurves.Count<128)ScaleCurves.Add(end,texture);
            return texture;
        }
    }

    public static ShaderMaterial Material(int mode,VfxPalette pal,float energy,int pattern=0,float width=.25f,float alpha=1,bool billboard=false,float seed=-1)
    {
        // Glow sprites (0), swing arcs (2), beams (3) and streaks (8) ignore depth so slopes never cut them
        // (a camera-facing sprite crossing the ground otherwise shows a hard seam); decals and shells keep it.
        // Fractures (4/2) and char (4/5) darken the floor, so they need premultiplied blending.
        var m=new ShaderMaterial{Shader=mode is 0 or 2 or 3 or 8?SurfaceTop:mode==4&&pattern is 2 or 5?SurfaceGround:Surface};
        m.SetShaderParameter("mode",mode);m.SetShaderParameter("pattern",pattern);
        m.SetShaderParameter("hot",pal.Hot);m.SetShaderParameter("mid",pal.Mid);m.SetShaderParameter("cool",pal.Cool);
        m.SetShaderParameter("energy",energy*Exposure*(VfxQuality.High?1:.8f));m.SetShaderParameter("width",width);m.SetShaderParameter("alpha",alpha);
        m.SetShaderParameter("billboard",billboard);m.SetShaderParameter("seed",seed>=0?seed:GD.Randf());
        return m;
    }
    public static ShaderMaterial SolidMaterial(int kind,Color baseColor,Color glow,float glowEnergy=0)
    {
        var m=new ShaderMaterial{Shader=Solid};m.SetShaderParameter("kind",kind);m.SetShaderParameter("base",baseColor);m.SetShaderParameter("glow",glow);
        m.SetShaderParameter("glow_energy",glowEnergy);m.SetShaderParameter("seed",GD.Randf()*10);return m;
    }
    /// <summary>See-through body of light for conjured weapons and shields.</summary>
    public static ShaderMaterial SpiritMaterial(Color body,Color glow,float energy)
    {
        var m=new ShaderMaterial{Shader=_spirit??=GD.Load<Shader>("res://shaders/vfx/fx_spirit.gdshader")};
        m.SetShaderParameter("base",body);m.SetShaderParameter("glow",glow);m.SetShaderParameter("glow_energy",energy);m.SetShaderParameter("seed",GD.Randf()*10);return m;
    }
    private static MeshInstance3D Mesh(Mesh mesh,Material material)=>new(){Mesh=mesh,MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,GIMode=GeometryInstance3D.GIModeEnum.Disabled};
    /// <summary>An unshadowed mesh instance for solid recipe bodies (hammers, shields, chains).</summary>
    public static MeshInstance3D Instance(Mesh mesh,Material material,Vector3 at,Vector3 scale){var node=Mesh(mesh,material);node.Position=at;node.Scale=scale;return node;}
    /// <summary>Shared primitive meshes (released with <see cref="ReleaseCaches"/>).</summary>
    /// <summary>Unit block with worn edges: the bevels catch rim light, so it never reads as a plain cube.</summary>
    public static Mesh Box=>Cached("box",()=>
    {
        using var surface=new SurfaceTool();surface.Begin(Godot.Mesh.PrimitiveType.Triangles);
        const float h=.5f,b=.41f;
        void Face(params Vector3[] p)
        {
            var normal=(p[2]-p[0]).Cross(p[1]-p[0]).Normalized();var centre=p[0]+p[1]+p[2];
            if(normal.Dot(centre)<0){System.Array.Reverse(p);normal=-normal;}
            for(int i=2;i<p.Length;i++)foreach(var at in new[]{p[0],p[i-1],p[i]}){surface.SetNormal(normal);surface.AddVertex(at);}
        }
        // Corner points pulled in on two axes, so each cube corner becomes three.
        static Vector3 On(int axis,float x,float y,float z)=>axis==0?new(x*h,y*b,z*b):axis==1?new(x*b,y*h,z*b):new(x*b,y*b,z*h);
        foreach(int s in new[]{-1,1})
        {
            Face(On(0,s,-1,-1),On(0,s,1,-1),On(0,s,1,1),On(0,s,-1,1));
            Face(On(1,-1,s,-1),On(1,1,s,-1),On(1,1,s,1),On(1,-1,s,1));
            Face(On(2,-1,-1,s),On(2,1,-1,s),On(2,1,1,s),On(2,-1,1,s));
            foreach(int t in new[]{-1,1})
            {
                Face(On(0,s,t,-1),On(0,s,t,1),On(1,s,t,1),On(1,s,t,-1));
                Face(On(0,s,-1,t),On(0,s,1,t),On(2,s,1,t),On(2,s,-1,t));
                Face(On(1,-1,s,t),On(1,1,s,t),On(2,1,s,t),On(2,-1,s,t));
                foreach(int u in new[]{-1,1})Face(On(0,s,t,u),On(1,s,t,u),On(2,s,t,u));
            }
        }
        return surface.Commit();
    });
    /// <summary>A splinter standing on its base: uneven rings under a point that leans off centre.</summary>
    private static Mesh Splinter(int sides,(float Height,float Radius)[] rings,Vector3 tip,float rough)
    {
        using var surface=new SurfaceTool();surface.Begin(Godot.Mesh.PrimitiveType.Triangles);
        float Rough(int ring,int side){float k=Mathf.Sin(ring*12.9f+side%sides*78.2f)*43.7f;return 1+rough*(2*(k-Mathf.Floor(k))-1);}
        Vector3 At(int ring,int side){float a=side*Mathf.Tau/sides+ring*.35f*rough;return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*rings[ring].Radius*Rough(ring,side)+Vector3.Up*(rings[ring].Height-.5f);}
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            var normal=(c-a).Cross(b-a).Normalized();var outward=a+b+c;outward.Y=0;
            if(normal.Dot(outward)<0){(b,c)=(c,b);normal=-normal;}
            foreach(var at in new[]{a,b,c}){surface.SetNormal(normal);surface.AddVertex(at);}
        }
        for(int side=0;side<sides;side++)
        {
            for(int ring=1;ring<rings.Length;ring++){Face(At(ring-1,side),At(ring-1,side+1),At(ring,side));Face(At(ring-1,side+1),At(ring,side+1),At(ring,side));}
            Face(At(rings.Length-1,side),At(rings.Length-1,side+1),tip);
        }
        return surface.Commit();
    }
    public static Mesh Rod=>Cached("rod",()=>new CylinderMesh{TopRadius=1,BottomRadius=1,Height=1,RadialSegments=10,Rings=1});
    public static Mesh Ball=>Cached("ball",()=>new SphereMesh{Radius=1,Height=2,RadialSegments=12,Rings=6});
    /// <summary>Weathered stone: many small faces with deep dents, so a big one still reads as rock.</summary>
    public static Mesh Boulder=>Cached("boulder",()=>Chunk(.66f,.4f));
    /// <summary>Rough-cut ice around a body: an uneven icosphere with flat faces. UV is barycentric and the
    /// vertex colour is one random value per face, so the shell shader can light facets and seams.</summary>
    private static Mesh IceShell=>Cached("ice-shell",()=>Chunk(.93f,.13f));
    /// <summary>Icosphere whose corners sit between <paramref name="near"/> and near+<paramref name="spread"/> from the centre.</summary>
    private static Mesh Chunk(float near,float spread)
    {
        using var surface=new SurfaceTool();surface.Begin(Godot.Mesh.PrimitiveType.Triangles);
        const float g=1.618034f;
        Vector3[] v=[new(-1,g,0),new(1,g,0),new(-1,-g,0),new(1,-g,0),new(0,-1,g),new(0,1,g),new(0,-1,-g),new(0,1,-g),new(g,0,-1),new(g,0,1),new(-g,0,-1),new(-g,0,1)];
        int[] f=[0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1];
        // The same direction always gets the same nudge, so neighbouring faces stay joined.
        Vector3 Cut(Vector3 p){p=p.Normalized();float k=Mathf.Sin(p.X*12.9f+p.Y*78.2f+p.Z*37.7f)*43.7f;return p*(near+spread*(k-Mathf.Floor(k)));}
        int face=0;
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            a=Cut(a);b=Cut(b);c=Cut(c);var normal=(c-a).Cross(b-a).Normalized();
            if(normal.Dot(a)<0){(b,c)=(c,b);normal=-normal;}
            float id=face++*.618034f;var tint=new Color(id-Mathf.Floor(id),0,0);
            foreach(var (at,uv) in new[]{(a,new Vector2(1,0)),(b,new Vector2(0,1)),(c,Vector2.Zero)}){surface.SetColor(tint);surface.SetNormal(normal);surface.SetUV(uv);surface.AddVertex(at);}
        }
        for(int i=0;i<f.Length;i+=3)
        {
            Vector3 a=v[f[i]],b=v[f[i+1]],c=v[f[i+2]],ab=a+b,bc=b+c,ca=c+a;
            Face(a,ab,ca);Face(b,bc,ab);Face(c,ca,bc);Face(ab,bc,ca);
        }
        return surface.Commit();
    }
    public static Mesh Cone=>Cached("cone",()=>new CylinderMesh{TopRadius=0,BottomRadius=1,Height=1,RadialSegments=8,Rings=1});
    public static Mesh Plate=>Cached("plate",()=>new CylinderMesh{TopRadius=1,BottomRadius=1,Height=1,RadialSegments=28,Rings=1});
    public static Mesh Flat=>Cached("disc",()=>new PlaneMesh{Size=new Vector2(2,2)});
    public static Mesh Link=>Cached("link",()=>new TorusMesh{InnerRadius=.7f,OuterRadius=1,Rings=14,RingSegments=6});
    /// <summary>Drops the shared shaders and meshes before engine teardown (see AlphaGame.RequestQuit).</summary>
    public static void ReleaseCaches()
    {
        lock(Meshes)Meshes.Clear();
        lock(ScaleCurves)ScaleCurves.Clear();
        lock(ParticleRamps)ParticleRamps.Clear();
        lock(ParticleMeshes)ParticleMeshes.Clear();
        _surface=_surfaceTop=_surfaceGround=_particle=_solid=_particleMix=_fire=_tongue=_spirit=null;
    }
    private static Mesh Cached(string key,Func<Mesh> make){lock(Meshes){if(!Meshes.TryGetValue(key,out var m))Meshes[key]=m=make();return m;}}

    /// <summary>Camera-facing soft glow of diameter <paramref name="size"/>.</summary>
    public static VfxNode.Part Glow(VfxNode n,VfxPalette pal,Vector3 at,float size,float delay,float duration,float energy=2.5f,Action<VfxNode.Part,float>? animate=null)
    {
        // Flash sprites stay a local accent: an uncapped radius-scaled glow fills the screen under bloom.
        var mat=Material(0,pal,energy,billboard:true);size=Math.Min(size,4.5f);
        var node=Mesh(Cached("quad",()=>new QuadMesh{Size=Vector2.One}),mat);node.Position=at;node.Scale=Vector3.One*size;
        return n.Add(node,delay,duration,mat,animate);
    }
    /// <summary>Flat disc in the ground plane (ring/decal modes). Diameter = 2*radius.</summary>
    public static VfxNode.Part Disc(VfxNode n,int mode,VfxPalette pal,float radius,float delay,float duration,float energy=2f,int pattern=0,float width=.25f,float height=.06f,float spin=0,Action<VfxNode.Part,float>? animate=null,World.WorldStreamer? world=null)
    {
        var mat=Material(mode,pal,energy,pattern,width);mat.SetShaderParameter("spin",spin);
        MeshInstance3D node;
        // A flat plane is cut off along a hard line wherever the terrain rises through it.
        bool flat=world is null;
        if(height<=.3f)world??=n.Ground;
        if(world is not null&&radius>=2.5f){var ground=new World.ConformingGround{World=world,Radius=radius,MaterialOverride=mat,Glide=n.Glides,FlatOnFloors=flat};node=ground;}
        else{node=Mesh(Cached("disc",()=>new PlaneMesh{Size=new Vector2(2,2)}),mat);node.Scale=new Vector3(radius,1,radius);}
        node.Position=new Vector3(0,height,0);
        return n.Add(node,delay,duration,mat,animate);
    }
    /// <summary>Expanding shockwave ring on the ground reaching <paramref name="radius"/>.</summary>
    public static VfxNode.Part Shockwave(VfxNode n,VfxPalette pal,float radius,float delay,float duration,float energy=2.2f,float width=.18f,float height=.1f)
        =>Disc(n,1,pal,radius,delay,duration,energy,width:width,height:height);

    /// <summary>Crescent slash sweeping across the forward arc. <paramref name="tilt"/> rolls it around the forward axis (radians).
    /// Mode 3 draws the whole band at once (soft edges, no sweep): rings, cone fronts and orbit trails. Circles break
    /// into wisps on the floor and drifting arcs in the air, so none of them shows as a closed hoop.</summary>
    public static VfxNode.Part Slash(VfxNode n,VfxPalette pal,float reach,float arcDegrees,float delay,float duration,float energy=3f,float thickness=.45f,float height=1.1f,float tilt=0,bool reverse=false,float yaw=0,int mode=2)
    {
        float sweep=Mathf.DegToRad(Math.Clamp(arcDegrees,20,360));
        string key=$"arc:{sweep:0.00}:{thickness:0.00}:{reverse}";
        var mesh=Cached(key,()=>ArcMesh(1-thickness,1,sweep,reverse));
        var mat=Material(mode,pal,energy,pattern:mode!=3?0:arcDegrees<270?5:arcDegrees<359?4:height<=.2f?2:3);
        var node=Mesh(mesh,mat);node.Scale=Vector3.One*reach;node.Position=new Vector3(0,height,0);
        node.Basis=new Basis(Vector3.Up,yaw)*new Basis(Vector3.Forward,tilt)*Basis.FromScale(Vector3.One*reach);
        return n.Add(node,delay,duration,mat);
    }
    /// <summary>Flat arc band centred on -Z: uv.x runs along the sweep, uv.y inner→outer.</summary>
    public static ArrayMesh ArcMesh(float inner,float outer,float sweep,bool reverse=false)
    {
        int segments=Math.Max(8,(int)(sweep/Mathf.Tau*64));
        var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
        for(int i=0;i<=segments;i++)
        {
            float f=i/(float)segments;float a=-sweep/2+sweep*(reverse?1-f:f);
            var dir=new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
            v.Add(dir*inner);uv.Add(new Vector2(f,0));v.Add(dir*outer);uv.Add(new Vector2(f,1));
            if(i<segments){int b=i*2;idx.AddRange([b,b+1,b+2,b+1,b+3,b+2]);}
        }
        return Build(v,uv,idx);
    }
    private static ArrayMesh Build(List<Vector3> v,List<Vector2> uv,List<int> idx,List<Vector3>? normals=null)
    {
        var mesh=new ArrayMesh();Fill(mesh,v,uv,idx,normals);return mesh;
    }
    private static void Fill(ArrayMesh mesh,List<Vector3> v,List<Vector2> uv,List<int> idx,List<Vector3>? normals=null)
    {
        var arrays=new Godot.Collections.Array();arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex]=v.ToArray();arrays[(int)Godot.Mesh.ArrayType.TexUV]=uv.ToArray();arrays[(int)Godot.Mesh.ArrayType.Index]=idx.ToArray();
        arrays[(int)Godot.Mesh.ArrayType.Normal]=(normals??v.Select(_=>Vector3.Up).ToList()).ToArray();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles,arrays);
    }
    /// <summary>Crossed ribbon along -Z of unit length (scaled to the beam length).</summary>
    public static ArrayMesh BeamMesh()
    {
        var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
        void Quad(Vector3 side){int b=v.Count;v.AddRange([-side,side,-side+Vector3.Forward,side+Vector3.Forward]);uv.AddRange([new(0,0),new(0,1),new(1,0),new(1,1)]);idx.AddRange([b,b+1,b+2,b+1,b+3,b+2]);}
        Quad(Vector3.Right*.5f);Quad(Vector3.Up*.5f);return Build(v,uv,idx);
    }
    /// <summary>Beam from the node origin along -Z, <paramref name="length"/> long and <paramref name="width"/> wide.</summary>
    public static VfxNode.Part Beam(VfxNode n,VfxPalette pal,float length,float width,float delay,float duration,float energy=3f,float height=1.2f,int mode=3)
    {
        var mat=Material(mode,pal,energy);
        var node=Mesh(Cached("beam",BeamMesh),mat);node.Position=new Vector3(0,height,0);node.Scale=new Vector3(width,width,length);
        return n.Add(node,delay,duration,mat);
    }
    /// <summary>Vertical column of light.</summary>
    public static VfxNode.Part Pillar(VfxNode n,VfxPalette pal,float radius,float height,float delay,float duration,float energy=2.5f)
    {
        var mat=Material(7,pal,energy);
        var node=Mesh(Cached("pillar",()=>new CylinderMesh{TopRadius=1,BottomRadius=1,Height=1,RadialSegments=24,Rings=1,CapTop=false,CapBottom=false}),mat);
        node.Scale=new Vector3(radius,height,radius);node.Position=new Vector3(0,height/2,0);
        return n.Add(node,delay,duration,mat);
    }
    /// <summary>Fresnel sphere (shield, orb body, explosion shell).</summary>
    public static VfxNode.Part Shell(VfxNode n,VfxPalette pal,Vector3 at,float radius,float delay,float duration,float energy=2f,Action<VfxNode.Part,float>? animate=null,bool ice=false)
    {
        var mat=Material(6,pal,energy,pattern:ice?1:0);
        var node=Mesh(ice?IceShell:Cached("sphere",()=>new SphereMesh{Radius=1,Height=2,RadialSegments=32,Rings=16}),mat);node.Position=at;node.Scale=Vector3.One*radius;
        return n.Add(node,delay,duration,mat,animate);
    }
    /// <summary>Standing flame, <paramref name="size"/> tall at full height.</summary>
    public static VfxNode.Part Flame(VfxNode n,VfxPalette pal,Vector3 at,float size,float delay,float duration,float energy=2.6f)
    {
        var mat=FireMaterial(TongueShader,pal,energy);mat.SetShaderParameter("seed",GD.Randf());
        var node=Mesh(Cached("quad",()=>new QuadMesh{Size=Vector2.One}),mat);node.Position=at+Vector3.Up*size*.58f;node.Scale=new Vector3(size*1.15f,size*1.4f,1);
        return n.Add(node,delay,duration,mat);
    }
    /// <summary>Forward speed streak (thrusts, dashes).</summary>
    public static VfxNode.Part Streak(VfxNode n,VfxPalette pal,float length,float width,float delay,float duration,float energy=3f,float height=1.1f)
        =>Beam(n,pal,length,width,delay,duration,energy,height,8);

    /// <summary>Continuous trail through where a moving effect has been over the last <paramref name="seconds"/>.</summary>
    public static VfxNode.Part Ribbon(VfxNode n,VfxPalette pal,Vector3 at,float width,float seconds,float energy=2.4f)
    {
        const int limit=20;
        var mat=Material(3,pal,energy,pattern:6);var mesh=new ArrayMesh();
        var node=Mesh(mesh,mat);node.TopLevel=true;
        var path=new List<(Vector3 At,float Born)>(limit+1);
        var v=new List<Vector3>(limit*2);var uv=new List<Vector2>(limit*2);var idx=new List<int>(limit*6);
        var part=n.Add(node,0,.4f,mat,(p,_)=>
        {
            var head=n.ToGlobal(at);
            if(path.Count==0||path[^1].At.DistanceSquaredTo(head)>.01f)path.Add((head,n.Age));
            while(path.Count>0&&(n.Age-path[0].Born>seconds||path.Count>limit))path.RemoveAt(0);
            mesh.ClearSurfaces();
            if(path.Count<2||node.GetViewport()?.GetCamera3D() is not {} camera)return;
            node.GlobalPosition=head;v.Clear();uv.Clear();idx.Clear();
            for(int i=path.Count-1;i>=0;i--)
            {
                var here=path[i].At;var along=path[Math.Min(path.Count-1,i+1)].At-path[Math.Max(0,i-1)].At;
                var side=along.Cross(camera.GlobalPosition-here);if(side.LengthSquared()<1e-6f)side=Vector3.Up;
                side=side.Normalized()*width*.5f;float age=Math.Clamp((n.Age-path[i].Born)/seconds,0,1);int b=v.Count;
                v.Add(here-head-side);v.Add(here-head+side);uv.Add(new Vector2(age,0));uv.Add(new Vector2(age,1));
                if(i>0)idx.AddRange([b,b+1,b+2,b+1,b+3,b+2]);
            }
            Fill(mesh,v,uv,idx);
        });
        part.Loop=true;return part;
    }
    /// <summary>Particle burst. Returns the part (the emitter starts when the part starts).</summary>
    public static VfxNode.Part Particles(VfxNode n,VfxPalette pal,Burst b,Vector3 at,float delay,float duration=-1)
    {
        // Style controls affect only decorative particles. Neither the
        // projectile speed nor the spell's impact time changes.
        if(n.ParticleLifetime!=1||n.ParticleSpeed!=1)
            b=b with{Lifetime=b.Lifetime*n.ParticleLifetime,
                VelocityMin=b.VelocityMin*n.ParticleSpeed,VelocityMax=b.VelocityMax*n.ParticleSpeed};
        int amount=Math.Max(1,(int)(b.Amount*VfxQuality.Particles*n.ParticleCount));
        var process=new ParticleProcessMaterial
        {
            Direction=b.Direction,Spread=b.Spread,InitialVelocityMin=b.VelocityMin,InitialVelocityMax=b.VelocityMax,
            Gravity=new Vector3(0,-b.Gravity,0),DampingMin=b.Damping,DampingMax=b.Damping*1.2f,
            // The angle reaches the sprite shaders as INSTANCE_CUSTOM.x: without it every puff is the same picture.
            AngleMin=0,AngleMax=360,
            ScaleMin=.7f,ScaleMax=1.3f,ParticleFlagAlignY=b.AlignVelocity,
            OrbitVelocityMin=b.Orbit,OrbitVelocityMax=b.Orbit*1.2f,RadialAccelMin=b.Radial,RadialAccelMax=b.Radial*1.2f,
        };
        if(b.Turbulence>0){process.TurbulenceEnabled=true;process.TurbulenceNoiseStrength=b.Turbulence;process.TurbulenceNoiseScale=1.6f;process.TurbulenceInfluenceMin=.06f;process.TurbulenceInfluenceMax=.16f;}
        if(b.Ring){process.EmissionShape=ParticleProcessMaterial.EmissionShapeEnum.Ring;process.EmissionRingRadius=b.EmitRadius;process.EmissionRingInnerRadius=b.RingInner;process.EmissionRingHeight=Math.Max(.01f,b.BoxHeight);process.EmissionRingAxis=Vector3.Up;}
        else if(b.BoxHeight>0){process.EmissionShape=ParticleProcessMaterial.EmissionShapeEnum.Box;process.EmissionBoxExtents=new Vector3(b.EmitRadius,b.BoxHeight,b.EmitRadius);}
        else if(b.EmitRadius>0){process.EmissionShape=ParticleProcessMaterial.EmissionShapeEnum.Sphere;process.EmissionSphereRadius=b.EmitRadius;}
        process.ScaleCurve=ScaleCurve(Math.Max(0,b.SizeEnd/Math.Max(.001f,b.Size)));
        process.ColorRamp=ParticleRamp(pal,Math.Clamp(b.Hot,.02f,.9f),b.Mix);
        bool fire=b.Shape==Burst.Fire;
        var mat=fire?FireMaterial(FireShader,pal,b.Energy,b.Soot):new ShaderMaterial{Shader=b.Mix?ParticleMix:ParticleShader};
        if(!fire){mat.SetShaderParameter("shape",b.Shape);mat.SetShaderParameter("energy",b.Mix?b.Energy:b.Energy*Exposure*(VfxQuality.High?1:.8f));if(!b.Mix)mat.SetShaderParameter("align_velocity",b.AlignVelocity);}
        var draw=ParticleMesh(b.AlignVelocity,b.Size);
        var gpu=new GpuParticles3D{Amount=amount,Lifetime=b.Lifetime,OneShot=b.OneShot,Explosiveness=b.Explosiveness,ProcessMaterial=process,DrawPass1=draw,MaterialOverride=mat,
            LocalCoords=b.Local,Emitting=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityAabb=new Aabb(-Vector3.One*20,Vector3.One*40),FixedFps=0,Interpolate=true};
        Node3D node=gpu;
        if(!VfxQuality.High){var cpu=new CpuParticles3D();cpu.ConvertFromParticles(gpu);cpu.Emitting=false;cpu.MaterialOverride=mat;cpu.LocalCoords=b.Local;gpu.Free();node=cpu;}
        // Smoke sorts far to near and draws behind the light it came from. Set this after the conversion:
        // it drops the offset, and the two emitters number their draw orders differently.
        if(b.Mix)
        {
            ((GeometryInstance3D)node).SortingOffset=-1;
            if(node is CpuParticles3D c)c.DrawOrder=CpuParticles3D.DrawOrderEnum.ViewDepth;else gpu.DrawOrder=GpuParticles3D.DrawOrderEnum.ViewDepth;
        }
        node.Position=at;
        float life=duration>0?duration:b.OneShot?b.Lifetime:1;
        var part=n.Add(node,delay,life,linger:b.Lifetime+.1f);
        part.OnStart=p=>{if(p.Node is GpuParticles3D gp){gp.Restart();gp.Emitting=true;}else if(p.Node is CpuParticles3D cp){cp.Restart();cp.Emitting=true;}};
        return part;
    }
    // All instances retain their own simulation, material and fade. Only
    // immutable inputs are shared. Bound both caches for custom spell looks.
    private static GradientTexture1D ParticleRamp(VfxPalette palette,float hot,bool mix)
    {
        lock(ParticleRamps)
        {
            if(ParticleRamps.TryGetValue((palette,hot,mix),out var ramp))return ramp;
            var gradient=new Gradient();
            if(mix)
            {
                // Blended bodies are authored as display colours, with the hot alpha as their opacity.
                // Convert where the renderer reads linear light, or brown dust turns pale; converting for
                // Compatibility too would turn it nearly black. Ease in from clear.
                static Color Read(Color c)=>VfxQuality.LinearColors?c.SrgbToLinear():c;
                float body=palette.Hot.A;
                gradient.SetColor(0,new Color(Read(palette.Hot),0));
                gradient.SetColor(1,new Color(Read(palette.Cool),0));
                gradient.AddPoint(Math.Min(.07f,hot*.5f),new Color(Read(palette.Hot),body));
                gradient.AddPoint(hot,new Color(Read(palette.Mid),body*.9f));
            }
            else
            {
                gradient.SetColor(0,new Color(palette.Hot,1));
                gradient.SetColor(1,new Color(palette.Cool,0));
                gradient.AddPoint(hot,new Color(palette.Mid,.9f));
            }
            ramp=new GradientTexture1D{Gradient=gradient,UseHdr=true};
            if(ParticleRamps.Count<128)ParticleRamps.Add((palette,hot,mix),ramp);
            return ramp;
        }
    }
    private static Mesh ParticleMesh(bool aligned,float size)
    {
        lock(ParticleMeshes)
        {
            if(ParticleMeshes.TryGetValue((aligned,size),out var mesh))return mesh;
            mesh=aligned?CrossMesh(size):new QuadMesh{Size=Vector2.One*size};
            if(ParticleMeshes.Count<128)ParticleMeshes.Add((aligned,size),mesh);
            return mesh;
        }
    }
    private static ArrayMesh CrossMesh(float size)
    {
        // Two perpendicular quads stretched along +Y (the velocity axis when aligned).
        var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
        void Quad(Vector3 side){int b=v.Count;float h=size*.5f;v.AddRange([-side*h*.25f+Vector3.Down*h,side*h*.25f+Vector3.Down*h,-side*h*.25f+Vector3.Up*h,side*h*.25f+Vector3.Up*h]);uv.AddRange([new(0,1),new(1,1),new(0,0),new(1,0)]);idx.AddRange([b,b+1,b+2,b+1,b+3,b+2]);}
        Quad(Vector3.Right);Quad(Vector3.Back);return Build(v,uv,idx);
    }

    /// <summary>Spikes erupting from the ground (ice/rock/holy blades): they rise, hold, then sink.
    /// <paramref name="outward"/> leans each spike away from the node origin (negative lean: inward), instead of at random.</summary>
    public static List<VfxNode.Part> Spikes(VfxNode n,int kind,Color baseColor,Color glow,float glowEnergy,IEnumerable<(Vector3 At,float Height,float Radius,float Lean)> spikes,float delay,float duration,float stagger=0,bool outward=false)
    {
        int i=0;var parts=new List<VfxNode.Part>();
        foreach(var s in spikes)
        {
            var mat=SolidMaterial(kind,baseColor,glow,glowEnergy);
            var mesh=Cached(kind==1?"ice-spike":"rock-spike",()=>kind==1
                ?Splinter(6,[(0,.8f),(.58f,1f)],new Vector3(.18f,.5f,-.1f),.14f)
                :Splinter(5,[(0,1.1f),(.34f,.82f),(.7f,.46f)],new Vector3(.2f,.5f,.12f),.34f));
            var node=Mesh(mesh,mat);node.Position=s.At;
            var flat=new Vector3(s.At.X,0,s.At.Z);
            var lean=outward&&flat.LengthSquared()>.0001f?new Basis(Vector3.Up.Cross(flat.Normalized()),s.Lean):new Basis(new Vector3(GD.Randf()-.5f,0,GD.Randf()-.5f).Normalized()+Vector3.Forward*.001f,s.Lean);
            float height=s.Height,radius=s.Radius;
            node.Basis=lean*Basis.FromScale(new Vector3(radius,height*.01f,radius));
            parts.Add(n.Add(node,delay+stagger*i++,duration,mat,(p,t)=>
            {
                float rise=t<.18f?Mathf.Ease(t/.18f,.25f):t>.78f?1-Mathf.Ease((t-.78f)/.22f,2f):1;
                var node3=p.Node;node3.Basis=lean*Basis.FromScale(new Vector3(radius,Math.Max(.01f,height*rise),radius));
                node3.Position=s.At+lean*Vector3.Up*height*rise*.5f-Vector3.Up*height*.12f;
            }));
        }
        return parts;
    }
    /// <summary>Jagged lightning ribbon from <paramref name="from"/> to <paramref name="to"/> (node-local), re-rolled every few frames.</summary>
    public static VfxNode.Part Lightning(VfxNode n,VfxPalette pal,Vector3 from,Vector3 to,float width,float delay,float duration,float energy=4f,int branches=2)
    {
        var mat=Material(3,pal,energy,pattern:1);mat.SetShaderParameter("fade_in",.02f);mat.SetShaderParameter("fade_out",.6f);
        var node=new MeshInstance3D{MaterialOverride=mat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        int lastRoll=0;
        void Roll()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var idx=new List<int>();
            Span<Vector3> spine=stackalloc Vector3[17];
            void Bolt(Vector3 a,Vector3 b,float w,int segments,Span<Vector3> path=default)
            {
                var axis=b-a;float len=axis.Length();if(len<.01f)return;var dir=axis/len;
                var side=dir.Cross(Vector3.Up);if(side.LengthSquared()<.01f)side=Vector3.Right;side=side.Normalized();var up=side.Cross(dir).Normalized();
                // Halve and displace: big bends carry smaller ones, down to a fine crackle.
                Span<Vector3> kink=stackalloc Vector3[17];kink[0]=a;kink[segments]=b;float reach=len*.26f;
                for(int step=segments;step>1;step/=2,reach*=.55f)
                    for(int i=step/2;i<segments;i+=step)
                        kink[i]=(kink[i-step/2]+kink[i+step/2])*.5f+(side*(GD.Randf()-.5f)+up*(GD.Randf()-.5f))*reach;
                if(!path.IsEmpty)kink[..(segments+1)].CopyTo(path);
                Vector3 prev=a;float thick=w;
                for(int i=1;i<=segments;i++)
                {
                    float f=i/(float)segments;var p=kink[i];w=thick*(1-.4f*f);
                    foreach(var s in new[]{side,up}){int b0=v.Count;v.AddRange([prev-s*w,prev+s*w,p-s*w,p+s*w]);uv.AddRange([new((i-1f)/segments,0),new((i-1f)/segments,1),new(f,0),new(f,1)]);idx.AddRange([b0,b0+1,b0+2,b0+1,b0+3,b0+2]);}
                    prev=p;
                }
            }
            // Anchor every offshoot to the actual kink in the main ribbon.
            Bolt(from,to,width*1.65f,16,spine);
            for(int b=0;b<branches;b++)
            {
                var start=spine[GD.RandRange(3,11)];
                var end=start+((to-from)*.35f).Rotated(Vector3.Up,(GD.Randf()-.5f)*2.2f)+Vector3.Up*(GD.Randf()-.3f);
                Bolt(start,end,width*.7f,8);
            }
            if(v.Count>0)node.Mesh=Build(v,uv,idx);
        }
        Roll();
        return n.Add(node,delay,duration,mat,(p,t)=>
        {
            int frame=(int)(t*duration*20);
            if(frame!=lastRoll){lastRoll=frame;Roll();}
        });
    }
}
