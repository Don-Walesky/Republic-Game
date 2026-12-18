namespace Republic.Core.Tests.Government;

using Republic.Core.Government.Campaign.Services;
using Republic.Core.World.Models;
using Xunit;

public class CampaignNegotiationTests
{
    [Fact]
    public void PartnershipTradesTrustAndCannotBeCollectedTwice()
    {
        var c = new Country();
        var o = c.CampaignOffice;
        var business = o.InterestGroups.Single(g => g.Id == "ig_industrialists");
        var labor = o.InterestGroups.Single(g => g.Id == "ig_unions");
        Assert.Equal("Invitation", labor.Offer);
        Assert.True(CampaignService.CampaignMove(c, labor.Id, "sign").Success);
        Assert.Equal(22m, business.PlayerReputation);
        Assert.Equal("EndorsingPlayer", labor.EndorsementStatus);
        Assert.False(CampaignService.CampaignMove(c, labor.Id, "sign").Success);
        Assert.Equal(4_750_000m, o.Purse);
        Assert.Equal(250_000m, o.AccountantGeneral.TotalExpenditures);
        Assert.Equal(38m, o.Polling);
        Assert.True(CampaignService.CampaignMove(c, labor.Id, "organise").Success);
        Assert.False(CampaignService.CampaignMove(c, labor.Id, "organise").Success);
        Assert.True(CampaignService.CampaignMove(c, "", "advance").Success);
        Assert.True(CampaignService.CampaignMove(c, labor.Id, "organise").Success);
    }

    [Theory]
    [InlineData("ig_industrialists", 350000)]
    [InlineData("ig_media", 100000)]
    public void CounterPriceDependsOnTrustAndIsBinding(string id, int cost)
    {
        var c = new Country();
        var o = c.CampaignOffice;
        Assert.False(CampaignService.CampaignMove(c, id, "sign").Success);
        Assert.True(CampaignService.CampaignMove(c, id, "open").Success);
        Assert.True(CampaignService.CampaignMove(c, id, "counter").Success);
        Assert.False(CampaignService.CampaignMove(c, id, "counter").Success);
        o.Purse = cost - 1;
        Assert.False(CampaignService.CampaignMove(c, id, "sign").Success);
        Assert.Equal(35m, o.Polling);
        o.Purse = cost;
        Assert.True(CampaignService.CampaignMove(c, id, "sign").Success);
        Assert.Equal(0m, o.Purse);
        CampaignService.InitializeCampaign(c);
        Assert.Equal(0m, o.Purse);
        Assert.Equal(36m, o.Polling);
    }

    [Fact]
    public void IdleRaceMovesBothWaysAndClosesAfterBallot()
    {
        var c = new Country();
        var o = c.CampaignOffice;
        var history = new List<decimal>();
        for (int i = 0; i < 30; i++)
        {
            Assert.True(CampaignService.CampaignMove(c, "", "advance").Success);
            history.Add(o.Polling);
            Assert.Equal(100m, o.Polling + o.UndecidedPolling + o.AiOpponents.Sum(a => a.Polling));
            Assert.All(o.AiOpponents, a => Assert.True(a.Polling >= 0 && a.FundsRepu >= 0));
        }
        Assert.True(history[0] < 35 && history[3] > history[2] && history.Last() < 35);
        CampaignService.ResolveElectionNight(c);
        Assert.Equal(100m, o.ElectionBreakdown.Values.Sum());
        Assert.False(CampaignService.CampaignMove(c, "", "advance").Success);
        Assert.False(CampaignService.ExecuteDecision(c, "dec_meet_labor").Success);
    }

    [Fact]
    public void DeclineAndExpiryCancelTerms()
    {
        var c = new Country();
        Assert.True(CampaignService.CampaignMove(c, "ig_unions", "decline").Success);
        Assert.False(CampaignService.CampaignMove(c, "ig_unions", "sign").Success);
        Assert.True(CampaignService.CampaignMove(c, "ig_professionals", "open").Success);
        Assert.True(CampaignService.CampaignMove(c, "ig_professionals", "counter").Success);
        for (int i = 0; i < 2; i++) CampaignService.CampaignMove(c, "", "advance");
        Assert.False(CampaignService.CampaignMove(c, "ig_professionals", "sign").Success);
    }
}
