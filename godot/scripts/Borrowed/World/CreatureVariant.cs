using Godot;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace Arpg.Client.World;

// Some citizens differ only in their baked clothing and face atlases. Reuse
// the native rig only for the pack writer's single-buffer, embedded PNG layout.
// The fingerprint includes mesh and animation bytes, all accessor definitions,
// node order, skins, clips and materials. Image data and the buffer offsets
// shifted by those images can differ. In fixed outfits only, the armature's
// default hair label is redundant with PackCharacter's explicit geosets.
internal sealed class CreatureVariant(string key,Dictionary<string,int> bindings,byte[][] images)
{
    internal string Key=>key;
    internal static CreatureVariant? Read(string path,bool outfit=false)
    {
        using var file=File.OpenRead(path);
        if(file.Length>=8*1024*1024)return null;
        int length=(int)file.Length;
        var buffer=System.Buffers.ArrayPool<byte>.Shared.Rent(length);
        try
        {
            file.ReadExactly(buffer.AsSpan(0,length));
            return Parse(buffer.AsMemory(0,length),outfit);
        }
        finally{System.Buffers.ArrayPool<byte>.Shared.Return(buffer);}
    }

    private static CreatureVariant? Parse(ReadOnlyMemory<byte> bytes,bool outfit)
    {
        int Int(int at)=>BinaryPrimitives.ReadInt32LittleEndian(bytes.Span[at..]);
        if(bytes.Length<28||Int(0)!=0x46546c67||Int(4)!=2||Int(16)!=0x4e4f534a)return null;
        int size=Int(12);
        if(size<0||size>bytes.Length-28||Int(24+size)!=0x004e4942)return null;
        using var doc=JsonDocument.Parse(bytes.Slice(20,size));
        var g=doc.RootElement;
        if(!g.TryGetProperty("images",out var pngs)||!g.TryGetProperty("animations",out _)||
           !g.TryGetProperty("skins",out _)||!g.TryGetProperty("materials",out var materials)||
           materials.GetArrayLength()<12||g.TryGetProperty("extensionsRequired",out _)||
           g.TryGetProperty("extensionsUsed",out var used)&&used.EnumerateArray().Any(e=>e.GetString()!="KHR_materials_unlit")||
           !g.TryGetProperty("buffers",out var buffers)||
           buffers.GetArrayLength()!=1||buffers[0].EnumerateObject().Count()!=1||
           !buffers[0].TryGetProperty("byteLength",out _))return null;
        var imageViews=new Dictionary<int,int>();
        foreach(var image in pngs.EnumerateArray())
        {
            if(!image.TryGetProperty("mimeType",out var type)||type.GetString()!="image/png"||
                !image.TryGetProperty("bufferView",out var view)||!imageViews.TryAdd(view.GetInt32(),imageViews.Count))return null;
        }
        var maps=new Dictionary<string,int>();
        foreach(var mat in materials.EnumerateArray())
        {
            if(!mat.TryGetProperty("pbrMetallicRoughness",out var pbr)||
               !mat.TryGetProperty("name",out var label)||label.GetString() is not {} name)return null;
            if(!pbr.TryGetProperty("baseColorTexture",out var texture))
            {
                if(!name.StartsWith("unbound_transparent__",StringComparison.Ordinal))return null;
                continue;
            }
            if(!name.StartsWith("mat_",StringComparison.Ordinal)||!texture.TryGetProperty("index",out var index)||
               !g.GetProperty("textures")[index.GetInt32()].TryGetProperty("source",out var source)||
               (uint)source.GetInt32()>=imageViews.Count||!maps.TryAdd(name,source.GetInt32()))return null;
        }
        if(maps.Count==0)return null;
        foreach(var accessor in g.GetProperty("accessors").EnumerateArray())
            if(!accessor.TryGetProperty("bufferView",out var view)||imageViews.ContainsKey(view.GetInt32())||
               accessor.TryGetProperty("sparse",out _))return null;
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // Hash JSON slices directly so thousands of animation keys do not
        // require individual strings or a second copy of the JSON header.
        var json=bytes.Span.Slice(20,size);
        var reader=new Utf8JsonReader(json);
        int from=0;
        while(reader.Read())
        {
            if(reader.TokenType!=JsonTokenType.PropertyName||reader.CurrentDepth!=1)continue;
            bool storage=reader.ValueTextEquals("bufferViews"u8)||reader.ValueTextEquals("buffers"u8);
            bool nodes=outfit&&reader.ValueTextEquals("nodes"u8);
            reader.Read();
            if(nodes&&reader.TokenType==JsonTokenType.StartArray)
            {
                // Examine only the first property of node zero emitted by
                // SkinnedGlbWriter. Preserve every child, bone and mesh name.
                var root=reader;
                const string label="Armature_HairGeoset_";
                if(root.Read()&&root.TokenType==JsonTokenType.StartObject&&
                   root.Read()&&root.TokenType==JsonTokenType.PropertyName&&root.ValueTextEquals("name"u8)&&
                   root.Read()&&root.TokenType==JsonTokenType.String&&root.GetString() is {} name&&
                   name.StartsWith(label,StringComparison.Ordinal)&&uint.TryParse(name.AsSpan(label.Length),out _))
                {
                    hash.AppendData(json[from..(int)root.TokenStartIndex]);
                    hash.AppendData("\0fixed-hair-label\0"u8);
                    from=(int)root.BytesConsumed;
                }
            }
            if(storage)hash.AppendData(json[from..(int)reader.TokenStartIndex]);
            reader.Skip();
            if(storage)from=(int)reader.BytesConsumed;
        }
        hash.AppendData(json[from..]);
        var pngData=new byte[imageViews.Count][];
        int i=0;
        Span<byte> layout=stackalloc byte[12];
        foreach(var view in g.GetProperty("bufferViews").EnumerateArray())
        {
            int offset=0,length=0,stride=0,target=0;
            foreach(var property in view.EnumerateObject())
            {
                if(property.NameEquals("byteOffset"u8))offset=property.Value.GetInt32();
                else if(property.NameEquals("byteLength"u8))length=property.Value.GetInt32();
                else if(property.NameEquals("byteStride"u8))stride=property.Value.GetInt32();
                else if(property.NameEquals("target"u8))target=property.Value.GetInt32();
                else if(!property.NameEquals("buffer"u8)||property.Value.GetInt32()!=0)return null;
            }
            if(offset<0||length<=0||28L+size+offset+length>bytes.Length)return null;
            var data=bytes.Slice(28+size+offset,length);
            if(imageViews.TryGetValue(i++,out var id)){pngData[id]=data.ToArray();continue;}
            BinaryPrimitives.WriteInt32LittleEndian(layout,length);
            BinaryPrimitives.WriteInt32LittleEndian(layout[4..],stride);
            BinaryPrimitives.WriteInt32LittleEndian(layout[8..],target);
            hash.AppendData(layout);
            hash.AppendData(data.Span);
        }
        return pngData.Any(x=>x==null)?null:new(Convert.ToHexString(hash.GetHashAndReset()),maps,pngData);
    }

