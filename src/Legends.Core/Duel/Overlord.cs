using System.Numerics;
namespace Legends.Duel;

/// <summary>
/// Who moves a boss. It does not press buttons and does not guess: it walks up, chooses from what makes sense at this distance and in this part of its fight, says so with its body and the floor, and then does it. What is fair about it is that everything can be seen coming.
/// </summary>
public sealed class Overlord(Duelist me, float skill, int seed)
{
    readonly Random dice = new(seed); readonly float[] wait = new float[me.Boss!.Feats.Length]; float rest = 1.1f, side = 1, sideLeft; string? then; int part; Attack? last;
    /// <summary>What it called out with its last move, if anything. The picture reads and forgets it.</summary>
    public string? Said; /// <summary>The move it has just begun.</summary>
    public string? Called;
    float Between(float a, float b) => a + (b - a) * dice.NextSingle();
    public void Tick(float dt)
    {
        var boss = me.Boss!; var b = me.Bout; if (b.Phase != Phase.Fight) { me.Wish = default; return; } var to = me.Foe.Pos - me.Pos; float far = MathF.Max(.01f, to.Length()), gap = me.Gap; var way = to / far;
        for (int i = 0; i < wait.Length; i++) wait[i] -= dt; sideLeft -= dt; if (sideLeft <= 0) { sideLeft = Between(1.2f, 3); if (dice.NextSingle() < .5f) side = -side; }
        if (me.Part != part) { part = me.Part; then = null; rest = .25f; for (int i = 0; i < wait.Length; i++) if (boss.Feats[i].From == part) wait[i] = 0; }
        if (me.Now == Act.Dazed) { then = null; rest = .5f; } if (me.Now == Act.Attack) { me.Wish = me.Blow!.Walks ? way * .74f : default; return; } if (me.Now != Act.Free) { me.Wish = default; return; }
        // Between two moves it comes nearer, slowly around the hero when it is near enough.
        if (!boss.Fixed) { float off = gap - boss.Keep; var wish = way * Math.Clamp(off * .7f, -.4f, 1) + new Vector2(-way.Y, way.X) * side * (MathF.Abs(off) < 1.5f ? .40f : .12f); if (!b.Stage.Sees(me.Pos, me.Foe.Pos, me.Girth * .5f)) wish = Around(b.Stage, way); me.Wish = wish.LengthSquared() > 1 ? Vector2.Normalize(wish) : wish; }
        rest -= dt; if (rest > 0 && then is null) return; int pick = -1; if (then is not null) { pick = Array.FindIndex(boss.Feats, f => f.What.Name == then); then = null; }
        else
        {
            float sum = 0; bool Can(int i) { var f = boss.Feats[i]; return !f.Follow && f.From <= me.Part && wait[i] <= 0 && gap >= f.Near && gap <= f.Far && f.What != last && !(f.What.Way is not Way.Floor && !boss.Fixed && !b.Stage.Sees(me.Pos, me.Foe.Pos)); }
            for (int i = 0; i < wait.Length; i++) if (Can(i)) sum += boss.Feats[i].Weight; if (sum <= 0) { last = null; return; } float at = dice.NextSingle() * sum; for (int i = 0; i < wait.Length; i++) if (Can(i) && (at -= boss.Feats[i].Weight) <= 0) { pick = i; break; }
        }
        if (pick < 0) return; var feat = boss.Feats[pick]; wait[pick] = feat.Wait * Between(.85f, 1.25f) * (1 - .10f * me.Part) / boss.Haste; then = feat.Then; last = feat.What; rest = Between(.45f, 1.0f) * (1.25f - .25f * skill) * (1 - .15f * me.Part) / boss.Haste; Said = feat.Say; Called = feat.What.Name; me.Wish = default; me.Unleash(feat.What);
    }
    Vector2 Around(Stage stage, Vector2 way)
    {
        foreach (var (at, r) in stage.Pillars) { var o = me.Pos - at; float along = -Vector2.Dot(o, way); if (along < 0 || along > me.Apart || (o + way * along).Length() > r + me.Girth) continue; float d = MathF.Max(.1f, o.Length()); var away = o / d; var past = new Vector2(-away.Y, away.X); if (Vector2.Dot(past, me.Foe.Pos - at) < 0) past = -past; return Vector2.Normalize(past + away * Math.Clamp((r + me.Girth + .6f - d) * .5f, -.6f, .6f)); } return way;
    }
}
