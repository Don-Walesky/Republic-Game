namespace Republic.Core.Tests.World;

using Republic.Core.Economy.Treasury;
using Republic.Core.Time;
using Republic.Core.World.Models;
using Xunit.Abstractions;

public sealed class LivingWorldBalanceTests(ITestOutputHelper log)
{
    private static Country Create(long residents = 10_000_000, double output = 200_000_000_000)
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        var country = Country.Found("Republic of Test", time, "test", treasury: new RepuTreasury(100_000_000),
            grossDomesticProduct: output, profile: new CountryProfile("Republic of Test", population: residents, foundingTime: time));
        country.Accounts.OpeningGdp = country.GDP;
        return country;
    }

    [Fact]
    public void StrengthRewardsServicesAndReadinessWithoutCashHoarding()
    {
        var country = Create();
        var initial = country.GetNationalStrength();
        Assert.False(initial.Provisional);
        Assert.True(initial.Military > 0);
        country.Treasury.Deposit(10_000_000_000);
        Assert.Equal(initial.Economic, country.GetNationalStrength().Economic);
        country.Accounts.Health += .1;
        country.Accounts.Education += .1;
        Assert.True(country.GetNationalStrength().HumanCapital > initial.HumanCapital);
        foreach (var branch in country.ArmedForces.Branches) branch.ReadinessScore = 0;
        Assert.Equal(0, country.GetNationalStrength().Military);
        country.OpenRelation("partner", country.FoundingTime);
        Assert.Equal(0, country.GetNationalStrength().Diplomatic);
        country.RecognizeRelation("partner", country.FoundingTime);
        Assert.True(country.GetNationalStrength().Diplomatic > 0);
    }

    [Fact]
    public void EquivalentPerResidentOutputAndDebtCarryEqualEconomicWeight()
    {
        var small = Create();
        var large = Create(20_000_000, 400_000_000_000);
        large.Debt.DomesticDebt *= 2;
        large.Debt.ExternalDebt *= 2;
        Assert.Equal(small.GetNationalStrength().Economic, large.GetNationalStrength().Economic, 8);
        large.Debt.ExternalDebt = large.GDP;
        Assert.True(small.GetNationalStrength().Economic > large.GetNationalStrength().Economic);
    }

    [Theory]
    [InlineData(20261221)]
    [InlineData(20261222)]
    public void QuarterlyPolicyStressIsRepeatableAndDoesNotMintRepu(int seed)
    {
        double[] Run(double tariff)
        {
            var rng = new Random(seed);
            var country = Create();
            var start = country.Treasury.Balance;
            var results = new List<double>();
            for (var q = 1; q <= 40; q++)
            {
                var time = country.FoundingTime.Add(TimeSpan.FromDays(90 * q));
                country.ApplyTradeTariff(tariff + (rng.NextDouble() - .5) * .02, time);
                Assert.InRange(country.InflationRate, .5, 35);
                Assert.InRange(country.ApprovalRating, 0, 100);
                Assert.InRange(country.StateCapacityScore, 0, 1);
                Assert.InRange(country.GetNationalStrength().Total, 0, 1);
                Assert.Equal(start, country.Treasury.Balance);
                results.AddRange([country.InflationRate, country.ApprovalRating, country.TradeBalance]);
            }
            log.WriteLine($"Seed {seed}, tariff {tariff:P0}, Q40 inflation {results[^3]:F1}%, approval {results[^2]:F1}, annualized trade R{results[^1]:N0}");
            return results.ToArray();
        }

        var open = Run(.05);
        Assert.Equal(open, Run(.05));
        var protectedMarket = Run(.35);
        Assert.NotEqual(open[^1], protectedMarket[^1]);
    }
}
