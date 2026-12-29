using Godot;
using Legends.Duel;
using Act = Legends.Duel.Act;
using Way = Legends.Duel.Way;
using N2 = System.Numerics.Vector2;
namespace Legends;

public partial class Game
{
    /// <summary>Every boss named does everything it can once, in its own room, and each time there is a small picture: `--try=feats --boss=vancleef,arugal [--a=Mage]`. With `--two` there is also one of the warning.</summary>
    async Task TryFeats()
    {
        string dir = Main.Work + "shots/feats"; System.IO.Directory.CreateDirectory(dir); string cls = Main.Value("--a") ?? "Warrior"; async Task Small(string name) { await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw); using var pic = GetViewport().GetTexture().GetImage(); pic.Resize(640, 360, Image.Interpolation.Bilinear); pic.SaveJpg($"{dir}/{name}.jpg", .86f); }
        foreach (string key in (Main.Value("--boss") ?? "herod").Split(','))
        {
            var boss = Bosses.Of(key); double began = Clock; ulong t0 = Time.GetTicksMsec(); await Fights(new Bill(cls, cls, boss.Realm, 1, 0, 1, Boss: key), 3); GD.Print($"[feats] {key}: there after {(Time.GetTicksMsec() - t0) / 1000f:0.0} s"); var m = Match!; m.Bout.Endless = true; m.Alone = true; m.Hands[0]!.Driven = Vector2.Zero; await Sleep(1.6); await Small($"{key}-00"); for (int i = 0; i < 600 && m.Bout.Phase != Phase.Fight; i++) await Frame(); await Sleep(.8); await Small($"{key}-01"); var it = m.B.Rules; var me = m.A.Rules; N2 post = it.Pos, door = me.Pos; int nr = 1;
            foreach (var f in boss.Feats)
            {
                nr++; m.Bout.Floors.Clear(); m.Bout.Shots.Clear(); me.Health = 100; it.Health = 100; if (!boss.Fixed) it.Pos = post; float near = boss.Girth + me.Girth + (f.What.Way is Way.Swing or Way.Cone or Way.Round ? 1.6f : 7); me.Pos = m.Bout.Stage.Keep(post + N2.Normalize(door - post) * (boss.Fixed ? (door - post).Length() : near), .5f); me.Free(0); it.Free(0); m.A.Keep(); m.B.Keep(); await Sleep(.35); it.Unleash(f.What); var a = it.Blow ?? f.What; float first = a.Lead + (a.Way == Way.Floor && a.Ground is { Length: > 0 } g ? g.Min(p => p.After + p.Warn) : a.Way == Way.Rush ? .15f : a.Way == Way.Shot ? .22f : 0), more = a.Ground is { Length: > 2 } g2 ? Math.Min(1.1f, (g2.Max(p => p.After) - g2.Min(p => p.After)) * .5f) : 0; double from = Clock; if (Main.Has("--two")) { while (Clock - from < first * .7f) await Frame(); await Small($"{key}-{nr:00}a"); } while (Clock - from < first + .08f + more) await Frame(); await Small($"{key}-{nr:00}");
                for (int i = 0; i < 420 && (it.Now != Act.Free || m.Bout.Floors.Count > 0 && Clock - from < first + 2.2f + more); i++) { me.Health = 100; await Frame(); }
            }
            GD.Print($"[feats] {key}: {boss.Feats.Length} moves in {Clock - began:0} s, {(Time.GetTicksMsec() - t0) / 1000f:0.0} s of real time");
        }
    }
}
