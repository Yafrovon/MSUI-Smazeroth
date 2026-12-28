using System.Text.Json;
namespace Arpg.Core;

public sealed record GeosetEquipment(GearSlot Slot,int DisplayId,int[] Groups);

/// <summary>MSUIClient CharacterGeosets.Visible rules, applied to the pack's naked appearance.</summary>
public static class CharacterGeosetRules
{
    /// <summary>Legends: what of a head disappears under a helmet, by display number, for men and women. The game reads it from _work/game/helmets.json.</summary>
    public static Dictionary<int,uint[][]> Helmets {get;set;}=[];
    public static void EnsureScalp(HashSet<int> visible){visible.Add(0);if(!visible.Any(x=>x is >0 and <100))visible.Add(1);}
    public static HashSet<int> Apply(IEnumerable<int> naked,IReadOnlyList<GeosetEquipment> items,uint race=1,uint sex=0)
    {
        var visible=naked.ToHashSet();EnsureScalp(visible);
        int? Group(GearSlot slot,int index){var item=items.FirstOrDefault(x=>x.Slot==slot);int n=item is not null&&index<item.Groups.Length?item.Groups[index]:0;return n==0?null:n;}
        void Hide(int min,int max)=>visible.RemoveWhere(x=>x>=min&&x<=max);
        var head=items.FirstOrDefault(x=>x.Slot==GearSlot.Head);
        if(head is not null&&Helmets.TryGetValue(head.DisplayId,out var sexes))ApplyHelmet(visible,sexes[sex==1?1:0],race);
        int? robe=Group(GearSlot.Chest,2)??Group(GearSlot.Legs,2);
        if(Group(GearSlot.Hands,0) is {} gloves){Hide(401,499);visible.Add(401+gloves);}
        else if(Group(GearSlot.Chest,0) is {} sleeves)visible.Add(801+sleeves);
        if(!items.Any(x=>x.Slot==GearSlot.Chest)&&Group(GearSlot.Shirt,0) is {} shirtSleeves)visible.Add(801+shirtSleeves);
        if(robe is {} skirt){Hide(501,599);Hide(902,999);Hide(1100,1199);Hide(1300,1399);visible.Add(1301+skirt);}
        else if(Group(GearSlot.Feet,0) is {} boots)visible.Add(501+boots);
        else if(Group(GearSlot.Legs,1) is {} knees)visible.Add(901+knees);
        if(robe is null&&Group(GearSlot.Tabard,0) is {} tabard)visible.Add(1201+tabard);
        if(Group(GearSlot.Shirt,1) is {} doublet)visible.Add(1001+doublet);
        if(robe is null&&Group(GearSlot.Legs,0) is {} pants)visible.Add(1102+pants);
        // 1501 is body skin that closes the neck and upper back. A cloak shape replaces it.
        Hide(1500,1599);visible.Add(1501+(Group(GearSlot.Back,0)??0));
        return visible;
    }
    public static void ApplyHelmet(HashSet<int> visible,uint[] masks,uint race)
    {
        int[] bases=[1,101,201,301,701];uint bit=1u<<(int)(race&31);
        for(int i=0;i<Math.Min(masks.Length,5);i++)if((masks[i]&bit)!=0){int group=bases[i]/100;visible.RemoveWhere(x=>x/100==group&&(group!=0||x!=0));visible.Add(bases[i]);}
    }
}
