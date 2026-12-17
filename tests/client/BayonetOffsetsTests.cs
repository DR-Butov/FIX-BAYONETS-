using FixBayonets;
using Xunit;

namespace FixBayonets.Tests;

public class BayonetOffsetsTests
{
    private const string Ak = "5ac4cd105acfc40016339859";

    [Fact]
    public void ParsesEntry()
    {
        var offsets = BayonetOffsets.Parse(
            "{\"" + Ak + "\": {\"px\": 0.1, \"py\": -0.02, \"pz\": 0.3, \"rx\": 90, \"ry\": 0, \"rz\": -180}}");

        Offset o = offsets.Get(Ak, out bool found);

        Assert.True(found);
        Assert.Equal(new Offset(0.1f, -0.02f, 0.3f, 90f, 0f, -180f), o);
    }

    [Fact]
    public void MissingHostGivesZero()
    {
        var offsets = BayonetOffsets.Parse("{}");

        Offset o = offsets.Get(Ak, out bool found);

        Assert.False(found);
        Assert.Equal(default(Offset), o);
    }

    [Fact]
    public void RoundTrip()
    {
        var offsets = BayonetOffsets.Parse("{}");
        var value = new Offset(0.01f, 0.02f, 0.03f, 10f, 20f, 30f);

        offsets.Set(Ak, value);
        Offset back = BayonetOffsets.Parse(offsets.ToJson()).Get(Ak, out bool found);

        Assert.True(found);
        Assert.Equal(value, back);
    }

    [Fact]
    public void EmptyOrBrokenFileIsEmpty()
    {
        BayonetOffsets.Parse("").Get(Ak, out bool foundInEmpty);
        BayonetOffsets.Parse("{ not json").Get(Ak, out bool foundInBroken);

        Assert.False(foundInEmpty);
        Assert.False(foundInBroken);
    }
}
