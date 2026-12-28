using Godot;
namespace Arpg.Client.World;
public static class PackGltfCache
{
    private sealed record Cached(Node3D Root,long Bytes,string? Rig);
    private static readonly object Gate=new();
    private static readonly Dictionary<string,Cached> Scenes=new();
    private static readonly Queue<string> Order=new();
    private static long _bytes;
    public static long Hits {get;private set;}
    internal sealed record CreatureProbe(string FileKey,CreatureVariant? Variant);
    private static string FileKey(FileInfo file)=>file.FullName+":"+file.Length+":"+file.LastWriteTimeUtc.Ticks;

    // CPU only. Keep no Godot object across the queue boundary. A cache hit
    // can still be evicted before adoption, in which case import normally.
    internal static CreatureProbe Probe(string path,bool outfit)
    {
        string key=FileKey(new FileInfo(path));
        lock(Gate)if(Scenes.ContainsKey(key))return new(key,null);
        return new(key,CreatureVariant.Read(path,outfit));
    }

    public static Node3D Load(string path,string directory,Func<Node3D> import,bool creature=false,bool placement=false)
        =>LoadPrepared(path,import,creature,null,placement);

    internal static Node3D LoadPrepared(string path,Func<Node3D> import,bool creature,CreatureProbe? probe,bool placement=false)
    {
        // A static streamed placement uses metadata until the world shader
        // binds. Other consumers of the same GLB need native materials.
        var file=new FileInfo(path);string key=FileKey(file)+(placement?":placement":"");
        lock(Gate)if(Scenes.TryGetValue(key,out var found)){Hits++;return (Node3D)found.Root.Duplicate();}
        var variant=creature&&file.Length<8*1024*1024&&!OS.GetCmdlineUserArgs().Contains("--native-creatures")
            ? (probe?.FileKey==key?probe.Variant:CreatureVariant.Read(path)) : null;
        Node3D? source=null;
        if(variant!=null)
        {
            // Hold the cache gate only while duplicating a resident prototype.
            // Eviction may free that prototype as soon as the lock is released.
            lock(Gate)
                if(Scenes.Values.FirstOrDefault(s=>s.Rig==variant.Key) is {} shared)
                    source=(Node3D)shared.Root.Duplicate();
            if(source!=null)
            {
                try
                {
                    if(!variant.Apply(source)){source.Free();source=null;}
                    else if(OS.GetCmdlineUserArgs().Contains("--check-creatures"))
                        CreatureVariant.Compare(source,import,path);
                    else if(OS.GetCmdlineUserArgs().Contains("--profile-import"))
                        GD.Print($"[creature-reuse] {file.Name}");
                }
                catch{source?.Free();throw;}
            }
        }
        // The shared rig stays in this cache. Give its private duplicate
        // directly to the bounded PackCharacter cache, which trims and owns
        // the outfit. Retaining another untrimmed copy evicts unrelated rigs.
        if(source!=null)return source;
        source=import();
        // Huge terrain is unique per tile and should not crowd out shared props and characters.
        if(file.Length>(OS.HasFeature("android")?8:64)*1024*1024)return source;
        lock(Gate){
            if(Scenes.TryGetValue(key,out var raced)){source.Free();return (Node3D)raced.Root.Duplicate();}
            Scenes[key]=new(source,file.Length,variant?.Key);Order.Enqueue(key);_bytes+=file.Length;
            while((Order.Count>(OS.HasFeature("android")?96:384)||_bytes>(OS.HasFeature("android")?64L:192L)*1024*1024)&&Order.Count>1){var old=Order.Dequeue();var value=Scenes[old];Scenes.Remove(old);_bytes-=value.Bytes;value.Root.Free();}
            return (Node3D)source.Duplicate();
        }
    }
    public static void Clear(){lock(Gate){foreach(var value in Scenes.Values)value.Root.Free();Scenes.Clear();Order.Clear();_bytes=0;}}
}
