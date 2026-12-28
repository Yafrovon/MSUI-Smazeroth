using Godot;
namespace Arpg.Client.World;
/// <summary>Content-keyed, byte-bounded warm resources. Eviction releases cache ownership, never live instances.</summary>
public static class AssetCache
{
    private sealed record Entry(ImageTexture Texture,long Bytes);
    private static readonly object Gate=new();
    private static readonly Dictionary<string,Entry> Textures=new();
    private static readonly LinkedList<string> Order=new();
    private static readonly Dictionary<string,LinkedListNode<string>> Positions=new();
    private static long _bytes;
    public static long Hits {get;private set;}
    public static long Misses {get;private set;}
    public static long ResidentBytes {get{lock(Gate)return _bytes;}}
    public static void Clear(){lock(Gate){Textures.Clear();Order.Clear();Positions.Clear();_bytes=0;}}
    public static ImageTexture Texture(string key,Func<ImageTexture> create)
    {
        lock(Gate){if(Textures.TryGetValue(key,out var entry)&&GodotObject.IsInstanceValid(entry.Texture)){
            Order.Remove(Positions[key]);Positions[key]=Order.AddLast(key);Hits++;return entry.Texture;
        }}
        var texture=create();long bytes=(long)texture.GetWidth()*texture.GetHeight()*4*4/3;
        lock(Gate){
            if(Textures.TryGetValue(key,out var existing))return existing.Texture;
            Textures[key]=new(texture,bytes);Positions[key]=Order.AddLast(key);_bytes+=bytes;Misses++;
            long limit=OS.HasFeature("android")?64L*1024*1024:192L*1024*1024;
            while(_bytes>limit&&Order.Count>1){string oldest=Order.First!.Value;Order.RemoveFirst();Positions.Remove(oldest);_bytes-=Textures[oldest].Bytes;Textures.Remove(oldest);}
        }
        return texture;
    }
}
