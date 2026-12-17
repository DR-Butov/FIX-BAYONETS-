using System.Collections.Generic;
using FixBayonets;
using Xunit;

namespace FixBayonets.Tests;

public class StabMathTests
{
    private const float Total = 0.35f;
    private const float Distance = 0.25f;

    [Fact]
    public void CurveIsZeroAtEnds()
    {
        Assert.Equal(0f, ThrustCurve.Offset(0f, Total, Distance));
        Assert.Equal(0f, ThrustCurve.Offset(-1f, Total, Distance));
        Assert.Equal(0f, ThrustCurve.Offset(Total, Total, Distance));
        Assert.Equal(0f, ThrustCurve.Offset(1f, Total, Distance));
    }

    [Fact]
    public void CurvePeaksAtFortyPercent()
    {
        Assert.Equal(Distance, ThrustCurve.Offset(Total * 0.4f, Total, Distance), 4);
    }

    [Fact]
    public void CurveNeverExceedsDistanceAndRisesThenFalls()
    {
        float previous = 0f;
        bool falling = false;
        for (float t = 0.001f; t < Total; t += 0.001f)
        {
            float o = ThrustCurve.Offset(t, Total, Distance);
            Assert.InRange(o, 0f, Distance + 1e-5f);
            if (o < previous - 1e-6f) falling = true;
            else if (falling) Assert.True(o <= previous + 1e-6f, $"rose again at {t}");
            previous = o;
        }
        Assert.True(falling);
    }

    [Fact]
    public void HitFrameFiresOnce()
    {
        int hits = 0;
        float prev = 0f;
        for (float t = 0.016f; t <= Total + 0.016f; t += 0.016f)
        {
            if (ThrustCurve.IsHitFrame(prev, t, Total)) hits++;
            prev = t;
        }
        Assert.Equal(1, hits);
    }

    [Fact]
    public void HitFrameFiresOnALongFrame()
    {
        Assert.True(ThrustCurve.IsHitFrame(0f, 0.3f, Total));
    }

    [Fact]
    public void DamageFresh() => Assert.Equal(31f, StabDamage.Compute(31, 0f, false, 0.5f));

    [Fact]
    public void DamageStrength() => Assert.Equal(37.2f, StabDamage.Compute(31, 0.2f, false, 0.5f), 3);

    [Fact]
    public void DamageExhausted() => Assert.Equal(15f, StabDamage.Compute(31, 0f, true, 0.5f));

    private static bool Gate(bool hasBayonet = true, bool cursor = false, bool sprinting = false, bool reloading = false,
        bool changing = false, bool busy = false, bool stationary = false, float sinceLast = 10f) =>
        StabGate.CanStab(hasBayonet, cursor, sprinting, reloading, changing, busy, stationary, sinceLast, 0.8f);

    [Fact] public void GateAllowsNormal() => Assert.True(Gate());
    [Fact] public void GateBlocksCursor() => Assert.False(Gate(cursor: true));
    [Fact] public void GateBlocksWithoutBayonet() => Assert.False(Gate(hasBayonet: false));
    [Fact] public void GateBlocksDuringCooldown() => Assert.False(Gate(sinceLast: 0.5f));
    [Fact] public void GateBlocksSprint() => Assert.False(Gate(sprinting: true));
    [Fact] public void GateBlocksReload() => Assert.False(Gate(reloading: true));
    [Fact] public void GateBlocksWeaponChange() => Assert.False(Gate(changing: true));
    [Fact] public void GateBlocksUninterruptible() => Assert.False(Gate(busy: true));
    [Fact] public void GateBlocksStationary() => Assert.False(Gate(stationary: true));

    [Fact]
    public void StaminaOnHitSolidSurface() => Assert.Equal(5f, StabStamina.OnHit(hitDeflectLayer: true, deflectionConsumption: 5f));

    [Fact]
    public void StaminaOnHitBody() => Assert.Equal(0f, StabStamina.OnHit(hitDeflectLayer: false, deflectionConsumption: 5f));

    [Fact]
    public void ErgonomicsDropsByTheFullPenalty()
    {
        // The game: total = base * (1 + delta). Base 50, mods +10 (delta 0.2): 60; with the bayonet's -10: 50.
        float delta = BayonetErgonomics.Delta(0.2f, 50f, -10f);
        Assert.Equal(50f, 50f * (1f + delta), 3);
    }

    [Fact]
    public void ErgonomicsPenaltyOnAZeroBaseRifle()
    {
        // The game divides by max(1, base): a base of 0 must not divide by zero.
        float delta = BayonetErgonomics.Delta(0f, 0f, -10f);
        Assert.Equal(-10f, delta, 3);
    }

    [Fact]
    public void FilterSkipsSelf()
    {
        var hits = new List<(string, bool)> { ("me", true), ("bot", true) };
        Assert.Equal(1, HitFilter.FirstValid(hits, "me"));
    }

    [Fact]
    public void FilterSkipsNonBallistic()
    {
        var hits = new List<(string, bool)> { (null, false), ("bot", true) };
        Assert.Equal(1, HitFilter.FirstValid(hits, "me"));
    }

    [Fact]
    public void FilterAcceptsWorld()
    {
        var hits = new List<(string, bool)> { (null, true) };
        Assert.Equal(0, HitFilter.FirstValid(hits, "me"));
    }

    [Fact]
    public void FilterNoneGivesMinusOne()
    {
        var hits = new List<(string, bool)> { ("me", true), (null, false) };
        Assert.Equal(-1, HitFilter.FirstValid(hits, "me"));
    }
}
