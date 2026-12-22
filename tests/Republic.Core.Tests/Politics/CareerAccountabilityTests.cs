namespace Republic.Core.Tests.Politics;

using Republic.Core.World.Models;

public class CareerAccountabilityTests
{
    [Fact]
    public void OldSavesKeepElapsedTimeAndNeverQueueMultipleOverdueBallots()
    {
        var c = new Country();
        var career = c.History.Career;
        career.Elections = 2;
        career.PlayedSeconds = 36_000_600;
        Assert.Equal(42_600, career.Remaining);
        career.PlayedSeconds += 200_000;
        Assert.Equal(0, career.Remaining);
        career.PlayerParty = "Union";
        career.BeginNextTerm(c, "Civic");
        Assert.True(career.Opposition);
        Assert.Equal(3, career.Elections);
        Assert.Equal(43_200, career.Remaining);
        Assert.Equal(36_200_600, career.PlayedSeconds);
    }

    [Theory]
    [InlineData("Delivered", 5)]
    [InlineData("Missed", -1)]
    [InlineData("Under construction", 2)]
    public void DistrictTrustAndOnePledgeVerdictAffectBallot(string status, double points)
    {
        var c = new Country { RuralRoadCommitment = new() { Status = status } };
        foreach (var district in c.History.Districts) district.Trust = 60;
        var career = c.History.Career;
        Assert.Equal(points, career.Accountability(c).Points);
        career.RoadVerdictRecorded = true;
        Assert.Equal(2, career.Accountability(c).Points);
    }
}
