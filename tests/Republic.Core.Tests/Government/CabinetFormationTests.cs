namespace Republic.Core.Tests.Government;

using System.Text.Json;
using Republic.Core.Cabinet.Models;
using Republic.Core.World.Models;
using Xunit;

public class CabinetFormationTests
{
    private readonly DateTimeOffset now = DateTimeOffset.UtcNow;

    [Fact]
    public void FiveImmediateThenHearingRequiresSignatureAndSurvivesReload()
    {
        var c = new Country();
        var f = new CabinetFormation();
        foreach (var seat in Enum.GetValues<CabinetPortfolio>().Take(5))
        {
            Assert.True(f.Decide(c, seat, "technocrat", "standard", f.Revision, now).Success);
            Assert.NotNull(c.GetMinister(seat));
        }
        Assert.Equal(0, f.FreeRemaining);
        Assert.Equal(1, f.SpeedUps);
        var old = c.GetMinister(CabinetPortfolio.Finance);
        var approval = c.HappinessRating;
        Assert.True(f.Decide(c, CabinetPortfolio.Finance, "loyalist", "standard", 5, now).Success);
        Assert.Equal(now.AddMinutes(10), f.RatifiedAt);
        f = JsonSerializer.Deserialize<CabinetFormation>(JsonSerializer.Serialize(f))!;
        Assert.False(f.Decide(c, CabinetPortfolio.Finance, "loyalist", "confirm", 6, now.AddSeconds(599)).Success);
        Assert.False(f.Decide(c, CabinetPortfolio.Interior, "loyalist", "standard", 6, now.AddMinutes(12)).Success);
        Assert.Same(old, c.GetMinister(CabinetPortfolio.Finance));
        Assert.Equal(approval, c.HappinessRating);
        Assert.True(f.Decide(c, CabinetPortfolio.Finance, "loyalist", "confirm", 6, now.AddMinutes(10)).Success);
        Assert.NotSame(old, c.GetMinister(CabinetPortfolio.Finance));
        Assert.False(f.Decide(c, CabinetPortfolio.Finance, "loyalist", "confirm", 6, now.AddMinutes(10)).Success);
    }

    [Fact]
    public void SpeedUpConsumesStockAndDoesNotAppoint()
    {
        var c = new Country();
        var f = new CabinetFormation { FreeRemaining = 0 };
        bool Act(string mode) => f.Decide(c, CabinetPortfolio.Health, "technocrat", mode, f.Revision, now).Success;
        Assert.True(Act("standard"));
        Assert.False(Act("speed_up"));
        f.SpeedUps = 1;
        Assert.True(Act("speed_up"));
        Assert.Equal(0, f.SpeedUps);
        Assert.Null(c.GetMinister(CabinetPortfolio.Health));
        Assert.False(Act("speed_up"));
        Assert.True(Act("confirm"));
        Assert.NotNull(c.GetMinister(CabinetPortfolio.Health));
    }

    [Theory]
    [InlineData("technocrat")]
    [InlineData("loyalist")]
    public void GemOrderCostsOnceAndCannotTriggerPenalties(string type)
    {
        var c = new Country { CorruptionIndex = 95, SovereignGems = CabinetFormation.GemPrice - 1 };
        var f = new CabinetFormation();
        var approval = c.HappinessRating;
        var stability = c.BaselineStability;
        var reports = c.MediaReports.Count;
        bool Buy() => f.Decide(c, CabinetPortfolio.Interior, type, "gems", 0, now).Success;
        Assert.False(Buy());
        Assert.Null(c.GetMinister(CabinetPortfolio.Interior));
        c.SovereignGems = CabinetFormation.GemPrice * 2;
        Assert.True(Buy());
        Assert.False(Buy());
        Assert.Equal(CabinetFormation.GemPrice, c.SovereignGems);
        Assert.Equal(5, f.FreeRemaining);
        Assert.Equal(89, c.CorruptionIndex);
        Assert.Equal(reports, c.MediaReports.Count);
        Assert.True(c.HappinessRating >= approval && c.BaselineStability >= stability);
        Assert.True(c.GetMinister(CabinetPortfolio.Interior)!.Competence >= .95);
    }

    [Fact]
    public void NoSecondAwardOrOppositionAccess()
    {
        var c = new Country();
        c.CampaignOffice.ElectionResolved = true;
        Assert.Null(CabinetFormation.For(c));
        c.CampaignOffice.ElectionWon = true;
        var f = CabinetFormation.For(c)!;
        Assert.True(f.Decide(c, CabinetPortfolio.Health, "technocrat", "standard", 0, now).Success);
        Assert.False(f.Decide(c, CabinetPortfolio.Health, "technocrat", "standard", 1, now).Success);
        Assert.True(f.Decide(c, CabinetPortfolio.Health, "dismiss", "standard", 1, now).Success);
        c.History.Career.Elections++;
        Assert.Equal(4, CabinetFormation.For(c)!.FreeRemaining);
        c.History.Career.Opposition = true;
        Assert.False(f.Decide(c, CabinetPortfolio.Health, "loyalist", "gems", 2, now).Success);
    }
}
