namespace Republic.Core.Tests.Economy;

using Republic.Core.Time;
using Republic.Core.World.Models;
using Xunit;

public class NationalAccountsTests
{
    [Fact]
    public void RoadIsPaidOnceAndAddsOutputOnlyOnDelivery()
    {
        var now = RepublicClock.CreateControlled().CurrentTime;
        var country = Country.Found("Arcadia", now);
        var initial = country.GDP;
        Assert.Null(country.StartRoadProject(now));
        country.Treasury.Deposit(500_000);
        Assert.NotNull(country.StartRoadProject(now));
        Assert.Equal(0, country.Treasury.Balance);
        NationalAccounts.Advance(country, 86399);
        Assert.Equal(initial, country.GDP);
        NationalAccounts.Advance(country, 86400);
        NationalAccounts.Advance(country, 86401);
        Assert.Equal(initial + 90_000, country.GDP);
        Assert.Single(country.Accounts.Recent);
        Assert.Equal(0, country.Treasury.Balance);
    }

    [Fact]
    public void PolicyReversalRestoresOutputAndAccessWithoutMintingMoney()
    {
        var country = Country.Found("Arcadia", RepublicClock.CreateControlled().CurrentTime);
        var start = country.GDP;
        country.Accounts.AdjustPolicy(country, "Increase", 20000, .001);
        country.Accounts.AdjustPolicy(country, "Reverse", -20000, -.001);
        Assert.Equal(start, country.GDP);
        Assert.Equal(.71, country.Accounts.Health, 8);
        Assert.Equal(0, country.Accounts.PolicyOutput);
        Assert.Equal(0, country.Treasury.Balance);
    }
}
