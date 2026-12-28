using Godot;
namespace Arpg.Client.World;

// WMO batches combine several rooms (and often every storey) by material.
// Give each connected architectural face a constant lookup address. The
// regular pack, source shading and physics bodies remain authoritative.
internal sealed class RoomSections(Node3D root)
{
    private const int Width=256;
    private readonly record struct Face(Aabb Box,Vector3 Normal,bool Exterior);
    private readonly List<Face> _faces=[];
    private readonly List<(Node3D Prop,Aabb Bounds,bool Mounted)> _props=[];
    private bool _openPlan;
    // XZ buckets hold exact floor triangles. A bounding box also covers
    // air beside a balcony, stair holes, courtyards and neighbouring wings.
    private readonly record struct Surface(Vector3 A,Vector3 B,Vector3 C,int Slot);
    private readonly Dictionary<Vector2I,List<Surface>> _floor=[];
    private static Vector2I Cell(Vector3 p)=>(Vector2I)(Plan(p)/5).Floor();

    internal bool Supports(Vector3 local,float tolerance,bool visibleOnly=false)=>
        SupportSlot(local,tolerance,visibleOnly)>=0;

    // The collision ramp can ride half a yard above separate visible
    // treads. Test the width of the feet across the gaps between risers.
    internal bool Footing(Vector3 p,bool visibleOnly=false)=>
        Supports(p,.6f,visibleOnly)||Supports(p+Vector3.Right*.22f,.6f,visibleOnly)||
        Supports(p+Vector3.Left*.22f,.6f,visibleOnly)||Supports(p+Vector3.Forward*.22f,.6f,visibleOnly)||
        Supports(p+Vector3.Back*.22f,.6f,visibleOnly);

    // On an open stair or gallery the overhead ray may clear the eave.
    // Stay inside while on a raised walk over another floor of this WMO.
    internal bool RaisedWalk(Vector3 local)=>Footing(local)&&
        SupportSlot(local-Vector3.Up*14,11,false)>=0;

    private int SupportSlot(Vector3 local,float tolerance,bool visibleOnly)
    {
        if(!_floor.TryGetValue(Cell(local),out var surfaces))return -1;
        foreach(var f in surfaces)
        {
            if(visibleOnly&&_mask[f.Slot]!=0)continue;
            var a=Plan(f.B-f.A);var b=Plan(f.C-f.A);var p=Plan(local-f.A);
            float det=a.Cross(b);
            float u=p.Cross(b)/det,v=a.Cross(p)/det;
            if(u<-.001f||v<-.001f||u+v>1.001f)continue;
            float y=f.A.Y+u*(f.B.Y-f.A.Y)+v*(f.C.Y-f.A.Y);
            if(Mathf.Abs(y-local.Y)<=tolerance)return f.Slot;
        }
        return -1;
    }

    // Whole cities contain unrelated streets and buildings in one mesh.
    // They use a local focus over their normal volume/connected floor cut.
    internal static bool Compound(string path)=>path.EndsWith("/stormwind/stormwind")||
        path.EndsWith("/bootybay")||path.EndsWith("/darnassis/darnassis")||
        path.EndsWith("/ogrimmar/ogrimmar")||path.EndsWith("/ironforge/ironforge")||
        path.EndsWith("/undercity/undercity")||path.Contains("/thunderbluff/");

    internal static bool Building(string path)=>!path.Contains("bridge")&&!path.EndsWith("/thandolspan")&&
        (path.Contains("buildings/")||path.Contains("/humanruinedbuildings/")||
         path.Contains("/collidabledoodads/silithus/nightelf")||path.EndsWith("/elventowersilithus01")||
         path.Contains("/collidabledoodads/")&&path.Contains("tent"));

    // Some open-sided inns, houses and towers have only outdoor batches.
    // Avoid treating every gate, wall, ruin fragment or raised road as a room.
    private static bool OpenBuilding(string path)
    {
        string name=path[(path.LastIndexOf('/')+1)..];
        return OpenNames.Any(name.Contains);
    }
    private static readonly string[] OpenNames=["inn","story","house","tower","keep","hut","lodge","barracks","tavern",
            "tent","stable","lumbermill","blacksmith","kennel","shop","pagoda","tepee",
            "greenhouse","mausoleum","shrine","hotel","outpost","building","fortress",
            "goblinbld","ziggurat","lorderonzeppelin","pigfarm","grimbatol","shipyard"];
    private readonly List<(MeshInstance3D Draw,Mesh Original,ArrayMesh Open)> _meshes=[];
    private byte[] _mask=[];
    private ImageTexture? _state;
    private float _deck;
    private bool _active;
    internal float FocusHeight {get;private set;}
    private MeshInstance3D? _backing;
    private bool _inn;
    // Source-local extent of both connected stair flights and their shared
    // landing. The bar shelves are at landing height on the opposite wall.
    private bool InnStair(Vector3 p)=>_inn&&p.X is >-14.6f and <-4.35f&&p.Z is >-15.1f and <-4.55f;
    private Aabb _bounds;
    private float _base=float.PositiveInfinity;
    private Vector3 _feet;
    internal bool HasFloor {get;private set;}
    // An open shelter over sloping terrain has no lower storey. Backing
    // the stairwell there would replace a real outdoor path with shadow.
    internal bool TerrainBacked=>_openPlan&&!HasFloor;
    internal bool Reaches(Vector3 point)=>root.ToLocal(point).Y+3.25f>=_base;
    public int Hidden {get;private set;}
    public int Count=>_faces.Count;
    private static Vector2 Plan(Vector3 p)=>new(p.X,p.Z);

