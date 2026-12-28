namespace Legends.Core;

/// <summary>A quest as the database has it. `wants`: what has to be done, `before`: the quest that must be finished (or, below zero, under way) first.</summary>
public sealed record Quest(string title, int level, int min, string side, int classes, string? details, string? goal, string? reward, string? waiting, Want[] wants, int before, int after, int next, int group, int money, int @base, int gives, int[][] choice, int[][] items, bool @event, int players, object[][] start, object[][] end) { public int Id; }
public sealed record Want(string kind, int id, int count, string? on, string? text);

/// <summary>What WoW does with a script, said in one line each: where something is used, who comes then, and who carries a thing that no list mentions.</summary>
public sealed record Errand(int Quest, string How, int[] Who, float X, float Y, float Z, float Wide, string Prompt, int Gives = 0, int Count = 1)
{
    /// <summary>`call`: using it at a place brings enemies. `rite`: the same, and when they are beaten it is done. `read`: using it there is enough. `turn`: used on a living creature it becomes another. `sortie`: a bombing flight that begins at somebody. `escort`: somebody walks along to a place. `reach`: being there is enough.</summary>
    public static readonly Errand[] All =
    [
        new(9370, "call", [16994], 92.8f, 3523.2f, 60.1f, 9, "Place the gem"), new(9427, "call", [17000], 410.5f, 3462.2f, 63.4f, 14, "Pour out the vial"), new(10250, "call", [19862], -1189.2f, 2259.9f, 46.3f, 9, "Blow the horn"), new(10351, "call", [19305], 134.1f, 4835.1f, 76.7f, 12, "Plant the seed"),
        new(10278, "call", [20145], -1412, 3028, -12, 75, "Start the generator"), new(10295, "call", [16939], -1412, 3028, -12, 75, "Start the generator"), new(10909, "call", [22454], -1127, 3213, 68, 45, "Hold up the relic", Count: 3),
        new(10146, "sortie", [19409], -225, 1517, 36, 82, "Climb on the gryphon"), new(10129, "sortie", [19401], -225, 1517, 36, 82, "Climb on the wyvern"), new(10162, "sortie", [19401], 770, 1780, 112, 72, "Fly to the shelf"), new(10163, "sortie", [20235], 770, 1780, 112, 72, "Fly to the shelf"),
        new(10935, "rite", [22454], -710.2f, 2754.4f, 102.4f, 8, "Begin the exorcism", 22432, 3), new(9545, "read", [], 191.2f, 4150.2f, 73.2f, 8, "Use the relic", 17413), new(10838, "read", [], -316, 2950, -65, 45, "Set up the scryer", 31607), new(10255, "turn", [16880, 16992], 0, 0, 0, 10, "Use the antidote"),
        new(9375, "escort", [16993], -588, 4090, 91, 30, "Walk with her"), new(9400, "reach", [], -17.6f, 3803.6f, 94.1f, 12, ""),
    ];
    /// <summary>Things that come from somebody or something although no loot list says so: the item, whether from creatures or objects, which ones, and how often of a hundred.</summary>
    public static readonly (int Item, bool Living, int[] From, int Chance)[] Carried = [(23248, true, [16863, 16879, 16880], 55), (23442, true, [16975], 60), (23486, false, [181582], 34), (30430, true, [16871, 16907, 19422, 19424, 16873], 70), (30794, true, [16863], 30), (23890, true, [17308, 17536, 17537], 100), (23892, true, [17308, 17536, 17537], 100), /* the Mag'har are friends here; the Bleeding Hollow robbed them */ (23589, true, [16871, 16907, 19422, 19424, 16873], 60)];
    /// <summary>Killing the first counts as killing the second.</summary>
    public static readonly Dictionary<int, int> Same = new() { [19354] = 20680 };
    /// <summary>People the zone does not have but a quest needs: who, where, which way, and for which quests they stand there. None: always.</summary>
    public static readonly (int Kind, float X, float Y, float Z, float Turn, int[] While)[] Guests = [(17085, -1320, 4041, 116.3f, 1.2f, [9418]), (4949, 151, 2719, 86, 5.2f, [9438, 9441])];
    /// <summary>Quests that lead out of the zone or into places that are not built yet, and drafts that were never finished.</summary>
    public static readonly HashSet<int> Out = [10103, 10130, 10152, 10876]; public static readonly int[] First = [9407, 10119];
    /// <summary>What a shop has only because a quest asks for it.</summary>
    public static readonly (int Vendor, int Item)[] Sold = [(16826, 23848)];
}

