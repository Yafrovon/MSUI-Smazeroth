using System.Text.RegularExpressions;
namespace Arpg.Core;
public static class M2MaterialRules
{
    public static int? BlendMode(string material,string mesh)
    {
        var match=Regex.Match(material,@"^m2_t\d+_b([0-6])_");
        if(!match.Success)match=Regex.Match(mesh,@"(?:^|_)blend([0-6])(?:_|$)");
        return match.Success?int.Parse(match.Groups[1].Value):null;
    }
}
