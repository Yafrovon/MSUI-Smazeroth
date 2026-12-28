using System.Collections.Concurrent;
using System.Diagnostics;
using Godot;
namespace Legends;

/// <summary>Hands every picture, exactly as it was drawn, to the encoder. What the engine writes by itself is squeezed twice; here it is only used for the sound.</summary>
public sealed class Film
{
    readonly Process coder; readonly BlockingCollection<byte[]> waiting = new(12); readonly Thread writer; public int Pictures { get; private set; } readonly Viewport from; public string? Broken { get; private set; } readonly Vector2I size;
    public Film(Viewport from, string encoder, string to, string quality)
    {
        this.from = from; using var first = from.GetTexture().GetImage(); size = first.GetSize(); var how = new ProcessStartInfo(encoder) { RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true }; foreach (string a in $"-v error -y -f rawvideo -pix_fmt rgba -s {size.X}x{size.Y} -r 60 -i - -an -c:v libx264 {quality} -vf scale=out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709".Split(' ', StringSplitOptions.RemoveEmptyEntries)) how.ArgumentList.Add(a); how.ArgumentList.Add(to); coder = Process.Start(how)!; GD.Print($"[film] {size.X} x {size.Y}");
        writer = new(() => { try { foreach (var p in waiting.GetConsumingEnumerable()) coder.StandardInput.BaseStream.Write(p); } catch (Exception e) { Broken = e.Message; foreach (var _ in waiting.GetConsumingEnumerable()) { } } }) { IsBackground = true }; writer.Start(); RenderingServer.FramePostDraw += Take;
    }
    void Take() { using var i = from.GetTexture().GetImage(); if (i.GetSize() != size) { Broken ??= $"the picture changed to {i.GetSize()}"; return; } if (i.GetFormat() != Image.Format.Rgba8) i.Convert(Image.Format.Rgba8); waiting.Add(i.GetData()); Pictures++; }
    public void End() { RenderingServer.FramePostDraw -= Take; waiting.CompleteAdding(); writer.Join(); coder.StandardInput.Close(); coder.WaitForExit(); GD.Print($"[film] {Pictures} pictures, encoder {(Broken ?? (coder.ExitCode == 0 ? "is content" : $"failed with {coder.ExitCode}"))}"); }
}
