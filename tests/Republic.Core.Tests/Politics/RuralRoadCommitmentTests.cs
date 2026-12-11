namespace Republic.Core.Tests.Politics;

using Republic.Core.Cabinet.Models;
using Republic.Core.Government.Campaign;
using Republic.Core.Government.Campaign.Services;
using Republic.Core.Time;
using Republic.Core.World.Models;
using System.Text.Json;
using Xunit;

public sealed class RuralRoadCommitmentTests
{
    [Fact]
    public void StagedCampaignPledgeSurvivesReloadAndChangesCabinetPolitics()
    {
        var country = new Country();
        country.CampaignOffice.Purse = 500_000m;
        country.Treasury.Deposit(1_000_000);
        var minister = new Minister { Name = "Ayo Mensah", PoliticalConnections = 0.5 };
        country.AppointMinister(minister, CabinetPortfolio.Infrastructure);
        var now = RepublicClock.CreateControlled().CurrentTime;

        Assert.True(CampaignService.CourtInterestGroup(country, RuralRoadCommitment.StakeholderId,
            200_000m, RuralRoadCommitment.CampaignPledge).Success);
        Assert.False(CampaignService.CourtInterestGroup(country, RuralRoadCommitment.StakeholderId,
            200_000m, RuralRoadCommitment.CampaignPledge).Success);
        Assert.Equal(300_000m, country.CampaignOffice.Purse);

        var commitment = Assert.IsType<RuralRoadCommitment>(country.RuralRoadCommitment);
        commitment.BeginTerm(now);
        var balance = country.Treasury.Balance;
        Assert.True(commitment.Decide(country, now, "stage").Success);
        Assert.Equal(balance - RuralRoadCommitment.StagedCost, country.Treasury.Balance);

        country.RuralRoadCommitment = JsonSerializer.Deserialize<RuralRoadCommitment>(JsonSerializer.Serialize(commitment));
        var restored = Assert.IsType<RuralRoadCommitment>(country.RuralRoadCommitment);
        Assert.Equal(0, country.CheckProjectsCompletion(now.Add(TimeSpan.FromHours(24))));
        Assert.Equal(1, country.CheckProjectsCompletion(now.Add(TimeSpan.FromHours(48))));
        Assert.Equal("Delivered", restored.Status);
        Assert.True(restored.CreditDecisionPending);
        Assert.True(restored.Decide(country, now.Add(TimeSpan.FromHours(48)), "share_credit").Success);
        Assert.False(restored.Decide(country, now.Add(TimeSpan.FromHours(48)), "share_credit").Success);
        Assert.Equal(0.56, minister.PoliticalConnections, 8);
    }

    [Fact]
    public void RenegotiatedDeadlineAppliesStakeholderReactionOnlyOnce()
    {
        var country = new Country();
        var commitment = new RuralRoadCommitment();
        country.RuralRoadCommitment = commitment;
        var now = RepublicClock.CreateControlled().CurrentTime;
        commitment.BeginTerm(now);

        Assert.True(commitment.Decide(country, now.Add(TimeSpan.FromDays(2)), "renegotiate").Success);
        country.CheckProjectsCompletion(now.Add(TimeSpan.FromDays(4)));
        Assert.Equal("Renegotiated", commitment.Status);
        country.CheckProjectsCompletion(now.Add(TimeSpan.FromDays(6)));
        var approval = country.HappinessRating;
        Assert.Equal("Missed", commitment.Status);
        country.CheckProjectsCompletion(now.Add(TimeSpan.FromDays(7)));
        Assert.Equal(approval, country.HappinessRating);
    }
}
