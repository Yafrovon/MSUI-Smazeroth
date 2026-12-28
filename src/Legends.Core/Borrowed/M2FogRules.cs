using System.Numerics;
namespace Arpg.Core;
/// <summary>MSUIClient's blend-neutral M2 fog: additive to black, modulate to white/half-grey.</summary>
public static class M2FogRules
{
 public static int Policy(int blend)=>blend is 3 or 4?1:blend==5?2:blend==6?3:0;
 public static Vector3 Target(int blend,Vector3 sky)=>Policy(blend) switch{1=>Vector3.Zero,2=>Vector3.One,3=>new(.5f),_=>sky};
}
