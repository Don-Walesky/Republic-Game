using Republic.Core.Networking;
using Republic.Core.World;

namespace Republic.Core.Tests;

public class FlexibleTradePersistenceTests
{
    [Fact]
    public void NegotiationsSurviveRestartAndSettleOnce()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        var offer = new FlexibleTradeTerms("nera", "tala", currencyPayment: 4);
        try
        {
            using (var host = new RepublicHost(saveFilePath: path))
            {
                Assert.True(host.TryClaimCountry("vale", "nera"));
                Assert.True(host.TryClaimCountry("sori", "tala"));
                host.RegisterTreasury("nera", new(10, "nera"));
                host.RegisterTreasury("tala", new(0, "tala"));
                Assert.True(host.SubmitFlexibleTradeProposal("vale", offer));
                Assert.False(host.SubmitFlexibleTradeProposal("vale", offer));
            }
            using (var host = new RepublicHost(saveFilePath: path))
            {
                var counter = offer with { LastModifiedByCountryId = "tala", RevisionNumber = 2,
                    Status = FlexibleTradeStatus.Countered, CurrencyPayment = 3,
                    ProposerApproved = false, TargetApproved = true };
                Assert.False(host.CounterFlexibleTradeProposal("sori", offer.Id, counter with { Id = "new" }));
                Assert.True(host.CounterFlexibleTradeProposal("sori", offer.Id, counter));
                Assert.False(host.CounterFlexibleTradeProposal("sori", offer.Id, counter));
                Assert.False(host.AcceptFlexibleTrade("sori", offer.Id));
                Assert.True(host.AcceptFlexibleTrade("vale", offer.Id));
            }
            using var restored = new RepublicHost(saveFilePath: path);
            Assert.False(restored.AcceptFlexibleTrade("vale", offer.Id));
            Assert.False(restored.SubmitFlexibleTradeProposal("vale", offer));
            Assert.Equal(7, restored.GetOrCreateTreasury("nera").Balance);
            Assert.Equal(3, restored.GetOrCreateTreasury("tala").Balance);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
