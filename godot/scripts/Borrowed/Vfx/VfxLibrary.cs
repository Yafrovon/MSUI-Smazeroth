using Godot;
namespace Arpg.Client.Vfx;

/// <summary>Everything a recipe needs. Position is on the ground; Forward is flat and normalised.</summary>
public sealed class VfxContext
{
    public Node Parent=null!;
    public Vector3 Position;
    public Vector3 Forward=Vector3.Forward;
    /// <summary>Radius (bursts/fields), reach (melee) or length (beams).</summary>
    public float Size=3;
    public float Arc=120;
    public float Duration=1;
    public VfxPalette Palette=VfxPalette.For("Physical");
    public string Element="Physical";
    /// <summary>Overall size multiplier (look scale × mastery).</summary>
    public float Scale=1;
    /// <summary>Brightness multiplier (mastery, player look intensity).</summary>
    public float Energy=1;
    /// <summary>Mastery rank 0..3: higher ranks add secondary layers (PROG-01: no full intensity early).</summary>
    public int Rank;
    public World.WorldStreamer? World;
    /// <summary>Optional WoW source spell layer factory: (spell id, phase) → node.</summary>
    public Func<int,string,Node3D?>? Source;
    public float Shake;
    public Node3D? Follow;
    public bool Persistent;
    // Workshop stages have their own camera and lighting. A delayed recipe
    // must never write into the outdoor light pool after the panel closes.
    internal bool Preview;
    internal float ParticleCount=1,ParticleLifetime=1,ParticleSpeed=1;
    /// <summary>The same context in another element's palette (a "recipe@Element" layer).</summary>
    public VfxContext Recolor(string element){var c=(VfxContext)MemberwiseClone();c.Element=element;c.Palette=VfxPalette.For(element);return c;}
}

/// <summary>
/// Named spell effect recipes. Skill looks (SQLite SkillLook) reference these names, '+'-joined to layer
/// several, "recipe@Element" to draw one layer in another element's palette (a fire accent on a holy cast), and
/// "src:&lt;spell&gt;:&lt;phase&gt;" to layer an original WoW spell kit. Recipes follow the
/// anticipation → core → secondary → residue structure with element palettes, lights and camera trauma.
/// See docs/CLASS-PIPELINE.md for the catalogue.
/// </summary>
public static class VfxLibrary
{
    private delegate void Recipe(VfxNode n,VfxContext c);
    private static readonly Dictionary<string,Recipe> Recipes=new()
    {
        // physical / warrior
        ["fault-line"]=FaultLine,["volley-aim"]=VolleyAim,
        ["arrow-rain"]=ArrowRain,["stonefall"]=Stonefall,
        ["iron-bash"]=IronBash,["dawn-strike"]=DawnStrike,["slash"]=Slash,["slash-heavy"]=SlashHeavy,["slash-wide"]=SlashWide,["thrust"]=Thrust,["slam"]=Slam,["slam-small"]=SlamSmall,["whirlwind"]=Whirlwind,
        ["warcry"]=Warcry,["dust"]=Dust,["blood"]=Blood,["spark"]=Spark,["fissure"]=Fissure,["axe"]=Axe,["charge"]=Charge,["leap-land"]=Slam,["rend"]=Rend,
        ["shockwave"]=ShockwaveCone,["ancient-hammer"]=AncientHammer,["earthquake"]=Earthquake,["avalanche"]=Avalanche,["tornado"]=Tornado,["spear"]=Spear,["spectral"]=Spectral,
        // fire
        ["fireball"]=Fireball,["fire-burst"]=FireBurst,["fire-burst-small"]=FireBurstSmall,["flame-cone"]=FlameCone,["meteor"]=Meteor,["fire-field"]=FireField,["fire-wave"]=FireWave,["firebolt"]=Firebolt,
        // frost
        ["frostbolt"]=Frostbolt,["frost-burst"]=FrostBurst,["frost-burst-small"]=FrostBurstSmall,["frost-nova"]=FrostNova,["blizzard"]=Blizzard,["frost-cone"]=FrostCone,["ice-shards"]=IceShards,["shatter"]=Shatter,["frozen-orb"]=FrozenOrb,
        // arcane
        ["star-descent"]=StarDescent,["star-impact"]=StarImpact,
        ["arcane-bolt"]=ArcaneBolt,["arcane-burst"]=ArcaneBurst,["arcane-orb"]=ArcaneOrb,["disintegrate"]=Disintegrate,["blink"]=Blink,["arcane-field"]=ArcaneField,["arcane-nova"]=ArcaneNova,["black-hole"]=BlackHole,["missiles"]=Missiles,
        // lightning
        ["spark-bolt"]=SparkBolt,["chain"]=Chain,["storm-burst"]=StormBurst,["storm-field"]=StormField,["lightning-beam"]=LightningBeam,["static"]=StaticBurst,["arc-cone"]=ArcCone,["ball-lightning"]=BallLightning,
        // holy
        ["holy-bolt"]=HolyBolt,["holy-burst"]=HolyBurst,["hammer"]=Hammer,["blessed-hammer"]=BlessedHammer,["consecration"]=Consecration,["judgment"]=Judgment,["heavens-fury"]=HeavensFury,
        ["shrine"]=Shrine,["shield-bash"]=ShieldBash,["blessed-shield"]=BlessedShield,["holy-aura"]=HolyAura,["heal"]=Heal,["divine-shield"]=DivineShield,["holy-slash"]=HolySlash,["falling-sword"]=FallingSword,["holy-nova"]=HolyNova,["banner"]=Banner,
        ["smite"]=Smite,["holy-cone"]=HolyCone,["steed"]=Steed,
        // modifier accents: a second read layered on a base look so a rune's mechanic shows (pull, stun, vulnerability, haste ...)
        ["vortex"]=Vortex,["seal"]=Seal,["hex"]=Hex,["weaken"]=Weaken,["haste"]=Haste,["fortify"]=Fortify,["surge"]=Surge,["fanatic"]=Fanatic,
        ["timewarp"]=TimeWarp,["thorns"]=Thorns,["crystal"]=Crystal,["halo"]=Halo,["daze"]=Daze,["fork"]=Fork,["mend"]=Mend,
        // generic
        ["status-burn"]=StatusBurn,["status-frozen"]=StatusFrozen,["status-bleed"]=StatusBleed,["status-mark"]=StatusMark,
        ["gather"]=Gather,["burst"]=Burst,["telegraph"]=Telegraph,["buff"]=Buff,["summon"]=Summon,["consume"]=Consume,["impact"]=Impact,["shield"]=ShieldShell,["nova"]=GenericNova,["field"]=GenericField,["orb"]=GenericOrb,["beam"]=GenericBeam,
    };
    public static IReadOnlyCollection<string> Names=>Recipes.Keys;
    public static bool Exists(string token)=>token.StartsWith("src:",StringComparison.Ordinal)||Recipes.ContainsKey(token.Split('@')[0]);

