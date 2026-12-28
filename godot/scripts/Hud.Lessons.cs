using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What a new player should know, one thing at a time, when it is needed. It goes away once it has been done, and never comes back.</summary>
public partial class Hud
{
    sealed record Lesson(string Key, string Keys, string Pads, Func<bool> When, Func<bool> Done);
    float run, shownFor, lessonFade; string lesson = "", written = ""; bool drank, rolled, usedSkill, rested; int sipsBefore = -1;
    static bool Fighting => G.Foes.Any(f => f.Rules.Awake && !f.Rules.Dead && f.GlobalPosition.DistanceTo(G.Me.GlobalPosition) < 30);
    Lesson[]? lessons; string taught = ""; Lesson[] Lessons { get { if (lessons is null || taught != G.Life.Class) { taught = G.Life.Class; lessons = All().Where(l => Tricks.Of(taught) is null ? l.Key is not ("triple" or "smash" or "guard" or "move" or "combos") : l.Key is not ("hit" or "skill")).ToArray(); } return lessons; } }
    static string End(string path) => G.Me.Rules.Pick(G.Me.Rules.TrickOf(path)!); static bool Did(string path) => G.Me.Rules.Using is { End: true } && G.Me.Rules.Chain == path;
    Lesson[] All() =>
    [
        new("run", "W A S D to run, the mouse to look around, Space to jump.", "Left stick to run, right stick to look around, {A} to jump.", () => true, () => run > 14),
        new("way", "The strip at the top shows the way to your quests. X calls your mount, M opens the map.", "The strip at the top shows the way to your quests. Down calls your mount, right opens the map.", () => !Fighting, () => G.Me.Mounted),
        new("hit", "Left mouse button: light blows. Q or E: a heavy one. Light, light, light, heavy ends with something big.", "{X}: light blows. {Y}: a heavy one. Light, light, light, heavy ends with something big.", () => Fighting, () => G.Me.Rules.Chain is { Length: > 2 } c && c.Contains('H') && c.Contains('L')),
        new("triple", $"Left mouse button strikes. The third blow in a row carries your skill: {(Tricks.Of(taught) is null ? "" : End("LLL"))}.", $"{{X}} strikes. The third blow in a row carries your skill: {(Tricks.Of(taught) is null ? "" : End("LLL"))}.", () => Fighting, () => Did("LLL")),
        new("smash", $"Q or E is the heavy blow. Light, light, heavy: {(Tricks.Of(taught) is null ? "" : End("LLH"))}, for when they stand around you.", $"{{Y}} is the heavy blow. {{X}}, {{X}}, {{Y}}: {(Tricks.Of(taught) is null ? "" : End("LLH"))}, for when they stand around you.", () => Fighting, () => Did("LLH")),
        new("roll", "Shift rolls out of the way, three times in a row. Roll away from red ground and red glints.", "{B} rolls out of the way, three times in a row. Roll away from red ground and red glints.", () => Fighting, () => rolled),
        new("block", "Hold the right mouse button to block. Raise the shield just before a blow lands, and it is a parry.", "Hold {LT} to block. Raise the shield just before a blow lands, and it is a parry.", () => Fighting && G.Me.Rules.Shield, () => G.Me.Rules.Now == Doing.Block),
        new("skill", "1 to 8 are your skills. A light in the frame means that one would finish an enemy.", "{RB} or {LB} with {A}, {B}, {X}, {Y} are your skills. A light in the frame means that one would finish an enemy.", () => Fighting, () => usedSkill),
        new("move", $"1 or V: {(Tricks.Of(taught) is null ? "" : End("M"))}. Press heavy as you arrive, and it becomes one blow.", $"{{RB}}: {(Tricks.Of(taught) is null ? "" : End("M"))}. Press {{Y}} as you arrive, and it becomes one blow.", () => Fighting, () => G.Me.Rules.Chain.Contains('M') && G.Me.Rules.Chain.EndsWith('H')),
        new("guard", "Hold the right mouse button and strike: from behind the guard the buttons do other things.", "Hold {LT} and strike: from behind the guard the buttons do other things.", () => Fighting, () => G.Me.Rules.Using is { End: true } && G.Me.Rules.Now == Doing.Skill && G.Blocking),
        new("combos", "K shows all your strings. There you choose what each of them ends in.", "Start, then Combos, shows all your strings. There you choose what each of them ends in.", () => !Fighting && G.Life.Learned.Contains("smash"), () => looked.Contains("Combos")),
        new("drink", $"F drinks a health potion{(G.Me.Rules.Rage ? "" : ", G one for mana")}, also while running. Traders in every camp sell more.", $"{{RT}} drinks a health potion{(G.Me.Rules.Rage ? "" : ", up one for mana")}, also while running. Traders in every camp sell more.", () => G.Me.Rules.Share < .62f, () => drank),
        new("talent", "N opens your talents. There are points to spend.", "Start opens your hero; there are talent points to spend.", () => !Fighting && G.Life.Points > 0 && G.Life.Played > 60, () => looked.Contains("Talents")),
        new("gear", "C opens your hero and bags. Something in there is better than what you wear.", "Start opens your hero and bags. Something in there is better than what you wear.", () => !Fighting && G.Life.Gear.Any(i => i.Base.need <= G.Life.Level && G.Life.Better(i) > .5f), () => looked.Contains("Hero") || looked.Contains("Bags")),
        new("rest", "B rests here. It fills you up, and here you will wake when you die. The enemies come back, too.", "Press the left stick to rest here. It fills you up, and here you will wake when you die. The enemies come back, too.", () => !Fighting && G.AtRest && G.Life.Played > 120, () => rested),
    ];
    readonly HashSet<string> looked = []; public void Looked(string page) => looked.Add(page); public void Rested() => rested = true;
    void Teach(Vector2 size, float dt)
    {
        var me = G.Me; var life = G.Life; if (!me.Mounted && me.Moving.Length() > 2) run += me.Moving.Length() * dt; if (me.Rules.Now == Doing.Dodge) rolled = true; if (me.Rules.Skills.Any(s => me.Rules.Waiting(s.Name) > 0)) usedSkill = true; int have = life.Things.Where(t => Goods.All.TryGetValue(t.Key, out var b) && b.Potion).Sum(t => t.Value); if (sipsBefore > have && me.Rules.Sip > 0) drank = true; sipsBefore = have;
        if (lesson != "" && Lessons.First(l => l.Key == lesson) is { } now) { shownFor += dt; if (now.Done() || shownFor > 26) { life.Learned.Add(lesson); lesson = ""; } else if (!now.When() && shownFor > 4) lesson = ""; }
        // Whoever is about to die needs to know about potions now, not after the lesson that happens to be up.
        bool dire = !life.Learned.Contains("drink") && me.Rules.Share < .5f && !me.Rules.Dead; if (dire && lesson is not ("" or "drink")) lesson = "";
        if (lesson == "" && lessonFade <= 0 && !G.Aloft && Lessons.OrderBy(l => dire && l.Key == "drink" ? 0 : 1).FirstOrDefault(l => !life.Learned.Contains(l.Key) && l.When()) is { } next) { if (next.Done()) life.Learned.Add(next.Key); else { lesson = next.Key; written = Caps.Words(G.Pad ? next.Pads : next.Keys); shownFor = 0; rolled = usedSkill = drank = rested = false; looked.Clear(); } }
        lessonFade = Mathf.MoveToward(lessonFade, lesson != "" ? 1 : 0, dt * 3); if (lessonFade <= 0) return; float a = lessonFade, wide = 400 * k, x = 30 * k, y = size.Y * .2f; int s = (int)(18 * k); var lines = new List<string>(); string line = ""; foreach (string w in written.Split(' ')) { if (Letters.GetStringSize(line + w, HorizontalAlignment.Left, -1, s).X > wide - 34 * k) { lines.Add(line.TrimEnd()); line = ""; } line += w + " "; } lines.Add(line.TrimEnd());
        float high = (lines.Count * 25 + 20) * k; DrawRect(new(x, y, wide, high), new(.05f, .04f, .04f, .72f * a)); DrawRect(new(x, y, 3 * k, high), new(1, .78f, .32f, a)); for (int i = 0; i < lines.Count; i++) Write(new(x + 18 * k, y + (29 + i * 25) * k), lines[i], 18, new(1, .96f, .88f, a));
    }
}
