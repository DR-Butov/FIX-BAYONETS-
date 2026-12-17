using System;
using System.Numerics;
using FixBayonets;
using Xunit;

namespace FixBayonets.Tests;

public class StabClipTests
{
    private const string Gun = "Weapon_root_anim";

    // Three frames at 10 fps: the gun goes 0.2 forward and turns 90 degrees about y, then back.
    private static readonly string Json = """
        {"fps": 10, "hit": 1, "tracks": {
          "Weapon_root_anim": [[0,0,0, 0,0,0,1], [0,0,0.2, 0,0.70710678,0,0.70710678], [0,0,0, 0,0,0,1]]
        }}
        """;

    private static void Near(float expected, float actual) => Assert.Equal(expected, actual, 4);

    [Fact]
    public void ParsesFramesAndTiming()
    {
        StabClip clip = StabClip.Parse(Json);

        Assert.NotNull(clip);
        Near(0.2f, clip.Duration);
        Near(0.1f, clip.HitTime);
        Assert.True(clip.HasTrack(Gun));
        Assert.False(clip.HasTrack("nothing"));
    }

    [Fact]
    public void SamplesAFrame()
    {
        StabClip clip = StabClip.Parse(Json);

        Assert.True(clip.TrySample(Gun, 0.1f, out Vector3 p, out Quaternion q));
        Near(0.2f, p.Z);
        Near(0.70710678f, q.Y);
        Near(0.70710678f, q.W);
    }

    [Fact]
    public void InterpolatesBetweenFrames()
    {
        StabClip clip = StabClip.Parse(Json);

        clip.TrySample(Gun, 0.05f, out Vector3 p, out Quaternion q);
        Near(0.1f, p.Z);
        // Halfway to 90 degrees about y is 45 degrees.
        Near(0.38268343f, q.Y);
        Near(0.92387953f, q.W);
    }

    [Fact]
    public void IdentityOutsideTheClip()
    {
        StabClip clip = StabClip.Parse(Json);

        Assert.False(clip.TrySample(Gun, -0.01f, out _, out _));
        Assert.False(clip.TrySample(Gun, 0.25f, out _, out _));
        Assert.False(clip.TrySample("nothing", 0.1f, out _, out _));
    }

    [Fact]
    public void HitDefaultsToFortyPercent()
    {
        StabClip clip = StabClip.Parse(Json.Replace("\"hit\": 1", "\"hit\": null"));

        Near(0.08f, clip.HitTime);
    }

    [Fact]
    public void BrokenOrEmptyFileGivesNull()
    {
        Assert.Null(StabClip.Parse("{ not json"));
        Assert.Null(StabClip.Parse(""));
        Assert.Null(StabClip.Parse("{\"fps\": 30, \"tracks\": {}}"));
        Assert.Null(StabClip.Parse("{\"fps\": 0, \"tracks\": {\"Weapon_root_anim\": [[0,0,0,0,0,0,1],[0,0,0,0,0,0,1]]}}"));
    }

    [Fact]
    public void HitAtTheFirstFrameStillHappens()
    {
        StabClip atZero = StabClip.Parse(Json.Replace("\"hit\": 1", "\"hit\": 0"));
        StabClip before = StabClip.Parse(Json.Replace("\"hit\": 1", "\"hit\": -3"));

        // The stab's first frame starts at 0: a hit there must still be crossed once.
        Assert.InRange(atZero.HitTime, 1e-6f, 0.05f);
        Assert.InRange(before.HitTime, 1e-6f, 0.05f);
    }

    [Fact]
    public void NonFiniteNumbersAreRejected()
    {
        Assert.Null(StabClip.Parse(Json.Replace("\"fps\": 10", "\"fps\": \"NaN\"")));
        Assert.Null(StabClip.Parse(Json.Replace("\"fps\": 10", "\"fps\": \"Infinity\"")));
        Assert.Null(StabClip.Parse(Json.Replace("[0,0,0.2, 0,0.70710678,0,0.70710678]", "[0,0,\"NaN\", 0,0,0,1]")));
        Assert.Null(StabClip.Parse(Json.Replace("\"hit\": 1", "\"hit\": \"NaN\"")));
    }

    [Fact]
    public void ZeroQuaternionIsRejected()
    {
        Assert.Null(StabClip.Parse(Json.Replace("[0,0,0.2, 0,0.70710678,0,0.70710678]", "[0,0,0.2, 0,0,0,0]")));
    }

    [Fact]
    public void TracksOfDifferentLengthsAreRejected()
    {
        string json = Json.Replace("\"tracks\": {", "\"tracks\": {\"Base HumanLUpperarm\": [[0,0,0,0,0,0,1],[0,0,0,0,0,0,1]],");
        Assert.Null(StabClip.Parse(json));
    }

    [Fact]
    public void ProceduralPeaksAtFortyPercent()
    {
        StabClip clip = StabClip.FromProcedural(0.25f, 0.35f);

        Near(0.35f, clip.Duration);
        Near(0.14f, clip.HitTime);
        Assert.True(clip.TrySample(Gun, 0.14f, out Vector3 p, out Quaternion q));
        Assert.InRange(p.Z, 0.249f, 0.2501f);
        Near(1f, q.W);
    }

    [Fact]
    public void ProceduralMovesTheArmsWithTheGun()
    {
        // As in the Blender reference: the upper arms go forward with the gun, or the left hand cannot reach the handguard.
        StabClip clip = StabClip.FromProcedural(0.25f, 0.35f);

        foreach (string arm in new[] { StabClip.LeftUpperarm, StabClip.RightUpperarm })
        {
            Assert.True(clip.TrySample(arm, 0.14f, out Vector3 p, out Quaternion q));
            Assert.InRange(p.Z, 0.249f, 0.2501f);
            Near(1f, q.W);
        }
    }
}

public class ShippedClipTests
{
    [Fact]
    public void TheUsersClipLoads()
    {
        string path = System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "client", "stab_clip.json");
        StabClip clip = StabClip.Parse(System.IO.File.ReadAllText(path));

        Assert.NotNull(clip);
        // 12 frames at 30 fps; the user's "hit" sphere stands for frame 4.
        Assert.Equal(11f / 30f, clip.Duration, 4);
        Assert.Equal(4f / 30f, clip.HitTime, 4);
        Assert.True(clip.HasTrack(StabClip.LeftUpperarm));
        Assert.True(clip.HasTrack(StabClip.RightUpperarm));
        // The gun's peak, frame 4: straight forward a quarter of a metre.
        Assert.True(clip.TrySample(StabClip.Gun, 4f / 30f, out System.Numerics.Vector3 p, out _));
        Assert.InRange(p.Z, 0.24f, 0.26f);
        Assert.InRange(System.Math.Abs(p.X) + System.Math.Abs(p.Y), 0f, 0.001f);
    }
}