/// <summary>The hero's quests: what is offered, what is under way and how far it is.</summary>
public sealed class QuestLog
{
    public readonly Dictionary<int, Quest> All; readonly Life life; readonly Dictionary<int, Quest[]> groups; public Action<Quest>? Changed; public Action<Quest, string>? Said; public const int Most = 25;
    public QuestLog(Life life, Dictionary<int, Quest> all) { this.life = life; foreach (var (id, q) in all) q.Id = id; All = all.Where(q => !Errand.Out.Contains(q.Key)).ToDictionary(); groups = All.Values.Where(q => q.group != 0).GroupBy(q => q.group).ToDictionary(g => g.Key, g => g.ToArray()); foreach (int id in life.Quests.Keys.Where(k => !All.ContainsKey(k)).ToArray()) life.Quests.Remove(id); }
    /// <summary>WoW asks for a crowd's worth of everything. One hero needs about a third to have seen what there is to see.</summary>
    public static int Needed(Want w) => w.kind is "kill" or "item" or "object" or "use" && w.count > 3 ? Math.Max(3, (int)MathF.Ceiling(w.count * .35f)) : w.count;
    static readonly string[] numbers = ["", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen", "twenty"]; static readonly Dictionary<string, int> words = numbers.Select((w, i) => (w, i)).Skip(4).Append(("thirty", 30)).Append(("forty", 40)).Append(("fifty", 50)).ToDictionary(x => x.Item1, x => x.Item2);
    /// <summary>What people say about how many: the number that is really asked for, in figures or in words.</summary>
    public static string Worded(string? text, Quest q)
    {
        if (string.IsNullOrEmpty(text)) return text ?? ""; var cut = q.wants.Where(w => w.count > 3 && Needed(w) != w.count).GroupBy(w => w.count).ToDictionary(g => g.Key, g => Needed(g.First())); if (cut.Count == 0) return text;
        return System.Text.RegularExpressions.Regex.Replace(text, @"\b(\d{1,2}|[A-Za-z]+)\b", m => { string t = m.Value; bool figure = char.IsDigit(t[0]); int n = figure ? int.Parse(t) : words.GetValueOrDefault(t.ToLowerInvariant()); if (n == 0 || !cut.TryGetValue(n, out int now)) return t; if (figure) return now.ToString(); string w = now < numbers.Length ? numbers[now] : now.ToString(); return char.IsUpper(t[0]) ? char.ToUpperInvariant(w[0]) + w[1..] : w; });
    }
    public IEnumerable<Quest> Active => life.Quests.Keys.Select(k => All[k]); public bool Has(int id) => life.Quests.ContainsKey(id); public bool Done(int id) => life.Done.Contains(id);
    public bool Offered(Quest q)
    {
        if (Has(q.Id) || Done(q.Id) || q.min > life.Level || q.classes > 0 && (q.classes & life.Calling.Bit) == 0) return false; if (q.group > 0 && groups[q.group].Any(o => o != q && (Has(o.Id) || Done(o.Id)))) return false;
        if (q.before > 0 && All.TryGetValue(q.before, out var b)) { if (!Done(b.Id)) return false; if (b.group < 0 && groups[b.group].Any(o => !Done(o.Id))) return false; } if (q.before < 0 && All.ContainsKey(-q.before) && !Has(-q.before)) return false; return true;
    }
    public string? Take(Quest q) { if (!Offered(q)) return "Not now."; if (life.Quests.Count >= Most) return $"You carry {Most} quests already."; life.Quests[q.Id] = new() { Have = new int[q.wants.Length] }; if (q.gives > 0 && Goods.All.ContainsKey(q.gives) && life.Count(q.gives) == 0) life.Add(q.gives); if (life.Track == 0) life.Track = q.Id; Changed?.Invoke(q); return null; }
    public void Drop(Quest q) { life.Quests.Remove(q.Id); Clean(q); if (life.Track == q.Id) life.Track = 0; }
    void Clean(Quest q) { foreach (int i in q.wants.Where(w => w.kind == "item").Select(w => w.id).Append(q.gives)) if (i > 0 && !Active.Any(o => o.gives == i || o.wants.Any(w => w.kind == "item" && w.id == i)) && Goods.All.TryGetValue(i, out var b) && (b.cls == 12 || i == q.gives)) life.Things.Remove(i); }
    public int Have(Quest q, int i) { var w = q.wants[i]; return Math.Min(Needed(w), w.kind == "item" ? life.Count(w.id) : life.Quests.TryGetValue(q.Id, out var s) && i < s.Have.Length ? s.Have[i] : 0); }
    public bool Met(Quest q, int i) => Have(q, i) >= Needed(q.wants[i]); public bool Ready(Quest q) => Has(q.Id) && Enumerable.Range(0, q.wants.Length).All(i => Met(q, i));
    /// <summary>A thing that was handed over at the start needs no line in the list.</summary>
    public bool Shown(Quest q, int i) => !(q.wants[i].kind == "item" && q.wants[i].id == q.gives);
    /// <summary>One step of a quest, in words. `name` turns a number into a name.</summary>
    public string Line(Quest q, int i, Func<string, int, string> name) { var w = q.wants[i]; int n = Needed(w); string what = !string.IsNullOrWhiteSpace(w.text) ? w.text! : name(w.kind == "item" ? "item" : w.kind == "event" ? "event" : w.on ?? "creature", w.id); return n > 1 ? $"{what}: {Have(q, i)} of {n}" : what + (Met(q, i) ? ": done" : ""); }

    // ───────────── what happens ─────────────
    void Step(Func<Want, bool> fits, int n = 1) { foreach (var q in Active.ToArray()) { var s = life.Quests[q.Id]; if (s.Have.Length != q.wants.Length) s.Have = [.. s.Have.Concat(new int[q.wants.Length]).Take(q.wants.Length)]; for (int i = 0; i < q.wants.Length; i++) if (q.wants[i].kind != "item" && fits(q.wants[i]) && !Met(q, i)) { s.Have[i] = Math.Min(Needed(q.wants[i]), s.Have[i] + n); Changed?.Invoke(q); } } }
    public void Killed(int kind, IEnumerable<int> credit) { var all = credit.Append(kind).ToHashSet(); if (Errand.Same.TryGetValue(kind, out int o)) all.Add(o); Step(w => w.kind == "kill" && all.Contains(w.id)); }
    public void Used(string on, int id) => Step(w => w.kind is "use" or "object" && w.on == on && w.id == id || w.kind == "kill" && on == "creature" && w.id == id);
    public void Happened(int quest) => Step(w => w.kind == "event" && w.id == quest);
    /// <summary>Whether somebody still needs this thing. Only then does it drop.</summary>
    public bool Needs(int item) => Active.Any(q => q.wants.Select((w, i) => (w, i)).Any(x => x.w.kind == "item" && x.w.id == item && !Met(q, x.i)));
    public bool Seeks(string on, int id) => Active.Any(q => q.wants.Select((w, i) => (w, i)).Any(x => x.w.kind is "use" or "object" && x.w.on == on && x.w.id == id && !Met(q, x.i)));
    /// <summary>Something has gone into the bags or out of them.</summary>
    public void Got(int item) { foreach (var q in Active.ToArray()) if (q.wants.Any(w => w.kind == "item" && w.id == item)) Changed?.Invoke(q); }
    public (int Xp, int Money) Pay(Quest q) => (life.ForQuest(q.level, q.@base), Math.Max(0, q.money));
    /// <summary>Hands a quest in. `choice`: which of the offered pieces is taken, -1 for none.</summary>
    public string? Finish(Quest q, int choice, Random dice, List<Item>? got = null)
    {
        if (!Ready(q)) return "This is not done yet."; int room = q.items.Count(i => Goods.All.TryGetValue(i[0], out var b) && b.Gear) + (q.choice.Length > 0 ? 1 : 0); if (life.Gear.Count + room > Life.Room) return "Your bags are full."; if (q.choice.Length > 0 && (choice < 0 || choice >= q.choice.Length)) return "Choose what you want.";
        foreach (var w in q.wants.Where(w => w.kind == "item")) life.Take(w.id, Math.Min(life.Count(w.id), Needed(w))); life.Quests.Remove(q.Id); life.Done.Add(q.Id); Clean(q); var (xp, money) = Pay(q); life.Gold += money;
        // What a quest gives is rolled like what drops, and never plain: it was earned.
        foreach (var i in q.items.Concat(q.choice.Length > 0 ? [q.choice[choice]] : [])) if (Goods.All.TryGetValue(i[0], out var b)) { if (b.Gear) { var item = Forge.Make(b.Id, dice, Math.Max(1, Forge.Tier(dice, .5f)), life.Calling); life.Add(item); got?.Add(item); } else life.Add(b.Id, Math.Max(1, i[1])); }
        if (life.Track == q.Id) life.Track = life.Quests.Keys.FirstOrDefault(); life.Learn(xp); return null;
    }
}
