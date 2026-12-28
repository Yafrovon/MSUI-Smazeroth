using System.Buffers.Binary;
using System.Text.Json;
using Godot;

namespace Arpg.Client.World;

// The land writer emits one untransformed triangle mesh per chunk. Supply the
// four attributes used by the terrain shaders directly. Skipping glTF scene,
// animation, tangent and PBR import is safe only for this exact layout.
internal static class TerrainMeshes
{
    // Flat exports have exactly one surface per mesh. The source material
    // supplies texture and blend metadata only. Attaching it would allocate
    // an unused StandardMaterial3D renderer handle on the streaming worker
    // just before the terrain or world shader replaces it.
    private const string SourceKey="flat_source_material";
    internal static Material? Source(Mesh mesh,int index)
    {
        if(index==0&&mesh.HasMeta(SourceKey))return mesh.GetMeta(SourceKey).AsGodotObject() as Material;
        return mesh.SurfaceGetMaterial(index);
    }
    internal static void CopySource(Mesh from,ArrayMesh to)
    {
        if(from.HasMeta(SourceKey))to.SetMeta(SourceKey,from.GetMeta(SourceKey));
        else to.SurfaceSetMaterial(0,from.SurfaceGetMaterial(0));
    }

    internal static void CheckBindings(RegionScene tile)
    {
        int splats=0,models=0,textured=0;
        foreach(var node in PackGltf.FindNodes<MeshInstance3D>(tile))
        {
            if(node.Mesh is not {} mesh||!mesh.HasMeta(SourceKey))continue;
            if(mesh.GetSurfaceCount()!=1||Source(mesh,0) is not StandardMaterial3D source||
               node.GetActiveMaterial(0) is not ShaderMaterial {Shader:not null} live)
                throw new InvalidDataException("Missing streamed material "+node.Name);
            if(tile.Terrain.IsAncestorOf(node))
            {
                if(live.GetShaderParameter("alpha_atlas").AsGodotObject() is not Texture2D||
                   live.GetShaderParameter("layer0").AsGodotObject() is not Texture2D)
                    throw new InvalidDataException("Missing terrain layer "+source.ResourceName);
                splats++;
            }
            else
            {
                if(live.ResourceName!=source.ResourceName||
                   live.GetShaderParameter("tint").AsColor()!=source.AlbedoColor||
                   source.AlbedoTexture!=null&&live.GetShaderParameter("albedo_texture").AsGodotObject()!=source.AlbedoTexture)
                    throw new InvalidDataException("Changed placement material "+source.ResourceName);
                models++;
                if(source.AlbedoTexture!=null)textured++;
            }
        }
        GD.Print($"[bindings] {tile.Name} terrain={splats} placements={models} textured={textured}");
    }

    private readonly record struct Attribute(int At,int Step,int Count);

    internal static Node3D? Read(string path,HashSet<string> splats,CancellationToken cancellation,
        Action<Vector3[]> addCollision)
    {
        // Do not publish partial chunks if a later primitive requires the
        // general importer. The same positions feed collision and rendering.
        var chunks=new List<Vector3[]>();
        var scene=ReadFlat(path,splats,cancellation,chunks);
        if(scene==null)return null;
        try
        {
            if(OS.GetCmdlineUserArgs().Contains("--check-terrain"))
            {
                int index=0;
                CollisionMeshReader.Read(path,expected=>
                {
                    if(index>=chunks.Count||!expected.AsSpan().SequenceEqual(chunks[index]))
                        throw new InvalidDataException($"Terrain collision mismatch at {path} chunk {index}");
                    index++;
                });
                if(index!=chunks.Count)throw new InvalidDataException("Extra terrain collision at "+path);
                GD.Print($"[ground-match] chunks={index} triangles={chunks.Sum(c=>c.Length/3)}");
            }
            foreach(var faces in chunks)addCollision(faces);
            return scene;
        }
        catch{scene.Free();throw;}
    }

