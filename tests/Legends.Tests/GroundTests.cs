using System.Numerics;
using Legends.Core;
using Xunit;
namespace Legends.Tests;

/// <summary>Dangerous floor must be fair: there is always a place to go, and always the time to get there.</summary>
public class GroundTests
{
    const float Run = 6.2f, Late = .35f; public static IEnumerable<object[]> All => Breeds.All.Values.SelectMany(b => b.Moves.Where(m => m.Ground is not null).Select(m => new object[] { b.Name, m.Name }));
    static Move Of(string breed, string move) => Breeds.All.Values.First(b => b.Name == breed).Moves.First(m => m.Name == move);

    [Fact] public void EveryDungeonBossHasAFloorOfItsOwn()
    {
        var bosses = new[] { 17306, 17308, 17536, 17381, 17380, 17377 }; var first = bosses.Select(k => Breeds.All[k].Moves.Where(m => m.Ground is not null).SelectMany(m => m.Ground!).Select(p => p.Figure).Distinct().ToArray()).ToArray(); Assert.All(first, f => Assert.NotEmpty(f));
        for (int i = 0; i < first.Length; i++) for (int k = i + 1; k < first.Length; k++) Assert.False(first[i].ToHashSet().SetEquals(first[k]), $"{bosses[i]} and {bosses[k]} do the same");
    }

    /// <summary>From anywhere near the boss somebody who looks up a third of a second late can run out of it, without a roll. Low waves are jumped, high ones have a hole.</summary>
    [Theory, MemberData(nameof(All))] public void ThereIsAlwaysAWayOut(string breed, string move)
    {
        var dice = new Random(4); foreach (var raw in Of(breed, move).Ground!) for (float r = 2.5f; r <= 16; r += 1.5f) for (int i = 0; i < 24; i++)
        {
            var hero = new Vector2(MathF.Sin(i * .2618f), MathF.Cos(i * .2618f)) * r; if (raw.OnHero) hero = default; var p = raw.Filled(dice, hero); if (p.Figure == Figure.Wave) { if (p.High) { float Way(float from, float at) { float a = from - at; a -= MathF.Round(a / MathF.Tau) * MathF.Tau; return Math.Max(0, Math.Abs(a) - p.Gap / 2 + .06f); } var all = Of(breed, move).Ground!; int n = Array.IndexOf(all, raw); // the first from where the hero stands, the others from the hole before
                if (n == 0) { float walk = Way(MathF.Atan2(hero.X, hero.Y), p.Turn + p.GapAt) * r; Assert.True(walk <= Run * (p.Warn - Late + Math.Max(0, r - p.Inner) / p.Speed), $"the hole is too far: {walk:0} yd at {r}"); } else if (r <= 9) { float walk = Way(all[n - 1].GapAt, all[n].GapAt) * r; Assert.True(walk <= Run * (all[n].After - all[n - 1].After), $"the next hole is too far: {walk:0} yd at {r}"); } } else Assert.True(p.Wide / p.Speed < .4f, "too wide to jump"); continue; }
            float time = p.Warn - Late, reach = Run * time; bool way = false; for (float d = 0; d <= reach && !way; d += .4f) for (int k = 0; k < 24 && !way; k++) way = !p.Covers(hero + new Vector2(MathF.Sin(k * .2618f), MathF.Cos(k * .2618f)) * d); Assert.True(way, $"{move}: no way out from {hero}");
        }
    }

    [Fact] public void WhatIsDrawnIsWhatHurts()
    {
        var lane = new Patch(Figure.Lane, 10) { Wide = 2 }; Assert.True(lane.Covers(new(0, 5))); Assert.True(lane.Covers(new(.9f, 9))); Assert.False(lane.Covers(new(1.2f, 5))); Assert.False(lane.Covers(new(0, -1))); Assert.False(lane.Covers(new(0, 11)));
        var turned = lane with { Turn = MathF.PI / 2 }; Assert.True(turned.Covers(new(5, 0))); Assert.False(turned.Covers(new(0, 5)));
        var ring = new Patch(Figure.Ring, 10) { Inner = 4 }; Assert.False(ring.Covers(new(0, 3))); Assert.True(ring.Covers(new(0, 7))); Assert.False(ring.Covers(new(0, 11)));
        var wheel = new Patch(Figure.Spokes, 10) { Arms = 4, Wide = 2, Spin = MathF.PI / 4 }; Assert.True(wheel.Covers(new(0, 6))); Assert.False(wheel.Covers(new(4, 4))); Assert.True(wheel.Covers(new(4, 4), 1)); Assert.False(wheel.Covers(new(0, 6), 1));
        var wave = new Patch(Figure.Wave, 12) { Inner = 1, Speed = 5, Wide = 1, Gap = 1, GapAt = 0 }; Assert.True(wave.Covers(new(0, -6), 1)); Assert.False(wave.Covers(new(0, 6), 1)); Assert.False(wave.Covers(new(0, -6), 0));
        var tiles = new Patch(Figure.Tiles, 20) { Wide = 4 }; Assert.NotEqual(tiles.Covers(new(2, 2)), tiles.Covers(new(6, 2))); Assert.NotEqual(tiles.Covers(new(2, 2)), (tiles with { Odd = 1 }).Covers(new(2, 2)));
    }

