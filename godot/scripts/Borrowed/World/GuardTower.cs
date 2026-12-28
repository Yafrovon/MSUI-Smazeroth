using Godot;

namespace Arpg.Client.World;

// This WMO uses separate batches for the outside, the two inner wall
// courses and the staircase. Keep all collision and the original textures.
// A landing and its risers must switch together, independent of the camera.
internal sealed class GuardTower(Node3D building)
{
    private readonly record struct Section(float From,int Side=-1);
    private readonly List<(Node3D Draw,Section Piece)> _parts=[];
    private const float Deck=35.14f;
    private bool _open,_onDeck;
    private float _feet;

    internal bool HidesCitizen(Vector3 position)
    {
        if(!_open)return false;
        var p=building.ToLocal(position);
        return Mathf.Abs(p.Y-_feet)>3 && p.X*p.X+p.Z*p.Z<15*15;
    }
    internal int Hidden{get;private set;}
    internal bool Open=>_open;
    internal int Count=>_parts.Count;

    internal static GuardTower? Prepare(Node3D root)
    {
        if(!root.GetMeta("source_asset","").AsString().EndsWith("/buildings/guardtower/guardtower",StringComparison.Ordinal))return null;
        var meshes=PackGltf.FindNodes<MeshInstance3D>(root).Where(m=>m.Mesh!=null&&m.Mesh.ResourceName.Contains("wmo_m")).ToArray();
        if(meshes.Length!=38||meshes.Any(m=>m.Mesh is not ArrayMesh geometry||geometry.GetSurfaceCount()!=1||geometry.SurfaceGetPrimitiveType(0)!=Mesh.PrimitiveType.Triangles))return null;
        var tower=new GuardTower(root);
        foreach(var m in meshes)tower.PrepareBatch(m);
        foreach(var child in root.GetChildren().OfType<Node3D>().Where(n=>n.HasMeta("source_parent")))
            tower._parts.Add((child,new Section(child.Position.Y-2)));
        return tower;
    }

