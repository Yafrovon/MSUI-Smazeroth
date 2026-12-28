using System.Text.Json;
using Godot;

namespace Arpg.Client.World;

// Only for flat placement GLBs from the local writer. Anything with animated
// nodes, unknown extensions or unsupported material features keeps the regular importer.
internal sealed class StaticPlacement(JsonElement glb,byte[] bytes,int bin)
{
    private readonly Dictionary<int,StandardMaterial3D> _materials=[];
    private readonly Dictionary<int,ImageTexture> _textures=[];

    internal StandardMaterial3D? MaterialAt(int index,JsonElement entry,bool colored)
    {
        if(_materials.TryGetValue(index,out var cached))return cached;
        if(!entry.TryGetProperty("extras",out var extras)||!extras.TryGetProperty("wowBlendMode",out var mode)||
           mode.GetInt32() is <0 or >6||
           !entry.TryGetProperty("pbrMetallicRoughness",out var pbr))return null;
        Color tint=Colors.White;
        bool tinted=pbr.TryGetProperty("baseColorFactor",out var factor);
        if(tinted)
        {
            // The writer stores linear RGBA. Godot stores the material tint
            // in sRGB and leaves alpha linear, even on an untextured batch.
            if(factor.ValueKind!=JsonValueKind.Array||factor.GetArrayLength()!=4||
                pbr.EnumerateObject().Any(k=>k.Name is not ("baseColorFactor" or "baseColorTexture" or "metallicFactor" or "roughnessFactor")))
                return null;
            foreach(var channel in factor.EnumerateArray())
                if(!channel.TryGetSingle(out float value)||value is <0 or >1)return null;
            tint=new Color(factor[0].GetSingle(),factor[1].GetSingle(),factor[2].GetSingle(),factor[3].GetSingle()).LinearToSrgb();
        }
        // Some cities contain a handful of unlit windows in an otherwise
        // ordinary flat building. Keep their lighting independent per batch.
        bool unlit=entry.TryGetProperty("extensions",out var extensions);
        if(unlit&&(!extensions.TryGetProperty("KHR_materials_unlit",out var marker)||
            marker.ValueKind!=JsonValueKind.Object||marker.EnumerateObject().Any()||
            extensions.EnumerateObject().Count()!=1))return null;
        string name=entry.GetProperty("name").GetString()!;
        ImageTexture? texture=null;
        if(name.StartsWith("tex:",StringComparison.Ordinal)){
            // RegionScene.BindExternalTextures resolves these from the pack.
            if(pbr.TryGetProperty("baseColorTexture",out _))return null;
        }else if(!name.StartsWith("wmo_",StringComparison.Ordinal)&&!name.StartsWith("m2_",StringComparison.Ordinal)){
            return null;
        }else if(pbr.TryGetProperty("baseColorTexture",out var albedo)){
            int source=glb.GetProperty("textures")[albedo.GetProperty("index").GetInt32()].GetProperty("source").GetInt32();
            if(!_textures.TryGetValue(source,out texture))
            {
                var image=glb.GetProperty("images")[source];
                if(!image.TryGetProperty("bufferView",out var viewId)||image.GetProperty("mimeType").GetString()!="image/png")return null;
                var view=glb.GetProperty("bufferViews")[viewId.GetInt32()];
                int length=view.GetProperty("byteLength").GetInt32();
                int at=view.TryGetProperty("byteOffset",out var offset)?offset.GetInt32():0;
                if(view.GetProperty("buffer").GetInt32()!=0||length<=0||at<0||(long)at+bin+length>bytes.Length)return null;
                using var pixels=new Image();
                if(pixels.LoadPngFromBuffer(bytes.AsSpan(bin+at,length).ToArray())!=Error.Ok||pixels.GenerateMipmaps()!=Error.Ok)
                    throw new InvalidDataException("Bad placement texture "+name);
                texture=ImageTexture.CreateFromImage(pixels);
                _textures.Add(source,texture);
            }
        }else if(!tinted)return null;
        var material=new StandardMaterial3D{ResourceName=name,AlbedoTexture=texture,AlbedoColor=tint,VertexColorUseAsAlbedo=colored,
            ShadingMode=unlit?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel,
            Roughness=pbr.TryGetProperty("roughnessFactor",out var rough)?rough.GetSingle():1,
            Metallic=pbr.TryGetProperty("metallicFactor",out var metal)?metal.GetSingle():1,
            CullMode=entry.TryGetProperty("doubleSided",out var both)&&both.GetBoolean()
                ?BaseMaterial3D.CullModeEnum.Disabled:BaseMaterial3D.CullModeEnum.Back};
        if(name.StartsWith("wmo_",StringComparison.Ordinal))
        {
            // Embedded WMO batches have no M2 blend tag. Match the GLB
            // material while externalized assets retain the source tag.
            var alpha=entry.TryGetProperty("alphaMode",out var a)?a.GetString():"OPAQUE";
            material.Transparency=alpha switch
            {
                "MASK"=>BaseMaterial3D.TransparencyEnum.AlphaScissor,
                "BLEND"=>BaseMaterial3D.TransparencyEnum.Alpha,
                _=>BaseMaterial3D.TransparencyEnum.Disabled
            };
            if(alpha=="MASK")material.AlphaScissorThreshold=entry.TryGetProperty("alphaCutoff",out var cut)?cut.GetSingle():.5f;
            PackGltf.ApplySourceBlend(material,null);
        }else{
            material.SetMeta("wow_blend",mode.GetInt32());
            PackGltf.ApplySourceBlend(material,mode.GetInt32());
        }
        _materials.Add(index,material);
        return material;
    }