    [Fact] public void TheSlimeLeavesADryPlaceCloseBy()
    {
        var dice = new Random(1); for (int i = 0; i < 200; i++) { float a = dice.NextSingle() * MathF.Tau, r = 2 + dice.NextSingle() * 16; var hero = new Vector2(MathF.Sin(a), MathF.Cos(a)) * r; var p = Grounds.Tide(3)[0].Filled(dice, hero); Assert.True(p.Holes.Length >= 1); Assert.True(p.Holes.Min(h => (h - hero).Length()) < 8.5f, $"nearest dry place {p.Holes.Min(h => (h - hero).Length()):0.0}"); Assert.All(p.Holes, h => Assert.False(p.Covers(h))); }
    }

    [Fact] public void StandingStillCosts()
    {
        var blows = Breeds.All[17308].Moves.First(m => m.Name == "Bane of Treachery").Ground!; Assert.All(blows, b => Assert.True(b.OnHero && b.Covers(default))); for (int i = 1; i < blows.Length; i++) Assert.True(blows[i].After > blows[i - 1].After); // and whoever runs is out of each of them in time
        Assert.All(blows, b => Assert.True(Run * (b.Warn - Late) > b.Reach + .2f));
    }

    static readonly int[] bosses = [17306, 17308, 17537, 17536, 17381, 17380, 17377]; public static IEnumerable<object[]> Bosses => bosses.Select(k => new object[] { k });

    /// <summary>One is locked up with every dungeon boss, and there is still room to get out of its way.</summary>
    [Theory, MemberData(nameof(Bosses))] public void EveryDungeonBossHasARing(int kind) { var b = Breeds.All[kind]; Assert.InRange(b.Arena, 18, 30); Assert.All(b.Moves.Where(m => m.Way == Way.Ring), m => Assert.True(m.Radius < b.Arena - 4, m.Name)); }

    /// <summary>While its floor works a boss walks at the hero, and starts nothing else on the floor.</summary>
    [Theory, MemberData(nameof(Bosses))] public void ABossComesAlongWithItsFloor(int kind)
    {
        var floors = Breeds.All[kind].Moves.Where(m => m.Way == Way.Floor && m.Stir > 0).ToArray(); if (kind != 17537) Assert.NotEmpty(floors);
        foreach (var m in floors)
        {
            var f = new Foe(kind, Breeds.All[kind], 90000, 300, 3); f.Wake(); var hero = new Vector2(0, 14); int others = 0; f.Began = b => { if (b != m && f.Stirring && b.Way is not (Way.Swing or Way.Bolt or Way.Call)) others++; }; for (int i = 0; i < 40; i++) f.Think(.05f, hero, true, true, false); f.Do(m); float start = 0, end = 0; bool stirred = false; for (int i = 0; i < 400; i++) { f.Think(.02f, hero, true, true, false); if (f.Stirring && !stirred) { stirred = true; start = (hero - f.At).Length(); } if (f.Stirring) { f.At += f.Want * .02f; end = (hero - f.At).Length(); } if ((hero - f.At).Length() < 5) hero += Vector2.UnitY * 9; }
            Assert.True(stirred, m.Name); Assert.Equal(0, others);
        }
    }

    /// <summary>Whoever keeps running for a wheel's whole length has the boss behind them the whole time, not left at the place where it began.</summary>
    [Fact] public void OmorWalksInsideHisWheel()
    {
        var omor = Breeds.All[17308]; Assert.All(omor.Moves.Where(m => m.Name.Contains("heel of shadow")), m => { Assert.True(m.Stir > 6); Assert.All(m.Ground!, g => Assert.True(g.Follows)); }); var f = new Foe(17308, omor, 90000, 300, 1); f.Wake(); var hero = new Vector2(0, 18); for (int i = 0; i < 60; i++) f.Think(.05f, hero, true, true, false); f.Do(omor.Moves.First(m => m.Name == "Wheel of shadow")); float gone = 0; for (int i = 0; i < 450; i++) { f.Think(.02f, hero, true, true, false); if (!f.Stirring) continue; f.At += f.Want * .02f; gone += f.Want.Length() * .02f; } Assert.True(gone > 6, $"walked {gone:0.0} yards");
    }
}
