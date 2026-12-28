using Godot;
namespace Arpg.Client.Vfx;

/// <summary>
/// A timed spell effect: a set of parts, each with a delay and duration. The node drives each part's
/// shader <c>progress</c> (0..1) and optional animator, starts particle bursts on time, and frees itself
/// when every part is finished. Engine.TimeScale (hit-stop) freezes it consistently with combat.
/// </summary>
public partial class VfxNode:Node3D
{
    public sealed class Part
    {
        public Node3D Node=null!;
        public float Delay,Duration,Linger;
        public ShaderMaterial? Material;
        public Action<Part,float>? Animate;
        public Action<Part>? OnStart;
        public bool Started,Finished,Loop;
        public Vector3 BaseScale=Vector3.One;
    }
    /// <summary>Whoever effects belong to. It sets the pace at which all of them run and can end them together. Changed from the ARPG's copy: a super move has a clock of its own, and it can be broken off.</summary>
    public class Source{public float Pace=1;public bool Over;}
    /// <summary>Whatever is made now belongs to this one.</summary>
    public static Source? Making;
    public Source? From=Making;private float _paced=1;
    private readonly List<Part> _parts=[];
    private float _age,_end;
    public float Age=>_age;
    internal float ParticleCount=1,ParticleLifetime=1,ParticleSpeed=1;
    /// <summary>The effect may travel (auras, drifting fields), so its floor discs glide over the terrain.</summary>
    internal bool Glides;
    private World.WorldStreamer? _ground;
    /// <summary>Terrain that floor-level discs follow. Nested impact nodes use their parent's.</summary>
    internal World.WorldStreamer? Ground{get=>_ground??(GetParentOrNull<VfxNode>()?.Ground);set=>_ground=value;}
    /// <summary>Age at which every scheduled part (with its linger) has finished.</summary>
    public float End=>_end;
    /// <summary>Keep alive (looping fields/projectiles) until <see cref="Release"/>.</summary>
    public bool Persistent;
    /// <summary>Age at which a non-persistent effect releases its looping parts (field recipes used as one-shots).</summary>
    public float AutoRelease=1;
    private bool _released;
    public Action<VfxNode,float>? Update;
    public int PartCount=>_parts.Count;

    public Part Add(Node3D node,float delay,float duration,ShaderMaterial? material=null,Action<Part,float>? animate=null,float linger=0)
    {
        AddChild(node);
        delay+=_age; // changed from the ARPG's copy: a part added later starts when it is added
        var part=new Part{Node=node,Delay=delay,Duration=Math.Max(.01f,duration),Material=material,Animate=animate,Linger=linger,BaseScale=node.Scale};
        node.Visible=false;_parts.Add(part);_end=Math.Max(_end,delay+part.Duration+linger);
        return part;
    }
    /// <summary>Ends a persistent effect: running parts finish their remaining fade over <paramref name="fade"/> seconds.</summary>
    public void Release(float fade=.35f)
    {
        if(_released)return;_released=true;Persistent=false;
        foreach(var p in _parts.ToArray()){if(p.Node is GpuParticles3D g)g.Emitting=false;if(p.Node is CpuParticles3D c)c.Emitting=false;}
        _releaseAge=_age;_releaseFade=fade;_end=_age+fade+1.2f;
    }
    private float _releaseAge=-1,_releaseFade;
    /// <summary>Seconds since <see cref="Release"/>, or -1 while not released.</summary>
    public float SinceRelease=>_releaseAge<0?-1:_age-_releaseAge;
    public override void _Process(double delta)
    {
        if(From is null){Step((float)delta);return;}
        if(From.Over){QueueFree();return;}
        if(Math.Abs(From.Pace-_paced)>.01f){_paced=From.Pace;foreach(var p in _parts)Speed(p);}
        var was=Making;Making=From;try{Step((float)delta*From.Pace);}finally{Making=was;}
    }
    private void Speed(Part p){if(p.Node is GpuParticles3D g)g.SpeedScale=_paced;else if(p.Node is CpuParticles3D c)c.SpeedScale=_paced;}
    private void Step(float dt)
    {
        _age+=dt;
        Update?.Invoke(this,dt);
        if(!Persistent&&_releaseAge<0&&_age>=AutoRelease&&_parts.Any(p=>p.Loop))Release();
        foreach(var p in _parts.ToArray())
        {
            if(p.Finished)continue;
            float t=(_age-p.Delay)/p.Duration;
            if(t<0)continue;
            if(!p.Started){p.Started=true;p.Node.Visible=true;if(From is not null)Speed(p);p.OnStart?.Invoke(p);}
            if(p.Loop)
            {
                // Looping parts (fields, projectiles) hold their fully-visible mid-life until released, then fade out.
                float shown=_releaseAge<0?Math.Min(t,.5f):Math.Min(.5f,(_releaseAge-p.Delay)/p.Duration)+(_age-_releaseAge)/Math.Max(.05f,_releaseFade)*.5f;
                if(shown>=1){Finish(p);continue;}
                p.Material?.SetShaderParameter("progress",shown);p.Animate?.Invoke(p,shown);continue;
            }
            if(t>1){if(_age>p.Delay+p.Duration+p.Linger)Finish(p);else{p.Material?.SetShaderParameter("progress",1f);}continue;}
            p.Material?.SetShaderParameter("progress",t);
            p.Animate?.Invoke(p,t);
        }
        if(!Persistent&&_age>_end+.05f&&(_releaseAge>=0||!_parts.Any(p=>p.Loop)))QueueFree();
    }
    private static void Finish(Part p)
    {
        p.Finished=true;
        if(p.Node is GpuParticles3D||p.Node is CpuParticles3D)return; // particles fade by lifetime; freed with the node
        p.Node.Visible=false;
    }
}
