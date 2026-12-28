using System.Diagnostics;
namespace Arpg.Client.World;
/// <summary>Bounded CPU work with a reserved critical lane. No caller waits on the render thread.</summary>
public static class AssetPreparation
{
    private static readonly SemaphoreSlim Slots=new(Math.Clamp(System.Environment.ProcessorCount-2,2,4));
    private static readonly SemaphoreSlim General=new(Math.Clamp(System.Environment.ProcessorCount-3,1,3));
    // Godot resource preparation has a single owner; CPU-only jobs use the bounded pool.
    private static readonly SemaphoreSlim Resources=new(1);
    public static async Task<T> Cpu<T>(Func<T> work,bool critical=false,CancellationToken cancel=default)
    {
        if(!critical)await General.WaitAsync(cancel).ConfigureAwait(false);
        try{await Slots.WaitAsync(cancel).ConfigureAwait(false);try{return await Task.Run(work,cancel).ConfigureAwait(false);}finally{Slots.Release();}}
        finally{if(!critical)General.Release();}
    }
    public static async Task<T> Resource<T>(Func<T> work,CancellationToken cancel=default)
    {
        await Resources.WaitAsync(cancel).ConfigureAwait(false);
        try{return await Cpu(work,true,cancel).ConfigureAwait(false);}finally{Resources.Release();}
    }
}