    internal bool Apply(Node3D copy)
    {
        var decoded=new ImageTexture?[images.Length];
        var used=new HashSet<string>();
        var overrides=new Dictionary<StandardMaterial3D,StandardMaterial3D>();
        foreach(var part in PackGltf.FindNodes<MeshInstance3D>(copy))
        for(int i=0;i<part.Mesh.GetSurfaceCount();i++)
        {
            if(part.GetActiveMaterial(i) is not StandardMaterial3D original)return false;
            if(original.AlbedoTexture==null)continue;
            string name=original.ResourceName;
            if(!bindings.TryGetValue(name,out var source))return false;
            if(decoded[source]==null)
            {
                using var pixels=new Image();
                if(pixels.LoadPngFromBuffer(images[source])!=Error.Ok||pixels.GenerateMipmaps()!=Error.Ok)return false;
                decoded[source]=ImageTexture.CreateFromImage(pixels);
            }
            // Duplicate materials too. Changing the shared mesh would also
            // change the original citizen and every other copy of that rig.
            if(!overrides.TryGetValue(original,out var material))
            {
                material=(StandardMaterial3D)original.Duplicate();
                material.ResourceName=name;
                material.AlbedoTexture=decoded[source];
                overrides.Add(original,material);
            }
            // The game draws a shader override, never this intermediate
            // resource. Retain the private source through prototype copies.
            part.SetMeta(SourceKey(i),material);
            used.Add(name);
        }
        copy.SetMeta("creature_outfit",true);
        return used.Count==bindings.Count;
    }

    private static string SourceKey(int slot)=>slot==0?"outfit_base":"outfit_"+slot;
    internal static Material? Source(MeshInstance3D node,int slot)
    {
        string key=SourceKey(slot);
        return node.HasMeta(key)?node.GetMeta(key).AsGodotObject() as Material:node.GetActiveMaterial(slot);
    }

    // The character preview uses the original standard material directly.
    internal static void BindPreview(Node3D scene)
    {
        foreach(var part in PackGltf.FindNodes<MeshInstance3D>(scene))
        for(int slot=0;slot<part.Mesh.GetSurfaceCount();slot++)
        {
            string key=SourceKey(slot);
            if(!part.HasMeta(key))continue;
            part.SetSurfaceOverrideMaterial(slot,Source(part,slot));
            part.RemoveMeta(key);
        }
        scene.RemoveMeta("creature_outfit");
    }

