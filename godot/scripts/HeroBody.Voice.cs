using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The hero's voice. Effort is short: a grunt with some light blows, a louder one with every heavy one and with the end of a string. Words are rare: at the first blow of a fight, on a charge, when a boss wakes and when he lies there. All of it is the client's own voice of that race and sex. There is one mouth: nothing covers a word, a word cuts off a grunt.</summary>
public partial class HeroBody
{
    AudioStreamPlayer? mouth; float busy, breath; bool words; readonly Dictionary<string, float> said = []; float peace = 99;
    public readonly List<string> Said = [];
    /// <summary>One sound from the mouth. `gap`: seconds until these words may come again.</summary>
    bool Speak(string what, float louder, bool word, float gap = 0, float pitch = 1)
    {
        if (Game.Voices <= .01f || busy > 0 && (words || !word) || Rules.Dead || said.TryGetValue(what, out float t) && G.Clock - t < gap) return false; if (Sounds.Get($"voice/{voice}/{what}") is not { } s) return false;
        if (mouth is null) AddChild(mouth = new()); mouth.Stop(); mouth.Stream = s.Sound; mouth.VolumeDb = s.Loud + louder + Mathf.LinearToDb(Game.Voices); mouth.PitchScale = pitch * (.97f + GD.Randf() * .06f); mouth.Play(); busy = Math.Min(3, (float)s.Sound.GetLength()) * (word ? 1 : .8f); words = word; said[what] = G.Clock; Said.Add($"{G.Clock:0.0} {what}"); return true;
    }
    /// <summary>Effort. 0: a light blow, not every one. 1: a heavy one. 2: everything there is.</summary>
    void Grunt(int strong)
    {
        if (strong == 0 && (breath > 0 || GD.Randf() > .4f) || strong == 1 && breath > 0 || breath > 1.2f) return; bool loud = strong == 2 && Sounds.Has($"voice/{voice}/strong");
        if (Speak(loud ? "strong" : "attack", strong switch { 0 => -5, 1 => -1, _ => 2.5f }, false, pitch: strong switch { 0 => 1.03f, 1 => 1, _ => loud ? 1 : .94f })) breath = strong == 0 ? 2.8f : 2.6f;
    }
    /// <summary>What belongs to a skill as it begins.</summary>
    void Shout(Skill s)
    {
        if (peace > 12 && Open()) return; if (s.Cooldown >= 45 && Speak("charge", 2, true, 12)) return; if (s.Form == Form.Dash && GD.Randf() < .4f && Speak("charge", 1, true, 24)) return;
        int strong = s.Raised || s.Smash || s.Heavy && s.End || s.Cooldown >= 45 ? 2 : s.Heavy || s.End || s.Form == Form.Dash ? 1 : 0; if (s.Raised) Later(Math.Max(0, Rules.Lead - .16f), () => Grunt(2)); else if (s.Form != Form.Self || s.Cooldown >= 20) Grunt(strong);
    }
    /// <summary>The first blow after some peace.</summary>
    bool Open() { peace = 0; return GD.Randf() < .65f && Speak(Rules.Caster && GD.Randf() < .7f ? "fire!" : "attack!", 1, true, 25); }
    /// <summary>A boss has seen the hero.</summary>
    public void Meets() { peace = 0; Later(1.6f, () => Speak(GD.Randf() < .5f ? "incoming" : "attack!", 2, true)); }
    /// <summary>The last one has fallen. After a boss always, after others now and then.</summary>
    public void Won(bool boss) { if (boss) Later(1.7f, () => Speak("cheer", 2, true)); else if (GD.Randf() < .3f) Later(.9f, () => Speak("cheer", 0, true, 75)); }
    void Breathe(float dt) { busy -= dt; breath -= dt; if (G.Foes.Any(f => f.Rules.Awake && !f.Rules.Dead)) peace = 0; else peace += dt; }
}