    // The placement exporter uses the same flat scene layout, with optional
    // vertex colour instead of a second UV set. Keep the material paths separate.
    internal static Node3D? ReadFlat(string path,HashSet<string>? splats,CancellationToken cancellation,
        List<Vector3[]>? terrainChunks=null)
    {
        bool prop=splats==null;
        var bytes=File.ReadAllBytes(path);
        if(bytes.Length<28||UseInt(0)!=0x46546c67||UseInt(4)!=2||UseInt(16)!=0x4e4f534a)return null;
        int header=UseInt(12);
        if(header<0||header>bytes.Length-28||UseInt(24+header)!=0x004e4942)return null;
        int bin=header+28;
        int UseInt(int at)=>BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at));
        float F(int at)=>BitConverter.Int32BitsToSingle(UseInt(at));
        using var document=JsonDocument.Parse(bytes.AsMemory(20,header));
        var g=document.RootElement;
        if(!g.TryGetProperty("scenes",out var scenes)||scenes.GetArrayLength()!=1||
            g.TryGetProperty("animations",out _)||g.TryGetProperty("extensionsRequired",out _))return null;
        if(prop&&(g.TryGetProperty("skins",out _)||g.TryGetProperty("extensionsUsed",out var used)&&
            used.EnumerateArray().Any(e=>e.GetString()!="KHR_materials_unlit")))return null;
        var nodes=g.GetProperty("nodes").EnumerateArray().ToArray();
        var meshes=g.GetProperty("meshes").EnumerateArray().ToArray();
        var materials=g.GetProperty("materials").EnumerateArray().ToArray();
        var accessors=g.GetProperty("accessors").EnumerateArray().ToArray();
        var views=g.GetProperty("bufferViews").EnumerateArray().ToArray();
        static int Optional(JsonElement obj,string key,int fallback=0)=>obj.TryGetProperty(key,out var value)?value.GetInt32():fallback;
        bool ReadAttribute(int index,string type,int format,int width,out Attribute result)
        {
            result=default;
            if((uint)index>=accessors.Length)return false;
            var a=accessors[index];
            if(a.GetProperty("type").GetString()!=type||Optional(a,"componentType")!=format||
                a.TryGetProperty("sparse",out _)||!a.TryGetProperty("bufferView",out var view))return false;
            var v=views[view.GetInt32()];
            int step=Optional(v,"byteStride",width),n=Optional(a,"count"),offset=Optional(a,"byteOffset");
            long end=offset+(n-1L)*step+width,at=bin+(long)Optional(v,"byteOffset");
            if(n<=0||offset<0||step<width||at<bin||Optional(v,"buffer")!=0||
                end>Optional(v,"byteLength")||at+end>bytes.Length)return false;
            result=new((int)at+offset,step,n);
            return true;
        }
        Node3D? root=new Node3D();
        try
        {
            var palette=new Dictionary<string,StandardMaterial3D>();
            var placement=prop?new StaticPlacement(g,bytes,bin):null;
            bool verify=OS.GetCmdlineUserArgs().Contains(prop?"--check-placement":"--check-terrain");
            float maxError=0;
            // Each upload copies these arrays into native packed buffers. Keep
            // only the separate collision faces after processing a chunk.
            Vector3[] v=[],normals=[];
            Vector2[] tiles=[],atlas=[];
            int[] indices=[];
            foreach(var nodeId in scenes[0].GetProperty("nodes").EnumerateArray())
            {
                cancellation.ThrowIfCancellationRequested();
                var node=nodes[nodeId.GetInt32()];
                if(node.EnumerateObject().Any(k=>k.Name!="mesh"))return null;
                var mesh=meshes[node.GetProperty("mesh").GetInt32()];
                var list=mesh.GetProperty("primitives");
                if(list.GetArrayLength()!=1)return null;
                var primitive=list[0];
                if(Optional(primitive,"mode",4)!=4||!primitive.TryGetProperty("material",out var mat))return null;
                string? name=materials[mat.GetInt32()].GetProperty("name").GetString();
                if(name==null||(!prop&&!splats!.Contains(name)))return null;
                if(prop&&(primitive.TryGetProperty("targets",out _)||mesh.TryGetProperty("weights",out _)))return null;
                var attrs=primitive.GetProperty("attributes");
                bool colored=prop&&attrs.TryGetProperty("COLOR_0",out _);
                Attribute uv2=default,color=default;
                if(attrs.EnumerateObject().Count()!=(prop&&!colored?3:4)||
                    !ReadAttribute(Optional(attrs,"POSITION",-1),"VEC3",5126,12,out var pos)||
                    !ReadAttribute(Optional(attrs,"NORMAL",-1),"VEC3",5126,12,out var normal)||
                    !ReadAttribute(Optional(attrs,"TEXCOORD_0",-1),"VEC2",5126,8,out var uv)||
                    (!prop&&!ReadAttribute(Optional(attrs,"TEXCOORD_1",-1),"VEC2",5126,8,out uv2))||
                    (colored&&(!ReadAttribute(Optional(attrs,"COLOR_0"),"VEC4",5121,4,out color)||
                        !accessors[Optional(attrs,"COLOR_0")].TryGetProperty("normalized",out var norm)||!norm.GetBoolean()))||
                    (!ReadAttribute(Optional(primitive,"indices",-1),"SCALAR",5123,2,out var faces)&&
                     (!prop||!ReadAttribute(Optional(primitive,"indices",-1),"SCALAR",5125,4,out faces)))||
                    faces.Count%3!=0||pos.Count!=normal.Count||pos.Count!=uv.Count||
                    (!prop&&pos.Count!=uv2.Count)||(colored&&pos.Count!=color.Count))return null;
                bool wide=accessors[Optional(primitive,"indices")].GetProperty("componentType").GetInt32()==5125;
                var colors=colored?new Color[pos.Count]:Array.Empty<Color>();
                if(v.Length!=pos.Count)
                {
                    v=new Vector3[pos.Count];normals=new Vector3[pos.Count];
                    tiles=new Vector2[pos.Count];
                    if(!prop)atlas=new Vector2[pos.Count];
                }
                if(indices.Length!=faces.Count)indices=new int[faces.Count];
                for(int i=0;i<v.Length;i++)
                {
                    int p=pos.At+i*pos.Step,n=normal.At+i*normal.Step,t=uv.At+i*uv.Step,b=uv2.At+i*uv2.Step;
                    v[i]=new(F(p),F(p+4),F(p+8));
                    normals[i]=new Vector3(F(n),F(n+4),F(n+8)).Normalized();
                    tiles[i]=new(F(t),F(t+4));
                    if(!prop)atlas[i]=new(F(b),F(b+4));
                    if(colored){
                        int k=color.At+i*color.Step;
                        colors[i]=new(bytes[k]/255f,bytes[k+1]/255f,bytes[k+2]/255f,bytes[k+3]/255f);
                    }
                }
                for(int j=0;j<indices.Length;j++)
                {
                    int at=faces.At+j*faces.Step;
                    int index=wide?UseInt(at):BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at));
                    if((uint)index>=v.Length)return null;
                    // glTF is counterclockwise, the engine uses clockwise fronts.
                    indices[j/3*3+(2-j%3)]=index;
                }
                if(terrainChunks!=null)
                {
                    // The render buffer reverses ABC to CBA. The CPU reader
                    // uses ACB, including the same first vertex per triangle.
                    var ground=new Vector3[indices.Length];
                    for(int j=0;j<indices.Length;j+=3)
                    {
                        ground[j]=v[indices[j+2]];
                        ground[j+1]=v[indices[j]];
                        ground[j+2]=v[indices[j+1]];
                    }
                    terrainChunks.Add(ground);
                }
                using var arrays=new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                arrays[(int)Mesh.ArrayType.Vertex]=v;
                arrays[(int)Mesh.ArrayType.Normal]=normals;
                arrays[(int)Mesh.ArrayType.TexUV]=tiles;
                if(!prop)arrays[(int)Mesh.ArrayType.TexUV2]=atlas;
                if(colored)arrays[(int)Mesh.ArrayType.Color]=colors;
                arrays[(int)Mesh.ArrayType.Index]=indices;
                var surface=new ArrayMesh{ResourceName=mesh.GetProperty("name").GetString()!};
                surface.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
                if(verify)
                {
                    // Check the uploaded geometry directly against the GLB inputs.
                    // The old tangent-compressed normals are not a reliable reference.
                    using var upload=surface.SurfaceGetArrays(0);
                    if(!upload[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(v)||
                       !upload[(int)Mesh.ArrayType.Index].AsInt32Array().SequenceEqual(indices)||
                       !upload[(int)Mesh.ArrayType.TexUV].AsVector2Array().SequenceEqual(tiles)||
                       (!prop&&!upload[(int)Mesh.ArrayType.TexUV2].AsVector2Array().SequenceEqual(atlas)))
                        throw new InvalidDataException("Terrain upload changed the source geometry or UVs");
                    var uploaded=upload[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    for(int i=0;i<normals.Length;i++)
                        maxError=Math.Max(maxError,normals[i].DistanceTo(uploaded[i]));
                    if(colored){
                        var values=upload[(int)Mesh.ArrayType.Color].AsColorArray();
                        for(int i=0;i<v.Length;i++)if(values[i].ToRgba32()!=colors[i].ToRgba32())
                            throw new InvalidDataException("Vertex colour changed on upload");
                    }
                    if(!(maxError<.0002f))throw new InvalidDataException($"Terrain source normal error {maxError}");
                }
                StandardMaterial3D? material;
                if(placement!=null){
                    material=placement.MaterialAt(mat.GetInt32(),materials[mat.GetInt32()],colored);
                    if(material==null)return null;
                }else if(!palette.TryGetValue(name,out material))
                    palette[name]=material=new StandardMaterial3D{ResourceName=name};
                surface.SetMeta(SourceKey,material);
                root.AddChild(new MeshInstance3D{Mesh=surface,Name=surface.ResourceName});
            }
            if(verify&&!prop)GD.Print($"[terrain-source] upload normal error {maxError}");
            var complete=root;root=null;return complete;
        }
        finally{root?.Free();}
    }

    internal static void Compare(Node3D built,string path,string tile)
    {
        var baseline=PackGltf.LoadScene(path,Path.GetDirectoryName(path)!,cache:false);
        try
        {
            var source=PackGltf.FindNodes<MeshInstance3D>(baseline).ToArray();
            var direct=PackGltf.FindNodes<MeshInstance3D>(built).ToArray();
            if(direct.Length!=source.Length)throw new InvalidDataException("Terrain chunk count changed");
            int triangles=0;
            float positionError=0,normalError=0,textureError=0;
            int changedNormals=0;
            for(int i=0;i<source.Length;i++)
            {
                var old=source[i].Mesh;var current=direct[i].Mesh;
                if(old.SurfaceGetMaterial(0).ResourceName!=Source(current,0)?.ResourceName)
                    throw new InvalidDataException("Splat assignment changed at "+i);
                using var a=old.SurfaceGetArrays(0);
                using var b=current.SurfaceGetArrays(0);
                var aIndices=a[(int)Mesh.ArrayType.Index].AsInt32Array();
                var bIndices=b[(int)Mesh.ArrayType.Index].AsInt32Array();
                if(aIndices.Length!=bIndices.Length)throw new InvalidDataException("Terrain triangle count changed");
                var aPos=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var bPos=b[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var aNormals=a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var bNormals=b[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var aUv=a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                var bUv=b[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                var aAtlas=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                var bAtlas=b[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                for(int j=0;j<aIndices.Length;j+=3)
                {
                    // Native glTF quantizes attributes and can rotate a
                    // triangle. Compare the closest start in the same winding.
                    int shift=0;
                    float best=float.PositiveInfinity;
                    for(int offset=0;offset<3;offset++)
                    {
                        float d=aPos[aIndices[j]].DistanceSquaredTo(bPos[bIndices[j+offset]]);
                        if(d<best){best=d;shift=offset;}
                    }
                    for(int k=0;k<3;k++)
                    {
                        int x=aIndices[j+k],y=bIndices[j+(shift+k)%3];
                        positionError=Math.Max(positionError,aPos[x].DistanceTo(bPos[y]));
                        normalError=Math.Max(normalError,aNormals[x].DistanceTo(bNormals[y]));
                        textureError=Math.Max(textureError,Math.Max(aUv[x].DistanceTo(bUv[y]),aAtlas[x].DistanceTo(bAtlas[y])));
                        if(aNormals[x].DistanceTo(bNormals[y])>.0005f)changedNormals++;
                        if(!(positionError<.01f&&textureError<.00005f))
                            throw new InvalidDataException($"Terrain difference in {tile} chunk={i} vertex={j+k} pos={aPos[x]}/{bPos[y]} normal={aNormals[x]}/{bNormals[y]} uv={aUv[x]}/{bUv[y]} atlas={aAtlas[x]}/{bAtlas[y]}");
                    }
                    triangles++;
                }
            }
            GD.Print($"[terrain-match] {tile} chunks={source.Length} triangles={triangles} position={positionError} normal={normalError} differingCorners={changedNormals} uv={textureError}");
        }
        finally{baseline.Free();}
    }
}