    internal static void Compare(Node3D variant,Func<Node3D> import,string path)
    {
        // Check the duplicate used by a live actor, including its surface overrides.
        var copy=(Node3D)variant.Duplicate();
        try
        {
            var reference=import();
            try
            {
                var left=PackGltf.FindNodes<MeshInstance3D>(copy).ToArray();
                var right=PackGltf.FindNodes<MeshInstance3D>(reference).ToArray();
                string[] Clips(Node root)=>PackGltf.FindNodes<AnimationPlayer>(root)
                    .SelectMany(player=>player.GetAnimationList().Select(name=>{
                        var clip=player.GetAnimation(name);
                        return $"{name} {clip.Length} {clip.GetTrackCount()}";
                    })).ToArray();
                static string Canonical(string name)=>System.Text.RegularExpressions.Regex.Replace(
                    name,@"Armature_HairGeoset_[0-9]+","Armature_HairGeoset");
                static IEnumerable<string> Bones(Node root)
                {
                    foreach(var skeleton in PackGltf.FindNodes<Skeleton3D>(root))
                    for(int i=0;i<skeleton.GetBoneCount();i++)
                        yield return $"{i} {Canonical(skeleton.GetBoneName(i).ToString())} {skeleton.GetBoneParent(i)} {skeleton.GetBoneRest(i)}";
                }
                static IEnumerable<string> Tracks(Node root)
                {
                    foreach(var player in PackGltf.FindNodes<AnimationPlayer>(root))
                    foreach(var name in player.GetAnimationList())
                    {
                        var clip=player.GetAnimation(name);
                        for(int i=0;i<clip.GetTrackCount();i++)
                        {
                            using var path=clip.TrackGetPath(i);
                            yield return $"{Canonical(path.ToString())} {clip.TrackGetType(i)} {clip.TrackGetKeyCount(i)}";
                        }
                    }
                }
                if(!Bones(copy).SequenceEqual(Bones(reference))||!Tracks(copy).SequenceEqual(Tracks(reference)))
                    throw new InvalidDataException("Creature skeleton or animation targets changed "+path);
                var clips=Clips(copy);
                if(left.Length!=right.Length||!clips.SequenceEqual(Clips(reference)))
                    throw new InvalidDataException("Creature hierarchy changed "+path);
                var compared=new HashSet<(ulong,ulong)>();
                for(int j=0;j<left.Length;j++)
                {
                    var a=left[j];var b=right[j];
                    if(a.Mesh.ResourceName!=b.Mesh.ResourceName||a.Skin?.GetBindCount()!=b.Skin?.GetBindCount()||
                        a.Mesh.GetSurfaceCount()!=b.Mesh.GetSurfaceCount()||a.Transform!=b.Transform)
                        throw new InvalidDataException("Creature mesh changed "+path);
                    for(int i=0;i<a.Mesh.GetSurfaceCount();i++)
                    {
                        var x=(StandardMaterial3D)Source(a,i)!;
                        var y=(StandardMaterial3D)b.GetActiveMaterial(i);
                        if(x.ResourceName!=y.ResourceName||x.Transparency!=y.Transparency||x.BlendMode!=y.BlendMode||
                           x.CullMode!=y.CullMode||x.ShadingMode!=y.ShadingMode||x.AlbedoColor!=y.AlbedoColor||x.TextureFilter!=y.TextureFilter||
                           PackGltf.SourceBlend(x,a.Mesh)!=PackGltf.SourceBlend(y,b.Mesh)||
                           (x.AlbedoTexture==null)!=(y.AlbedoTexture==null))
                            throw new InvalidDataException($"Creature material changed {path} {x.ResourceName} / {y.ResourceName}");
                        if(x.AlbedoTexture==null||y.AlbedoTexture==null||!compared.Add((x.AlbedoTexture.GetInstanceId(),y.AlbedoTexture.GetInstanceId())))continue;
                        using var first=x.AlbedoTexture.GetImage();
                        using var second=y.AlbedoTexture.GetImage();
                        if(first.GetSize()!=second.GetSize()||first.GetFormat()!=second.GetFormat()||
                            !first.GetData().AsSpan().SequenceEqual(second.GetData()))
                            throw new InvalidDataException("Creature texture changed "+path);
                    }
                }
                var expected=left.SelectMany(m=>Enumerable.Range(0,m.Mesh.GetSurfaceCount()).Select(i=>Source(m,i))).ToArray();
                PackGltf.OnEngineThread(()=>{BindPreview(copy);return true;});
                if(!expected.SequenceEqual(left.SelectMany(m=>Enumerable.Range(0,m.Mesh.GetSurfaceCount()).Select(m.GetActiveMaterial))))
                    throw new InvalidDataException("Creature preview material changed "+path);
                GD.Print($"[creature-match] {Path.GetFileName(path)} meshes={left.Length} clips={clips.Length} images={compared.Count}");
            }
            finally{reference.Free();}
        }
        finally{copy.Free();}
    }
}