    internal static void Compare(Node3D built,Node3D old,string file)
    {
        var meshes=PackGltf.FindNodes<MeshInstance3D>(built).ToArray();
        var reference=PackGltf.FindNodes<MeshInstance3D>(old).ToArray();
        if(meshes.Length!=reference.Length)throw new InvalidDataException("Different placement mesh count "+file);
        int triangles=0;
        float pos=0,normal=0,uv=0;
        for(int i=0;i<meshes.Length;i++)
        {
            var a=meshes[i].Mesh;var b=reference[i].Mesh;
            var left=(StandardMaterial3D)TerrainMeshes.Source(a,0)!;
            var right=(StandardMaterial3D)TerrainMeshes.Source(b,0)!;
            // Native and managed sRGB conversion can round one float apart.
            // Require identical 8-bit channels as well as the float bound.
            var lTint=left.AlbedoColor;
            var rTint=right.AlbedoColor;
            if(left.CullMode!=right.CullMode||left.ShadingMode!=right.ShadingMode||
               left.Transparency!=right.Transparency||left.BlendMode!=right.BlendMode||
               lTint.ToRgba32()!=rTint.ToRgba32()||lTint.A!=rTint.A||
               Math.Abs(lTint.R-rTint.R)>1e-6f||Math.Abs(lTint.G-rTint.G)>1e-6f||Math.Abs(lTint.B-rTint.B)>1e-6f||
               PackGltf.SourceBlend(left,a)!=PackGltf.SourceBlend(right,b))
                throw new InvalidDataException($"Placement material differs {a.ResourceName} {b.ResourceName} {left.ResourceName} {right.ResourceName} tint={left.AlbedoColor}/{right.AlbedoColor} {file}");
            if(left.AlbedoTexture==null||right.AlbedoTexture==null){
                if(left.AlbedoTexture!=right.AlbedoTexture||left.ResourceName!=right.ResourceName)
                    throw new InvalidDataException("External texture differs "+a.ResourceName);
            }else{
                using var p=left.AlbedoTexture.GetImage();using var q=right.AlbedoTexture.GetImage();
                if(q.GetFormat()!=p.GetFormat())q.Convert(p.GetFormat());
                if(!p.GetData().AsSpan().SequenceEqual(q.GetData()))throw new InvalidDataException("Placement image "+a.ResourceName);
            }
            using var x=a.SurfaceGetArrays(0);using var y=b.SurfaceGetArrays(0);
            var xi=x[(int)Mesh.ArrayType.Index].AsInt32Array();var yi=y[(int)Mesh.ArrayType.Index].AsInt32Array();
            var xv=x[(int)Mesh.ArrayType.Vertex].AsVector3Array();var yv=y[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var xn=x[(int)Mesh.ArrayType.Normal].AsVector3Array();var yn=y[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var xt=x[(int)Mesh.ArrayType.TexUV].AsVector2Array();var yt=y[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var xc=x[(int)Mesh.ArrayType.Color].AsColorArray();var yc=y[(int)Mesh.ArrayType.Color].AsColorArray();
            if(xi.Length!=yi.Length||xc.Length>0!= (yc.Length>0))throw new InvalidDataException("Placement attributes "+a.ResourceName);
            // Godot quantizes the old importer UVs relative to the largest
            // absolute coordinate. Some repeating props exceed 650 tiles.
            float uvLimit=.0001f+xt.Max(v=>v.Abs().Length())/24000;
            triangles+=xi.Length/3;
            for(int k=0;k<xi.Length;k+=3){
                int shift=0;float best=float.PositiveInfinity;
                for(int s=0;s<3;s++){
                    float error=0;
                    for(int j=0;j<3;j++)error+=xv[xi[k+j]].DistanceSquaredTo(yv[yi[k+(s+j)%3]]);
                    if(error<best){best=error;shift=s;}
                }
                for(int j=0;j<3;j++){
                    int l=xi[k+j],r=yi[k+(shift+j)%3];
                    pos=Math.Max(pos,xv[l].DistanceTo(yv[r]));
                    normal=Math.Max(normal,xn[l].DistanceTo(yn[r]));
                    float error=xt[l].DistanceTo(yt[r]);
                    if(!(error<uvLimit))throw new InvalidDataException($"UV delta {error} limit {uvLimit} {a.ResourceName}");
                    uv=Math.Max(uv,error);
                    if(xc.Length>0&&xc[l].ToRgba32()!=yc[r].ToRgba32())throw new InvalidDataException($"Colour {xc[l]} {yc[r]} {a.ResourceName}");
                }
            }
        }
        GD.Print($"[prop-match] {Path.GetFileName(file)} meshes={meshes.Length} triangles={triangles} position={pos} normal={normal} uv={uv}");
        if(!(pos<.04f))throw new InvalidDataException("Placement geometry differs "+file);
    }
}
