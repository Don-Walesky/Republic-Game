using Republic.Core.Time;
using Republic.Core.World.Models;
using Republic.Core.Client;
using System.Text.Json;

namespace Republic.Core.Tests;

public class EnterpriseTests
{
    private static readonly DateOnly Date = new(2028,2,28);
    private static readonly RepublicTime Time = new(DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch);

    [Fact]
    public void DailyGiftSurvivesReloadAndCannotBeClaimedTwice()
    {
        var c = new Country();
        var funds = c.Treasury.Balance;
        var gems = c.SovereignGems;
        var book = c.History.Enterprise;
        book.Settle(c,Time,Date);
        book = JsonSerializer.Deserialize<CivicEconomy>(JsonSerializer.Serialize(book))!;
        book.Settle(c,Time,Date);
        book.Settle(c,Time,Date.AddDays(-1));
        Assert.Equal(funds + 10000,c.Treasury.Balance);
        book.Settle(c,Time,Date.AddDays(1));
        Assert.Equal(gems + 4,c.SovereignGems);
        Assert.Equal(Date,book.Founded);
        Assert.Equal(funds + 20000,c.Treasury.Balance);
    }

    [Fact]
    public void OversightPreventsCorruptionAndDuplicateDeals()
    {
        var c = new Country();
        c.Treasury.Deposit(150000);
        var book = c.History.Enterprise;
        var index = c.CorruptionIndex;
        var approval = c.HappinessRating;
        var balance = c.Treasury.Balance;
        Assert.NotNull(book.Act(c,Time,null,"safeguard","capital","",Date));
        Assert.Equal(index,c.CorruptionIndex);
        Assert.Equal(approval-1,c.HappinessRating);
        Assert.Equal(balance-55000,c.Treasury.Balance);
        Assert.Null(book.Act(c,Time,null,"sign","capital","",Date));
        c.History.Career.Opposition = true;
        Assert.Null(book.Act(c,Time,null,"sign","union","",Date));
    }

    [Fact]
    public void OverseasIncomeIsTaxedOnceAndCanBeReinvestedAtHome()
    {
        var c = new Country();
        c.Treasury.Deposit(100000);
        var book = c.History.Enterprise;
        book.Settle(c,Time,Date);
        var market = CivicEconomy.Markets(c,null,Time)[0];
        var host = market.Id;
        Assert.Null(book.Act(c,Time,null,"expand","investor_solaria_energy",host,Date));
        Assert.Null(book.Act(c,Time,null,"expand","investor_vanguard_steel",c.Id,Date));
        Assert.NotNull(book.Act(c,Time,null,"expand","investor_vanguard_steel",host,Date));
        Assert.Null(book.Act(c,Time,null,"expand","investor_vanguard_steel",host,Date));
        var balance = c.Treasury.Balance;
        book.Settle(c,Time,Date.AddDays(2));
        book.Settle(c,Time,Date.AddDays(2));
        var tax = 160000 * CivicEconomy.MarketRate(market);
        Assert.Equal(tax,book.Ventures[0].TaxPaid);
        Assert.Equal(balance + 10000 + tax,c.Treasury.Balance);
        var gdp = c.GDP;
        Assert.NotNull(book.Act(c,Time,null,"reinvest","","",Date.AddDays(2)));
        Assert.Equal(gdp + tax * 1.2,c.GDP);
        Assert.Null(book.Act(c,Time,null,"reinvest","","",Date.AddDays(2)));
    }

    [Fact]
    public void ReorderingMarketsDoesNotChangeContractProfit()
    {
        var target = Country.Found("Target Republic", Time, "target", profile: new CountryProfile("Target Republic", population: 50_000_000, foundingTime: Time));
        var other = new Country { Id = "other" };
        int Open(Country[] markets)
        {
            var home = new Country { Id = "home" };
            home.Treasury.Deposit(100000);
            var book = home.History.Enterprise;
            Assert.NotNull(book.Act(home, Time, markets, "expand", "investor_vanguard_steel", target.Id, Date));
            return Assert.Single(book.Ventures).Profit;
        }
        Assert.Equal(0.025, CivicEconomy.MarketRate(target));
        Assert.Equal(Open([target, other]), Open([other, target]));
    }

    [Fact]
    public void RoutedDealAndVenturePersist()
    {
        var folder = Directory.CreateTempSubdirectory("republic-commerce-");
        try
        {
            var path = Path.Combine(folder.FullName,"state.json");
            var save = Path.ChangeExtension(path,".sav");
            var request = Path.Combine(folder.FullName,"request.json");
            var c = new Country { Name = "Aster" };
            c.Treasury.Deposit(300000);
            PresidentialDeskBridge.SaveAuthoritativeState(c,Time,0,save);
            void Order(string choice,string id,string market = "")
            {
                File.WriteAllText(request, JsonSerializer.Serialize(new { action="enterprise", choice,id,market,request_id=Guid.NewGuid().ToString() }));
                var result = PresidentialDeskBridge.ProcessPendingDecisionRequest(path,save,request);
                Assert.True(result?.Success,result?.Message);
            }
            Order("sign","steel");
            var snapshot = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path));
            var destination = snapshot.GetProperty("diplomatic_profiles")[1].GetProperty("country_id").GetString()!;
            Order("expand","investor_meridian_tech",destination);
            Order("collect","");
            var data = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path)).GetProperty("enterprise");
            Assert.Equal(1,data.GetProperty("ventures").GetArrayLength());
            Assert.Equal("Signed",data.GetProperty("offers")[0].GetProperty("decision").GetString());
        }
        finally { folder.Delete(true); }
    }
}
