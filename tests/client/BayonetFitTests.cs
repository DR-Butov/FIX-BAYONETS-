using System.Collections.Generic;
using FixBayonets;
using Xunit;

namespace FixBayonets.Tests;

public class BayonetFitTests
{
    private const string Ak = "ak", Fsb = "fsb", Kh5 = "6kh5", Ful = "fulcrum";

    [Fact]
    public void FitsTheBuildsBayonetFromTheStash()
    {
        var build = new List<(string, string)> { (Ak, Kh5) };
        var body = new List<(string, string)> { (Ak, null) };
        var stash = new List<string> { Ful, Kh5 };

        Assert.Equal(new List<(int, int)> { (1, 0) }, BayonetFit.Plan(build, body, stash));
    }

    [Fact]
    public void LeavesASlotThatAlreadyHoldsTheRightBayonet()
    {
        var build = new List<(string, string)> { (Ak, Kh5) };
        var body = new List<(string, string)> { (Ak, Kh5) };

        Assert.Empty(BayonetFit.Plan(build, body, new List<string> { Kh5 }));
    }

    [Fact]
    public void LeavesAnOccupiedSlotAlone()
    {
        // Something else already fixed there: not swapped behind the player's back.
        var build = new List<(string, string)> { (Ak, Kh5) };
        var body = new List<(string, string)> { (Ak, Ful) };

        Assert.Empty(BayonetFit.Plan(build, body, new List<string> { Kh5 }));
    }

    [Fact]
    public void NothingInTheStashNothingMoves()
    {
        var build = new List<(string, string)> { (Ak, Kh5) };
        var body = new List<(string, string)> { (Ak, null) };

        Assert.Empty(BayonetFit.Plan(build, body, new List<string> { Ful }));
    }

    [Fact]
    public void MatchesTheHostAndUsesEachKnifeOnce()
    {
        // The build's bayonet sits on the front sight; the body has the slot on the front sight too.
        var build = new List<(string, string)> { (Fsb, Ful) };
        var body = new List<(string, string)> { (Ak, null), (Fsb, null) };
        var stash = new List<string> { Ful };

        Assert.Equal(new List<(int, int)> { (0, 1) }, BayonetFit.Plan(build, body, stash));
    }

    [Fact]
    public void BuildWithoutBayonetMovesNothing()
    {
        Assert.Empty(BayonetFit.Plan(new List<(string, string)>(), new List<(string, string)> { (Ak, null) }, new List<string> { Kh5 }));
    }
}