    internal static RoomSections? Prepare(Node3D root)
    {
        var path=root.GetMeta("source_asset","").AsString();
        if(!Building(path)||Compound(path))return null;
        var draws=PackGltf.FindNodes<MeshInstance3D>(root).Where(m=>m.Mesh?.ResourceName.Contains("wmo_m")==true).ToList();
        bool openPlan=!draws.Any(d=>d.Mesh.ResourceName.Contains("_wt2"));
        if(draws.Count==0||openPlan&&!OpenBuilding(path)||
           draws.Any(d=>d.Mesh is not ArrayMesh mesh||mesh.GetSurfaceCount()!=1||
               mesh.SurfaceGetPrimitiveType(0)!=Mesh.PrimitiveType.Triangles||
               mesh.SurfaceGetArrayIndexLen(0)==0||mesh.ResourceName.Contains("_va1")))return null;
        var rooms=new RoomSections(root){_inn=path.EndsWith("/goldshireinn"),_openPlan=openPlan};
        foreach(var draw in draws)rooms.Split(draw);
        if(rooms._floor.Count==0)return null;
        foreach(var node in root.GetChildren().OfType<Node3D>().Where(n=>n.HasMeta("source_parent")&&n.Visible))
            {
                var box=new Aabb(node.Position,Vector3.Zero);
                foreach(var mesh in PackGltf.FindNodes<MeshInstance3D>(node))
                {
                    var local=mesh.Transform;
                    for(var parent=mesh.GetParent();parent!=root;parent=parent.GetParent())
                        if(parent is Node3D spatial)local=spatial.Transform*local;
                    box=box.Merge(local*mesh.GetAabb());
                }
                string asset=node.GetMeta("source_asset","").AsString();
                rooms._props.Add((node,box,asset.Contains("drapery")||asset.Contains("banner")||asset.Contains("bust")||asset.Contains("wall")));
            }
        rooms._mask=new byte[((rooms.Count+Width-1)/Width)*Width];
        return rooms;
    }