    private void PrepareBatch(MeshInstance3D node)
    {
        var mesh=node.Mesh;
        var name=mesh.ResourceName;
        int start=name.IndexOf("wmo_m",StringComparison.Ordinal)+5;
        int material=int.Parse(name[start..name.IndexOf('_',start)]);
        bool outside=name.Contains("_wt3");
        var box=node.GetAabb();
        if(outside&&material is not (19 or 11))
        {
            // Keep the approach road, foundation and retaining edge. The
            // external walls and their attached trim form a single shell.
            if(material is 6 or 9 or 16)return;
            _parts.Add((node,new Section(Deck)));
            return;
        }
        if(material==8){_parts.Add((node,new Section(Deck)));return;}
        bool wall=material is 10 or 12 or 17;
        if(!outside&&!wall&&box.Size.Y<1.5f){
            _parts.Add((node,new Section(box.Position.Y)));return;
        }
        using var arrays=mesh.SurfaceGetArrays(0);
        var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        var groups=new Dictionary<Section,List<int>>();
        void Add(Section section,int a,int b,int c)
        {
            if(!groups.TryGetValue(section,out var faces))groups.Add(section,faces=[]);
            faces.Add(a);faces.Add(b);faces.Add(c);
        }
        // Never separate adjacent treads by the individual vertex height.
        // Collect complete connected elements including UV seam duplicates.
        int[] parent=Enumerable.Range(0,v.Length).ToArray();
        int Find(int index)
        {
            while(index!=parent[index]){parent[index]=parent[parent[index]];index=parent[index];}
            return index;
        }
        var positions=new Dictionary<Vector3I,int>();
        for(int i=0;i<v.Length;i++){
            var key=(Vector3I)(v[i]*100).Round();
            if(!positions.TryAdd(key,i))parent[i]=positions[key];
        }
        for(int j=0;j<indices.Length;j+=3){
            int a=Find(indices[j]);
            parent[Find(indices[j+1])]=a;
            parent[Find(indices[j+2])]=a;
        }
        var baseY=Enumerable.Range(0,v.Length).GroupBy(Find).ToDictionary(g=>g.Key,g=>g.Min(i=>v[i].Y));
        // The outer parapet consists of eight separate spans. Keep complete
        // spans, including their crenellations, when looking across the deck.
        var spans=outside?Enumerable.Range(0,v.Length).GroupBy(Find).ToDictionary(g=>g.Key,g=>{
            var centre=g.Aggregate(new Aabb(v[g.Key],Vector3.Zero),(bounds,i)=>bounds.Expand(v[i])).GetCenter();
            return (16+Mathf.RoundToInt(Mathf.Atan2(centre.Z,centre.X)*8/Mathf.Pi))%16;
        }):null;
        for(int j=0;j<indices.Length;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            int side=-1;
            if(wall){
                // Group both triangles of each polygonal wall bay by the
                // midpoint of its two jambs, ignoring tessellation density.
                var u=v[a];var w=v[b];var z=v[c];
                var middle=new Aabb(u,Vector3.Zero).Expand(w).Expand(z).GetCenter();
                side=(16+Mathf.RoundToInt(Mathf.Atan2(middle.Z,middle.X)*8/Mathf.Pi))%16;
            }
            float low=baseY[Find(a)];
            if(outside){
                // Preserve the coping and deck lip on the camera side.
                bool parapet=material==19&&Mathf.Max(v[a].Y,Mathf.Max(v[b].Y,v[c].Y))>36;
                // Retain ground-level courtyard edging throughout the climb.
                Add(new Section(low<0?low:Deck,parapet?spans![Find(a)]:-1),a,b,c);
            }else Add(new Section(Mathf.Floor(low*2)*.5f,side),a,b,c);
        }
        if(groups.Count==1){_parts.Add((node,groups.Keys.First()));return;}
        int part=0;
        foreach(var (key,faces) in groups)
        {
            var draw=part++==0?node:new MeshInstance3D{Name="tower_section_"+_parts.Count,Transform=node.Transform};
            arrays[(int)Mesh.ArrayType.Index]=faces.ToArray();
            var piece=new ArrayMesh{ResourceName=name};
            piece.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            TerrainMeshes.CopySource(mesh,piece);
            draw.Mesh=piece;
            if(draw!=node)node.GetParent().AddChild(draw);
            _parts.Add((draw,key));
        }
    }

    public void Update(Vector3 point,Vector3 camera,List<ShaderMaterial> materials)
    {
        if(!building.Visible)return;
        var p=building.ToLocal(point);
        var flat=new Vector2(p.X,p.Z);
        var eye=building.ToLocal(camera);
        var view=new Vector2(eye.X-p.X,eye.Z-p.Z).Normalized();
        // The regular roof ray goes clear at the stair opening. Stay in
        // the same interior until the rider has actually emerged on deck.
        bool inside=flat.Length()<(_open?17:15.5f)&&p.Y>=-2&&p.Y<39.5f;
        _feet=p.Y;
        _onDeck=inside&&p.Y>=(_onDeck?33.3f:33.8f);
        if(!inside&&!_open)return;
        if(inside!=_open){
            _open=inside;
            foreach(var m in materials)m.SetShaderParameter("section_bridge",inside);
        }
        Hidden=0;
        foreach(var (draw,piece) in _parts)
        {
            bool show=true;
            if(inside){
                show=_onDeck||piece.From!=Deck&&piece.From<=p.Y+(draw.Visible?2.2f:1.8f);
                if(show&&piece.Side>=0&&(!_onDeck||piece.From==Deck)){
                    var outward=Vector2.FromAngle(piece.Side*Mathf.Pi/8);
                    show=outward.Dot(view)<(draw.Visible?.1f:-.1f);
                }
            }
            if(!show)Hidden++;
            if(draw.Visible!=show)draw.Visible=show;
        }
    }
}