    /// <summary>Builds the recipes in <paramref name="recipes"/> ('+'-joined) as one effect node. Unknown names fall back to "burst".</summary>
    public static VfxNode? Play(string recipes,VfxContext c)
    {
        if(string.IsNullOrWhiteSpace(recipes)||recipes=="none")return null;
        var node=new VfxNode{Name="Vfx_"+recipes.Replace('+','_').Replace(':','_'),Persistent=c.Persistent,
            ParticleCount=c.ParticleCount,ParticleLifetime=c.ParticleLifetime,ParticleSpeed=c.ParticleSpeed,AutoRelease=Math.Max(.8f,c.Duration),Ground=c.World,Glides=c.Persistent||c.Follow is not null};
        node.SetMeta("recipe",recipes);
        c.Parent.AddChild(node);
        node.GlobalPosition=c.Position;
        var f=c.Forward;f.Y=0;if(f.LengthSquared()<.0001f)f=Vector3.Forward;f=f.Normalized();c.Forward=f;
        node.Basis=new Basis(Vector3.Up,Mathf.Atan2(-f.X,-f.Z));
        foreach(string raw in recipes.Split('+',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            if(raw.StartsWith("src:",StringComparison.Ordinal))
            {
                var parts=raw.Split(':');
                if(parts.Length>=2&&int.TryParse(parts[1],out int spell)&&c.Source?.Invoke(spell,parts.Length>2?parts[2]:"impact") is {} source)
                    node.Add(source,0,Math.Max(.6f,c.Duration),linger:1.5f);
                continue;
            }
            int at=raw.IndexOf('@');
            if(at>0)(Recipes.GetValueOrDefault(raw[..at])??Burst)(node,c.Recolor(raw[(at+1)..]));
            else (Recipes.GetValueOrDefault(raw)??Burst)(node,c);
        }
        if(c.Shake>0)Shake(c,c.Shake);
        if(c.Follow is {} follow)node.Update+=(v,_)=>{if(GodotObject.IsInstanceValid(follow))v.GlobalPosition=follow.GlobalPosition;};
        if(node.PartCount==0){node.QueueFree();return null;}
        return node;
    }

    private const int FireShape=Vfx.Burst.Fire; // "Burst" alone is a recipe in this class
    private static float S(VfxContext c)=>c.Size*c.Scale;
    private static float E(VfxContext c,float e)=>e*c.Energy;
    /// <summary>Glow inside stone: plain earth has none, elemental rock shows it in its seams.</summary>
    private static float StoneGlow(VfxContext c,float e)=>c.Element is "Physical" or ""?0:E(c,e);
    private static bool Extra(VfxContext c,int rank)=>c.Rank>=rank&&VfxQuality.High||c.Rank>=rank+1;
    private static void Shake(VfxContext context,float amount)
    {
        if(!context.Preview)CameraFx.Add(amount);
    }
    private static void WorldLight(VfxContext context,Vector3 position,Color color,float intensity,float radius,float life,Node3D? follow=null)
    {
        if(!context.Preview)FxLights.Add(position,color,intensity,radius,life,follow);
    }
    private static void Light(VfxNode n,VfxContext c,float intensity,float radius,float life,float height=1.5f)=>WorldLight(c,n.GlobalPosition+Vector3.Up*height,c.Palette.Light,intensity*c.Energy,radius*c.Scale,life,c.Follow);
    private static Vector3 Fwd=>Vector3.Forward;
    /// <summary>Large areas keep their outline but not their glare: energy falls off past a 5-yard radius.</summary>
    private static float Big(float radius)=>Math.Clamp(5f/Math.Max(.1f,radius),.5f,1f);
    /// <summary>Holds a part at full presence while the effect is persistent (auras, fields); one-shot otherwise.</summary>
    private static VfxNode.Part Hold(VfxNode.Part p,VfxContext c){if(c.Persistent)p.Loop=true;return p;}
    private static float Life(VfxContext c,float oneShot)=>c.Persistent?1:oneShot;
    /// <summary>Metal for solid weapon bodies: gilded for holy, steel otherwise; the rim takes the element.</summary>
    private static Color Metal(VfxContext c)=>c.Element switch{"Holy"=>new(.84f,.62f,.26f),"Fire"=>new(.42f,.3f,.24f),"Frost"=>new(.62f,.72f,.82f),_=>new(.56f,.57f,.62f)};

    // ───────────────────────────── physical ─────────────────────────────
    private static void Slash(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(1.6f,S(c));float tilt=(GD.Randf()-.5f)*.5f;
        VfxBuild.Slash(n,c.Palette,reach,c.Arc,0,.22f,E(c,3.2f),.5f,1.05f,tilt);
        VfxBuild.Slash(n,new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid),reach*.97f,c.Arc*.9f,.02f,.18f,E(c,2.4f),.12f,1.05f,tilt);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=14,Lifetime=.3f,Direction=Fwd,Spread=c.Arc/2,VelocityMin=5,VelocityMax=11,Size=.18f,Shape=1,AlignVelocity=true,Damping=6,Energy=3},new Vector3(0,1,-reach*.8f),.07f);
        Light(n,c,.8f,6,.18f);
    }
    // A single rotating frame owns the grip, guard and striking edge. No contacts
    // are emitted here, so a swing into open space never produces a hit flash.
    private static void IronBash(VfxNode n,VfxContext c)=>EchoSwing(n,c,Math.Max(2,S(c)),false);
    private static void DawnStrike(VfxNode n,VfxContext c)=>EchoSwing(n,c,Math.Max(1.6f,S(c)),true);
    private static void EchoSwing(VfxNode n,VfxContext c,float reach,bool holy)
    {
        float length=Math.Min(reach,4.5f);
        float arc=Mathf.DegToRad(Math.Min(c.Arc,150));
        float life=holy?.24f:.3f;
        var grip=new Node3D{Position=Vector3.Up*1.05f};
        VfxBuild.Slash(n,c.Palette,length,c.Arc,0,life,E(c,3.6f),.52f,1.05f,-.2f);
        VfxBuild.Slash(n,new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid),length*.96f,c.Arc,.02f,life*.84f,E(c,2.7f),.09f,1.05f,-.2f);
        Light(n,c,1.15f,6,life);
        var metal=VfxBuild.SpiritMaterial(holy?c.Palette.Mid*.7f:new Color(.42f,.33f,.24f),c.Palette.Mid,E(c,1.6f));
        var edge=VfxBuild.SpiritMaterial(c.Palette.Mid,c.Palette.Hot,E(c,1.9f));
        void Piece(Mesh mesh,Material mat,Vector3 pos,Vector3 size,float roll=0)
        {
            var piece=VfxBuild.Instance(mesh,mat,pos,size);
            piece.Rotation=new Vector3(0,0,roll);
            grip.AddChild(piece);
        }
        Piece(VfxBuild.Rod,metal,new(0,.38f,0),new(.025f,.76f,.025f));
        if(holy)
        {
            Piece(VfxBuild.Box,edge,new(0,.29f,0),new(.4f,.035f,.045f));
            Piece(VfxBuild.Cone,edge,new(0,.64f,0),new(.078f,.72f,.04f));
            Piece(VfxBuild.Link,metal,new(0,.29f,0),Vector3.One*.14f);
            Piece(VfxBuild.Ball,edge,new(0,.29f,0),Vector3.One*.06f);
        }
        else
        {
            // Taper the flanges back toward the shaft and keep the center dark.
            Piece(VfxBuild.Ball,metal,new(0,.76f,0),new(.16f,.16f,.115f));
            foreach(int sign in new[]{-1,1})
            {
                float turn=-sign*Mathf.Pi/2;
                Piece(VfxBuild.Cone,metal,new(sign*.2f,.76f,0),new(.13f,.3f,.11f),-turn);
                Piece(VfxBuild.Rod,edge,new(sign*.34f,.76f,0),new(.14f,.022f,.12f),turn);
                Piece(VfxBuild.Rod,metal,new(sign*.37f,.76f,0),new(.11f,.046f,.1f),turn);
            }
            Piece(VfxBuild.Box,edge,new(0,.76f,.115f),new(.08f,.08f,.02f),Mathf.Pi/4);
            Piece(VfxBuild.Cone,metal,new(0,.94f,0),new(.065f,.16f,.065f));
        }
        n.Add(grip,0,life,metal,(p,t)=>
        {
            float swing=Mathf.SmoothStep(0,1,t*1.45f);
            float yaw=(.5f-swing)*arc;
            float pitch=Mathf.Lerp(holy?-.95f:-.48f,-1.73f,swing);
            float scale=length*(.65f+.35f*Mathf.SmoothStep(0,.28f,t))*(1-.98f*Mathf.SmoothStep(.63f,1,t));
            p.Node.Basis=new Basis(Vector3.Up,yaw)*new Basis(Vector3.Right,pitch)*Basis.FromScale(Vector3.One*scale);
            edge.SetShaderParameter("progress",t);
        });
    }
    private static void SlashHeavy(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(2,S(c));float tilt=(GD.Randf()-.5f)*.35f;
        VfxBuild.Slash(n,c.Palette,reach,c.Arc,0,.3f,E(c,2.5f),.39f,.82f,tilt);
        VfxBuild.Slash(n,new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid),reach,c.Arc*.92f,.03f,.24f,E(c,2.2f),.09f,.82f,tilt);
        VfxBuild.Slash(n,c.Palette,reach*.95f,c.Arc,.05f,.35f,E(c,.85f),.48f,.15f,0);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=22,Lifetime=.45f,Direction=Fwd,Spread=c.Arc/2,VelocityMin=6,VelocityMax=14,Size=.22f,Shape=1,AlignVelocity=true,Damping=5,Gravity=8,Energy=3.2f},new Vector3(0,.9f,-reach*.75f),.08f);
        Dust(n,c,reach*.7f,.06f,10);
        Light(n,c,1.4f,8,.25f);
    }
    private static void SlashWide(VfxNode n,VfxContext c){var w=new VfxContext{Parent=c.Parent,Preview=c.Preview,ParticleCount=c.ParticleCount,ParticleLifetime=c.ParticleLifetime,ParticleSpeed=c.ParticleSpeed,Size=c.Size,Arc=Math.Max(c.Arc,200),Palette=c.Palette,Scale=c.Scale,Energy=c.Energy,Rank=c.Rank};SlashHeavy(n,w);}
    private static void Thrust(VfxNode n,VfxContext c)
    {
        float length=Math.Max(2.5f,S(c));
        VfxBuild.Streak(n,c.Palette,length,.9f,0,.2f,E(c,4f));
        VfxBuild.Glow(n,c.Palette,new Vector3(0,1.1f,-length),1.8f,.08f,.18f,E(c,3f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=12,Lifetime=.3f,Direction=Fwd,Spread=25,VelocityMin=6,VelocityMax=12,Size=.16f,Shape=1,AlignVelocity=true,Damping=5,Energy=3},new Vector3(0,1.1f,-length),.08f);
        Light(n,c,.7f,5,.15f);
    }
    private static void Slam(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));float big=Big(r);
        // Big stomps read through their outline (ring, cracks, dust), not a white first-frame flash:
        // the ring drops the white-hot core colour, and the flash, ring and spell light fall off with radius.
        var ringPal=big<1?new VfxPalette(c.Palette.Mid,c.Palette.Mid,c.Palette.Cool):c.Palette;
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.6f,Math.Min(r*1.2f,2.6f),0,.18f,E(c,1.6f*big));
        float ring=r>5?.11f:.2f,ringE=r>5?2.4f*big:2.6f;
        VfxBuild.Shockwave(n,ringPal,r,0,.38f,E(c,ringE),ring);
        // A short crown of lifting earth, then the dust settles into the cracks.
        VfxBuild.Spikes(n,0,new Color(.32f,.24f,.17f),c.Palette.Cool,E(c,.5f),
            Enumerable.Range(0,8).Select(i=>(Fwd.Rotated(Vector3.Up,i*Mathf.Tau/8)*r*.68f,.65f+.15f*(i%2),.36f,.9f)),.1f,.42f,outward:true);
        Cracks(n,c,c.Palette,r*.85f,0,1.6f,E(c,1.6f*Math.Max(.75f,big)));
        RockDebris(n,c,r*.35f,18,0);
        Dust(n,c,r*.7f,0,18);
        if(Extra(c,2))VfxBuild.Shockwave(n,new(c.Palette.Mid,c.Palette.Cool,c.Palette.Cool),r*1.5f,.08f,.6f,E(c,.8f*big),.06f);
        Light(n,c,2.2f*big,Math.Min(r*2.6f,12),.35f);
        Shake(c,.32f);
    }
    private static void SlamSmall(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.5f,S(c));
        VfxBuild.Shockwave(n,c.Palette,r,0,.35f,E(c,2.2f),.22f);
        Dust(n,c,r*.6f,0,8);RockDebris(n,c,r*.3f,7,0);
        Light(n,c,1.1f,r*2,.22f);Shake(c,.15f);
    }
    private static void Whirlwind(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        for(int i=0;i<3;i++)
        {
            int k=i;var p=VfxBuild.Slash(n,i==0?new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid):c.Palette,r*(1-i*.08f),220,0,.45f,E(c,i==0?2.4f:3f),i==0?.12f:.45f,.8f+i*.25f,(i-1)*.25f);
            p.Loop=true;var baseBasis=p.Node.Basis;
            p.Animate=(part,t)=>{part.Node.Basis=new Basis(Vector3.Up,-n.Age*(14+k*2.5f)+k*2.1f)*baseBasis;part.Material?.SetShaderParameter("progress",.45f);};
        }
        var dust=VfxBuild.Particles(n,VfxPalette.For("Physical"),new Burst{Amount=36,Lifetime=.7f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r*.8f,RingInner=r*.4f,Orbit=1.5f,VelocityMin=.5f,VelocityMax=1.5f,Direction=Vector3.Up,Spread=40,Size=.9f,SizeEnd=1.6f,Shape=2,Energy=.35f,Local=true},Vector3.Up*.3f,0,1);
        dust.Loop=true;
    }
    private static void Warcry(VfxNode n,VfxContext c)
    {
        float r=Math.Max(4,S(c));float big=Big(r);
        // Anticipation: the roar gathers at the caster for a few frames, then thin element-coloured rings roll out.
        var ringPal=new VfxPalette(c.Palette.Mid,c.Palette.Mid,c.Palette.Cool);
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.4f,2f,0,.32f,E(c,1.2f),(p,t)=>p.Node.Scale=Vector3.One*2f*Math.Min(1,.25f+t*3));
        VfxBuild.Shockwave(n,ringPal,r,.06f,.55f,E(c,1.8f*big),.09f,.15f);
        VfxBuild.Shockwave(n,ringPal,r*.7f,.15f,.5f,E(c,.9f*big),.08f,.12f);
        VfxBuild.Pillar(n,c.Palette,.9f,4,0,.6f,E(c,.8f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.8f,EmitRadius=1,Direction=Vector3.Up,Spread=35,VelocityMin=3,VelocityMax=7,Size=.2f,Shape=0,Damping=2,Energy=2.5f},Vector3.Up*.5f,.04f);
        Light(n,c,1.2f,Math.Min(10,r*1.2f),.5f);Shake(c,.18f);
    }
    /// <summary>Broken ground. Plain earth keeps almost no light in the splits; elements glow, then cool.
    /// A held field stays lit until it is released.</summary>
    private static VfxNode.Part Cracks(VfxNode n,VfxContext c,VfxPalette pal,float radius,float delay,float duration,float energy,bool world=true,bool held=false,float height=.06f)
    {
        var part=VfxBuild.Disc(n,4,pal,radius,delay,duration,energy,pattern:2,height:height,world:world?c.World:null);
        bool plain=c.Element is "Physical" or "";
        part.Material!.SetShaderParameter("ember",plain?.2f:held?4f:1f);
        // Keep splits a similar width on the floor whether the patch is one yard or ten.
        part.Material.SetShaderParameter("width",(plain?.4f:.25f)*Math.Clamp(5f/Math.Max(.1f,radius),.8f,2.2f));
        part.Loop=held;return part;
    }
    private static void Dust(VfxNode n,VfxContext c)=>Dust(n,c,Math.Max(1,S(c)),0,14);
    private static void Dust(VfxNode n,VfxContext c,float radius,float delay,int amount)
    {
        // Earthy and semi-transparent: light grey reads as snow against Elwynn grass.
        var dust=new VfxPalette(new Color(.52f,.44f,.33f,.55f),new Color(.45f,.38f,.28f),new Color(.36f,.3f,.22f));
        VfxBuild.Particles(n,dust,new Burst{Amount=Math.Max(3,amount*2/3),Lifetime=.9f,Ring=true,EmitRadius=radius,RingInner=radius*.3f,Direction=Vector3.Up,Spread=60,VelocityMin=1.2f,VelocityMax=3,Damping=3,Size=.8f,SizeEnd=1.7f,Shape=2,Mix=true,Energy=1f,Hot=.4f},Vector3.Up*.15f,delay);
    }
    private static void RockDebris(VfxNode n,VfxContext c,float radius,int amount,float delay)
    {
        var rock=new VfxPalette(new Color(1f,.85f,.6f),new Color(.6f,.45f,.3f),new Color(.25f,.2f,.15f));
        VfxBuild.Particles(n,rock,new Burst{Amount=amount,Lifetime=.8f,EmitRadius=radius,Direction=Vector3.Up,Spread=55,VelocityMin=5,VelocityMax=10,Gravity=26,Size=.24f,SizeEnd=.2f,Shape=3,Energy=.9f,Hot=.08f},Vector3.Up*.3f,delay);
    }
    private static void Blood(VfxNode n,VfxContext c)
    {
        VfxBuild.Particles(n,VfxPalette.For("Blood"),new Burst{Amount=16,Lifetime=.55f,EmitRadius=.3f,Direction=Vector3.Up+Fwd,Spread=60,VelocityMin=2,VelocityMax=6,Gravity=18,Size=.18f,SizeEnd=.1f,Shape=0,Energy=1.2f},Vector3.Up*1.1f,0);
    }
    private static void Spark(VfxNode n,VfxContext c)
    {
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.1f,1.1f,0,.1f,E(c,3f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=10,Lifetime=.25f,Direction=Vector3.Up,Spread=180,VelocityMin=4,VelocityMax=9,Size=.14f,Shape=1,AlignVelocity=true,Damping=8,Energy=3},Vector3.Up*1.1f,0);
    }
    private static void Impact(VfxNode n,VfxContext c)=>Spark(n,c);
    // The supporting ground shader owns the full hit area. Keep solid
    // fragments inside a narrow strip, even on a 30 yard attack.
    private static void FaultLine(VfxNode n,VfxContext c)
    {
        float length=c.Size;
        bool ice=c.Element=="Frost";
        int pieces=VfxQuality.High?12:7;
        var rock=ice?Ice:new Color(.24f,.18f,.15f);
        VfxBuild.Beam(n,c.Palette,length,.36f,0,.26f,E(c,1.55f),.16f);
        VfxBuild.Spikes(n,ice?1:0,rock,c.Palette.Mid,E(c,1.25f),Enumerable.Range(0,pieces).Select(i=>
            (new Vector3(GD.Randf()*.84f-.42f,0,-length*(i+.5f)/pieces),
            .7f+GD.Randf()*1.1f,.16f+.18f*GD.Randf(),.21f)),0,.53f,.012f);
        for(int i=0;i<4;i++)
            VfxBuild.Particles(n,c.Palette,new Burst{Amount=9,Lifetime=.46f,VelocityMin=2,VelocityMax=6,
                Gravity=10,Size=.115f,EmitRadius=.55f,Shape=1,AlignVelocity=true,Spread=34,
                Direction=Vector3.Up,Energy=2f},new Vector3(0,.17f,-length*(i+.5f)/4),i*.035f);
    }

    private static void VolleyAim(VfxNode n,VfxContext c)
    {
        var at=new Vector3(0,1,-.82f);
        VfxBuild.Beam(n,c.Palette,5,.125f,0,c.Duration,E(c,1.1f),.88f);
        VfxBuild.Glow(n,c.Palette,at,1.05f,0,c.Duration,E(c,1.8f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=12,Lifetime=.4f,EmitRadius=.72f,Radial=-2,
            VelocityMin=0,VelocityMax=.2f,Size=.085f,Shape=1,Energy=2f},at,0);
    }

    private static void Fissure(VfxNode n,VfxContext c)
    {
        // Travel visual for ground waves: the client spawns this repeatedly along the path.
        float r=Math.Max(.8f,S(c)*.5f);
        var rock=new Color(.33f,.29f,.25f);
        VfxBuild.Spikes(n,0,rock,c.Palette.Mid,StoneGlow(c,1.2f),Enumerable.Range(0,3).Select(i=>(new Vector3((GD.Randf()-.5f)*r*1.6f,0,(GD.Randf()-.5f)*r),.9f+GD.Randf()*.9f,.25f+GD.Randf()*.2f,.35f)),0,.7f,.03f);
        Cracks(n,c,c.Palette,r*1.3f,0,.74f,E(c,1.4f));
        VfxBuild.Slash(n,c.Palette,r,115,0,.22f,E(c,2.2f),.23f,.24f);
        Dust(n,c,r*.6f,0,4);
    }
    private static void ShockwaveCone(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(3,S(c));
        VfxBuild.Slash(n,c.Palette,reach,c.Arc,0,.32f,E(c,2.6f),.85f,.2f,0);
        for(int i=1;i<=4;i++){float d=reach*i/4.5f;Dust(n,c,.6f,.04f*i,4);VfxBuild.Spikes(n,0,new Color(.33f,.29f,.25f),c.Palette.Mid,StoneGlow(c,.8f),Enumerable.Range(0,2+i).Select(k=>(new Vector3(Mathf.Sin((k/(1f+i)-.5f)*Mathf.DegToRad(c.Arc))*d,0,-Mathf.Cos((k/(1f+i)-.5f)*Mathf.DegToRad(c.Arc))*d),.7f+GD.Randf()*.6f,.2f+GD.Randf()*.15f,.4f)),.04f*i,.6f);}
        Light(n,c,1.2f,reach*1.5f,.3f);Shake(c,.2f);
    }
    private static void Axe(VfxNode n,VfxContext c)
    {
        // Spinning thrown weapon: a tight looping crescent with a sparkle trail.
        var p=VfxBuild.Slash(n,c.Palette,1.4f*c.Scale,330,0,.4f,E(c,3f),.55f,1.2f,Mathf.Pi/2);p.Loop=true;var b=p.Node.Basis;
        p.Animate=(part,t)=>{part.Node.Basis=new Basis(Vector3.Right,n.Age*22)*b;part.Material?.SetShaderParameter("progress",.4f);};
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=10,Lifetime=.35f,Explosiveness=0,OneShot=false,EmitRadius=.3f,Spread=180,VelocityMin=.3f,VelocityMax=1.4f,Size=.1f,Shape=1,AlignVelocity=true,Energy=2.4f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        VfxBuild.Ribbon(n,c.Palette,Vector3.Up*1.2f,.7f*c.Scale,.18f,E(c,1.4f));
    }
    private static void Charge(VfxNode n,VfxContext c)
    {
        VfxBuild.Streak(n,c.Palette,Math.Max(3,S(c)),1.4f,0,.3f,E(c,2.2f),1f);
        Dust(n,c,1,0,10);
    }
    private static void Rend(VfxNode n,VfxContext c)
    {
        Slash(n,c);Blood(n,c);
        VfxBuild.Slash(n,VfxPalette.For("Blood"),Math.Max(1.6f,S(c))*.9f,c.Arc,.06f,.25f,E(c,1.8f),.3f,1f,.4f);
    }

    /// <summary>A giant spectral ancestral hammer: it appears raised behind the caster, swings down and lands head-first
    /// on the target, holds for a beat, then dissolves. A rim-lit solid body (banded head, haft, pommel) keeps a hammer
    /// silhouette at gameplay distance; element runes recolour it.</summary>
    private static void AncientHammer(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        var spirit=c.Element is "Physical" or ""?new VfxPalette(new Color(1f,.95f,.82f),new Color(.85f,.68f,.4f),new Color(.35f,.25f,.12f)):c.Palette;
        float haft=r*1.85f,head=r*.88f;const float strike=.24f,life=.85f;
        // Pivot on the ground toward the caster: the haft runs up from it and the head comes down on the target.
        var pivot=new Node3D{Position=new Vector3(0,head*.6f,haft)};
        // Body: dark spirit-metal veined with glowing runes; trim bands, collar and pommel carry a bright rim.
        var mat=VfxBuild.SpiritMaterial(spirit.Mid*.42f,spirit.Mid,E(c,1.5f));
        var trim=VfxBuild.SpiritMaterial(spirit.Mid*.7f,spirit.Hot,E(c,1.7f));
        pivot.AddChild(VfxBuild.Instance(VfxBuild.Rod,mat,new Vector3(0,haft*.5f,0),new Vector3(r*.085f,haft,r*.085f)));
        pivot.AddChild(VfxBuild.Instance(VfxBuild.Ball,trim,Vector3.Zero,Vector3.One*r*.16f));
        pivot.AddChild(VfxBuild.Instance(VfxBuild.Rod,trim,new Vector3(0,haft*.35f,0),new Vector3(r*.12f,r*.1f,r*.12f)));
        var headNode=VfxBuild.Instance(VfxBuild.Box,mat,new Vector3(0,haft,0),new Vector3(head*.62f,head*.62f,head*1.25f));pivot.AddChild(headNode);
        foreach(float z in new[]{-.5f,.5f})pivot.AddChild(VfxBuild.Instance(VfxBuild.Box,trim,new Vector3(0,haft,head*z),new Vector3(head*.7f,head*.7f,head*.14f)));
        // Wound back past vertical, accelerating down until the head meets the ground; a quick pop as it appears.
        n.Add(pivot,0,life,mat,(p,t)=>{float k=Math.Clamp(n.Age/strike,0,1);p.Node.Rotation=new Vector3(Mathf.Lerp(.55f,-Mathf.Pi/2,Mathf.Ease(k,2.6f)),0,0);p.Node.Scale=Vector3.One*(.75f+.25f*Math.Min(1,n.Age/.08f));});
        n.Add(new Node3D(),0,life,trim); // drives the trim's dissolve with the body
        var trail=VfxBuild.Particles(n,spirit,new Burst{Amount=30,Lifetime=.25f,Explosiveness=0,OneShot=false,EmitRadius=.35f,VelocityMin=0,VelocityMax=.3f,Size=head*.2f,SizeEnd=0,Shape=0,Energy=1.2f},Vector3.Zero,0,strike);
        trail.Node.Reparent(headNode,false);trail.Node.Scale=new Vector3(1/(head*.62f),1/(head*.62f),1/(head*1.25f)); // world-space motes left along the swing
        // Empty one-shots expire after 50 ms. Start the impact clock at
        // contact so the shockwave lives for its full duration.
        bool done=false;
        n.Update+=(node,_)=>
        {
            if(done||node.Age<strike)return;
            done=true;
            StopEmitting(trail.Node);
            var slam=new VfxNode();
            node.AddChild(slam);
            Slam(slam,c);
            VfxBuild.Shockwave(slam,spirit,r*1.3f,0,.4f,E(c,2.2f),.15f);
        };
        WorldLight(c,n.GlobalPosition+Vector3.Up*2,spirit.Light,.8f*c.Energy,r*3,life,n);
        n.Add(new Node3D(),strike,1.8f); // keep the node (and the slam child) alive past the swing
    }
    /// <summary>Persistent quake: glowing cracks, rumbling dust and rock spikes erupting at random.</summary>
    private static void Earthquake(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));
        var lava=c.Element=="Physical"?new VfxPalette(new Color(.95f,.85f,.65f),new Color(.6f,.45f,.28f),new Color(.25f,.18f,.1f)):new VfxPalette(new Color(1f,.85f,.55f),c.Palette.Mid,c.Palette.Cool);
        Cracks(n,c,lava,r,0,1,E(c,1.6f),held:true);
        var dust=VfxBuild.Particles(n,new VfxPalette(new Color(.52f,.44f,.33f,.5f),new Color(.45f,.38f,.28f),new Color(.36f,.3f,.22f)),new Burst{Amount=(int)(3*r),Lifetime=1.2f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.8f,Direction=Vector3.Up,Spread=40,VelocityMin=.8f,VelocityMax=2f,Size=1.4f,SizeEnd=2.6f,Shape=2,Mix=true,Energy=1},Vector3.Up*.2f,0,1);dust.Loop=true;
        float next=0;
        n.Update+=(node,dt)=>
        {
            if(!node.Persistent&&node.Age>c.Duration+.3f)return;
            next-=dt;if(next>0)return;next=.25f+GD.Randf()*.2f;
            var at=new Vector3((GD.Randf()-.5f)*r*1.5f,0,(GD.Randf()-.5f)*r*1.5f);
            var burst=new VfxNode();node.AddChild(burst);burst.Position=at;
            VfxBuild.Spikes(burst,0,new Color(.33f,.29f,.25f),lava.Mid,E(c,1f),Enumerable.Range(0,3).Select(i=>(new Vector3((GD.Randf()-.5f)*1.2f,0,(GD.Randf()-.5f)*1.2f),.8f+GD.Randf()*1f,.3f,.35f)),0,.8f,.04f);
            RockDebris(burst,c,.4f,5,0);
            if(GD.Randf()<.35f)Shake(c,.05f);
        };
        WorldLight(c,n.GlobalPosition+Vector3.Up,lava.Light,.6f*c.Energy,r*2,Math.Max(1,c.Duration),n);
    }
    // Reuse a small set of shafts for the whole field. Rotate the landing pattern
    // on each pass and keep the tips inside the actual damage radius.
    private static void ArrowRain(VfxNode n,VfxContext c)
    {
        int count=VfxQuality.High?14:8;
        var angle=new Basis(Vector3.Right,-1.18f);
        var direction=angle*Fwd;
        for(int i=0;i<count;i++)
        {
            int index=i;
            float length=(2.1f+.3f*(i%3))*c.Scale;
            var shaft=VfxBuild.Streak(n,c.Palette,length,.26f*c.Scale,0,1,E(c,2.4f));
            shaft.Loop=true;
            shaft.Node.Basis=angle*Basis.FromScale(shaft.BaseScale);
            var point=VfxBuild.Glow(n,c.Palette,Vector3.Zero,.6f*c.Scale,0,1,E(c,2.1f));
            point.Loop=true;
            n.Update+=(node,_)=>
            {
                float cycle=node.Age*2+index/(float)count;
                float t=cycle-MathF.Floor(cycle);
                float a=index*2.4f+MathF.Floor(cycle)*1.72f;
                var at=new Vector3(MathF.Cos(a),0,MathF.Sin(a))*(c.Size*MathF.Sqrt((index+.4f)/count));
                float drop=Math.Max(0,1-t/.72f);
                var tip=at+Vector3.Up*.12f-direction*(drop*(6+index%4));
                shaft.Node.Position=tip-direction*(length*.7f);
                point.Node.Position=tip;
                float fade=Math.Clamp((t-.74f)/.22f,0,1);
                if(node.SinceRelease>=0)fade=Math.Max(fade,Math.Min(1,node.SinceRelease*6));
                shaft.Material!.SetShaderParameter("alpha",1-fade);
                point.Material!.SetShaderParameter("alpha",(1-fade)*(drop>0?.5f:1));
            };
        }
    }

    private static void FallingRock(VfxNode n,Material material,Vector3 start,Vector3 end,float size,float delay,float fall)
    {
        var rock=VfxBuild.Instance(VfxBuild.Boulder,material,start,new Vector3(1,.74f,.87f)*size);
        float spin=GD.Randf()*Mathf.Tau;
        n.Add(rock,delay,fall-delay,null,(p,t)=>
        {
            p.Node.Position=start.Lerp(end+Vector3.Up*size*.5f,t*t);
            p.Node.Basis=Basis.FromEuler(new Vector3(spin+4*t,spin,2*t))*Basis.FromScale(p.BaseScale);
        });
    }
    // One stone per delayed entity. The combat event supplies the slam on arrival.
    private static void Stonefall(VfxNode n,VfxContext c)
    {
        float fall=Math.Max(.05f,c.Duration);
        Cracks(n,c,c.Palette,c.Size,0,fall,E(c,1.1f));
        // The landing patch darkens under the falling stone, so the area reads without an outline.
        var shadow=VfxBuild.SolidMaterial(2,new Color(.05f,.04f,.04f),c.Palette.Mid,0);
        n.Add(VfxBuild.Instance(VfxBuild.Flat,shadow,Vector3.Up*.05f,Vector3.One),0,fall,null,(p,t)=>
        {
            float reach=c.Size*(.45f+.5f*t);
            p.Node.Scale=new Vector3(reach,1,reach);
            shadow.SetShaderParameter("alpha",.18f+.5f*t);
        });
        var material=VfxBuild.SolidMaterial(0,new Color(.45f,.36f,.29f),c.Palette.Mid,StoneGlow(c,.6f));
        FallingRock(n,material,new Vector3(1,10,3),Vector3.Zero,Math.Min(.87f,S(c)*.18f),0,fall);
    }
    /// <summary>Delayed avalanche: boulders tumble out of the sky over the telegraph, then a crushing slam.</summary>
    private static void Avalanche(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));float fall=Math.Max(.3f,c.Duration);
        n.Basis=Basis.Identity;
        Warning(n,c,r,fall,true);
        var rockMat=VfxBuild.SolidMaterial(c.Element=="Frost"?1:0,c.Element=="Frost"?new Color(.6f,.8f,.95f):new Color(.42f,.34f,.28f),c.Palette.Mid,StoneGlow(c,.55f));
        for(int i=0;i<7;i++)
        {
            float a=i*2.4f;
            var off=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(c.Size*Mathf.Sqrt((i+.25f)/9));
            var start=off+new Vector3(r*.35f,12+GD.Randf()*4,-r*.7f);
            FallingRock(n,rockMat,start,off,Math.Min(1.35f,r*(.09f+GD.Randf()*.075f)),GD.Randf()*fall*.35f,fall);
        }
        var impact=new VfxContext{Parent=c.Parent,Preview=c.Preview,ParticleCount=c.ParticleCount,ParticleLifetime=c.ParticleLifetime,ParticleSpeed=c.ParticleSpeed,Size=r,Palette=c.Palette,Energy=c.Energy,Scale=c.Scale,Rank=Math.Max(2,c.Rank),World=c.World,Element=c.Element};
        bool done=false;
        n.Update+=(node,_)=>
        {
            if(done||node.Age<fall)return;done=true;var later=new VfxNode();node.AddChild(later);
            Slam(later,impact);RockDebris(later,impact,r*.5f,26,0);
            if(c.Element=="Frost")FrostNova(later,impact);
        };
        n.Add(new Node3D(),fall,2.5f);
    }
    /// <summary>A wandering dust devil (drifting field look).</summary>
    private static void Tornado(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));
        var dust=new VfxPalette(new Color(.5f,.43f,.33f),new Color(.42f,.36f,.27f),new Color(.3f,.26f,.2f));
        var column=VfxBuild.Particles(n,dust,new Burst{Amount=60,Lifetime=.9f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r*.6f,RingInner=r*.3f,Orbit=3.5f,Direction=Vector3.Up,Spread=5,VelocityMin=3,VelocityMax=5,Radial=-1,Size=.8f,SizeEnd=1.6f,Shape=2,Mix=true,Energy=1,Local=true},Vector3.Up*.1f,0,1);column.Loop=true;
        var streaks=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.6f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r*.7f,Orbit=4f,Direction=Vector3.Up,Spread=10,VelocityMin=2,VelocityMax=4,Size=.25f,Shape=1,AlignVelocity=true,Energy=1.6f,Local=true},Vector3.Up*.3f,0,1);streaks.Loop=true;
    }
    /// <summary>Thrown spear: a long bright streak with a speed trail.</summary>
    private static void Spear(VfxNode n,VfxContext c)
    {
        float s=c.Scale;
        var shaft=VfxBuild.Streak(n,c.Palette,3.6f*s,.55f*s,0,.4f,E(c,2.4f),1.2f);shaft.Loop=true;shaft.Node.Position=new Vector3(0,1.2f,1.8f*s);
        shaft.Animate=(p,t)=>p.Material?.SetShaderParameter("progress",.62f);
        var tip=VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-1.2f*s),.9f*s,0,.4f,E(c,2.6f));tip.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=8,Lifetime=.35f,Explosiveness=0,OneShot=false,EmitRadius=.12f,Spread=180,VelocityMin=.3f,VelocityMax=1.2f,Size=.09f,Shape=1,AlignVelocity=true,Energy=2.4f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        VfxBuild.Ribbon(n,c.Palette,Vector3.Up*1.2f,.34f*s,.15f,E(c,2f));
    }
    /// <summary>Spectral aura for summoned ancestors (attached to the summon).</summary>
    private static void Spectral(VfxNode n,VfxContext c)
    {
        var spirit=new VfxPalette(new Color(.85f,.95f,1f),new Color(.45f,.65f,1f),new Color(.1f,.2f,.55f));
        var glow=VfxBuild.Glow(n,spirit,Vector3.Up*1.2f,3.2f,0,1,1.1f);glow.Loop=true;
        var motes=VfxBuild.Particles(n,spirit,new Burst{Amount=14,Lifetime=1.1f,Explosiveness=0,OneShot=false,BoxHeight=.8f,EmitRadius=.5f,Direction=Vector3.Up,Spread=20,VelocityMin=.4f,VelocityMax=1.2f,Size=.12f,Shape=0,Energy=2.2f},Vector3.Up*1f,0,1);motes.Loop=true;
    }

    // ───────────────────────────── fire ─────────────────────────────
    // A continuous tapered wake fills the gaps between world-space particles.
    private static void MissileBody(VfxNode n,VfxContext c,float s,bool fire)
    {
        var center=Vector3.Up*1.2f;
        var wake=VfxBuild.Streak(n,c.Palette,4.6f*s,.64f*s,0,.2f,E(c,3.5f),1.2f);
        wake.Node.Position=center+Vector3.Back*4.05f*s;
        wake.Loop=true;
        wake.Animate=(part,t)=>part.Material!.SetShaderParameter("progress",.64f+Math.Max(0,t-.5f)*.72f);
        if(fire)return; // the burning head is particles. No solid core here: its rim light reads as an outlined egg.
        VfxBuild.Ribbon(n,c.Palette,center,s*.75f,.22f,E(c,2.4f));
        int orbits=Extra(c,2)?3:2;
        for(int i=0;i<orbits;i++)
        {
            float phase=i*Mathf.Pi/orbits,rate=(i%2==0?1:-1)*9;
            var band=VfxBuild.Slash(n,c.Palette,s*.87f,315,0,.16f,E(c,3.2f),.16f,1.2f);
            band.Loop=true;
            band.Animate=(part,t)=>
            {
                float spin=rate*n.Age;
                part.Node.Basis=new Basis(Vector3.Forward,phase+spin*.41f)*new Basis(Vector3.Up,spin)*Basis.FromScale(part.BaseScale);
                part.Material!.SetShaderParameter("progress",.5f+Math.Max(0,t-.5f));
            };
        }
    }
    /// <summary>Fire carried by a moving effect trails behind it instead of standing upright.</summary>
    private static void Blown(VfxNode n,VfxNode.Part fire)
    {
        var mat=(ShaderMaterial)((GeometryInstance3D)fire.Node).MaterialOverride;
        fire.Animate=(_,_)=>mat.SetShaderParameter("stream",n.GlobalBasis*Vector3.Back);
    }
    private static void Fireball(VfxNode n,VfxContext c)
    {
        float s=.9f*c.Scale*(1+c.Rank*.12f);
        MissileBody(n,c,s,true);
        var core=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,s*1.4f,0,.4f,E(c,2.2f));core.Loop=true;
        var head=VfxBuild.Particles(n,c.Palette,new Burst{Amount=12,Lifetime=.24f,Explosiveness=0,OneShot=false,Local=true,EmitRadius=s*.12f,Direction=Vector3.Back,Spread=30,VelocityMin=.5f,VelocityMax=2f,Size=s*1.15f,SizeEnd=s*.8f,Shape=FireShape,Energy=E(c,1.6f)},Vector3.Up*1.2f,0,1);head.Loop=true;Blown(n,head);
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=38,Lifetime=.5f,Explosiveness=0,OneShot=false,EmitRadius=s*.22f,VelocityMin=.1f,VelocityMax=.9f,Direction=Vector3.Up,Spread=60,Size=s*1.2f,SizeEnd=s*.8f,Shape=FireShape,Energy=E(c,1.45f),Soot=Soot(c,.4f)},Vector3.Up*1.2f,0,1);trail.Loop=true;Blown(n,trail);
        VfxBuild.Ribbon(n,c.Palette,Vector3.Up*1.2f,s*.8f,.2f,E(c,2f));
        var embers=VfxBuild.Particles(n,c.Palette,new Burst{Amount=20,Lifetime=.6f,Explosiveness=0,OneShot=false,EmitRadius=s*.25f,VelocityMin=.5f,VelocityMax=2,Direction=Vector3.Up,Spread=90,Gravity=-2,Turbulence=2f,Size=.09f,Shape=0,Energy=3},Vector3.Up*1.2f,0,1);embers.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.9f*c.Energy,6,1.2f,n);
    }
    /// <summary>Searing bolt: a stretched flame envelope, with a streak, flame tail and smoke wisps.</summary>
    private static void Firebolt(VfxNode n,VfxContext c)
    {
        float s=.62f*c.Scale*(1+c.Rank*.08f);var at=Vector3.Up*1.2f;
        var envelope=VfxBuild.Shell(n,c.Palette,at+Vector3.Back*.15f*s,1,0,.4f,E(c,1.8f));envelope.Loop=true;envelope.Node.Scale=new Vector3(.24f,.24f,.8f)*s;
        var streak=VfxBuild.Streak(n,c.Palette,2.4f*s,.5f*s,0,.4f,E(c,1.8f),1.2f);streak.Loop=true;streak.Node.Position=new Vector3(0,1.2f,1.5f*s);
        streak.Animate=(p,t)=>p.Material?.SetShaderParameter("progress",.62f);
        Hold(VfxBuild.Glow(n,c.Palette,at+Vector3.Forward*.3f*s,s*1.1f,0,.4f,E(c,1.6f)),c).Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=44,Lifetime=.32f,Explosiveness=0,OneShot=false,EmitRadius=s*.1f,VelocityMin=0,VelocityMax=.5f,Direction=Vector3.Up,Spread=50,Size=s*1.15f,SizeEnd=s*.7f,Shape=FireShape,Energy=E(c,c.Element=="Fire"?1.3f:.95f)},at,0,1);trail.Loop=true;Blown(n,trail);
        VfxBuild.Ribbon(n,c.Palette,at,s*.62f,.17f,E(c,2.2f));
        var smoke=VfxBuild.Particles(n,new VfxPalette(new Color(.2f,.16f,.14f),new Color(.14f,.12f,.11f),new Color(.08f,.08f,.08f)),new Burst{Amount=14,Lifetime=.5f,Explosiveness=0,OneShot=false,EmitRadius=s*.2f,Direction=Vector3.Up,Spread=40,VelocityMin=.2f,VelocityMax=.8f,Size=s*.6f,SizeEnd=s*1.2f,Shape=2,Mix=true,Energy=1,Hot=.3f},at,0,1);smoke.Loop=true;
        WorldLight(c,n.GlobalPosition+at,c.Palette.Light,.6f*c.Energy,5,1.2f,n);
    }
    private static void FireBurst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.6f,S(c));float body=Math.Min(r,3f);float big=Big(r);
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.32f,Math.Min(r*.85f,2.2f),0,.11f,E(c,1.25f*big));
        // Keep the centre open for the struck model when lightning and fire land together.
        // The blast rolls outward, slows, lifts and blackens. A few patches keep burning where it passed.
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(9+body*4),Lifetime=.62f,Explosiveness=.94f,Ring=true,EmitRadius=r*.55f,RingInner=r*.3f,Direction=Vector3.Up,Spread=95,VelocityMin=r*.7f,VelocityMax=r*1.7f,Damping=r*2.4f,Gravity=-1.8f,Size=body*.55f,SizeEnd=body*.85f,Shape=FireShape,Energy=E(c,1.1f*big),Soot=Soot(c,.6f)},Vector3.Up*.35f,0);
        Smoke(n,r*.4f,.24f,9);
        int patches=Math.Clamp((int)(r*1.1f),3,6);
        for(int i=0;i<patches;i++)
        {
            float a=GD.Randf()*Mathf.Tau;var at=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r*(.25f+GD.Randf()*.6f);float tall=body*(.3f+GD.Randf()*.3f);
            for(int k=0;k<2;k++)VfxBuild.Flame(n,c.Palette,at+new Vector3(GD.Randf()-.5f,0,GD.Randf()-.5f)*tall*.9f*k,tall*(1-.35f*k),.06f+GD.Randf()*.12f,.65f+GD.Randf()*.65f,E(c,1.6f));
        }
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=22,Lifetime=1.35f,Explosiveness=.8f,EmitRadius=r*.45f,Direction=Vector3.Up,Spread=55,VelocityMin=1,VelocityMax=3.6f,Damping=.8f,Gravity=-1,Turbulence=3f,Size=.085f,SizeEnd=.03f,Shape=0,Energy=3.4f,Hot=.35f},Vector3.Up*.5f,.05f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=32,Lifetime=.7f,EmitRadius=.4f,Direction=Vector3.Up,Spread=80,VelocityMin=5,VelocityMax=11,Gravity=9,Damping=1.5f,Size=.14f,Shape=1,AlignVelocity=true,Energy=3.2f},Vector3.Up*.8f,0);
        VfxBuild.Shockwave(n,c.Palette,r*1.2f,0,.35f,E(c,1.8f*big),r>5?.12f:.25f);
        Scorch(n,c,r*.9f,2.6f);
        Light(n,c,1.5f*big,Math.Min(r*3.2f,14),.35f);Shake(c,.2f);
    }
    private static void FireBurstSmall(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.53f,r*1.1f,0,.13f,E(c,1.6f));
        for(int i=0;i<3;i++)VfxBuild.Flame(n,c.Palette,new Vector3((GD.Randf()-.5f)*r,0,(GD.Randf()-.5f)*r),r*(.4f+GD.Randf()*.3f),.02f*i,.4f+GD.Randf()*.2f,E(c,1.6f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=8,Lifetime=.42f,EmitRadius=r*.2f,Direction=Vector3.Up,Spread=110,VelocityMin=r*.6f,VelocityMax=r*1.6f,Damping=r*3f,Size=r*.55f,SizeEnd=r*.75f,Shape=FireShape,Energy=E(c,1.35f),Soot=Soot(c,.35f)},Vector3.Up*.9f,0);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=14,Lifetime=.45f,EmitRadius=.2f,Spread=180,VelocityMin=3,VelocityMax=7,Gravity=6,Size=.12f,Shape=1,AlignVelocity=true,Energy=3},Vector3.Up*1.1f,0);
        Light(n,c,.75f,r*3,.22f);
    }
    /// <summary>Only real fire leaves smoke; frost, fel or storm versions of a fire look stay clean.</summary>
    private static float Soot(VfxContext c,float amount)=>c.Element=="Fire"?amount:0;
    private static void Scorch(VfxNode n,VfxContext c,float radius,float life)
    {
        radius=Math.Min(radius,3.2f);
        // Soft char with dying embers. A flat glowing disc here outlived the blast as a solid patch.
        VfxBuild.Disc(n,4,c.Palette,radius,0,life,E(c,1.1f),pattern:5,height:.04f);
    }
    private static void Smoke(VfxNode n,float radius,float delay,int amount)
    {
        var smoke=new VfxPalette(new Color(.35f,.32f,.3f),new Color(.22f,.2f,.19f),new Color(.1f,.1f,.1f));
        VfxBuild.Particles(n,new VfxPalette(new Color(.32f,.29f,.27f,.45f),new Color(.2f,.19f,.18f),new Color(.12f,.12f,.12f)),new Burst{Amount=amount,Lifetime=1.6f,EmitRadius=radius,Direction=Vector3.Up,Spread=30,VelocityMin=1,VelocityMax=2.6f,Damping=.7f,Size=1.6f,SizeEnd=3.4f,Shape=2,Mix=true,Energy=1f,Hot=.35f},Vector3.Up*.9f,delay);
    }
    private static void FlameCone(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(3,S(c));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=46,Lifetime=.5f,Explosiveness=.15f,Direction=Fwd,Spread=c.Arc/2,VelocityMin=reach*1.5f,VelocityMax=reach*2.3f,Damping=2,Size=1.1f,SizeEnd=2.3f,Shape=FireShape,Energy=E(c,1.6f),Soot=Soot(c,.45f)},Vector3.Up*1.1f,0,.3f);
        for(int i=0;i<5;i++){float a=Mathf.DegToRad(c.Arc)*(i/4f-.5f);float d=reach*(.45f+GD.Randf()*.45f);VfxBuild.Flame(n,c.Palette,new Vector3(Mathf.Sin(a)*d,0,-Mathf.Cos(a)*d),1.6f,.05f+i*.02f,.45f,E(c,2.2f));}
        Light(n,c,1.6f,reach*1.6f,.35f);
    }
    private static void FireWave(VfxNode n,VfxContext c)
    {
        float r=Math.Max(.8f,S(c)*.5f);
        for(int i=0;i<3;i++)VfxBuild.Flame(n,c.Palette,new Vector3((i-1)*r*.8f,0,(GD.Randf()-.5f)*.6f),r*1.6f,.02f*i,.55f,E(c,2.4f));
        Cracks(n,c,c.Palette,r*1.3f,0,1.2f,E(c,1.4f),world:false);
    }
    private static void Meteor(VfxNode n,VfxContext c)
    {
        // Falling rock over the telegraph delay, then the explosion and a burning crater.
        float r=Math.Max(2.5f,S(c));float fall=Math.Max(.35f,c.Duration);
        // Ground effect: fall in world space from the far side so the whole descent stays on screen.
        n.Basis=Basis.Identity;
        Warning(n,c,r,fall,false);
        var rockMat=VfxBuild.SolidMaterial(0,new Color(.25f,.2f,.17f),c.Palette.Mid,E(c,2.5f));
        var rock=new MeshInstance3D{Mesh=VfxBuild.Boulder,MaterialOverride=rockMat,Scale=Vector3.One*r*.32f};
        var start=new Vector3(r*.9f,15,-r*2.2f);
        n.Add(rock,0,fall,rockMat,(p,t)=>{p.Node.Position=start.Lerp(Vector3.Up*.5f,t*t);p.Node.RotateX(.15f);});
        var head=VfxBuild.Glow(n,c.Palette,start,r*1.2f,0,fall,E(c,2.4f),(p,t)=>p.Node.Position=start.Lerp(Vector3.Up*.5f,t*t));
        head.Material!.SetShaderParameter("fade_out",.02f);
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=60,Lifetime=.6f,Explosiveness=0,OneShot=false,EmitRadius=r*.18f,Direction=Vector3.Up,Spread=70,VelocityMin=.2f,VelocityMax=1.4f,Size=r*.62f,SizeEnd=r*.7f,Shape=FireShape,Energy=E(c,1.2f),Soot=.6f},start,0,fall);
        trail.Animate=(p,t)=>p.Node.Position=start.Lerp(Vector3.Up*.5f,t*t);
        var impact=new VfxContext{Parent=c.Parent,Preview=c.Preview,ParticleCount=c.ParticleCount,ParticleLifetime=c.ParticleLifetime,ParticleSpeed=c.ParticleSpeed,Size=r,Palette=c.Palette,Energy=c.Energy,Scale=c.Scale,Rank=Math.Max(2,c.Rank),World=c.World,Element=c.Element};
        bool exploded=false;
        n.Update+=(node,_)=>
        {
            if(exploded||node.Age<fall)return;exploded=true;
            var later=new VfxNode();node.AddChild(later);
            FireBurst(later,impact);RockDebris(later,impact,r*.35f,20,0);Dust(later,impact,r*.7f,0,16);
            VfxBuild.Shockwave(later,c.Palette,r*1.5f,.06f,.6f,E(c,1.4f),.12f);Cracks(later,c,c.Palette,r,0,3.2f,E(c,1.8f));Shake(c,.35f);
        };
        n.Add(new Node3D(),fall,2.5f);
    }
    private static void FireField(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        Cracks(n,c,c.Palette,r,0,1,E(c,1.6f),held:true);
        var glow=VfxBuild.Disc(n,0,c.Palette,r,0,1,E(c,.22f));glow.Loop=true;
        var flames=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(10*r),Lifetime=.85f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.68f,Direction=Vector3.Up,Spread=12,VelocityMin=.9f,VelocityMax=2.2f,Size=1.15f,SizeEnd=1.5f,Shape=FireShape,Energy=E(c,1.5f),Soot=Soot(c,.25f)},Vector3.Up*.2f,0,1);flames.Loop=true;
        var embers=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(8*r),Lifetime=1.2f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.8f,Direction=Vector3.Up,Spread=25,VelocityMin=1,VelocityMax=3,Turbulence=2.5f,Size=.08f,Shape=0,Energy=3},Vector3.Up*.3f,0,1);embers.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up,c.Palette.Light,.8f*c.Energy,r*2.2f,Math.Max(1,c.Duration),n);
    }

    // ───────────────────────────── frost ─────────────────────────────
    private static readonly Color Ice=new(.62f,.82f,.95f);
    private static void Frostbolt(VfxNode n,VfxContext c)
    {
        float s=.75f*c.Scale*(1+c.Rank*.1f);
        var core=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,s*1.4f,0,.4f,E(c,3f));core.Loop=true;
        var shard=n.Add(VfxBuild.Instance(VfxBuild.Boulder,VfxBuild.SolidMaterial(1,Ice,c.Palette.Mid,E(c,1.8f)),Vector3.Up*1.2f,new Vector3(.2f,.2f,.72f)*s),0,.4f);shard.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=18,Lifetime=.6f,Explosiveness=0,OneShot=false,EmitRadius=s*.22f,Spread=180,VelocityMin=.2f,VelocityMax=1f,Gravity=2.5f,Size=s*.17f,SizeEnd=s*.05f,Shape=3,Energy=2.2f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        VfxBuild.Ribbon(n,c.Palette,Vector3.Up*1.2f,s*.7f,.22f,E(c,2.4f));
        var mist=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.6f,Explosiveness=0,OneShot=false,EmitRadius=s*.2f,VelocityMin=0,VelocityMax=.3f,Size=s*1.1f,SizeEnd=s*1.6f,Shape=2,Energy=.5f},Vector3.Up*1.2f,0,1);mist.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.6f*c.Energy,5,1.2f,n);
    }
    private static void FrostBurst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.4f,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,r*1.8f,0,.18f,E(c,3f));
        VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,1.2f),Enumerable.Range(0,7).Select(i=>{float a=i/7f*Mathf.Tau;return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r*.35f,r*(.5f+GD.Randf()*.5f),.18f*r,.55f);}),0,1.1f,.01f);
        VfxBuild.Disc(n,4,c.Palette,r*.95f,0,2.2f,E(c,1.5f),pattern:1,world:c.World);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=26,Lifetime=.6f,EmitRadius=.3f,Spread=180,VelocityMin=3,VelocityMax=8,Gravity=10,Damping=1.5f,Size=.2f,Shape=3,Energy=2.6f},Vector3.Up*1f,0);
        VfxBuild.Shockwave(n,c.Palette,r*1.1f,0,.35f,E(c,1.8f),.22f);
        Light(n,c,1.8f,r*3,.35f);Shake(c,.12f);
    }
    private static void FrostBurstSmall(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.1f,r*1.5f,0,.14f,E(c,3f));
        VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,1f),Enumerable.Range(0,4).Select(i=>{float a=i/4f*Mathf.Tau+GD.Randf();return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r*.3f,r*(.35f+GD.Randf()*.3f),.12f*r,.6f);}),0,.7f,.01f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=14,Lifetime=.45f,EmitRadius=.2f,Spread=180,VelocityMin=3,VelocityMax=7,Gravity=10,Size=.16f,Shape=3,Energy=2.6f},Vector3.Up*1.1f,0);
        Light(n,c,1.1f,r*3,.22f);
    }
    private static void FrostNova(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));float big=Big(r);
        var ringPal=big<1?new VfxPalette(c.Palette.Mid,c.Palette.Mid,c.Palette.Cool):c.Palette;
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.8f,2.4f,0,.18f,E(c,1.8f*big));
        VfxBuild.Shockwave(n,ringPal,r,0,.5f,E(c,3f*big),r>5?.1f:.16f,.15f);
        VfxBuild.Disc(n,4,c.Palette,r,0,2.6f,E(c,1.6f),pattern:1,world:c.World);
        int count=VfxQuality.High?18:12;
        VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,1f),Enumerable.Range(0,count).Select(i=>{float a=i/(float)count*Mathf.Tau;bool point=i%(count/6)==0;float d=r*(point?.83f:.69f);return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*d,point?2.25f:1.05f,point?.37f:.23f,point?.68f:.48f);}),.09f,1.25f,.004f,outward:true);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=40,Lifetime=.9f,Ring=true,EmitRadius=r*.9f,RingInner=r*.4f,Direction=Vector3.Up,Spread=40,VelocityMin=1,VelocityMax=3,Size=1.2f,SizeEnd=2.4f,Shape=2,Energy=.45f},Vector3.Up*.2f,.05f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.8f,Ring=true,EmitRadius=r*.8f,Direction=Vector3.Up,Spread=60,VelocityMin=2,VelocityMax=5,Gravity=6,Size=.16f,Shape=5,Energy=2.5f},Vector3.Up*.3f,.05f);
        Light(n,c,2.2f*big,Math.Min(r*2.2f,12),.5f);Shake(c,.18f);
    }
    private static void FrostCone(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(3,S(c));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=60,Lifetime=.4f,Explosiveness=.4f,Direction=Fwd,Spread=c.Arc/2,VelocityMin=reach*2f,VelocityMax=reach*2.8f,Damping=3,Size=.9f,SizeEnd=2f,Shape=2,Energy=1f},Vector3.Up*1.1f,0,.2f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.45f,Direction=Fwd,Spread=c.Arc/2,VelocityMin=reach*1.8f,VelocityMax=reach*2.6f,Damping=2,Size=.18f,Shape=5,Energy=2.6f},Vector3.Up*1.1f,0);
        VfxBuild.Slash(n,c.Palette,reach,c.Arc,0,.35f,E(c,1.6f),.9f,.15f,0);
        float arc=Mathf.DegToRad(c.Arc);
        VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,.9f),Enumerable.Range(0,9).Select(i=>{float a=arc*(GD.Randf()-.5f);float d=reach*(.35f+GD.Randf()*.6f);return (new Vector3(Mathf.Sin(a)*d,0,-Mathf.Cos(a)*d),.6f+GD.Randf()*.7f,.2f,.7f);}),.05f,1.2f,.015f);
        Light(n,c,1.6f,reach*1.5f,.35f);
    }
    private static void IceShards(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.2f,S(c));
        // Keep repeated trap hits around the feet, below the frozen shell.
        float phase=GD.Randf()*Mathf.Tau;
        VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,.9f),Enumerable.Range(0,5).Select(i=>
        {
            float angle=phase+i*Mathf.Tau/5;
            var at=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(r*.56f);
            return (at,.42f+GD.Randf()*.5f,.14f,.45f);
        }),0,.85f,.02f,outward:true);
        VfxBuild.Disc(n,4,c.Palette,r,0,1.6f,E(c,1.2f),pattern:1);
    }
    private static void Blizzard(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));
        var decal=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,1.3f),pattern:1,world:c.World);decal.Loop=true;
        var cloud=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(10*r),Lifetime=1.6f,Explosiveness=0,OneShot=false,BoxHeight=.4f,EmitRadius=r*.8f,Direction=Vector3.Right,Spread=180,VelocityMin=.1f,VelocityMax=.35f,Size=2.6f,SizeEnd=3.4f,Shape=2,Energy=.17f,Local=true},Vector3.Up*4.5f,0,1);cloud.Loop=true;
        var shards=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(14*r),Lifetime=.55f,Explosiveness=0,OneShot=false,BoxHeight=.2f,EmitRadius=r*.85f,Direction=Vector3.Down+Vector3.Right*.25f,Spread=6,VelocityMin=9,VelocityMax=12,Size=.45f,Shape=1,AlignVelocity=true,Energy=2.6f},Vector3.Up*4.5f,0,1);shards.Loop=true;
        var mist=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(6*r),Lifetime=1.2f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.8f,Direction=Vector3.Up,Spread=30,VelocityMin=.3f,VelocityMax=.8f,Size=1.4f,SizeEnd=2.4f,Shape=2,Energy=.35f},Vector3.Up*.2f,0,1);mist.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*2,c.Palette.Light,.6f*c.Energy,r*2,Math.Max(1,c.Duration),n);
    }
    private static void Shatter(VfxNode n,VfxContext c)
    {
        var pal=VfxPalette.For("Frost");
        VfxBuild.Glow(n,pal,Vector3.Up*1f,2.6f,0,.15f,E(c,3.2f));
        VfxBuild.Particles(n,pal,new Burst{Amount=30,Lifetime=.8f,EmitRadius=.5f,Direction=Vector3.Up,Spread=90,VelocityMin=4,VelocityMax=9,Gravity=20,Size=.3f,SizeEnd=.15f,Shape=3,Energy=2.2f,Hot=.1f},Vector3.Up*1f,0);
        VfxBuild.Shockwave(n,pal,2.4f,0,.3f,E(c,2f),.25f);
        WorldLight(c,n.GlobalPosition+Vector3.Up,pal.Light,1.4f,5,.25f);
    }
    private static void FrozenOrb(VfxNode n,VfxContext c)
    {
        float s=1.1f*c.Scale;
        var core=VfxBuild.Shell(n,c.Palette,Vector3.Up*1.3f,s*.6f,0,.4f,E(c,2.6f),ice:c.Element=="Frost");core.Loop=true;
        core.Animate=(p,_)=>p.Node.Basis=new Basis(new Vector3(.4f,1,.2f).Normalized(),n.Age*3)*Basis.FromScale(p.BaseScale);
        var glow=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.3f,s*2.4f,0,.4f,E(c,2f));glow.Loop=true;
        var shards=VfxBuild.Particles(n,c.Palette,new Burst{Amount=40,Lifetime=.5f,Explosiveness=0,OneShot=false,EmitRadius=s*.3f,Direction=Vector3.Right,Spread=180,VelocityMin=6,VelocityMax=9,Size=.35f,Shape=1,AlignVelocity=true,Energy=2.6f},Vector3.Up*1.3f,0,1);shards.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.3f,c.Palette.Light,1f*c.Energy,7,4,n);
    }

    // ───────────────────────────── arcane ─────────────────────────────
    private static void ArcaneBolt(VfxNode n,VfxContext c)
    {
        float s=.7f*c.Scale*(1+c.Rank*.12f);
        MissileBody(n,c,s,false);
        var core=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,s*1.5f,0,.4f,E(c,3.4f));core.Loop=true;
        var swirl=VfxBuild.Particles(n,c.Palette,new Burst{Amount=22,Lifetime=.32f,Explosiveness=0,OneShot=false,Local=true,EmitRadius=s*.4f,Orbit=2.5f,VelocityMin=0,VelocityMax=.2f,Size=s*.45f,SizeEnd=0,Shape=4,Energy=2.2f},Vector3.Up*1.2f,0,1);swirl.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=20,Lifetime=.16f,Explosiveness=0,OneShot=false,EmitRadius=s*.1f,VelocityMin=0,VelocityMax=.1f,Size=s*.36f,SizeEnd=0,Shape=0,Energy=2f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.6f*c.Energy,5,1.2f,n);
    }
    private static void Missiles(VfxNode n,VfxContext c){var w=new VfxContext{Parent=c.Parent,Preview=c.Preview,Palette=c.Palette,Scale=c.Scale*.6f,Energy=c.Energy,Rank=c.Rank};ArcaneBolt(n,w);}
    // Starfire is a delayed ground strike. The entity owns the descent.
    // Only the combat impact event should emit the expanding ring.
    private static void StarDescent(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c)),delay=Math.Max(.01f,c.Duration);
        Warning(n,c,r,delay,false);
        for(int i=0;i<4;i++)
        {
            int tail=i;
            var start=new Vector3(1.6f,9,-2.2f);
            VfxBuild.Glow(n,c.Palette,start,1.6f-tail*.3f,0,delay,E(c,1.65f-tail*.32f),
                (p,t)=>
                {
                    float u=t*t;
                    p.Node.Position=start.Lerp(Vector3.Up*.4f,u)+Vector3.Up*(tail*.58f*Mathf.Sin(t*Mathf.Pi));
                });
        }
    }
    private static void StarImpact(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.4f,2,0,.16f,E(c,1.35f));
        VfxBuild.Shockwave(n,c.Palette,r,0,.28f,E(c,1.45f),.12f);
        VfxBuild.Disc(n,4,c.Palette,r,0,.38f,E(c,1.05f),pattern:0,spin:1.5f,world:c.World);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=18,Lifetime=.35f,EmitRadius=r*.75f,Ring=true,VelocityMin=1,VelocityMax=3,Size=.16f,Shape=4,Energy=1.7f},Vector3.Up*.25f,0);
        Light(n,c,.8f,r,.2f);
    }
    private static void ArcaneBurst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.4f,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,r*2f,0,.2f,E(c,3.2f));
        VfxBuild.Shell(n,c.Palette,Vector3.Up*1f,r*.6f,0,.3f,E(c,1.3f),(p,t)=>p.Node.Scale=Vector3.One*r*.6f*(1.2f-t*.9f));
        VfxBuild.Disc(n,4,c.Palette,r,0,.44f,E(c,1.8f),pattern:0,spin:1.5f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=26,Lifetime=.5f,EmitRadius=r*.8f,Radial=-14,VelocityMin=.1f,VelocityMax=1,Size=.3f,Shape=1,AlignVelocity=true,Energy=2.8f},Vector3.Up*1f,0);
        Light(n,c,1.8f,r*3,.3f);
    }
    private static void ArcaneNova(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,3.5f,0,.2f,E(c,3f));
        VfxBuild.Shockwave(n,c.Palette,r,0,.45f,E(c,3f),.2f,.6f);
        VfxBuild.Disc(n,4,c.Palette,r*.9f,0,.8f,E(c,2f),pattern:4,world:c.World);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=50,Lifetime=.55f,Ring=true,EmitRadius=.6f,Direction=Vector3.Right,Spread=180,VelocityMin=r*1.5f,VelocityMax=r*2f,Damping=r,Size=.2f,Shape=4,Energy=2.6f},Vector3.Up*1f,0);
        Light(n,c,2f,r*2.2f,.35f);Shake(c,.12f);
    }
    private static void ArcaneOrb(VfxNode n,VfxContext c)
    {
        float s=1.2f*c.Scale*(1+c.Rank*.1f);
        var shell=VfxBuild.Shell(n,c.Palette,Vector3.Up*1.4f,s*.7f,0,.4f,E(c,2.4f));shell.Loop=true;
        var glow=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.4f,s*2.6f,0,.4f,E(c,2.2f));glow.Loop=true;
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=36,Lifetime=.8f,Explosiveness=0,OneShot=false,EmitRadius=s*.9f,Orbit=1.8f,Radial=-1,VelocityMin=0,VelocityMax=.3f,Size=.22f,Shape=4,Energy=2.6f,Local=true},Vector3.Up*1.4f,0,1);motes.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.4f,c.Palette.Light,1f*c.Energy,8,4,n);
    }
    private static void Disintegrate(VfxNode n,VfxContext c)
    {
        float length=Math.Max(3,S(c));
        VfxBuild.Beam(n,c.Palette,length,.9f*c.Scale*(1+c.Rank*.15f),0,.28f,E(c,3.4f));
        VfxBuild.Beam(n,new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid),length,.28f*c.Scale,0,.26f,E(c,3f));
        VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-.6f),1.6f,0,.25f,E(c,3f));
        VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-length),1.4f,0,.25f,E(c,2.6f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=10,Lifetime=.3f,Spread=180,VelocityMin=2,VelocityMax=5,Size=.14f,Shape=1,AlignVelocity=true,Energy=3},new Vector3(0,1.2f,-length),0);
        Light(n,c,1f,length*.8f,.2f);
    }
    private static void BlackHole(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));
        var swirl=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,2.2f),pattern:4,spin:2.5f,world:c.World);swirl.Loop=true;
        var ring=VfxBuild.Disc(n,4,c.Palette,r*.95f,0,1,E(c,1.2f),pattern:0,spin:-1.4f,height:.1f);ring.Loop=true;
        // A true void: neutral black core, an element-coloured event-horizon rim and a tilted accretion ring,
        // so element runes (storm, frost, fire) recolour everything but the hole itself.
        var core=VfxBuild.Shell(n,new VfxPalette(c.Palette.Hot,c.Palette.Mid,c.Palette.Mid*.4f),Vector3.Up*1.4f,1.15f,0,1,E(c,2.2f));core.Loop=true;
        var dark=VfxBuild.Particles(n,new VfxPalette(new Color(.03f,.03f,.035f),new Color(.02f,.02f,.025f),new Color(0,0,0)),new Burst{Amount=28,Lifetime=.8f,Explosiveness=0,OneShot=false,EmitRadius=.6f,Size=1.5f,SizeEnd=.5f,Shape=2,Mix=true,Energy=1,Local=true},Vector3.Up*1.4f,0,1);dark.Loop=true;
        var disk=VfxBuild.Slash(n,c.Palette,2.1f,360,0,1,E(c,1.7f),.4f,1.4f,.45f,mode:3);disk.Loop=true;
        var inward=VfxBuild.Particles(n,c.Palette,new Burst{Amount=60,Lifetime=.7f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r,RingInner=r*.8f,Radial=-r*4,Orbit=1.2f,VelocityMin=0,VelocityMax=.5f,Size=.22f,Shape=1,AlignVelocity=true,Energy=2.6f,Local=true},Vector3.Up*.6f,0,1);inward.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.4f,c.Palette.Light,1f*c.Energy,r*2,Math.Max(1,c.Duration),n);
    }
    private static void Blink(VfxNode n,VfxContext c)
    {
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.1f,3,0,.25f,E(c,3f));
        VfxBuild.Shell(n,c.Palette,Vector3.Up*1.1f,1.2f,0,.3f,E(c,2.2f),(p,t)=>p.Node.Scale=Vector3.One*(1.4f-t));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.5f,EmitRadius=.8f,Spread=180,VelocityMin=1,VelocityMax=3,Size=.18f,Shape=4,Energy=2.6f},Vector3.Up*1.1f,0);
        Light(n,c,1.4f,6,.25f);
    }
    private static void ArcaneField(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        var decal=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,1.8f),pattern:0,spin:.4f,world:c.World);decal.Loop=true;
        var swirl=VfxBuild.Disc(n,4,c.Palette,r*.9f,0,1,E(c,.9f),pattern:4,height:.1f);swirl.Loop=true;
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(8*r),Lifetime=1.3f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.75f,Direction=Vector3.Up,Spread=10,VelocityMin=1,VelocityMax=2.2f,Size=.16f,Shape=4,Energy=2.4f},Vector3.Up*.2f,0,1);motes.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up,c.Palette.Light,.6f*c.Energy,r*2,Math.Max(1,c.Duration),n);
    }

    // ───────────────────────────── lightning ─────────────────────────────
    private static void SparkBolt(VfxNode n,VfxContext c)
    {
        float s=.6f*c.Scale;
        var core=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,s*1.6f,0,.4f,E(c,3.6f));core.Loop=true;
        var arcs=VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.2f+Vector3.Back*.2f,Vector3.Up*1.2f+Vector3.Back*1.6f,.06f,0,.4f,E(c,3f),1);arcs.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.25f,Explosiveness=0,OneShot=false,EmitRadius=s*.2f,Spread=180,VelocityMin=1,VelocityMax=3,Size=.1f,Shape=1,AlignVelocity=true,Energy=3},Vector3.Up*1.2f,0,1);trail.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.7f*c.Energy,5,1.2f,n);
    }
    /// <summary>Chain link: lightning from the node origin to <see cref="VfxContext.Size"/> ahead.</summary>
    private static void Chain(VfxNode n,VfxContext c)
    {
        float length=Math.Max(1,c.Size);
        VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.2f,new Vector3(0,1.2f,-length),.09f*c.Scale,0,.22f,E(c,4.2f),2);
        VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-length),1.4f,0,.18f,E(c,3f));
        Light(n,c,1.2f,6,.18f);
    }
    private static void LightningBeam(VfxNode n,VfxContext c)
    {
        float length=Math.Max(3,S(c));
        VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.2f,new Vector3(0,1.2f,-length),.12f*c.Scale,0,.25f,E(c,4f),3);
        VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.2f,new Vector3(0,1.2f,-length),.06f*c.Scale,.03f,.22f,E(c,3f),1);
        Light(n,c,1.2f,length,.2f);
    }
    private static void StormBurst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.4f,S(c));
        VfxBuild.Lightning(n,c.Palette,new Vector3(GD.Randf()-.5f,14,GD.Randf()-.5f),Vector3.Up*.2f,.11f,0,.21f,E(c,3.25f),2);
        VfxBuild.Glow(n,c.Palette,Vector3.Up*.28f,Math.Min(r*1.1f,2.35f),0,.14f,E(c,1.65f));
        VfxBuild.Shockwave(n,c.Palette,r*1.1f,0,.3f,E(c,2.4f),.2f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=22,Lifetime=.4f,EmitRadius=.3f,Direction=Vector3.Up,Spread=90,VelocityMin=4,VelocityMax=9,Gravity=10,Size=.12f,Shape=1,AlignVelocity=true,Energy=3.4f},Vector3.Up*.4f,0);
        Light(n,c,1.25f,Math.Min(r*3.5f,10),.18f);Shake(c,.14f);
    }
    private static void StaticBurst(VfxNode n,VfxContext c)
    {
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.1f,1.4f,0,.14f,E(c,3f));
        for(int i=0;i<3;i++){var to=new Vector3(GD.Randf()-.5f,GD.Randf()*.6f,GD.Randf()-.5f).Normalized()*1.4f;VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.1f,Vector3.Up*1.1f+to,.04f,i*.03f,.16f,E(c,3.5f),0);}
    }
    private static void ArcCone(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(3,S(c));float arc=Mathf.DegToRad(c.Arc);
        for(int i=0;i<5;i++){float a=arc*(i/4f-.5f)+(GD.Randf()-.5f)*.15f;float d=reach*(.7f+GD.Randf()*.3f);VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.1f,new Vector3(Mathf.Sin(a)*d,.9f,-Mathf.Cos(a)*d),.07f,i*.015f,.22f,E(c,4f),1);}
        VfxBuild.Slash(n,c.Palette,reach,c.Arc,0,.25f,E(c,1.8f),.3f,.9f,0);
        VfxBuild.Glow(n,c.Palette,new Vector3(0,1.1f,-.6f),1.6f,0,.15f,E(c,2f));
        Light(n,c,1.4f,reach*1.4f,.2f);
    }
    /// <summary>Ball lightning: a large crackling sphere with arcs inside, throwing bolts to the ground around it.</summary>
    private static void BallLightning(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2f,S(c));float s=Math.Clamp(r*.42f,1.1f,1.7f)*(1+c.Rank*.05f);var at=Vector3.Up*1.6f;
        Hold(VfxBuild.Shell(n,c.Palette,at,s,0,.5f,E(c,2.4f)),c);
        Hold(VfxBuild.Glow(n,c.Palette,at,s*2.2f,0,.5f,E(c,2f)),c);
        for(int i=0;i<4;i++){var d=new Vector3(GD.Randf()-.5f,GD.Randf()-.5f,GD.Randf()-.5f).Normalized()*s*.95f;Hold(VfxBuild.Lightning(n,c.Palette,at,at+d,.05f,0,.5f,E(c,3.4f),1),c);}
        Hold(VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.3f,Explosiveness=0,OneShot=false,EmitRadius=s*.9f,Spread=180,VelocityMin=1,VelocityMax=3,Size=.12f,Shape=1,AlignVelocity=true,Energy=3.2f},at,0,.5f),c);
        float next=0;
        n.Update+=(node,dt)=>
        {
            if(node.SinceRelease>=0||!node.Persistent&&node.Age>c.Duration)return;
            next-=dt;if(next>0)return;next=.12f+GD.Randf()*.14f;
            float a=GD.Randf()*Mathf.Tau,d=r*(.45f+GD.Randf()*.55f);
            var zap=new VfxNode();node.AddChild(zap);
            VfxBuild.Lightning(zap,c.Palette,at,new Vector3(Mathf.Cos(a)*d,.1f,Mathf.Sin(a)*d),.07f,0,.16f,E(c,3.6f),1);
            VfxBuild.Glow(zap,c.Palette,new Vector3(Mathf.Cos(a)*d,.3f,Mathf.Sin(a)*d),1.2f,0,.14f,E(c,2.4f));
        };
        WorldLight(c,n.GlobalPosition+at,c.Palette.Light,1.2f*c.Energy,r*2.4f,Math.Max(1,c.Duration),n);
    }
    private static void StormField(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));
        var decal=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,1.2f),pattern:4,world:c.World);decal.Loop=true;
        var cloud=VfxBuild.Particles(n,new VfxPalette(c.Palette.Mid*.6f,c.Palette.Cool*.6f,new Color(.05f,.05f,.1f)),new Burst{Amount=(int)(8*r),Lifetime=1.8f,Explosiveness=0,OneShot=false,BoxHeight=.4f,EmitRadius=r*.8f,Direction=Vector3.Right,Spread=180,VelocityMin=.1f,VelocityMax=.35f,Size=2.8f,SizeEnd=3.6f,Shape=2,Energy=.24f,Local=true},Vector3.Up*5,0,1);cloud.Loop=true;
        float next=0;
        n.Update+=(node,dt)=>
        {
            if(node.Persistent==false&&node.Age>c.Duration+.5f)return;
            next-=dt;if(next>0)return;next=.18f+GD.Randf()*.25f;
            var at=new Vector3((GD.Randf()-.5f)*r*1.6f,0,(GD.Randf()-.5f)*r*1.6f);
            var strike=new VfxNode();node.AddChild(strike);strike.Position=at;
            VfxBuild.Lightning(strike,c.Palette,new Vector3(0,5,0),Vector3.Up*.1f,.1f,0,.18f,E(c,4f),1);
            VfxBuild.Glow(strike,c.Palette,Vector3.Up*.4f,1.6f,0,.15f,E(c,3f));
            WorldLight(c,strike.GlobalPosition+Vector3.Up,c.Palette.Light,1.6f,6,.15f);
        };
    }

    // ───────────────────────────── holy ─────────────────────────────
    /// <summary>Javelin of light: a solid gilded spearhead leading a bright shaft.</summary>
    private static void HolyBolt(VfxNode n,VfxContext c)
    {
        float s=.75f*c.Scale*(1+c.Rank*.08f);
        Spearhead(n,c,s);
        var spear=VfxBuild.Streak(n,c.Palette,s*3,.38f*s,0,.4f,E(c,2.6f),1.2f);spear.Loop=true;spear.Node.Position=new Vector3(0,1.2f,s*1.2f);
        spear.Animate=(p,t)=>p.Material?.SetShaderParameter("progress",.62f);
        var core=VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-.2f*s),s*.9f,0,.4f,E(c,2f));core.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.45f,Explosiveness=0,OneShot=false,EmitRadius=s*.15f,Direction=Vector3.Up,Spread=60,VelocityMin=.2f,VelocityMax=1,Size=.15f,Shape=5,Energy=2.4f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.7f*c.Energy,5,1.2f,n);
    }
    private static void Spearhead(VfxNode n,VfxContext c,float s)
    {
        var mat=VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,2f));
        var tip=n.Add(VfxBuild.Instance(VfxBuild.Cone,mat,new Vector3(0,1.2f,-.35f*s),Vector3.One),0,.4f,mat);tip.Loop=true;
        tip.Node.Basis=new Basis(Vector3.Right,-Mathf.Pi/2)*Basis.FromScale(new Vector3(.22f*s,1.1f*s,.22f*s));
        var guard=n.Add(VfxBuild.Instance(VfxBuild.Box,mat,new Vector3(0,1.2f,.25f*s),new Vector3(.6f*s,.1f*s,.12f*s)),0,.4f,null);guard.Loop=true;
    }
    /// <summary>Smite: a gilded spearhead dragging a holy chain that binds whatever it strikes.</summary>
    private static void Smite(VfxNode n,VfxContext c)
    {
        float s=.95f*c.Scale*(1+c.Rank*.06f);
        Spearhead(n,c,s);
        var mat=VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,1.6f));
        float link=.2f*s,step=link*2.1f;
        for(int i=0;i<7;i++)
        {
            int k=i;var at=new Vector3(0,1.2f,.35f*s+i*step);
            var part=n.Add(VfxBuild.Instance(VfxBuild.Link,mat,at,Vector3.One),0,.4f,i==0?mat:null,(p,t)=>
            {
                // Links alternate planes; the chain whips gently behind the head.
                float sway=Mathf.Sin(n.Age*22-k*.9f)*.05f*k*s;
                p.Node.Position=at+Vector3.Right*sway;
                p.Node.Basis=(k%2==0?Basis.Identity:new Basis(Vector3.Forward,Mathf.Pi/2))*Basis.FromScale(new Vector3(link,link,link*1.5f));
            });
            part.Loop=true;
        }
        var core=VfxBuild.Glow(n,c.Palette,new Vector3(0,1.2f,-.2f*s),s*.9f,0,.4f,E(c,2f));core.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.35f,Explosiveness=0,OneShot=false,EmitRadius=s*.2f,Spread=180,VelocityMin=.2f,VelocityMax=.8f,Size=.14f,Shape=5,Energy=2.4f},new Vector3(0,1.2f,1.2f*s),0,1);trail.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.7f*c.Energy,5,1.2f,n);
    }
    private static void HolyBurst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.5f,S(c));float big=Big(r);
        // A per-hit impact for many holy projectiles: a compact flash so the projectile body, not the burst, reads.
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,Math.Min(r*1.1f,2.6f),0,.16f,E(c,1.6f*big));
        VfxBuild.Disc(n,4,c.Palette,r,0,.9f,E(c,2.2f*big),pattern:3);
        VfxBuild.Shockwave(n,c.Palette,r*1.15f,0,.35f,E(c,2.4f*big),r>5?.1f:.18f);
        VfxBuild.Pillar(n,c.Palette,Math.Min(r*.35f,1.1f),5,0,.4f,E(c,2f*big));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.8f,EmitRadius=r*.5f,Direction=Vector3.Up,Spread=30,VelocityMin=2,VelocityMax=5,Damping=1,Size=.16f,Shape=5,Energy=2.8f},Vector3.Up*.4f,0);
        Light(n,c,2.2f*big,Math.Min(r*3,12),.35f);Shake(c,.12f);
    }
    private static void HolyNova(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,2.8f,0,.2f,E(c,1.8f));
        VfxBuild.Shockwave(n,c.Palette,r,0,.5f,E(c,3f),.18f,.4f);
        VfxBuild.Disc(n,4,c.Palette,r,0,1.1f,E(c,2f),pattern:3,world:c.World);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=40,Lifetime=.9f,Ring=true,EmitRadius=r*.7f,Direction=Vector3.Up,Spread=20,VelocityMin=2,VelocityMax=5,Size=.18f,Shape=5,Energy=2.8f},Vector3.Up*.2f,.04f);
        Light(n,c,2.4f,r*2.4f,.45f);Shake(c,.16f);
    }
    /// <summary>Hammer of Wrath: a solid gilded hammer tumbling end over end, with a faint motion arc and sparks.</summary>
    private static void Hammer(VfxNode n,VfxContext c)=>HammerBody(n,c,false);
    /// <summary>Blessed Hammer: the hammer lies flat and whirls as it spirals out.</summary>
    private static void BlessedHammer(VfxNode n,VfxContext c)=>HammerBody(n,c,true);
    private static void HammerBody(VfxNode n,VfxContext c,bool flat)
    {
        float s=1.25f*c.Scale*(1+c.Rank*.08f);
        var mat=VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,1.8f));
        // Haft along +Y with the head at its end; a flat hammer lays the haft forward (-Z) and spins about Y.
        var spin=new Node3D{Position=Vector3.Up*1.25f};var body=new Node3D{Rotation=flat?new Vector3(-Mathf.Pi/2,0,0):Vector3.Zero};spin.AddChild(body);
        body.AddChild(VfxBuild.Instance(VfxBuild.Rod,mat,new Vector3(0,-.12f*s,0),new Vector3(.07f*s,.95f*s,.07f*s)));
        body.AddChild(VfxBuild.Instance(VfxBuild.Box,mat,new Vector3(0,.42f*s,0),flat?new Vector3(.82f*s,.36f*s,.36f*s):new Vector3(.36f*s,.36f*s,.82f*s)));
        body.AddChild(VfxBuild.Instance(VfxBuild.Ball,mat,new Vector3(0,-.62f*s,0),Vector3.One*.1f*s));
        if(flat)
        {
            var rim=VfxBuild.SpiritMaterial(c.Palette.Mid*.7f,c.Palette.Hot,E(c,1.6f));
            foreach(int sign in new[]{-1,1})
                body.AddChild(VfxBuild.Instance(VfxBuild.Box,rim,new Vector3(.41f*sign,.42f,0)*s,new Vector3(.1f,.47f,.45f)*s));
            body.AddChild(VfxBuild.Instance(VfxBuild.Link,rim,new Vector3(0,.42f,0)*s,Vector3.One*.32f*s));
            n.Update+=(node,dt)=>rim.SetShaderParameter("progress",Math.Max(0,node.SinceRelease)*4);
        }
        var part=n.Add(spin,0,.4f,mat,(p,t)=>p.Node.Basis=flat?new Basis(Vector3.Up,-n.Age*15):new Basis(Vector3.Right,-n.Age*17));part.Loop=true;
        var glow=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.25f,s*1.1f,0,.4f,E(c,1.3f));glow.Loop=true;
        var arc=flat?VfxBuild.Slash(n,c.Palette,s*.9f,300,0,.4f,E(c,1.2f),.3f,1.25f):VfxBuild.Slash(n,c.Palette,s*.75f,300,0,.4f,E(c,1.2f),.3f,0,Mathf.Pi/2);arc.Loop=true;var ab=arc.Node.Basis;
        if(!flat)arc.Node.Position=Vector3.Up*1.25f;
        arc.Animate=(p,t)=>{p.Node.Basis=(flat?new Basis(Vector3.Up,-n.Age*15):new Basis(Vector3.Right,-n.Age*17))*ab;p.Material?.SetShaderParameter("progress",.42f);};
        var sparks=VfxBuild.Particles(n,c.Palette,new Burst{Amount=20,Lifetime=.45f,Explosiveness=0,OneShot=false,EmitRadius=s*.5f,Spread=180,VelocityMin=.3f,VelocityMax=1.2f,Size=.13f,Shape=5,Energy=2.6f},Vector3.Up*1.25f,0,1);sparks.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.8f*c.Energy,6,3,n);
    }
    private static void Consecration(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        var glyph=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,2f),pattern:0,spin:.25f,world:c.World);glyph.Loop=true;
        var rays=VfxBuild.Disc(n,4,c.Palette,r*.95f,0,1,E(c,.65f),pattern:3,height:.09f,world:c.World);rays.Loop=true;
        rays.Animate=(p,t)=>p.Material!.SetShaderParameter("energy",E(c,.42f+.18f*Mathf.Sin(n.Age*Mathf.Tau)));
        VfxBuild.Shockwave(n,c.Palette,r,0,.52f,E(c,1.4f),.055f);
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=(int)(10*r),Lifetime=1.4f,Explosiveness=0,OneShot=false,BoxHeight=.05f,EmitRadius=r*.75f,Direction=Vector3.Up,Spread=8,VelocityMin=1,VelocityMax=2.5f,Size=.15f,Shape=5,Energy=2.6f},Vector3.Up*.15f,0,1);motes.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up,c.Palette.Light,.7f*c.Energy,r*2.2f,Math.Max(1,c.Duration),n);
    }
    private static void Judgment(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2.5f,S(c));float big=Big(r);
        VfxBuild.Disc(n,4,c.Palette,r,0,1.2f,E(c,2.4f),pattern:0,spin:-1.2f,world:c.World);
        VfxBuild.Pillar(n,c.Palette,.35f,14,0,.3f,E(c,2.4f));
        VfxBuild.Pillar(n,c.Palette,Math.Min(r*.2f,1.1f),6,.05f,.45f,E(c,1.2f));
        VfxBuild.Shockwave(n,c.Palette,r*1.2f,.05f,.4f,E(c,2.6f*big),r>5?.1f:.15f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=30,Lifetime=.7f,Ring=true,EmitRadius=r*.8f,Direction=Vector3.Up,Spread=15,VelocityMin=3,VelocityMax=6,Size=.18f,Shape=5,Energy=2.8f},Vector3.Up*.2f,.05f);
        Light(n,c,2.6f*big,Math.Min(r*3,12),.45f);Shake(c,.22f);
    }
    private static void FallingSword(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));
        VfxBuild.Pillar(n,c.Palette,.6f,18,0,.25f,E(c,3.5f));
        Judgment(n,c);Slam(n,c);
    }
    private static void HeavensFury(VfxNode n,VfxContext c)
    {
        float r=Math.Clamp(S(c)*.3f,.8f,1.4f);
        var beam=VfxBuild.Pillar(n,c.Palette,r*1.25f,22,0,1,E(c,1.7f));beam.Loop=true;
        var core=VfxBuild.Pillar(n,new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid),r*.4f,22,0,1,E(c,1.5f));core.Loop=true;
        var decal=VfxBuild.Disc(n,4,c.Palette,r*2,0,1,E(c,2f),pattern:3);decal.Loop=true;
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=40,Lifetime=.6f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r*1.4f,Direction=Vector3.Up,Spread=10,VelocityMin=4,VelocityMax=8,Size=.18f,Shape=5,Energy=3f},Vector3.Up*.2f,0,1);motes.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*2,c.Palette.Light,1.6f*c.Energy,r*5,Math.Max(1,c.Duration),n);
    }
    /// <summary>Shield Bash contact: the shield face slams forward into the first enemy, flaring and cracking the ground.</summary>
    private static void ShieldBash(VfxNode n,VfxContext c)
    {
        float reach=Math.Clamp(S(c)*.4f,1.1f,1.8f);
        var mat=VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,1.3f));
        n.Add(VfxBuild.Instance(VfxBuild.Plate,mat,new Vector3(0,1.1f,0),Vector3.One),0,.45f,mat,(p,t)=>
        {
            float push=Math.Min(1,t*6);
            p.Node.Position=new Vector3(0,1.1f,-reach*push);
            // Swung in from the side, so its face shows instead of a thin edge.
            p.Node.Basis=new Basis(Vector3.Up,Mathf.Lerp(1.5f,.62f,push))*new Basis(Vector3.Right,Mathf.Pi/2)*Basis.FromScale(new Vector3(.95f,.14f,.95f));
        });
        VfxBuild.Shell(n,c.Palette,new Vector3(0,1.1f,-reach-.15f),.9f,.04f,.22f,E(c,2.2f),(p,t)=>p.Node.Scale=new Vector3(1.3f,1.3f,.3f)*(.6f+t*.8f));
        VfxBuild.Streak(n,c.Palette,reach+.6f,1.1f,0,.16f,E(c,2.4f));
        VfxBuild.Shockwave(n,c.Palette,2.2f,.04f,.3f,E(c,2f),.2f);
        var contact=new VfxNode();n.AddChild(contact);contact.Position=new Vector3(0,0,-reach);Spark(contact,c);Dust(contact,c,.8f,.02f,8);
        Light(n,c,1f,6,.2f);Shake(c,.12f);
    }
    /// <summary>Blessed Shield: a solid round shield (face, gilded rim, boss and a glowing sigil) spinning flat as it flies.</summary>
    private static void BlessedShield(VfxNode n,VfxContext c)
    {
        float s=1f*c.Scale*(1+c.Rank*.06f);
        var face=VfxBuild.SpiritMaterial(Metal(c)*.7f,c.Palette.Mid,E(c,1.4f));
        var rim=VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,2.2f));
        var spin=new Node3D{Position=Vector3.Up*1.2f};
        spin.AddChild(VfxBuild.Instance(VfxBuild.Plate,face,Vector3.Zero,new Vector3(s,.12f*s,s)));
        spin.AddChild(VfxBuild.Instance(VfxBuild.Link,rim,Vector3.Zero,new Vector3(s*1.04f,s*.5f,s*1.04f)));
        spin.AddChild(VfxBuild.Instance(VfxBuild.Ball,rim,Vector3.Up*.06f*s,new Vector3(.2f,.12f,.2f)*s));
        var part=n.Add(spin,0,.4f,face,(p,t)=>p.Node.Basis=new Basis(Vector3.Up,n.Age*14));part.Loop=true;
        var sigil=VfxBuild.Disc(n,4,c.Palette,s*.8f,0,.4f,E(c,1.6f),pattern:0,spin:6,height:1.2f+.08f*s);sigil.Loop=true;
        var glow=VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,s*1.2f,0,.4f,E(c,1.2f));glow.Loop=true;
        var trail=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.35f,Explosiveness=0,OneShot=false,EmitRadius=s*.8f,Ring=true,RingInner=s*.7f,VelocityMin=0,VelocityMax=.3f,Size=.16f,Shape=5,Energy=2.4f},Vector3.Up*1.2f,0,1);trail.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*1.2f,c.Palette.Light,.7f*c.Energy,6,3,n);
    }
    /// <summary>Cone sweep (Zeal): bands of light race outward low over the ground through the cone, with forward sparks.</summary>
    private static void HolyCone(VfxNode n,VfxContext c)
    {
        float reach=Math.Max(3,S(c));float arc=Math.Clamp(c.Arc,30,200);
        for(int i=0;i<3;i++)
        {
            int k=i;
            var band=VfxBuild.Slash(n,k==0?new(c.Palette.Hot,c.Palette.Hot,c.Palette.Mid):c.Palette,reach,arc,k*.05f,.3f,E(c,k==0?2.2f:1.5f),.22f,.35f-k*.08f,mode:3);
            band.Animate=(p,t)=>p.Node.Basis=Basis.FromScale(Vector3.One*reach*(.2f+.85f*Mathf.Ease(t,.45f))*(1-k*.1f));
        }
        // A faint fan fills the wedge so the cone reads as an area from the caster, not a floating crescent.
        var fan=VfxBuild.Slash(n,c.Palette,reach,arc,0,.28f,E(c,.9f),.9f,.12f,mode:3);fan.Material!.SetShaderParameter("fade_out",.7f);
        float half=Mathf.DegToRad(arc)/2;
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=36,Lifetime=.35f,Direction=Fwd,Spread=arc/2,VelocityMin=reach*1.6f,VelocityMax=reach*2.6f,Damping=4,Size=.22f,Shape=1,AlignVelocity=true,Energy=3},Vector3.Up*.6f,0);
        for(int i=0;i<5;i++){float a=half*(i/2f-1);var at=new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a))*reach*.9f;VfxBuild.Glow(n,c.Palette,at+Vector3.Up*.5f,1.1f,.12f+GD.Randf()*.05f,.18f,E(c,1.6f));}
        Light(n,c,1.2f,reach*1.4f,.3f);
    }
    /// <summary>Steed Charge: the celestial charger's light — hoof glow, a trail of motes left behind and a soft mane flare.
    /// The client seats the hero on the mount model for the buff (AlphaGame.Steed).</summary>
    private static void Steed(VfxNode n,VfxContext c)
    {
        float life=Math.Max(.6f,c.Duration);
        Hold(VfxBuild.Disc(n,4,c.Palette,1.9f*c.Scale,0,life,E(c,1.2f),pattern:3,height:.08f),c);
        Hold(VfxBuild.Particles(n,c.Palette,new Burst{Amount=46,Lifetime=.7f,Explosiveness=0,OneShot=false,EmitRadius=.9f,BoxHeight=.05f,Direction=Vector3.Up,Spread=25,VelocityMin=.3f,VelocityMax=1.2f,Size=.5f,SizeEnd=.05f,Shape=2,Energy=1.5f},Vector3.Up*.2f,0,life),c);
        Hold(VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=1f,Explosiveness=0,OneShot=false,EmitRadius=.8f,Direction=Vector3.Up,Spread=30,VelocityMin=.6f,VelocityMax=1.8f,Size=.13f,Shape=5,Energy=2.6f},Vector3.Up*1.4f,0,life),c);
        Hold(VfxBuild.Glow(n,c.Palette,Vector3.Up*1.9f,2.2f,0,life,E(c,1f)),c);
        WorldLight(c,n.GlobalPosition+Vector3.Up,c.Palette.Light,.7f*c.Energy,6,life,n);
    }
    /// <summary>World shrine/pylon: a column of light over a slowly turning glyph, in the shrine's colour.</summary>
    private static void Shrine(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.2f,S(c)*.6f);
        var glyph=VfxBuild.Disc(n,4,c.Palette,r*1.6f,0,1,E(c,1.4f),pattern:0,spin:.4f,world:c.World);glyph.Loop=true;
        var beam=VfxBuild.Pillar(n,c.Palette,r*.45f,9,0,1,E(c,1.3f));beam.Loop=true;
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=1.6f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r,RingInner=r*.5f,Direction=Vector3.Up,Spread=8,VelocityMin=1,VelocityMax=2.4f,Size=.14f,Shape=5,Energy=2.2f,Local=true},Vector3.Up*.2f,0,1);motes.Loop=true;
        WorldLight(c,n.GlobalPosition+Vector3.Up*2,c.Palette.Light,.7f*c.Energy,r*4,999,n);
    }
    private static void HolyAura(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));
        var ring=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,1.2f),pattern:0,spin:.3f);ring.Loop=true;
        var motes=VfxBuild.Particles(n,c.Palette,new Burst{Amount=18,Lifetime=1.2f,Explosiveness=0,OneShot=false,Ring=true,EmitRadius=r*.9f,RingInner=r*.6f,Direction=Vector3.Up,Spread=10,VelocityMin=.8f,VelocityMax=1.6f,Size=.12f,Shape=5,Energy=2.4f,Local=true},Vector3.Up*.1f,0,1);motes.Loop=true;
    }
    private static void Heal(VfxNode n,VfxContext c)
    {
        var pal=c.Element=="Holy"?c.Palette:VfxPalette.For("Nature");
        VfxBuild.Pillar(n,pal,1.1f,4,0,.8f,E(c,1.6f));
        VfxBuild.Particles(n,pal,new Burst{Amount=30,Lifetime=1f,Ring=true,EmitRadius=1,Direction=Vector3.Up,Spread=10,VelocityMin=1.5f,VelocityMax=3.5f,Size=.2f,Shape=5,Energy=2.4f},Vector3.Up*.2f,0);
        VfxBuild.Glow(n,pal,Vector3.Up*1.2f,3,0,.5f,E(c,1.6f));
        Light(n,c,1.2f,6,.6f);
    }
    private static void DivineShield(VfxNode n,VfxContext c)
    {
        // The fresnel rim uses the palette's cool tone; keep it in the element's hue (Holy's is red-brown).
        var pal=c.Palette with{Cool=c.Palette.Mid*.75f};
        var shell=VfxBuild.Shell(n,pal,Vector3.Up*1.1f,1.6f*c.Scale,0,.6f,E(c,1.8f));shell.Loop=true;
        VfxBuild.Glow(n,pal,Vector3.Up*1.1f,2.5f,0,.25f,E(c,1.4f));
        Light(n,c,1.2f,6,.4f);
    }
    private static void HolySlash(VfxNode n,VfxContext c)
    {
        Slash(n,c);
        VfxBuild.Disc(n,4,c.Palette,Math.Max(1.5f,S(c))*.6f,.05f,.5f,E(c,1.2f),pattern:3);
    }
    private static void Banner(VfxNode n,VfxContext c)
    {
        float r=Math.Max(3,S(c));
        var glyph=VfxBuild.Disc(n,4,c.Palette,r,0,1,E(c,1.4f),pattern:0,spin:.2f,world:c.World);glyph.Loop=true;
        var pole=VfxBuild.Pillar(n,c.Palette,.12f,4.5f,0,1,E(c,2.4f));pole.Loop=true;
        var flare=VfxBuild.Glow(n,c.Palette,Vector3.Up*4.4f,1.6f,0,1,E(c,2.6f));flare.Loop=true;
    }

    // ───────────────────────────── modifier accents ─────────────────────────────
    // Layered on a base look ("judgment+vortex") so a rune's mechanic reads at a glance. Each works as a one-shot cast or
    // impact layer, or holds for the effect's life inside a persistent field or aura ("holy-aura+haste").
    private static readonly VfxPalette Crimson=new(new Color(1f,.55f,.45f),new Color(.9f,.12f,.08f),new Color(.3f,0f,0f));
    private static readonly VfxPalette Shade=new(new Color(.7f,.55f,.9f),new Color(.3f,.12f,.45f),new Color(.06f,.02f,.1f));
    private static readonly VfxPalette Fervour=new(new Color(1f,.95f,.7f),new Color(1f,.35f,.1f),new Color(.45f,.02f,0f));
    private static readonly VfxPalette Verdant=new(new Color(.95f,1f,.8f),new Color(.55f,.95f,.4f),new Color(.1f,.4f,.1f));
    private static Burst Emit(Burst b,VfxContext c,float explosive)=>b with{OneShot=!c.Persistent,Explosiveness=c.Persistent?0:explosive};

    /// <summary>Pull: a ring of light contracts onto the centre while motes and dust spiral inward.</summary>
    private static void Vortex(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));float life=Life(c,.7f);
        var ring=Hold(VfxBuild.Slash(n,c.Palette,r,360,0,life,E(c,2f),.1f,.15f,mode:3),c);
        ring.Animate=(p,t)=>{float k=c.Persistent?1-n.Age*1.4f%1:1-Mathf.Ease(t,.6f)*.85f;p.Node.Basis=Basis.FromScale(Vector3.One*r*Math.Max(.15f,k));};
        Hold(VfxBuild.Disc(n,4,c.Palette,r,0,life,E(c,1.2f),pattern:4,spin:-3f,height:.08f),c);
        Hold(VfxBuild.Particles(n,c.Palette,Emit(new Burst{Amount=(int)(10*r),Lifetime=.6f,Ring=true,EmitRadius=r,RingInner=r*.8f,Radial=-r*5,Orbit=1.6f,VelocityMin=0,VelocityMax=.5f,Size=.22f,Shape=1,AlignVelocity=true,Energy=2.6f,Local=true},c,.5f),Vector3.Up*.5f,0,life),c);
        Dust(n,c,r*.8f,0,(int)(2*r));
    }
    /// <summary>Long stun: a cage of light — bars rise around the area over a slowly turning seal.</summary>
    private static void Seal(VfxNode n,VfxContext c)
    {
        float r=Math.Max(2,S(c));float life=Life(c,1.6f);
        Hold(VfxBuild.Disc(n,4,c.Palette,r*.9f,.05f,life,E(c,1.6f),pattern:0,spin:.6f,height:.09f),c);
        int bars=Math.Clamp((int)(r*1.6f),6,12);
        for(int i=0;i<bars;i++)
        {
            float a=i/(float)bars*Mathf.Tau;
            var bar=Hold(VfxBuild.Pillar(n,c.Palette,.14f,3.2f,.08f+i*.015f,life,E(c,2f)),c);bar.Node.Position+=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r*.85f;
        }
        Hold(VfxBuild.Slash(n,c.Palette,r*.85f,360,.1f,life,E(c,1f),.14f,3.2f,mode:3),c);
    }
    /// <summary>Vulnerable: a crimson cracked sigil under the targets, with shards driving down through it.</summary>
    private static void Hex(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.5f,S(c));float life=Life(c,1.3f);
        Hold(VfxBuild.Disc(n,4,Crimson,r*.85f,.04f,life,E(c,1.8f),pattern:2,height:.07f),c);
        Hold(VfxBuild.Disc(n,4,Crimson,r*.95f,0,life,E(c,1.2f),pattern:0,spin:-.8f,height:.08f),c);
        Hold(VfxBuild.Particles(n,Crimson,Emit(new Burst{Amount=(int)(8*r),Lifetime=.6f,BoxHeight=.2f,EmitRadius=r*.7f,Direction=Vector3.Down,Spread=5,VelocityMin=5,VelocityMax=8,Size=.3f,Shape=1,AlignVelocity=true,Energy=2.4f},c,.3f),Vector3.Up*3.5f,.05f,life),c);
    }
    /// <summary>Weaken: dark violet mist sinks over the targets.</summary>
    private static void Weaken(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1.5f,S(c));float life=Life(c,1.3f);
        Hold(VfxBuild.Disc(n,4,Shade,r*.9f,0,life,E(c,1.1f),pattern:4,spin:.6f,height:.07f),c);
        Hold(VfxBuild.Particles(n,new VfxPalette(new Color(.3f,.2f,.38f,.5f),new Color(.1f,.06f,.14f),new Color(.04f,.03f,.05f)),Emit(new Burst{Amount=(int)(6*r),Lifetime=1.1f,BoxHeight=.3f,EmitRadius=r*.7f,Direction=Vector3.Down,Spread=20,VelocityMin=.4f,VelocityMax=1f,Size=1.2f,SizeEnd=2f,Shape=2,Mix=true,Energy=1,Hot=.3f},c,.4f),Vector3.Up*2.6f,0,life),c);
        Hold(VfxBuild.Particles(n,Shade,Emit(new Burst{Amount=(int)(5*r),Lifetime=.9f,BoxHeight=.3f,EmitRadius=r*.7f,Direction=Vector3.Down,Spread=10,VelocityMin=1,VelocityMax=2,Size=.14f,Shape=4,Energy=1.5f},c,.4f),Vector3.Up*2.6f,0,life),c);
    }
    /// <summary>Haste (attack or movement speed): wind streaks spiral up around the caster between two fast rings.</summary>
    private static void Haste(VfxNode n,VfxContext c)
    {
        float life=Life(c,.8f);
        Hold(VfxBuild.Particles(n,c.Palette,Emit(new Burst{Amount=44,Lifetime=.5f,Ring=true,EmitRadius=2f,RingInner=1.8f,Orbit=2.4f,Direction=Vector3.Up,Spread=8,VelocityMin=3,VelocityMax=5,Size=.45f,Shape=1,AlignVelocity=true,Energy=2.8f,Local=true},c,.2f),Vector3.Up*.2f,0,life),c);
        foreach(float h in new[]{.5f,1.7f})
        {
            var band=Hold(VfxBuild.Slash(n,c.Palette,2f,280,0,life,E(c,1.5f),.16f,h,mode:3),c);var b=band.Node.Basis;
            band.Animate=(p,t)=>p.Node.Basis=new Basis(Vector3.Up,n.Age*(h<1?9:-11))*b;
        }
    }
    /// <summary>Armour or damage reduction: plates of light orbit in and lock around the caster.</summary>
    private static void Fortify(VfxNode n,VfxContext c)
    {
        float life=Life(c,.9f);
        // Earth and bark orbit as broken slabs; forged elements keep metal plates.
        bool raw=c.Element is "Physical" or "Nature" or "";
        var mat=raw?VfxBuild.SolidMaterial(0,c.Element=="Nature"?new Color(.36f,.29f,.18f):new Color(.46f,.41f,.35f),c.Palette.Mid,E(c,c.Element=="Nature"?1.1f:.35f)):VfxBuild.SpiritMaterial(Metal(c)*.8f,c.Palette.Hot,E(c,2f));
        var ring=new Node3D{Position=Vector3.Up*1.1f};var plates=new List<Node3D>();
        for(int i=0;i<8;i++){var plate=raw?VfxBuild.Instance(VfxBuild.Boulder,mat,Vector3.Zero,new Vector3(.24f+GD.Randf()*.12f,.36f+GD.Randf()*.2f,.11f)):VfxBuild.Instance(VfxBuild.Box,mat,Vector3.Zero,new Vector3(.62f,.9f,.08f));ring.AddChild(plate);plates.Add(plate);}
        Hold(n.Add(ring,0,life,mat,(p,t)=>
        {
            float k=c.Persistent?1.95f:Mathf.Lerp(3f,1.95f,Mathf.Ease(Math.Min(1,t*2.5f),.5f));
            for(int i=0;i<plates.Count;i++){float a=i/(float)plates.Count*Mathf.Tau+n.Age*2.2f;plates[i].Position=new Vector3(Mathf.Cos(a)*k,0,Mathf.Sin(a)*k);plates[i].Rotation=new Vector3(0,Mathf.Pi/2-a,0);}
        }),c);
    }
    /// <summary>Resource surge: motes rush in from all around and flare up through the caster.</summary>
    private static void Surge(VfxNode n,VfxContext c)
    {
        float life=Life(c,.6f);
        Hold(VfxBuild.Particles(n,c.Palette,Emit(new Burst{Amount=64,Lifetime=.45f,Ring=true,EmitRadius=4.5f,RingInner=3f,BoxHeight=1f,Radial=-24,VelocityMin=0,VelocityMax=.5f,Size=.34f,Shape=1,AlignVelocity=true,Energy=3.2f,Local=true},c,.6f),Vector3.Up*1.1f,0,life),c);
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,2f,.3f,.3f,E(c,2f));
        VfxBuild.Pillar(n,c.Palette,.45f,3.5f,.3f,.4f,E(c,1.6f));
    }
    /// <summary>Critical strike and damage fervour: red-gold flames lick up around the caster among bright glints.</summary>
    private static void Fanatic(VfxNode n,VfxContext c)
    {
        float life=Life(c,.9f);
        Hold(VfxBuild.Particles(n,Fervour,Emit(new Burst{Amount=20,Lifetime=.6f,Ring=true,EmitRadius=1.15f,RingInner=.8f,BoxHeight=.05f,Direction=Vector3.Up,Spread=10,VelocityMin=1f,VelocityMax=2.6f,Size=.85f,SizeEnd=1.05f,Shape=FireShape,Energy=E(c,1.6f),Local=true},c,.25f),Vector3.Up*.25f,0,life),c);
        Hold(VfxBuild.Particles(n,Fervour,Emit(new Burst{Amount=18,Lifetime=.4f,EmitRadius=1.2f,BoxHeight=1f,Spread=180,VelocityMin=0,VelocityMax=.4f,Size=.5f,SizeEnd=0,Shape=5,Energy=3.2f},c,.3f),Vector3.Up*1.4f,.05f,life),c);
    }
    /// <summary>Cooldown: a clock dial on the ground with racing hands.</summary>
    private static void TimeWarp(VfxNode n,VfxContext c)
    {
        float r=2.2f*c.Scale;float life=Life(c,.9f);
        Hold(VfxBuild.Slash(n,c.Palette,r,360,0,life,E(c,1.8f),.06f,.1f,mode:3),c);
        for(int i=0;i<12;i++){float a=i/12f*Mathf.Tau;Hold(VfxBuild.Glow(n,c.Palette,new Vector3(Mathf.Cos(a)*r*.86f,.15f,Mathf.Sin(a)*r*.86f),i%3==0?.55f:.32f,0,life,E(c,2.2f)),c);}
        foreach(var (len,speed) in new[]{(r*.8f,-9f),(r*.55f,-2.2f)})
        {
            var hand=Hold(VfxBuild.Beam(n,c.Palette,len,.16f,0,life,E(c,2.4f),.14f),c);var hb=hand.Node.Basis;
            hand.Animate=(p,t)=>p.Node.Basis=new Basis(Vector3.Up,n.Age*speed)*hb;
        }
    }
    /// <summary>Thorns and reflection: a ring of spikes bristles outward around the caster.</summary>
    private static void Thorns(VfxNode n,VfxContext c)
    {
        float life=Life(c,1.1f);bool ice=c.Element=="Frost";
        foreach(var p in VfxBuild.Spikes(n,ice?1:0,ice?Ice:Metal(c),c.Palette.Hot,E(c,1.4f),Enumerable.Range(0,10).Select(i=>{float a=i/10f*Mathf.Tau+GD.Randf()*.2f;return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*1.3f,.9f+GD.Randf()*.5f,.13f,.75f);}),0,life,.01f,outward:true))Hold(p,c);
    }
    /// <summary>A cocoon of ice crystals closes around the caster (a heavier barrier).</summary>
    private static void Crystal(VfxNode n,VfxContext c)
    {
        float life=Life(c,1.4f);
        foreach(var p in VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,E(c,1.4f),Enumerable.Range(0,9).Select(i=>{float a=i/9f*Mathf.Tau+GD.Randf()*.25f;return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(1.2f+GD.Randf()*.35f),.55f+GD.Randf()*.75f,.17f+GD.Randf()*.09f,.2f+GD.Randf()*.25f);}),0,life,.02f,outward:true))Hold(p,c);
        Hold(VfxBuild.Shell(n,c.Palette,Vector3.Up*1.2f,1.7f,0,life,E(c,1.4f),ice:c.Element=="Frost"),c);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=26,Lifetime=.6f,EmitRadius=1.2f,Spread=180,VelocityMin=2,VelocityMax=5,Gravity=8,Size=.18f,Shape=3,Energy=2.4f},Vector3.Up*1.2f,0);
    }
    /// <summary>Empowerment: a crown of light turns above the caster's head.</summary>
    private static void Halo(VfxNode n,VfxContext c)
    {
        float life=Life(c,1.1f);
        foreach(int way in new[]{-1,1})
        {
            // Two short wisps chase each other. A full circle here is a hoop.
            var band=Hold(VfxBuild.Slash(n,c.Palette,1.25f,280,0,life,E(c,1.7f),.2f,3f+way*.08f,mode:3),c);var b=band.Node.Basis;
            band.Animate=(p,t)=>p.Node.Basis=new Basis(Vector3.Up,n.Age*5*way+way)*b;
        }
        Hold(VfxBuild.Particles(n,c.Palette,Emit(new Burst{Amount=14,Lifetime=.9f,Ring=true,EmitRadius=1.3f,RingInner=1.05f,BoxHeight=.05f,Direction=Vector3.Up,Spread=25,VelocityMin=.1f,VelocityMax=.5f,Orbit=.35f,Size=.22f,Shape=5,Energy=2.8f,Local=true},c,.3f),Vector3.Up*3f,0,life),c);
        VfxBuild.Pillar(n,c.Palette,.6f,3f,0,.5f,E(c,1.2f));
    }
    /// <summary>Stun: sparks circle above the target's head.</summary>
    private static void Daze(VfxNode n,VfxContext c)
    {
        float life=Life(c,.9f);
        for(int i=0;i<5;i++){int k=i;Hold(VfxBuild.Glow(n,c.Palette,Vector3.Up*2.3f,.45f,0,life,E(c,2.6f),(p,t)=>{float a=n.Age*7+k*Mathf.Tau/5;p.Node.Position=new Vector3(Mathf.Cos(a)*.55f,2.3f+Mathf.Sin(a*2)*.08f,Mathf.Sin(a)*.55f);}),c);}
        Hold(VfxBuild.Slash(n,c.Palette,.6f,360,0,life,E(c,1.2f),.15f,2.3f,mode:3),c);
    }
    /// <summary>Fork: two bolts split away ahead of the struck target.</summary>
    private static void Fork(VfxNode n,VfxContext c)
    {
        foreach(float a in new[]{-.55f,.55f}){var to=new Vector3(Mathf.Sin(a)*3.2f,1.1f,-Mathf.Cos(a)*3.2f);VfxBuild.Lightning(n,c.Palette,Vector3.Up*1.1f,to,.06f,0,.22f,E(c,3.6f),1);VfxBuild.Glow(n,c.Palette,to,.9f,.02f,.16f,E(c,2.4f));}
    }
    /// <summary>Healing over time: green-gold motes drift up over a soft radiance.</summary>
    private static void Mend(VfxNode n,VfxContext c)
    {
        float life=Life(c,1.2f);float r=Math.Clamp(S(c),1.5f,3f);
        Hold(VfxBuild.Particles(n,Verdant,Emit(new Burst{Amount=30,Lifetime=1.2f,BoxHeight=.05f,EmitRadius=r,Direction=Vector3.Up,Spread=10,VelocityMin=.8f,VelocityMax=1.8f,Size=.2f,Shape=5,Energy=2.6f,Local=true},c,.3f),Vector3.Up*.2f,0,life),c);
        Hold(VfxBuild.Disc(n,4,Verdant,r,0,life,E(c,.9f),pattern:3,height:.07f),c);
        Hold(VfxBuild.Glow(n,Verdant,Vector3.Up*1.2f,1.8f,0,life,E(c,.9f)),c);
    }

    // ───────────────────────────── statuses (attached to an actor) ─────────────────────────────
    private static void StatusBurn(VfxNode n,VfxContext c)
    {
        var f=VfxBuild.Particles(n,c.Palette,new Burst{Amount=11,Lifetime=.6f,Explosiveness=0,OneShot=false,BoxHeight=.55f,EmitRadius=.3f,Direction=Vector3.Up,Spread=15,VelocityMin=.9f,VelocityMax=2f,Size=.8f,SizeEnd=.75f,Shape=FireShape,Energy=1.5f,Soot=Soot(c,.35f),Local=false},Vector3.Up*.9f,0,1);f.Loop=true;
        var e=VfxBuild.Particles(n,c.Palette,new Burst{Amount=8,Lifetime=.8f,Explosiveness=0,OneShot=false,BoxHeight=.6f,EmitRadius=.4f,Direction=Vector3.Up,Spread=30,VelocityMin=1,VelocityMax=2.5f,Size=.07f,Shape=0,Energy=3},Vector3.Up*1f,0,1);e.Loop=true;
    }
    private static void StatusFrozen(VfxNode n,VfxContext c)
    {
        // Crystals grip the body from the ground up; the victim stays visible between them.
        int count=VfxQuality.High?7:4;float turn=GD.Randf()*Mathf.Tau;
        foreach(var p in VfxBuild.Spikes(n,1,Ice,c.Palette.Mid,1.3f,Enumerable.Range(0,count).Select(i=>{float a=turn+i*Mathf.Tau/count+(GD.Randf()-.5f)*.5f;return (new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.42f+GD.Randf()*.16f),i%2==0?1.25f+GD.Randf()*.5f:.6f+GD.Randf()*.3f,.13f+GD.Randf()*.08f,.16f+GD.Randf()*.16f);}),0,.5f,.01f,outward:true))p.Loop=true;
        var mist=VfxBuild.Particles(n,c.Palette,new Burst{Amount=8,Lifetime=1f,Explosiveness=0,OneShot=false,EmitRadius=.6f,Direction=Vector3.Up,Spread=40,VelocityMin=.2f,VelocityMax=.5f,Size=.9f,SizeEnd=1.4f,Shape=2,Energy=.35f},Vector3.Up*.6f,0,1);mist.Loop=true;
    }
    private static void StatusBleed(VfxNode n,VfxContext c)
    {
        var d=VfxBuild.Particles(n,c.Palette,new Burst{Amount=6,Lifetime=.6f,Explosiveness=0,OneShot=false,BoxHeight=.5f,EmitRadius=.3f,Direction=Vector3.Down,Spread=20,VelocityMin=.5f,VelocityMax=1.2f,Gravity=10,Size=.12f,Shape=0,Energy=1.1f},Vector3.Up*1.2f,0,1);d.Loop=true;
    }
    private static void StatusMark(VfxNode n,VfxContext c)
    {
        var g=VfxBuild.Disc(n,4,c.Palette,.55f,0,1,1.8f,pattern:0,spin:1.5f,height:3.1f);g.Loop=true;
        var glow=VfxBuild.Glow(n,c.Palette,Vector3.Up*3.1f,.9f,0,1,1.6f);glow.Loop=true;
    }

    // ───────────────────────────── generic ─────────────────────────────
    private static void Burst(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));float big=Big(r);
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1f,Math.Min(r*1.8f,3.2f),0,.18f,E(c,3f*big));
        VfxBuild.Shockwave(n,c.Palette,r,0,.32f,E(c,2.2f*big),r>5?.1f:.22f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=18,Lifetime=.45f,EmitRadius=.3f,Spread=180,VelocityMin=3,VelocityMax=8,Gravity=6,Size=.14f,Shape=1,AlignVelocity=true,Energy=3},Vector3.Up*1f,0);
        Light(n,c,1.4f*big,Math.Min(r*3,12),.25f);
    }
    private static void GenericNova(VfxNode n,VfxContext c)=>(c.Element switch{"Frost"=>(Recipe)FrostNova,"Arcane"=>ArcaneNova,"Holy"=>HolyNova,"Fire"=>FireBurst,"Lightning"=>StormBurst,_=>Slam})(n,c);
    private static void GenericField(VfxNode n,VfxContext c)=>(c.Element switch{"Frost"=>(Recipe)Blizzard,"Arcane"=>ArcaneField,"Holy"=>Consecration,"Fire"=>FireField,"Lightning"=>StormField,_=>ArcaneField})(n,c);
    private static void GenericOrb(VfxNode n,VfxContext c)=>(c.Element switch{"Frost"=>(Recipe)Frostbolt,"Arcane"=>ArcaneBolt,"Holy"=>HolyBolt,"Fire"=>Fireball,"Lightning"=>SparkBolt,_=>Axe})(n,c);
    private static void GenericBeam(VfxNode n,VfxContext c)=>(c.Element=="Lightning"?(Recipe)LightningBeam:Disintegrate)(n,c);
    private static void Gather(VfxNode n,VfxContext c)=>GatherAt(n,c,Math.Max(1,S(c)),Math.Max(.2f,c.Duration));
    private static void GatherAt(VfxNode n,VfxContext c,float r,float d)
    {
        // A player's delayed cast pulls motes into the landing patch. Enemy
        // telegraphs alone have an uninterrupted border right up to impact.
        VfxBuild.Disc(n,4,c.Palette,r,0,d,E(c,1.25f),pattern:0,spin:1.9f,world:c.World);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=d,Explosiveness=.85f,Ring=true,
            EmitRadius=r*.88f,RingInner=r*.62f,Radial=-1.55f*r/(d*d),Orbit=.2f/d,
            Direction=Vector3.Up,Spread=10,VelocityMin=.15f/d,VelocityMax=.55f/d,
            Size=.12f,SizeEnd=.035f,AlignVelocity=true,Shape=1,Energy=1.5f},Vector3.Up*.14f,0);
    }
    /// <summary>Heavy ground warning for falling skills (Avalanche, Meteor): a gathering glow and a shadow
    /// that darkens as the mass approaches; <paramref name="rubble"/> adds pebbles and dust shaken loose from above.</summary>
    private static void Warning(VfxNode n,VfxContext c,float r,float d,bool rubble)
    {
        GatherAt(n,c,r,d);
        var shadow=VfxBuild.SolidMaterial(2,new Color(.05f,.04f,.04f),c.Palette.Mid,0);
        n.Add(new MeshInstance3D{Mesh=new PlaneMesh{Size=new Vector2(2,2)},MaterialOverride=shadow,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Position=Vector3.Up*.05f},0,d,null,(p,t)=>{p.Node.Scale=new Vector3(r*(.3f+.75f*t),1,r*(.3f+.75f*t));shadow.SetShaderParameter("alpha",.1f+.45f*t);});
        if(!rubble)return;
        var rock=new VfxPalette(new Color(.42f,.37f,.31f),new Color(.32f,.28f,.23f),new Color(.2f,.17f,.14f));
        VfxBuild.Particles(n,rock,new Burst{Amount=(int)(6*r),Lifetime=.7f,Explosiveness=0,OneShot=false,BoxHeight=.2f,EmitRadius=r*.75f,Direction=Vector3.Down,Spread=8,VelocityMin=4,VelocityMax=7,Gravity=18,Size=.2f,SizeEnd=.16f,Shape=3,Energy=.9f,Hot=.05f},Vector3.Up*7,0,Math.Max(.2f,d-.3f));
        Dust(n,c,r*.8f,d*.4f,(int)(3*r));
    }
    private static void StopEmitting(Node3D node){if(node is GpuParticles3D g)g.Emitting=false;else if(node is CpuParticles3D cpu)cpu.Emitting=false;}
    private static void Telegraph(VfxNode n,VfxContext c)
    {
        float r=Math.Max(1,S(c));float d=Math.Max(.3f,c.Duration);
        var warn=new VfxPalette(c.Palette.Hot,c.Palette.Mid,c.Palette.Cool);
        VfxBuild.Disc(n,9,warn,r,0,d,E(c,1.3f),world:c.World);
    }
    private static void Buff(VfxNode n,VfxContext c)
    {
        VfxBuild.Shell(n,c.Palette,Vector3.Up*1.1f,1.3f,0,.4f,E(c,2f),(p,t)=>p.Node.Scale=Vector3.One*(1+t*.5f));
        VfxBuild.Shockwave(n,c.Palette,3,0,.4f,E(c,2f),.2f);
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=24,Lifetime=.7f,Ring=true,EmitRadius=.9f,Direction=Vector3.Up,Spread=15,VelocityMin=2,VelocityMax=4,Size=.16f,Shape=0,Energy=2.6f},Vector3.Up*.2f,0);
        Light(n,c,1.2f,6,.4f);
    }
    private static void ShieldShell(VfxNode n,VfxContext c)
    {
        bool storm=c.Element=="Lightning";float r=1.5f*c.Scale;var at=Vector3.Up*1.1f;
        Hold(VfxBuild.Shell(n,c.Palette,at,r,0,.5f,E(c,storm?1.2f:1.9f),ice:c.Element=="Frost"),c);
        if(!storm)return;
        // Arcs hop across the surface from point to point.
        float next=0;
        n.Update+=(node,dt)=>
        {
            if(node.SinceRelease>=0||!c.Persistent&&node.Age>.35f)return;
            next-=dt;if(next>0)return;next=.1f+GD.Randf()*.16f;
            float a=GD.Randf()*Mathf.Tau,b=a+(GD.Randf()>.5f?1:-1)*(.6f+GD.Randf()*.8f);
            Vector3 On(float turn,float up)=>at+new Vector3(Mathf.Cos(turn)*Mathf.Sqrt(1-up*up),up,Mathf.Sin(turn)*Mathf.Sqrt(1-up*up))*r;
            var hop=new VfxNode();node.AddChild(hop);
            VfxBuild.Lightning(hop,c.Palette,On(a,GD.Randf()*1.2f-.4f),On(b,GD.Randf()*1.2f-.4f),.035f,0,.14f+GD.Randf()*.08f,E(c,3.4f),1);
        };
    }
    private static void Summon(VfxNode n,VfxContext c)
    {
        VfxBuild.Disc(n,4,c.Palette,2.2f,0,1.2f,E(c,2.2f),pattern:0,spin:2);
        VfxBuild.Pillar(n,c.Palette,.9f,4,0,.6f,E(c,2f));
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,3,0,.3f,E(c,3f));
        Light(n,c,1.6f,7,.5f);
    }
    private static void Consume(VfxNode n,VfxContext c)
    {
        VfxBuild.Glow(n,c.Palette,Vector3.Up*1.2f,2.4f,0,.2f,E(c,3.4f));
        VfxBuild.Shell(n,c.Palette,Vector3.Up*1.2f,1f,0,.25f,E(c,2.6f),(p,t)=>p.Node.Scale=Vector3.One*(.4f+t*1.4f));
        VfxBuild.Particles(n,c.Palette,new Burst{Amount=16,Lifetime=.4f,EmitRadius=.2f,Spread=180,VelocityMin=4,VelocityMax=8,Size=.16f,Shape=4,Energy=3},Vector3.Up*1.2f,0);
        Light(n,c,1.4f,5,.2f);
    }
}