    private void Split(MeshInstance3D draw)
    {
        var mesh=draw.Mesh;
        bool exterior=!_openPlan&&mesh.ResourceName.Contains("_wt3")&&!mesh.ResourceName.Contains("_lit");
        var local=draw.Transform;
        for(var parent=draw.GetParent();parent!=root;parent=parent.GetParent())
            if(parent is Node3D node)local=node.Transform*local;
        using var arrays=mesh.SurfaceGetArrays(0);
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var points=vertices.Select(v=>local*v).ToArray();
        var keys=points.Select(p=>(Vector3I)(p*100).Round()).ToArray();
        var normals=new Vector3[indices.Length/3];
        var parents=Enumerable.Range(0,normals.Length).ToArray();
        int Find(int i)
        {
            while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}
            return i;
        }
        // Weld UV/light seams for connectivity only. Corners and door
        // returns remain separate from the broad planes beside them.
        // A 15-degree weld joins every bay around a circular tower into
        // one wall, so clearing the front would erase the far side too.
        var seams=new Dictionary<(Vector3I,Vector3I),int>();
        for(int i=0;i<normals.Length;i++)
        {
            var a=points[indices[3*i]];
            var cross=(points[indices[3*i+2]]-a).Cross(points[indices[3*i+1]]-a);
            normals[i]=cross.Normalized();
            for(int e=0;e<3;e++)
            {
                var p=keys[indices[3*i+e]];var q=keys[indices[3*i+(e+1)%3]];
                if(seams.TryGetValue((q,p),out int other)&&normals[other].Dot(normals[i])>.9995f)
                    parents[Find(i)]=Find(other);
                seams[(p,q)]=i;
            }
        }
        var slots=new Dictionary<int,int>();
        var uv=new Vector2[indices.Length];
        for(int i=0;i<indices.Length;i++)
        {
            int owner=Find(i/3);
            var p=points[indices[i]];
            if(!slots.TryGetValue(owner,out int slot))
            {
                slots[owner]=slot=Count;
                _faces.Add(new Face(new Aabb(p,Vector3.Zero),normals[owner],exterior));
            }
            var f=_faces[slot];
            _faces[slot]=f with{Box=f.Box.Expand(p)};
            if(i%3==0&&normals[i/3].Y>.62f)
            {
                var surface=new Surface(p,points[indices[i+1]],points[indices[i+2]],slot);
                var bounds=new Aabb(p,Vector3.Zero).Expand(surface.B).Expand(surface.C);
                var lo=Cell(bounds.Position);var hi=Cell(bounds.End);
                for(int x=lo.X;x<=hi.X;x++)
                for(int z=lo.Y;z<=hi.Y;z++)
                {
                    var key=new Vector2I(x,z);
                    if(!_floor.TryGetValue(key,out var list))_floor.Add(key,list=[]);
                    list.Add(surface);
                }
            }
            // Texel addresses, independent of final texture height.
            uv[i]=new Vector2(slot%Width+.5f,slot/Width+.5f);
        }
        foreach(int slot in slots.Values)
        {
            var f=_faces[slot];
            _base=Mathf.Min(_base,f.Box.Position.Y);
            _bounds=_bounds.Merge(f.Box);
        }
        T[] Expand<T>(T[] input)=>indices.Select(i=>input[i]).ToArray();
        arrays[(int)Mesh.ArrayType.Vertex]=Expand(vertices);
        arrays[(int)Mesh.ArrayType.Normal]=Expand(arrays[(int)Mesh.ArrayType.Normal].AsVector3Array());
        arrays[(int)Mesh.ArrayType.TexUV]=Expand(arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array());
        if(arrays[(int)Mesh.ArrayType.Color].VariantType!=Variant.Type.Nil)
            arrays[(int)Mesh.ArrayType.Color]=Expand(arrays[(int)Mesh.ArrayType.Color].AsColorArray());
        arrays[(int)Mesh.ArrayType.Tangent]=default;
        arrays[(int)Mesh.ArrayType.TexUV2]=uv;
        arrays[(int)Mesh.ArrayType.Index]=default;
        var piece=new ArrayMesh{ResourceName=mesh.ResourceName};
        piece.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        TerrainMeshes.CopySource(mesh,piece);
        _meshes.Add((draw,mesh,piece));
    }

    internal bool HidesCitizen(Vector3 point)
    {
        if(!_active)return false;
        var p=root.ToLocal(point);
        float height=Mathf.Abs(p.Y-_deck);
        if(height>3&&_bounds.Grow(.5f).HasPoint(p))return true;
        // An outdoor vendor on the hillside can be closer in height than
        // the next storey. Don't leave their label above the cleared snow.
        return HasFloor&&height>2.1f&&Plan(p-_feet).LengthSquared()<24*24&&!Footing(p);
    }

    internal void Update(bool active,Vector3 position,Vector3 camera,List<ShaderMaterial> materials)
    {
        if(!_active&&!active)return;
        var feet=root.ToLocal(position);
        var eye=root.ToLocal(camera);
        var view=Plan(eye-feet).Normalized();
        if(active)
        {
            // Track the walking surface continuously through ramps and long
            // spiral stairs. Never snap to a floor in a different wing.
            _deck=feet.Y;
            _feet=feet;
            HasFloor=Footing(feet);
            FocusHeight=position.Y;
            float ceiling=_deck+3.25f;
            int standing=SupportSlot(feet,.45f,false);
            var chest=feet+Vector3.Up*1.15f;
            float grade=Mathf.Max(0,eye.Y-feet.Y)/Mathf.Max(1,Plan(eye-feet).Length());
            bool changed=false;
            Hidden=0;
            for(int i=0;i<Count;i++)
            {
                var face=_faces[i];var box=face.Box;
                // A veranda or tower deck can be tagged as exterior even
                // when the rest of the occupied floor is tagged interior.
                // A pitched roof can slope down past the landing. Only
                // protect it if it is actually underfoot, not for crossing
                // the floor height somewhere at the edge of its bounds.
                bool walking=face.Normal.Y>.62f&&box.Position.Y<=_deck+1.65f&&
                    box.End.Y>=_deck-3.2f&&(!face.Exterior||box.End.Y<_deck+1.65f);
                bool hide=!walking&&(face.Exterior?box.End.Y>_deck+1.2f:
                    !TerrainBacked&&(box.Position.Y>ceiling||box.Position.Y>_deck+2.1f&&Mathf.Abs(face.Normal.Y)>.6f));
                // Retire a lower storey's wall as a whole. Keep stair
                // risers, newel posts and the descending tread silhouettes.
                if(_inn&&_deck>6)
                {
                    if(box.End.Y<6.7f&&!InnStair(box.GetCenter()))hide=true;
                    // Close the return at the stairwell when seen edge-on from
                    // a bedroom. The outer glass and plaster share the return.
                    bool jamb=box.GetCenter() is {X: <-13.6f and >-16.3f,Z:<-5f}&&box.Size.Y>1&&
                        Mathf.Abs(face.Normal.X)>.8f&&box.Position.Y<7.4f;
                    bool window=box.GetCenter() is {X: >-15.5f and <-14.0f,Y: >7.6f and <12,Z: >-11.7f and <-7};
                    if(feet.Z>-4.5f&&eye.Z<-5&&(jamb||window))hide=true;
                }
                if(box.End.Y<_deck+.15f&&box.Position.Y<_deck-2.8f&&
                    box.Size.Y>2.5f&&Mathf.Abs(face.Normal.Y)<.25f)hide=true;
                // Keep both treads and risers while climbing, including intermediate landings.
                if(!hide&&!walking&&box.End.Y>feet.Y+1.2f&&Mathf.Abs(face.Normal.Y)<.98f)
                {
                    float facing=Plan(face.Normal).Dot(view)+grade*face.Normal.Y;
                    if(Mathf.Abs(facing)>.08f)
                    {
                        float distance=face.Normal.Dot(box.GetCenter()-feet)/facing;
                        float margin=_mask[i]>0?.55f:0;
                        var intercept=view*distance-Plan(box.GetCenter()-feet);
                        var extents=Plan(box.Size)*.5f;
                        bool crosses=Mathf.Abs(intercept.X)<extents.X+3+margin&&Mathf.Abs(intercept.Y)<extents.Y+3+margin;
                        hide=crosses&&distance>-.15f-margin&&distance*grade<box.End.Y-feet.Y+margin;
                    }
                }
                // Curved roofs and long ramps may wrap around a corner.
                // The representative face normal alone is then insufficient.
                if(!hide&&box.End.Y>chest.Y&&box.Grow(.18f).IntersectsSegment(chest,eye))
                    hide=true;
                if(i==standing)hide=false;
                byte value=hide?(byte)255:(byte)0;
                if(value!=_mask[i]){changed=true;_mask[i]=value;}
                if(hide)Hidden++;
            }
            if(changed||_state==null)
            {
                using var image=Image.CreateFromData(Width,_mask.Length/Width,false,Image.Format.R8,_mask);
                if(_state==null)_state=ImageTexture.CreateFromImage(image);else _state.Update(image);
            }
        }
        foreach(var (node,box,mounted) in _props)
        {
            var delta=Plan(box.GetCenter()-feet);
            float along=delta.Dot(view);
            float radius=Plan(box.Size).Length()*.5f;
            float margin=node.Visible?0:.45f;
            float pitch=(eye.Y-feet.Y)/Mathf.Max(1,Plan(eye-feet).Length());
            bool inFront=along>0&&Mathf.Abs(delta.Cross(view))<radius+(mounted?3:.65f)+margin
                &&box.End.Y>feet.Y+1+(along-radius-margin)*pitch;
            bool lower=_inn&&_deck>6?node.Position.Y<6.5f&&!InnStair(node.Position):box.End.Y<_deck-2.5f||!mounted&&node.Position.Y<_deck-3;
            bool show=!active||box.Position.Y<_deck+3.05f&&!lower&&!inFront;
            if(show!=node.Visible)node.Visible=show;
        }
        if(active&&!TerrainBacked)
        {
            // Some WMO footprints have actual holes in the underlying ADT.
            // Back those openings below the deepest shaded stair tread.
            if(_backing==null)
            {
                _backing=new MeshInstance3D{Mesh=new PlaneMesh{Size=Plan(_bounds.Size)+Vector2.One*3},
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                    MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                        AlbedoColor=new Color("151110"),DisableFog=true}};
                root.AddChild(_backing);
            }
            _backing.Position=_bounds.GetCenter() with{Y=_deck-3.5f};
        }
        if(_backing!=null&&_backing.Visible!=(active&&!TerrainBacked))_backing.Visible=active&&!TerrainBacked;
        if(active==_active)return;
        _active=active;
        foreach(var (draw,original,open) in _meshes)
        {
            var material=draw.GetSurfaceOverrideMaterial(0);
            draw.Mesh=active?open:original;
            draw.SetSurfaceOverrideMaterial(0,material);
        }
        foreach(var material in materials)
        {
            material.SetShaderParameter("section_bridge",active);
            if(material.GetShaderParameter("wmo_batch").AsInt32()==0)continue;
            material.SetShaderParameter("room_sections",active);
            material.SetShaderParameter("architecture_state",active?(Variant)_state!:default);
        }
    }
}
