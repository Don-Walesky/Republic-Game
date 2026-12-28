namespace Republic.Core.Tests.Networking;

using System.Text.Json;
using Republic.Core.Economy.Treasury;
using Republic.Core.Networking;
using Republic.Core.Time;
using Republic.Core.World.Models;

public sealed class HostedGovernanceTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
    private readonly RepublicHost _host;
    private Country CountryOf(string id) => _host.World.Countries.Single(c => c.Id == id);
    private JsonElement Read(string id) => JsonSerializer.SerializeToElement(_host.ReadOffice(id), new JsonSerializerOptions(JsonSerializerDefaults.Web));
    private string Move(string who, string verb, string? target = null) =>
        Read(who).GetProperty("actions").EnumerateArray().First(a => a.GetProperty("verb").GetString() == verb &&
            (target == null || a.GetProperty("target").GetString() == target)).GetProperty("id").GetString()!;
    private void Act(string who, string verb, string? target = null) =>
        Assert.NotNull(_host.SubmitOfficeAction(who, Move(who, verb, target), Guid.NewGuid().ToString()));

    public HostedGovernanceTests()
    {
        _host = new RepublicHost(saveFilePath: _path);
        foreach (var id in new[] { "north", "south", "west" })
        {
            var c = new Country { Id = id, Name = id, FoundingTime = RepublicClock.CreateControlled().CurrentTime,
                RulingParty = new() { Name = "Union", Support = 55 }, HappinessRating = 38,
                Treasury = new RepuTreasury(100_000_000, id) };
            c.History.Career.Identify(c, id);
            Assert.True(_host.ProvisionOffice(id, c));
        }
    }

    [Fact]
    public void OneListingOneBuyerAndAtomicRollback()
    {
        Act("north", "produce");
        Act("north", "list");
        var first = Move("south", "buy", "north");
        var second = Move("west", "buy", "north");
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitOfficeAction("south", first, "buy"));
        Assert.Equal(98_000_000, CountryOf("north").Treasury.Balance);
        Assert.Equal(100_000_000, CountryOf("south").Treasury.Balance);
        Assert.NotNull(CountryOf("north").ExportListing);
        _host.SaveFilePath = _path;
        var receipt = _host.SubmitOfficeAction("south", first, "buy");
        Assert.NotNull(receipt);
        Assert.Null(_host.SubmitOfficeAction("west", second, "buy"));
        Assert.Equal(103_000_000, CountryOf("north").Treasury.Balance);
        Assert.Equal(95_000_000, CountryOf("south").Treasury.Balance);
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.Equal(receipt, restored.SubmitOfficeAction("south", first, "buy"));
        Assert.Equal(100, restored.World.Countries.Single(c => c.Id == "south").Inventory.GetQuantity("Industrial supplies"));
        Assert.Null(restored.World.Countries.Single(c => c.Id == "north").ExportListing);
    }

    [Fact]
    public void SanctionsAndMutualConsentChangeTradeDefenseAndIntelligence()
    {
        Act("north", "produce");
        Act("north", "list");
        var stale = Move("south", "buy", "north");
        Act("north", "Sanctioned", "south");
        Assert.Null(_host.SubmitOfficeAction("south", stale, "buy"));
        Act("south", "assess", "north");
        Assert.Equal(99_000_000, CountryOf("south").Treasury.Balance);
        Act("north", "Recognized", "south");
        Assert.True(CountryOf("north").HasRelation("south"));
        Act("north", "AllianceOffered", "south");
        Assert.False(_host.AreAllied("north","south"));
        Act("south", "AllianceOffered", "north");
        Assert.True(_host.AreAllied("north","south"));
        Act("south", "assess", "north");
        Assert.Equal(99_000_000, CountryOf("south").Treasury.Balance);
        var before = CountryOf("north").ArmedForces.CompositeReadiness;
        Act("south", "exercise", "north");
        Assert.Equal(Math.Min(100, before + 5), CountryOf("north").ArmedForces.CompositeReadiness);
        Assert.DoesNotContain("readiness estimate", Read("west").ToString());
        Assert.DoesNotContain("readiness estimate", Read("north").ToString());
    }

    [Fact]
    public void MajorityUnlocksOneHealthActAndPlayClockIgnoresLongGaps()
    {
        Act("north", "chair", "lawmaker_sterling");
        Act("north", "grant", "lawmaker_thorne");
        var before = CountryOf("north").Treasury.Balance;
        Act("north", "bill-Health");
        Assert.Equal(before - 200_000, CountryOf("north").Treasury.Balance);
        Assert.True(Assert.Single(CountryOf("north").Bills).EffectsFunded);
        foreach (var category in NationalAccounts.Policies.Keys.Where(k => k != "Health"))
            Act("north", "bill-" + category);
        Assert.Equal(7, CountryOf("north").Bills.Count);
        Assert.True(CountryOf("north").Legislature.HasWorkingMajority);
        Assert.DoesNotContain(Read("north").GetProperty("actions").EnumerateArray(), a => a.GetProperty("verb").GetString() == "bill-Health");
        Tick(1);
        Tick(6);
        Tick(6);
        Tick(2000);
        Assert.Equal(5, CountryOf("north").History.Career.PlayedSeconds);
    }

    [Fact]
    public void DistrictAndAuditShareDailyLimitAndReturnWithReports()
    {
        Act("north", "home-meet", "fund:0");
        Act("north", "home-meet", "audit");
        var c = CountryOf("north");
        Assert.Equal(99_900_000, c.Treasury.Balance);
        Assert.True(c.History.Career.Accountability(c).Points > 0);
        Assert.DoesNotContain(Read("north").GetProperty("actions").EnumerateArray(),
            a => a.GetProperty("verb").GetString() == "home-meet");
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 100, SimulationTime = c.FoundingTime.Add(TimeSpan.FromDays(10)) });
        Act("north", "home-meet", "partner:0");
        Act("north", "home-meet", "release_findings");
        Assert.Null(CountryOf("north").History.AuditDueDay);
        Assert.NotEmpty(CountryOf("north").History.Districts[0].Ending);
        Assert.Equal(100_000_000, CountryOf("south").Treasury.Balance);
    }

    [Fact]
    public void HospitalRequiresMinisterAndActivePlayWithAtomicDelivery()
    {
        Assert.DoesNotContain(Read("north").GetProperty("actions").EnumerateArray(),
            a => a.GetProperty("target").GetString() == "Hospital");
        Act("north", "home-appoint", "Health");
        Act("north", "home-build", "Hospital");
        var c = CountryOf("north");
        Assert.Equal(98_900_000, c.Treasury.Balance);
        var career = c.History.Career;
        career.PlayedSeconds = NationalAccounts.Remaining(c, c.Projects.Single()) - 5;
        career.TermStartedAt = career.PlayedSeconds;
        Tick(1);
        Tick(101);
        Assert.True(CountryOf("north").Projects.Single().IsActive);
        _host.SaveFilePath = Path.GetDirectoryName(_path)!;
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 106 });
        Assert.Null(_host.ActiveOffice("north"));
        Assert.True(CountryOf("north").Projects.Single().IsActive);
        _host.SaveFilePath = _path;
        Tick(106);
        Assert.True(CountryOf("north").Projects.Single().Completed);
        Tick(111);
        Assert.Equal(99_000, CountryOf("north").Accounts.ProjectOutput);
    }

    [Fact]
    public void EnterpriseDecisionExcludesCompetingTerms()
    {
        var stale = Move("north", "home-sign", "steel");
        Act("north", "home-safeguard", "steel");
        Assert.Null(_host.SubmitOfficeAction("north", stale, "renegotiate"));
        Assert.Equal(99_900_000, CountryOf("north").Treasury.Balance);
        Assert.Equal(14000, CountryOf("north").History.Enterprise.Output);
        Assert.Empty(CountryOf("south").History.Enterprise.Decisions);
    }

    [Fact]
    public void RepairTakesTwoHoursAndForecastMatchesCompletion()
    {
        var c = CountryOf("north");
        var report = JsonSerializer.SerializeToElement(c.Accounts.Report(c));
        var quotes = report.GetProperty("projects").EnumerateArray().ToArray();
        Assert.Equal(44, quotes.Length);
        Assert.All(quotes, q => Assert.True(q.GetProperty("hours").GetDouble() >= 2));
        var repair = quotes.Single(q => q.GetProperty("key").GetString() == "RoadRepair");
        Act("north", "home-build", "RoadRepair");
        c = CountryOf("north");
        var project = c.Projects.Single();
        Assert.Equal(7200, NationalAccounts.Remaining(c, project));
        var opening = c.GDP;
        NationalAccounts.Advance(c, 7199);
        Assert.Equal(opening, c.GDP);
        Assert.Equal(28, c.Accounts.Unemployment);
        NationalAccounts.Advance(c, 7200);
        NationalAccounts.Advance(c, 7201);
        Assert.Equal(opening + repair.GetProperty("output").GetDouble(), c.GDP);
        Assert.Equal(repair.GetProperty("unemployment").GetDouble(), c.Accounts.Unemployment);
        Assert.Equal(repair.GetProperty("life_expectancy").GetDouble(), c.Accounts.LifeExpectancy);
        Assert.Equal(repair.GetProperty("hdi").GetDouble(),
            JsonSerializer.SerializeToElement(c.Accounts.Report(c)).GetProperty("hdi").GetDouble());
    }

    [Fact]
    public void AirportExpansionRequiresDeliveredAirportAndCannotRepeat()
    {
        bool Available() => Read("north").GetProperty("actions").EnumerateArray()
            .Any(a => a.GetProperty("target").GetString() == "AirportUpgrade");
        Assert.False(Available());
        Act("north", "home-build", "Airport");
        Assert.False(Available());
        NationalAccounts.Advance(CountryOf("north"), 78 * 3600);
        Assert.True(Available());
        Act("north", "home-build", "AirportUpgrade");
        Assert.False(Available());
        NationalAccounts.Advance(CountryOf("north"), 118 * 3600);
        Assert.False(Available());
        Assert.Equal(2, CountryOf("north").Projects.Count(p => p.Completed));
    }

    [Fact]
    public void UncoveredAssetLosesOutputOnceAndRestorationSurvivesRestart()
    {
        Act("north", "home-build", "RoadRepair");
        var c = CountryOf("north");
        NationalAccounts.Advance(c, 14 * 3600 - 1);
        Assert.Equal(1500, c.Accounts.ProjectOutput);
        NationalAccounts.Advance(c, 14 * 3600);
        NationalAccounts.Advance(c, 14 * 3600);
        Assert.Equal(1350, c.Accounts.ProjectOutput);
        var id = c.Projects.Single().Id;
        var balance = c.Treasury.Balance;
        Act("north", "home-manage", $"repair/{id}/90");
        Act("north", "home-manage", $"maintain/{id}");
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        Assert.Equal(1500, c.Accounts.ProjectOutput);
        Assert.Equal(balance - 500, c.Treasury.Balance);
        NationalAccounts.Advance(c, 38 * 3600);
        Assert.Equal(100, c.Projects.Single().Condition);
        Assert.Equal(balance - 1000, c.Treasury.Balance);
        Assert.True(c.Treasury.TryWithdraw(c.Treasury.Balance));
        NationalAccounts.Advance(c, 50 * 3600);
        Assert.Equal(90, c.Projects.Single().Condition);
        Assert.Equal(0, c.Treasury.Balance);
    }

    [Fact]
    public void CorruptionDelaysConstructionUntilContractorIsReplaced()
    {
        CountryOf("north").CorruptionIndex = 60;
        Act("north", "home-build", "RoadRepair");
        var c = CountryOf("north");
        var id = c.Projects.Single().Id;
        Assert.Equal(9000, NationalAccounts.Remaining(c, c.Projects.Single()));
        Act("north", "home-manage", $"replace/{id}");
        c = CountryOf("north");
        Assert.Equal(7200, NationalAccounts.Remaining(c, c.Projects.Single()));
        Assert.Equal(58, c.CorruptionIndex);
        Assert.Equal(99_974_750, c.Treasury.Balance);
        NationalAccounts.Advance(c, 7200);
        Assert.True(c.Projects.Single().Completed);
    }

    [Fact]
    public void AbandonmentForfeitsFundsAndBlocksAnyLaterDelivery()
    {
        Act("north", "home-build", "School");
        var c = CountryOf("north");
        var approval = c.HappinessRating;
        var balance = c.Treasury.Balance;
        Act("north", "home-manage", "abandon/" + c.Projects.Single().Id);
        c = CountryOf("north");
        var abandoned = c.Projects.Single();
        Assert.False(abandoned.IsActive);
        Assert.False(abandoned.Complete(c, abandoned.FinishBoundary));
        NationalAccounts.Advance(c, 48 * 3600);
        Assert.Equal(0, c.Accounts.ProjectOutput);
        Assert.Equal(balance, c.Treasury.Balance);
        Assert.Equal(approval - 2, c.HappinessRating);
        Act("north", "home-build", "School");
        Assert.Single(CountryOf("north").Projects, p => p.IsActive);
    }

    [Fact]
    public void FailedMaintenanceCheckpointRollsBackFeeAndRetriesOnce()
    {
        Act("north", "home-build", "RoadRepair");
        var c = CountryOf("north");
        NationalAccounts.Advance(c, 7200);
        Act("north", "home-manage", "maintain/" + c.Projects.Single().Id);
        c = CountryOf("north");
        var balance = c.Treasury.Balance;
        c.History.Career.PlayedSeconds = 50400 - 5;
        c.History.Career.TermStartedAt = 43200;
        Tick(1);
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 6 });
        Assert.Null(_host.ActiveOffice("north"));
        Assert.Equal(balance, CountryOf("north").Treasury.Balance);
        _host.SaveFilePath = _path;
        Tick(6);
        Tick(6);
        Assert.Equal(balance - 250, CountryOf("north").Treasury.Balance);
        Assert.Equal(93600L, CountryOf("north").Projects.Single().ServiceDue);
    }

    [Fact]
    public void DashboardTracksLocationPetitionsAndRepairsAcrossRestart()
    {
        Act("north", "home-build", "RoadRepair");
        var id = CountryOf("north").Projects.Single().Id;
        Act("north", "home-manage", $"site/{id}/1");
        var c = CountryOf("north");
        Assert.Equal(1, c.Projects.Single().District);
        Assert.DoesNotContain(Read("north").GetProperty("actions").EnumerateArray(),
            a => a.GetProperty("target").GetString()?.StartsWith("site/") == true);
        NationalAccounts.Advance(c, 50 * 3600);
        Assert.Equal(47, c.History.Districts[1].Trust);
        Assert.Equal(50, c.History.Districts[0].Trust);
        var report = Read("north").GetProperty("infrastructureReport");
        Assert.Contains("Ife, a midwife", report.ToString());
        Assert.Equal(2000, report.GetProperty("repairs").GetDouble());
        Act("north", "home-manage", $"repair/{id}/60");
        Act("north", "home-manage", $"maintain/{id}");
        using var restored = new RepublicHost(saveFilePath: _path);
        var loaded = restored.World.Countries.Single(n => n.Id == "north");
        Assert.Equal(50, loaded.History.Districts[1].Trust);
        Assert.False(loaded.Projects.Single().ServiceComplaint);
        Assert.Equal(1, loaded.Projects.Single().District);
        Assert.Equal(500, Read("north").GetProperty("infrastructureReport").GetProperty("forecast").GetDouble());
    }

    [Fact]
    public void RegionalConcentrationAndUnresolvedSitesAffectBallot()
    {
        foreach (var key in new[] { "RoadRepair", "Maintenance", "School" })
        {
            Act("north", "home-build", key);
            var p = CountryOf("north").Projects.Last();
            if (p.District != 0) Act("north", "home-manage", $"site/{p.Id}/0");
        }
        NationalAccounts.Advance(CountryOf("north"), 43200);
        var c = CountryOf("north");
        Assert.Equal(-1, c.History.Career.Accountability(c).Points);
        Act("north", "home-build", "Water");
        var id = CountryOf("north").Projects.Last().Id;
        Act("north", "home-manage", $"abandon/{id}");
        c = CountryOf("north");
        Assert.Equal(-2, c.History.Career.Accountability(c).Points);
        var before = c.Treasury.Balance;
        Act("north", "home-manage", $"clear/{id}");
        c = CountryOf("north");
        Assert.Equal(before - 6400, c.Treasury.Balance);
        Assert.Equal(-1, c.History.Career.Accountability(c).Points);
        Assert.True(c.Projects.Last().Abandoned);
    }

    [Fact]
    public void MinisterProposesMaintenanceForUncoveredAssetsOnly()
    {
        Act("north", "home-build", "RoadRepair");
        Act("north", "home-build", "Maintenance");
        var c = CountryOf("north");
        NationalAccounts.Advance(c, 14400);
        c.AppointMinister(new Republic.Core.Cabinet.Models.Minister {
            Name = "Taylor", Portfolio = Republic.Core.Cabinet.Models.CabinetPortfolio.Infrastructure });
        var offer = Read("north").GetProperty("actions").EnumerateArray()
            .Single(a => a.GetProperty("target").GetString()?.StartsWith("plan/") == true);
        Assert.Contains("Taylor", offer.GetProperty("text").GetString());
        Act("north", "home-manage", offer.GetProperty("target").GetString());
        Assert.All(CountryOf("north").Projects, p => Assert.True(p.MaintenancePlan));
        Assert.Equal(1500, Read("north").GetProperty("infrastructureReport").GetProperty("forecast").GetDouble());
    }

    private Country Populated(string id)
    {
        var c = CountryOf(id);
        c.Profile = c.Profile with { Population = 10_000_000 };
        return c;
    }

    [Fact]
    public void HourlyBudgetIsAtomicAndDeliversOnceAcrossRestart()
    {
        var c = Populated("north");
        c.History.Career.PlayedSeconds = 3595;
        var cash = c.Treasury.Balance;
        Tick(1);
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 6 });
        Assert.Null(_host.ActiveOffice("north"));
        Assert.Equal(cash, CountryOf("north").Treasury.Balance);
        Assert.Empty(CountryOf("north").Accounts.Economy.Statements);
        _host.SaveFilePath = _path;
        Tick(6);
        Tick(6);
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        var statement = Assert.Single(c.Accounts.Economy.Statements);
        Assert.True(statement.Gross > statement.Spending);
        Assert.Equal(cash + statement.Net, c.Treasury.Balance, 2);
        OfficeEconomy.Advance(c, 3600);
        Assert.Single(c.Accounts.Economy.Statements);
    }

    [Fact]
    public void OperatingDeficitRecordsUnpaidBillsAndRepaysThem()
    {
        var c = Populated("north");
        c.Treasury.Withdraw(c.Treasury.Balance);
        c.GDP = c.QuarterlyImports = 0;
        OfficeEconomy.Advance(c, 3600);
        var economy = c.Accounts.Economy;
        Assert.Equal(0, c.Treasury.Balance);
        Assert.True(economy.Arrears > 0);
        var due = economy.Arrears;
        c.AdditionalQuarterlyRevenue = 10_000_000_000;
        OfficeEconomy.Advance(c, 7200);
        Assert.Equal(0, economy.Arrears);
        Assert.Equal(economy.Statements[0].Net - due, c.Treasury.Balance, 2);
    }

    [Fact]
    public void FinanceMeetingAffectsCreditProfitsAndInvestorCapital()
    {
        foreach (var id in new[] { "north", "south" })
        {
            var c = Populated(id);
            c.PrivateInvestors.Add(new() { Id = "mill", CapitalCapacity = 1000000 });
            c.AppointMinister(new Republic.Core.Cabinet.Models.Minister {
                Name = "Musa", Portfolio = Republic.Core.Cabinet.Models.CabinetPortfolio.Finance });
            Assert.Contains("Musa recommends", Read(id).GetProperty("economy").ToString());
            var step = id == "north" ? -1 : 1;
            Act(id, "home-economy", $"economy/mpr/{step}/0/450");
            Assert.DoesNotContain("economy/mpr/", Read(id).GetProperty("economy").ToString());
            OfficeEconomy.Advance(CountryOf(id), 21600);
            Assert.Contains("economy/mpr/", Read(id).GetProperty("economy").ToString());
        }
        var n = CountryOf("north");
        var s = CountryOf("south");
        Assert.True(n.Accounts.Economy.Statements[0].Corporate > s.Accounts.Economy.Statements[0].Corporate);
        Assert.True(n.PrivateInvestors.Single().CapitalCapacity > s.PrivateInvestors.Single().CapitalCapacity);
        Assert.True(n.InflationRate > s.InflationRate);
    }

    [Fact]
    public void HousingRelievesPressureAndPopulationDoesNotDoubleCountUrbanMovers()
    {
        var n = Populated("north");
        var s = Populated("south");
        Act("north", "home-build", "Housing");
        n = CountryOf("north");
        OfficeEconomy.Advance(n, 86400);
        for (var i = 1; i <= 24; i++) OfficeEconomy.Advance(s, i * 3600);
        var economy = n.Accounts.Economy;
        Assert.Equal(24, economy.Statements.Count);
        Assert.True(economy.UrbanShare > .48);
        Assert.Equal(10000000 + economy.BirthsLessDeaths + economy.NetMigration, n.Profile.Population);
        Assert.True(economy.Statements[0].Capacity > s.Accounts.Economy.Statements[0].Capacity);
        Assert.True(economy.Statements[0].InfrastructureTax > 0);
        Assert.True(economy.Statements[0].Gross > s.Accounts.Economy.Statements[0].Gross);
    }

    [Fact]
    public void TradeCashFlowsAreReportedWithoutPayingTheSaleTwice()
    {
        Populated("north");
        Populated("south");
        Act("north", "produce");
        Act("north", "list");
        Act("south", "buy", "north");
        var c = CountryOf("north");
        var cash = c.Treasury.Balance;
        Assert.Equal(5000000, CountryOf("south").Accounts.Economy.ImportPurchases);
        OfficeEconomy.Advance(c, 7200);
        var hours = c.Accounts.Economy.Statements;
        Assert.Equal(5000000, hours[1].Sales);
        Assert.Equal(0, hours[0].Sales);
        Assert.Equal(cash + hours.Sum(h => h.Net), c.Treasury.Balance, 2);
    }

    [Fact]
    public void TaxAndBudgetDecisionsChangeTheAssessmentAndQuarterlyProjection()
    {
        Populated("north");
        var reference = Populated("south");
        Act("north", "home-economy", "economy/income/1/2500");
        Act("north", "home-economy", "economy/education/1/350000000");
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 3600);
        OfficeEconomy.Advance(reference, 3600);
        var actual = c.Accounts.Economy.Statements.Single();
        var baseline = reference.Accounts.Economy.Statements.Single();
        Assert.True(actual.Income > baseline.Income);
        Assert.True(actual.Capacity > baseline.Capacity);
        Assert.True(actual.Ministries > baseline.Ministries);
        Assert.Equal(actual.Gross * 2160, QuarterlyForecast.For(c).Revenue, 2);
    }

    [Fact]
    public void MultipleRoadContractsAreIndependentAndPaidOnce()
    {
        var pair = Move("north", "home-pair", "Roads");
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitOfficeAction("north", pair, "pair"));
        Assert.Empty(CountryOf("north").Projects);
        Assert.Equal(100000000, CountryOf("north").Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitOfficeAction("north", pair, "pair"));
        Assert.NotNull(_host.SubmitOfficeAction("north", pair, "pair"));
        Act("north", "home-build", "Roads");
        Act("north", "home-build", "School");
        var c = CountryOf("north");
        Assert.Equal(98320000, c.Treasury.Balance);
        Assert.Equal(4, c.Projects.Select(p => p.Id).Distinct().Count());
        Assert.Equal(4, c.Projects.Select(p => p.District).Distinct().Count());
        Act("north", "home-manage", "abandon/" + c.Projects[0].Id);
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        NationalAccounts.Advance(c, 43200);
        Assert.Equal(2, c.Projects.Count(p => p.IsActive));
        NationalAccounts.Advance(c, 86400);
        Assert.Equal(3, c.Projects.Count(p => p.Completed));
        Assert.Single(c.Projects, p => p.Abandoned);
    }

    [Fact]
    public void PairRequiresFullFundingMinisterAndRepeatableType()
    {
        bool Pair(string key) => Read("north").GetProperty("actions").EnumerateArray()
            .Any(a => a.GetProperty("verb").GetString() == "home-pair" && a.GetProperty("target").GetString() == key);
        Assert.False(Pair("Hospital"));
        Act("north", "home-appoint", "Health");
        Assert.True(Pair("Hospital"));
        Act("north", "home-pair", "Hospital");
        NationalAccounts.Advance(CountryOf("north"), 48 * 3600);
        Assert.False(Pair("HospitalUpgrade"));
        Act("north", "home-build", "HospitalUpgrade");
        var order = Move("north", "home-pair", "Roads");
        var c = CountryOf("north");
        c.Treasury.Withdraw(c.Treasury.Balance - 999999);
        Assert.False(Pair("Roads"));
        Assert.Null(_host.SubmitOfficeAction("north", order, "stale"));
        Assert.Equal(999999, c.Treasury.Balance);
        Assert.Equal(3, c.Projects.Count);
    }

    [Fact]
    public void AuditRecoversRecordedTaxOnceAndSurvivesRestart()
    {
        Populated("north");
        Act("north", "home-market", "market/director/audit/0");
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 3600);
        var unpaid = c.Accounts.Economy.Market.Industries[0].Unpaid;
        Assert.True(unpaid > 0);
        var cash = c.Treasury.Balance;
        var order = Move("north", "home-market", "market/audit/Agriculture/0");
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitOfficeAction("north", order, "audit"));
        Assert.Equal(cash, CountryOf("north").Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitOfficeAction("north", order, "audit"));
        Assert.Null(_host.SubmitOfficeAction("north", order, "another"));
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        var recovered = Math.Round(unpaid * .65, 2);
        Assert.Equal(cash - 25000 + recovered, c.Treasury.Balance, 2);
        Assert.Equal(unpaid - recovered, c.Accounts.Economy.Market.Industries[0].Unpaid, 2);
        Assert.Equal(25200, c.Accounts.Economy.Market.NextAudit);
    }

    [Fact]
    public void ExpensiveCreditAndCapitalFlightHurtRegistrationAndEmployment()
    {
        var easy = Populated("north");
        var tight = Populated("south");
        easy.CentralBank.SetInterestRate(2);
        tight.CentralBank.SetInterestRate(22);
        tight.CorruptionIndex = 85;
        tight.TaxPolicy.CorporateTaxRate = .4;
        var peers = new[] { easy, tight };
        foreach (var c in peers) OfficeEconomy.Advance(c, 86400, peers);
        var healthy = easy.Accounts.Economy.Market.Industries.First();
        var stressed = tight.Accounts.Economy.Market.Industries.First();
        Assert.True(healthy.NewLoans > stressed.NewLoans);
        Assert.True(healthy.Opened > stressed.Opened);
        Assert.True(healthy.Inflow > stressed.Inflow);
        Assert.True(healthy.Flight < stressed.Flight);
        Assert.True(healthy.Bankrupt < stressed.Bankrupt);
        Assert.True(healthy.Defaults < stressed.Defaults);
        Assert.True(healthy.InformalShare < stressed.InformalShare);
        Assert.True(easy.Accounts.Unemployment < tight.Accounts.Unemployment);
        Assert.True(easy.GDP > tight.GDP);
    }

    [Fact]
    public void IndustryRateAndFundedRegistrationChangeTaxBase()
    {
        Populated("north");
        var other = Populated("south");
        Act("north", "home-market", "market/director/register/0");
        Act("north", "home-market", "market/fund");
        Act("north", "home-market", "market/tax/Technology/2/2000");
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 86400);
        OfficeEconomy.Advance(other, 86400);
        var market = c.Accounts.Economy.Market;
        Assert.Equal(.22, market.Industries[2].Rate(c), 5);
        Assert.Equal(.20, market.Industries[0].Rate(c), 5);
        Assert.True(market.Industries[0].InformalShare < other.Accounts.Economy.Market.Industries[0].InformalShare);
        var a = c.Accounts.Economy.Statements[0];
        var b = other.Accounts.Economy.Statements[0];
        Assert.True(a.Corporate > b.Corporate);
        Assert.Equal(12000, a.Ministries - b.Ministries, 2);
    }

    [Fact]
    public void SettlingWageDemandPreventsStrikeAndRaisesPayrollAcrossRestart()
    {
        var north = Populated("north");
        var south = Populated("south");
        OfficeEconomy.Advance(north, 21600);
        OfficeEconomy.Advance(south, 21600);
        var stale = Move("north", "home-labour", "labour/compromise/32400");
        Act("north", "home-labour", "labour/accept/32400");
        Assert.Null(_host.SubmitOfficeAction("north", stale, "again"));
        using var restored = new RepublicHost(saveFilePath: _path);
        north = restored.World.Countries.Single(c => c.Id == "north");
        var labour = north.Accounts.Economy.Labour;
        Assert.Equal(1320, labour.MinimumWage);
        Assert.Equal(.05, labour.PublicRaise);
        Assert.True(labour.Measure(north).SalaryBudget > 0);
        OfficeEconomy.Advance(north, 36000);
        OfficeEconomy.Advance(south, 36000);
        Assert.Equal(0, labour.Strikes);
        Assert.Equal(1, south.Accounts.Economy.Labour.Strikes);
        Assert.True(north.HappinessRating > south.HappinessRating);
        Assert.True(north.Accounts.Economy.Statements[0].Ministries > south.Accounts.Economy.Statements[0].Ministries);
        var hours = south.Accounts.Economy.Statements;
        Assert.Equal(hours[1].Income * .75, hours[0].Income, 1);
        OfficeEconomy.Advance(south, 43200);
        Assert.Equal(0, south.Accounts.Economy.Labour.StrikeUntil);
        Assert.Equal(hours[0].Income, hours[3].Income);
    }

    [Fact]
    public void AgreementAllowsLongerNegotiationsAndCompromiseEndsStoppage()
    {
        Populated("north");
        Act("north", "home-sign", "union");
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 21600);
        Assert.Equal(36000, c.Accounts.Economy.Labour.Deadline);
        OfficeEconomy.Advance(c, 36000);
        Assert.Equal(43200, c.Accounts.Economy.Labour.StrikeUntil);
        Act("north", "home-labour", "labour/compromise/43200");
        var labour = CountryOf("north").Accounts.Economy.Labour;
        Assert.Equal(1260, labour.MinimumWage);
        Assert.Equal(0, labour.StrikeUntil);
        Assert.Equal(.025, labour.PublicRaise);
    }

    [Fact]
    public void ReliefLowersPovertyAndCostsTheTreasuryOnlyAtSettlement()
    {
        var c = Populated("north");
        var reference = Populated("south");
        var baseline = c.Accounts.Economy.Labour.Measure(c);
        var cash = c.Treasury.Balance;
        foreach (var choice in new[] { "food", "power", "welfare", "training" })
            Act("north", "home-labour", $"labour/{choice}/on");
        c = CountryOf("north");
        var h = c.Accounts.Economy.Labour.Measure(c);
        Assert.Equal(cash, c.Treasury.Balance);
        Assert.True(h.Poverty < baseline.Poverty);
        Assert.True(h.Basket < baseline.Basket);
        OfficeEconomy.Advance(c, 3600);
        OfficeEconomy.Advance(reference, 3600);
        Assert.Equal(h.HourlyCost, reference.Treasury.Balance - c.Treasury.Balance, 2);
        OfficeEconomy.Advance(c, 86400);
        OfficeEconomy.Advance(reference, 86400);
        Assert.True(c.Accounts.Economy.Labour.Graduates > 0);
        Assert.True(c.Accounts.Economy.Labour.LastMigration > reference.Accounts.Economy.Labour.LastMigration);
        Assert.True(c.HappinessRating > reference.HappinessRating);
    }

    [Fact]
    public void ParallelJobsEndIndependentlyAndOnlyCompletedSitesCreatePermanentJobs()
    {
        Populated("north");
        Act("north", "home-pair", "School");
        var c = CountryOf("north");
        var during = c.Accounts.Economy.Labour.Measure(c);
        Assert.True(during.TemporaryJobs > 0);
        Assert.True(during.Unemployment < c.Accounts.Unemployment);
        Act("north", "home-manage", "abandon/" + c.Projects.First().Id);
        c = CountryOf("north");
        var labour = c.Accounts.Economy.Labour;
        Assert.True(labour.Measure(c).TemporaryJobs < during.TemporaryJobs);
        OfficeEconomy.Advance(c, 43200);
        Assert.Equal(0, labour.Measure(c).TemporaryJobs);
        Assert.Equal(2400, labour.PermanentJobs);
        Assert.Equal(27.96, c.Accounts.Unemployment, 4);
        OfficeEconomy.Advance(c, 43201);
        Assert.Equal(2400, labour.PermanentJobs);
    }

    [Fact]
    public void WageReviewHasACooldownAndFailedSavePreservesPriorPolicy()
    {
        Populated("north");
        var choice = Move("north", "home-labour", "labour/wage/1250/0");
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitOfficeAction("north", choice, "wage"));
        Assert.Equal(1200, CountryOf("north").Accounts.Economy.Labour.MinimumWage);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitOfficeAction("north", choice, "wage"));
        Assert.Equal(1250, CountryOf("north").Accounts.Economy.Labour.MinimumWage);
        Assert.DoesNotContain("labour/wage/", Read("north").GetProperty("economy").ToString());
    }

    [Fact]
    public void TransitFaresAndTourismSettleOnceAndAffectAccess()
    {
        Populated("north");
        string Order(string op) => Read("north").GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-transport" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + op)).GetProperty("id").GetString()!;
        var bus = Order("bus");
        Assert.NotNull(_host.SubmitOfficeAction("north", bus, "bus"));
        var normal = Read("north").GetProperty("economy").GetProperty("transport").GetProperty("flow");
        Assert.NotNull(_host.SubmitOfficeAction("north", Order("4"), "fare"));
        var high = Read("north").GetProperty("economy").GetProperty("transport").GetProperty("flow");
        Assert.True(high.GetProperty("bus").GetInt32() < normal.GetProperty("bus").GetInt32());
        Assert.True(high.GetProperty("minutes").GetDouble() > normal.GetProperty("minutes").GetDouble());
        Act("north", "home-build", "Hotel");
        Act("north", "home-build", "Attraction");
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 36 * 3600);
        var e = c.Accounts.Economy;
        Assert.True(e.Transport.Jobs > 0);
        Assert.All(e.Statements, s => Assert.True(s.Fares > 0));
        Assert.True(e.Statements[0].Tourism > e.Statements[^1].Tourism);
    }

    private string ContractOrder(string operation) =>
        Read("north").GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-procure" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    private void Procure(string key) =>
        Assert.NotNull(_host.SubmitOfficeAction("north", ContractOrder(key), Guid.NewGuid().ToString()));

    [Fact]
    public void CompetitiveAwardEscrowsOnlyOnceAndPaysAtMilestones()
    {
        Populated("north");
        Procure("select/RoadRepair");
        var order = ContractOrder("award/0");
        Assert.NotNull(_host.SubmitOfficeAction("north", order, "award"));
        Assert.Null(_host.SubmitOfficeAction("north", order, "again"));
        var c = CountryOf("north");
        var p = c.Projects.Single();
        Assert.Equal(99975000, c.Treasury.Balance);
        Assert.Equal(7500, p.Released);
        OfficeEconomy.Advance(c, 3600);
        Assert.Equal(17500, p.Released);
        Assert.False(p.Completed);
        OfficeEconomy.Advance(c, 7200);
        Assert.True(p.Completed);
        Assert.Equal(25000, p.Released);
    }

    [Fact]
    public void SuspendedWorkResumesAfterAuditAndExcludesBlacklistedBuilder()
    {
        Populated("north").InvestigativeBureau.Commission();
        Procure("select/RoadRepair");
        Procure("direct/1");
        CountryOf("north").History.Career.PlayedSeconds = 6 * 3600 - 5;
        Tick(10);
        Tick(15);
        var c = CountryOf("north");
        var p = c.Projects.Single();
        Assert.False(p.Completed);
        Assert.NotNull(p.DisputedAt);
        Assert.False(p.Complete(c, p.FinishBoundary));
        using (var paused = new RepublicHost(saveFilePath: _path))
        {
            var copy = paused.World.Countries.Single(n => n.Id == "north");
            Assert.NotNull(copy.Projects.Single().DisputedAt);
            OfficeEconomy.Advance(copy, 10 * 3600);
            Assert.False(copy.Projects.Single().Completed);
        }
        Procure("audit/" + p.Id);
        Procure("bar/" + p.Id);
        Procure("case/" + p.Id);
        Procure("select/RoadRepair");
        Assert.Throws<InvalidOperationException>(() => ContractOrder("direct/1"));
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        p = c.Projects.Single();
        Assert.True(p.Prosecuted && p.FraudFound);
        Assert.Equal(1, c.Accounts.Economy.Safety.PendingCases);
        Assert.Equal(5400, NationalAccounts.Remaining(c, p));
        OfficeEconomy.Advance(c, 8 * 3600);
        Assert.True(p.Completed);
        Assert.Equal(24300, p.Released);
    }

    [Fact]
    public void AbandonedContractReturnsOnlyUnreleasedEscrow()
    {
        Populated("north");
        BudgetSteps("open", "submit", "amend", "vote");
        Procure("select/RoadRepair");
        Procure("direct/0");
        var c = CountryOf("north");
        var p = c.Projects.Single();
        OfficeEconomy.Advance(c, 3600);
        var before = c.Treasury.Balance;
        Procure("accept/" + p.Id);
        Assert.Equal(before - 2160, CountryOf("north").Treasury.Balance, 2);
        Act("north", "home-manage", "abandon/" + p.Id);
        Assert.Equal(before - 2160 + 8748, CountryOf("north").Treasury.Balance, 2);
        Assert.Equal(20412, CountryOf("north").Accounts.Economy.Plan.Committed);
        Assert.True(CountryOf("north").Projects.Single().Abandoned);
    }

    private string BudgetOrder(string operation) =>
        Read("north").GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-budget" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    private void BudgetSteps(params string[] steps)
    {
        foreach (var step in steps)
            Assert.NotNull(_host.SubmitOfficeAction("north", BudgetOrder(step), Guid.NewGuid().ToString()));
    }

    [Fact]
    public void BudgetDefeatAmendmentAndSupplementPreserveExistingContracts()
    {
        Populated("north");
        BudgetSteps("open", "edit/Health/-1", "submit", "vote");
        var c = CountryOf("north");
        Assert.Equal("Draft", c.Accounts.Economy.Plan.Stage);
        Assert.Equal(400000000, c.MinistryBudget.HealthcareAllocation);
        BudgetSteps("submit", "amend", "vote");
        c = CountryOf("north");
        Assert.Equal(425000000, c.MinistryBudget.HealthcareAllocation);
        Assert.Equal(100000000, c.Treasury.Balance);
        Act("north", "home-pair", "Roads");
        BudgetSteps("release", "open", "edit/Capital/1", "submit", "amend", "vote");
        using var restored = new RepublicHost(saveFilePath: _path);
        var plan = restored.World.Countries.Single(n => n.Id == "north").Accounts.Economy.Plan;
        Assert.Equal(1, plan.Supplements);
        Assert.Equal(12000000, plan.Capital);
        Assert.Equal(1000000, plan.Committed);
        Assert.Equal(11000000, plan.Available);
        Assert.Equal(1000000, plan.Reserve);
    }

    [Fact]
    public void CapitalLimitsAndAuditRespectCashAndPriorSpending()
    {
        Populated("north");
        BudgetSteps("open");
        for (int i = 0; i < 10; i++) BudgetSteps("edit/Capital/-1");
        BudgetSteps("submit", "amend", "vote");
        Assert.Throws<InvalidOperationException>(() => Move("north", "home-build", "Roads"));
        var c = CountryOf("north");
        var authorized = c.MinistryBudget.EducationAllocation;
        c.MinistryBudget.EducationAllocation += 25000000;
        OfficeEconomy.Advance(c, 3600);
        var actual = c.Accounts.Economy.Plan.Actual;
        Assert.Equal(c.Accounts.Economy.Statements.Single().Spending, actual, 2);
        BudgetSteps("audit");
        c = CountryOf("north");
        Assert.Equal(authorized, c.MinistryBudget.EducationAllocation);
        Assert.Equal(actual, c.Accounts.Economy.Plan.Actual);
        Assert.Contains("Education", c.Accounts.Economy.Plan.Finding);
        BudgetSteps("release");
        Act("north", "home-build", "Roads");
    }

    [Fact]
    public void FiscalRolloverRequiresNewAuthorityWithoutResettingTreasury()
    {
        Populated("north");
        BudgetSteps("open", "submit", "amend", "vote");
        var c = CountryOf("north");
        c.History.Career.PlayedSeconds = 8639 * 3600;
        OfficeEconomy.Advance(c, 8640 * 3600);
        Assert.True(c.Accounts.Economy.Plan.Closed);
        Assert.Equal(0, c.Accounts.Economy.Plan.Available);
        var balance = c.Treasury.Balance;
        BudgetSteps("open", "submit", "amend", "vote");
        c = CountryOf("north");
        Assert.Equal(8640, c.Accounts.Economy.Plan.Start);
        Assert.Equal(10000000, c.Accounts.Economy.Plan.Available);
        Assert.NotEmpty(c.Accounts.Economy.Plan.Previous);
        Assert.Equal(balance, c.Treasury.Balance);
    }

    private string TaxOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-tax" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void NewTaxesSettleOnceAndReviewSurvivesRestart()
    {
        Populated("north");
        var order = TaxOrder("north", "vat/5");
        Assert.NotNull(_host.SubmitOfficeAction("north", order, "vat"));
        Assert.Null(_host.SubmitOfficeAction("north", order, "repeat"));
        foreach (var key in new[] { "gains", "dividends", "estate", "exports", "excise", "luxury" })
            Assert.NotNull(_host.SubmitOfficeAction("north", TaxOrder("north", key + "/5"), key));
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 24 * 3600);
        Assert.NotNull(_host.SubmitOfficeAction("north", TaxOrder("north", "bands"), "bands"));
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        var e = c.Accounts.Economy;
        Assert.Equal(24, e.Revenue.ReviewHour);
        Assert.Equal(e.Statements.Sum(s => s.AdditionalTaxes!.Total), e.Revenue.Receipts, 2);
        var collected = e.Revenue.Receipts;
        OfficeEconomy.Advance(c, 25 * 3600);
        var t = e.Statements[0].AdditionalTaxes!;
        Assert.True(t.Vat > 0 && t.Dividends > 0 && t.Estates > 0 && t.Exports > 0);
        Assert.True(t.Luxury > 0 && t.Excise > 0 && t.Gains >= 0);
        Assert.Equal(collected + t.Total, e.Revenue.Receipts, 2);
        OfficeEconomy.Advance(c, 25 * 3600);
        Assert.Equal(collected + t.Total, e.Revenue.Receipts, 2);
    }

    [Fact]
    public void FoodExemptionAndProgressiveBandsHelpLowIncomeHouseholds()
    {
        Populated("north");
        Assert.NotNull(_host.SubmitOfficeAction("north", TaxOrder("north", "vat/5"), "vat"));
        var c = CountryOf("north");
        var before = c.Accounts.Economy.Labour.Measure(c);
        foreach (var key in new[] { "food", "bands", "register" })
            Assert.NotNull(_host.SubmitOfficeAction("north", TaxOrder("north", key), key));
        c = CountryOf("north");
        var after = c.Accounts.Economy.Labour.Measure(c);
        Assert.True(after.Food < before.Food);
        Assert.True(after.TakeHome > before.TakeHome);
        Assert.Equal(6000, c.Accounts.Economy.Revenue.Cost);
    }

    private string PopulationOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-people" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void RegionalMigrationCommitsBothSidesOnceAfterSaveFailure()
    {
        var a = Populated("north");
        var b = Populated("south");
        a.HappinessRating = 15;
        b.HappinessRating = 95;
        a.History.Career.Elections = 1;
        a.History.Career.PlayedSeconds = 86400 - 5;
        Tick(10);
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 15 });
        Assert.Null(_host.ActiveOffice("north"));
        Assert.Equal(10000000, CountryOf("south").Profile.Population);
        Assert.Equal(10000000, CountryOf("north").Profile.Population);
        _host.SaveFilePath = _path;
        Tick(15);
        Tick(15);
        using var restored = new RepublicHost(saveFilePath: _path);
        a = restored.World.Countries.Single(n => n.Id == "north");
        b = restored.World.Countries.Single(n => n.Id == "south");
        var e = a.Accounts.Economy;
        var other = b.Accounts.Economy.People;
        Assert.True(other.Arrivals > 0 && other.SkilledBalance > 0);
        Assert.Equal(e.People.Departures, other.Arrivals);
        Assert.Equal(-e.People.SkilledBalance, other.SkilledBalance);
        Assert.Equal(10000000 + other.Arrivals, b.Profile.Population);
        Assert.Equal(10000000 + e.BirthsLessDeaths + e.NetMigration, a.Profile.Population);
    }

    [Fact]
    public void RestrictedEntryBlocksRegionalArrivals()
    {
        Populated("south").HappinessRating = 95;
        Assert.NotNull(_host.SubmitOfficeAction("south", PopulationOrder("south", "entry/Restricted"), "restrict"));
        var a = Populated("north");
        a.History.Career.Elections = 1;
        a.History.Career.PlayedSeconds = 86400 - 5;
        Tick(10);
        Tick(15);
        Assert.Equal(0, CountryOf("south").Accounts.Economy.People.Arrivals);
        Assert.Equal(10000000, CountryOf("south").Profile.Population);
    }

    [Fact]
    public void RetirementFamilySupportAndCitizenshipReconcile()
    {
        Populated("north");
        var control = Populated("south");
        foreach (var op in new[] { "age/60", "family", "child", "refuge", "rural" })
            Assert.NotNull(_host.SubmitOfficeAction("north", PopulationOrder("north", op), op));
        var c = CountryOf("north");
        var e = c.Accounts.Economy;
        Assert.True(e.Labour.Measure(c).LabourForce < 6000000);
        OfficeEconomy.Advance(c, 86400);
        OfficeEconomy.Advance(control, 86400);
        Assert.True(e.Care.Births > control.Accounts.Economy.Care.Births);
        Assert.True(e.RuralToUrban < control.Accounts.Economy.RuralToUrban);
        Assert.True(e.Statements[0].Spending > control.Accounts.Economy.Statements[0].Spending);
        Assert.Equal(100, e.People.Refugees);
        var n = c.Profile.Population;
        Assert.Equal(n, e.People.Children!.Value + e.Labour.Measure(c).LabourForce + e.People.Seniors!.Value +
            Math.Round((n - e.People.Children.Value - e.People.Seniors.Value) * 5d / 47));
        var cash = c.Treasury.Balance;
        var order = PopulationOrder("north", "citizen");
        Assert.NotNull(_host.SubmitOfficeAction("north", order, "citizenship"));
        Assert.Null(_host.SubmitOfficeAction("north", order, "repeat"));
        c = CountryOf("north");
        Assert.Equal(cash - 10000, c.Treasury.Balance, 2);
        Assert.Equal(n, c.Profile.Population);
        Assert.Equal(0, c.Accounts.Economy.People.Refugees);
        Assert.Equal(100, c.Accounts.Economy.People.Naturalized);
    }

    private string EnvironmentOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-eco" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void EnvironmentalPoliciesReducePollutionAndCollectTax()
    {
        Populated("north");
        var control = Populated("south");
        foreach (var key in new[] { "rules", "waste", "green", "trees", "tax" })
            Assert.NotNull(_host.SubmitOfficeAction("north", EnvironmentOrder("north", key), key));
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 48 * 3600);
        OfficeEconomy.Advance(control, 48 * 3600);
        var clean = c.Accounts.Economy.Ecology;
        var other = control.Accounts.Economy.Ecology;
        Assert.True(clean.HourlyTax > 0);
        Assert.Equal(24000, clean.HourlyCost);
        Assert.True(clean.Emissions < other.Emissions);
        Assert.True(clean.ClimateStress < other.ClimateStress);
        Assert.True(clean.Air < other.Air && clean.Water < other.Water);
        Assert.True(clean.Waste < other.Waste && clean.Forest > other.Forest);
    }

    [Fact]
    public void FloodReliefSurvivesRestartAndProtectsPublicWorksOnce()
    {
        foreach (var id in new[] { "north", "south" })
        {
            Populated(id).History.Career.PlayedSeconds = 10 * 24 * 3600;
            Act(id, "home-build", "Drainage");
        }
        var deposit = EnvironmentOrder("north", "aid");
        var before = CountryOf("north").Treasury.Balance;
        Assert.NotNull(_host.SubmitOfficeAction("north", deposit, "reserve"));
        Assert.Null(_host.SubmitOfficeAction("north", deposit, "duplicate"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        var control = restored.World.Countries.Single(n => n.Id == "south");
        var office = c.Accounts.Economy.Ecology;
        Assert.Equal(before - 100000, c.Treasury.Balance, 2);
        Assert.Equal(100000, office.Relief);
        const long flood = (11 * 24 + 6) * 3600;
        OfficeEconomy.Advance(c, flood);
        OfficeEconomy.Advance(control, flood);
        Assert.Equal("Flood", office.Hazard);
        Assert.Equal(0, office.Impact);
        Assert.InRange(office.Relief, 1, 99999);
        Assert.True(c.Projects.Single().Condition > control.Projects.Single().Condition);
        Assert.True(c.Accounts.Economy.Farms.Crops > control.Accounts.Economy.Farms.Crops);
        var remaining = office.Relief;
        OfficeEconomy.Advance(c, flood);
        Assert.Equal(remaining, office.Relief);
        OfficeEconomy.Advance(c, flood + 6 * 3600);
        Assert.Equal(remaining, office.Relief);
    }

    [Fact]
    public void ReforestationThresholdPreventsWildfireButDroughtStillOccurs()
    {
        var c = Populated("north");
        var b = Populated("south");
        c.History.Career.PlayedSeconds = b.History.Career.PlayedSeconds = 7 * 24 * 3600;
        c.Accounts.Economy.Ecology.Forest = 70;
        OfficeEconomy.Advance(c, 174 * 3600);
        OfficeEconomy.Advance(b, 174 * 3600);
        Assert.Equal("None", c.Accounts.Economy.Ecology.Hazard);
        Assert.Equal("Wildfire", b.Accounts.Economy.Ecology.Hazard);
        Assert.True(b.Accounts.Economy.Ecology.Forest < 60);
        OfficeEconomy.Advance(c, 198 * 3600);
        Assert.Equal("Drought", c.Accounts.Economy.Ecology.Hazard);
        Assert.Equal("Drought", c.Accounts.Economy.Farms.Weather);
    }

    private string FarmOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-farm" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void FarmCreditIsPaidOnceAndExpiresAcrossRestart()
    {
        Populated("north");
        var loan = FarmOrder("north", "loan");
        var cash = CountryOf("north").Treasury.Balance;
        Assert.NotNull(_host.SubmitOfficeAction("north", loan, "fund"));
        Assert.Null(_host.SubmitOfficeAction("north", loan, "repeat"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        Assert.Equal(cash - 120000, c.Treasury.Balance);
        var f = c.Accounts.Economy.Farms;
        OfficeEconomy.Advance(c, 71 * 3600);
        Assert.Equal(1, f.LoanHours);
        Assert.Equal(1750, f.Repayment);
        OfficeEconomy.Advance(c, 72 * 3600);
        Assert.Equal(0, f.Repayment);
        Assert.True(f.Crops > 96);
        OfficeEconomy.Advance(c, 78 * 3600);
        Assert.Equal("Harvest", f.Season);
    }

    [Fact]
    public void RuralFacilitiesPreserveFoodAndOnlyDevelopedLandCanBeAllocated()
    {
        var c = Populated("north");
        c.Profile = c.Profile with { Population = 1000000 };
        Assert.Throws<InvalidOperationException>(() => FarmOrder("north", "land/100"));
        foreach (var key in new[] { "Farmland", "Processing", "Fishery" })
            Act("north", "home-build", key);
        c = CountryOf("north");
        OfficeEconomy.Advance(c, 24 * 3600);
        Assert.NotNull(_host.SubmitOfficeAction("north", FarmOrder("north", "land/100"), "pasture"));
        c = CountryOf("north");
        OfficeEconomy.Advance(c, 30 * 3600);
        var f = c.Accounts.Economy.Farms;
        Assert.True(f.Livestock > 0 && f.Fish > 0 && f.Jobs > 0);
        Assert.InRange(f.Stored, 1, 60);
        Assert.Equal(1, c.Accounts.Economy.Commodities.FoodCoverage);
        var saved = f.Stored;
        OfficeEconomy.Advance(c, 30 * 3600);
        Assert.Equal(saved, f.Stored);
    }

    [Fact]
    public void FoodTariffsChangeCustomsAndFundedInputsImproveNutrition()
    {
        Populated("north");
        var control = Populated("south");
        Assert.NotNull(_host.SubmitOfficeAction("north", FarmOrder("north", "duty/0"), "free"));
        var low = Read("north").GetProperty("economy").GetProperty("next").GetProperty("duties").GetDouble();
        Assert.NotNull(_host.SubmitOfficeAction("north", FarmOrder("north", "duty/20"), "duty"));
        Assert.NotNull(_host.SubmitOfficeAction("north", FarmOrder("north", "inputs"), "seeds"));
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 6 * 3600);
        OfficeEconomy.Advance(control, 6 * 3600);
        var e = c.Accounts.Economy;
        Assert.True(e.Statements[0].Duties > low);
        Assert.True(e.Farms.NutritionRisk < control.Accounts.Economy.Farms.NutritionRisk);
        Assert.True(e.Farms.Vote > control.Accounts.Economy.Farms.Vote);
    }

    private string GridOrder(string id, string label) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-grid" &&
            a.GetProperty("target").GetString()!.Contains("/" + label, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void SolarExportsSettleOnceAndExpireAfterDispatch()
    {
        Populated("north");
        Populated("south");
        Act("north", "home-build", "Solar");
        var a = CountryOf("north");
        OfficeEconomy.Advance(a, 12 * 3600);
        Assert.Equal(0, a.Accounts.Economy.Grid.Solar);
        OfficeEconomy.Advance(a, 18 * 3600);
        var grid = a.Accounts.Economy.Grid;
        Assert.True(grid.Solar > 0 && grid.Surplus >= 10);
        Assert.NotNull(_host.SubmitOfficeAction("north", GridOrder("north", "offer"), "list"));
        var order = GridOrder("south", "buy/");
        var before = a.Treasury.Balance;
        var b = CountryOf("south");
        var cash = b.Treasury.Balance;
        Assert.NotNull(_host.SubmitOfficeAction("south", order, "power"));
        Assert.Null(_host.SubmitOfficeAction("south", order, "duplicate"));
        using var restoredGrid = new RepublicHost(saveFilePath: _path);
        a = restoredGrid.World.Countries.Single(n => n.Id == "north");
        b = restoredGrid.World.Countries.Single(n => n.Id == "south");
        grid = a.Accounts.Economy.Grid;
        Assert.Equal(before + 1000, a.Treasury.Balance, 2);
        Assert.Equal(cash - 1000, b.Treasury.Balance, 2);
        Assert.Equal(10, grid.Sold);
        OfficeEconomy.Advance(b, 21600);
        Assert.Equal(10, b.Accounts.Economy.Grid.Imported);
        OfficeEconomy.Advance(b, 43200);
        Assert.Equal(0, b.Accounts.Economy.Grid.Imported);
        OfficeEconomy.Advance(a, 24 * 3600);
        Assert.False(grid.Export);
        Assert.Equal(0, grid.Solar);
    }

    [Fact]
    public void EmergencySheddingDivertsOnlyUsablePower()
    {
        Populated("north");
        var b = Populated("south");
        Assert.NotNull(_host.SubmitOfficeAction("north", GridOrder("north", "shed"), "emergency"));
        var a = CountryOf("north");
        OfficeEconomy.Advance(a, 21600);
        OfficeEconomy.Advance(b, 21600);
        var e = a.Accounts.Economy;
        Assert.True(e.Commodities.FactoryOutput > b.Accounts.Economy.Commodities.FactoryOutput);
        Assert.InRange(e.Grid.OutageHours, .001, .901);
        Assert.Equal(e.Commodities.Generation, e.Grid.Delivered, 6);
        Assert.True(a.InflationRate > b.InflationRate);
    }

    [Fact]
    public void GridSubsidyAndTariffsChangeHourlySettlement()
    {
        Populated("north");
        Assert.NotNull(_host.SubmitOfficeAction("north", GridOrder("north", "aid"), "aid"));
        Assert.NotNull(_host.SubmitOfficeAction("north", GridOrder("north", "180"), "price"));
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 7 * 3600);
        var e = c.Accounts.Economy;
        Assert.Equal(150, e.Grid.ConsumerRate);
        Assert.Equal(0, e.Statements[1].Electricity);
        Assert.Equal(e.Grid.Delivered * 30, e.Statements[0].Electricity);
        Assert.Equal(e.Grid.Delivered * 20, e.Grid.HourlyCost);
    }

    private string SafetyOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-safety" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void PoliceTrainingAndBureauInquiriesRequireFundedHoursAcrossRestart()
    {
        var c = Populated("north");
        Assert.Throws<InvalidOperationException>(() => SafetyOrder("north", "inquiry"));
        c.InvestigativeBureau.Commission();
        var academy = SafetyOrder("north", "academy");
        Assert.NotNull(_host.SubmitOfficeAction("north", academy, "hire"));
        Assert.NotNull(_host.SubmitOfficeAction("north", academy, "hire"));
        Assert.Null(_host.SubmitOfficeAction("north", academy, "duplicate"));
        Assert.NotNull(_host.SubmitOfficeAction("north", SafetyOrder("north", "inquiry"), "audit"));
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        var e = c.Accounts.Economy;
        Assert.Equal(98850000, c.Treasury.Balance);
        var corruption = c.CorruptionIndex;
        e.Arrears = 1000000000;
        OfficeEconomy.Advance(c, 3600);
        Assert.Equal(24, e.Safety.AcademyHours);
        Assert.Equal(24, e.Safety.InvestigationHours);
        c.Treasury.Deposit(2000000000);
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(28000, c.PoliceForce.OfficerCount);
        OfficeEconomy.Advance(c, 90000);
        OfficeEconomy.Advance(c, 90000);
        Assert.Equal(28500, c.PoliceForce.OfficerCount);
        Assert.Equal(46000000, c.PoliceForce.QuarterlyFunding);
        Assert.True(c.CorruptionIndex < corruption);
        Assert.Single(c.History.Events, item => item.Headline == "Investigative bureau reports to the courts");
    }

    [Fact]
    public void CourtAndPrisonCapacityWaitForDeliveryAndCasesReconcile()
    {
        Populated("north");
        foreach (var key in new[] { "PoliceStation", "Courthouse", "CorrectionalCentre" })
            Act("north", "home-build", key);
        Assert.NotNull(_host.SubmitOfficeAction("north", SafetyOrder("north", "rehab"), "rehab"));
        var c = CountryOf("north");
        var justice = c.Accounts.Economy.Safety;
        justice.PendingCases = 1000;
        justice.Prisoners = 3600;
        OfficeEconomy.Advance(c, 86399);
        Assert.Single(c.Projects, p => p.Completed);
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(2, c.Projects.Count(p => p.Completed));
        // The new court opens at the boundary, after the preceding day settles.
        Assert.InRange(justice.Heard, 1, 150);
        Assert.Equal(1000 + justice.Referrals - justice.Heard, justice.PendingCases);
        Assert.Equal(3600 + justice.Admissions - justice.Released, justice.Prisoners);
        Assert.True(justice.Rehabilitated > 0);
        OfficeEconomy.Advance(c, 129600);
        Assert.All(c.Projects, p => Assert.True(p.Completed));
        Assert.Contains("4,200", Read("north").GetProperty("economy").GetProperty("safety").GetRawText());
        OfficeEconomy.Advance(c, 172800);
        Assert.True(justice.Heard > 150);
    }

    [Fact]
    public void SafetyPoliciesChangeCrimeInvestmentTourismAndAccountability()
    {
        Populated("north");
        var other = Populated("south");
        foreach (var policy in new[] { "community", "oversight" })
            Assert.NotNull(_host.SubmitOfficeAction("north", SafetyOrder("north", policy), policy));
        var c = CountryOf("north");
        var e = c.Accounts.Economy;
        OfficeEconomy.Advance(c, 90000);
        OfficeEconomy.Advance(other, 90000);
        var control = other.Accounts.Economy;
        Assert.True(e.Safety.Independence > control.Safety.Independence);
        Assert.True(c.PoliceForce.CrimeRateIndex < other.PoliceForce.CrimeRateIndex);
        Assert.True(e.Safety.InvestmentEffect > control.Safety.InvestmentEffect);
        Assert.True(e.Safety.Vote > control.Safety.Vote);
        Assert.True(e.Statements[0].Tourism > control.Statements[0].Tourism);
        Assert.Equal(e.Statements[0].Tourism + 24 * e.Statements[1].Tourism, e.Safety.TourismReceipts, 2);
    }

    [Fact]
    public void CourtBacklogProvokesInteriorResponseAndOneHearing()
    {
        Populated("north");
        Act("north", "home-appoint", "Interior");
        var c = CountryOf("north");
        var safety = c.Accounts.Economy.Safety;
        safety.PendingCases = 5000;
        OfficeEconomy.Advance(c, 172800);
        Assert.Equal(2, safety.ComplaintDays);
        Assert.True(safety.OutreachHours > 0);
        Assert.Contains("opposition", safety.Bulletin);
        var hearing = SafetyOrder("north", "hearing");
        Assert.NotNull(_host.SubmitOfficeAction("north", hearing, "response"));
        Assert.Null(_host.SubmitOfficeAction("north", hearing, "again"));
        Assert.True(CountryOf("north").Accounts.Economy.Safety.HearingHeld);
    }

    private string SchoolOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-schools" &&
            a.GetProperty("target").GetString()!.Contains("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void SchoolPoliciesPersistAndShareOneApprenticeshipBudget()
    {
        Populated("north");
        var control = Populated("south");
        foreach (var key in new[] { "hire", "scholarships", "research", "training" })
            Assert.NotNull(_host.SubmitOfficeAction("north", SchoolOrder("north", key), key));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        var e = c.Accounts.Economy;
        Assert.True(e.Labour.Apprenticeships);
        Assert.Equal(100000000, c.Treasury.Balance);
        OfficeEconomy.Advance(c, 3600);
        OfficeEconomy.Advance(control, 3600);
        Assert.Equal(87000, e.Statements[0].Spending - control.Accounts.Economy.Statements[0].Spending, 2);
        OfficeEconomy.Advance(c, 86400);
        OfficeEconomy.Advance(control, 86400);
        Assert.True(e.Schools.Hires > 0);
        Assert.True(e.Schools.NewJobs > 0);
        Assert.True(e.Schools.Literacy > control.Accounts.Economy.Schools.Literacy);
        Assert.True(c.Accounts.Education > control.Accounts.Education);
        Assert.True(e.Labour.Graduates > control.Accounts.Economy.Labour.Graduates);
        Assert.True(e.Schools.Research > control.Accounts.Economy.Schools.Research);
        Assert.True(e.Schools.Productivity > control.Accounts.Economy.Schools.Productivity);
        Assert.True(e.Schools.InvestmentBonus > control.Accounts.Economy.Schools.InvestmentBonus);
        OfficeEconomy.Advance(c, 3 * 86400);
        Assert.False(e.Schools.Recruiting);
    }

    [Fact]
    public void ResearchUsesPaidHoursAndBooksOneInnovationAcrossRestart()
    {
        var c = Populated("north");
        c.Accounts.Economy.Schools.Research = 99;
        Assert.NotNull(_host.SubmitOfficeAction("north", SchoolOrder("north", "research"), "research"));
        c = CountryOf("north");
        OfficeEconomy.Advance(c, 12 * 3600);
        Assert.NotNull(_host.SubmitOfficeAction("north", SchoolOrder("north", "focus/Tertiary"), "focus"));
        using var restored = new RepublicHost(saveFilePath: _path);
        c = restored.World.Countries.Single(n => n.Id == "north");
        var school = c.Accounts.Economy.Schools;
        Assert.Equal("Tertiary", school.Priority);
        Assert.Equal(12, school.Samples);
        var science = c.Yield.ScienceCapacity;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(1, school.Innovations);
        Assert.Equal(science + 1, c.Yield.ScienceCapacity);
        Assert.True(school.ResearchOutput > 0);
        var gdp = c.GDP;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(gdp, c.GDP);
        Assert.Single(c.Accounts.Recent, item => item.Title == "University research adopted by industry");
        var stalled = Populated("south");
        stalled.Accounts.Economy.Arrears = 1000000000;
        stalled.Accounts.Economy.Schools.Grants = true;
        OfficeEconomy.Advance(stalled, 86400);
        Assert.Equal(0, stalled.Accounts.Economy.Schools.Research);
    }

    [Fact]
    public void SchoolDisputeEscalatesAndMediationOnlyEndsTeacherStrike()
    {
        Populated("north");
        Act("north", "home-appoint", "Education");
        var c = CountryOf("north");
        c.MinistryBudget.EducationAllocation = 0;
        OfficeEconomy.Advance(c, 86400);
        var school = c.Accounts.Economy.Schools;
        Assert.Equal(1, school.DisputeDays);
        Assert.True(school.MinisterHours > 0);
        Assert.Contains(c.History.Events, item => item.Category == "Education" && item.Minister != null);
        OfficeEconomy.Advance(c, 172800);
        Assert.Equal(6, school.StrikeHours);
        Assert.Contains("opposition", school.Bulletin);
        Assert.True(school.Vote < 0);
        var settle = SchoolOrder("north", "mediate");
        var cash = c.Treasury.Balance;
        Assert.NotNull(_host.SubmitOfficeAction("north", settle, "agreement"));
        Assert.Null(_host.SubmitOfficeAction("north", settle, "again"));
        c = CountryOf("north");
        school = c.Accounts.Economy.Schools;
        Assert.True(c.Treasury.Balance < cash);
        Assert.Equal(0, school.StrikeHours);
        Assert.Equal(2, school.DisputeDays);
        c.MinistryBudget.EducationAllocation = 400000000;
        OfficeEconomy.Advance(c, 259200);
        Assert.Equal(0, school.DisputeDays);
        Assert.Contains(c.History.Events, item => item.Headline == "School access recovers");
    }

    private string CareOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-care" &&
            a.GetProperty("target").GetString()!.Contains("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void HealthProgrammesSettleHourlyAndStockOrdersSurviveRestart()
    {
        Populated("north");
        var control = Populated("south");
        foreach (var key in new[] { "staff", "vaccines", "reserve", "insurance" })
            Assert.NotNull(_host.SubmitOfficeAction("north", CareOrder("north", key), key));
        Assert.Equal(100000000, CountryOf("north").Treasury.Balance);
        var purchase = CareOrder("north", "medicine");
        Assert.NotNull(_host.SubmitOfficeAction("north", purchase, "supplies"));
        Assert.NotNull(_host.SubmitOfficeAction("north", purchase, "supplies"));
        Assert.Null(_host.SubmitOfficeAction("north", purchase, "duplicate"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        var care = c.Accounts.Economy.Care;
        Assert.Equal(99800000, c.Treasury.Balance);
        Assert.Equal(48, care.MedicineHours);
        OfficeEconomy.Advance(c, 3600);
        OfficeEconomy.Advance(control, 3600);
        Assert.Equal(82000, c.Accounts.Economy.Statements[0].Spending - control.Accounts.Economy.Statements[0].Spending, 2);
        OfficeEconomy.Advance(c, 86400);
        OfficeEconomy.Advance(control, 86400);
        Assert.Equal(800, care.Recruits);
        Assert.Equal(12, care.EmergencyHours);
        Assert.True(care.Immunization > control.Accounts.Economy.Care.Immunization);
        Assert.True(care.DailyCoverage > control.Accounts.Economy.Care.DailyCoverage);
        Assert.True(care.Productivity > control.Accounts.Economy.Care.Productivity);
        var cash = c.Treasury.Balance;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(cash, c.Treasury.Balance);
        Assert.Equal(800, care.Recruits);
        OfficeEconomy.Advance(c, 3 * 86400);
        Assert.False(care.Recruitment);
        Assert.True(care.Recruits > 800);
    }

    [Fact]
    public void HealthShortfallTriggersMinisterPetitionAndOppositionUntilRecovery()
    {
        Populated("north");
        Act("north", "home-appoint", "Health");
        var c = CountryOf("north");
        var healthy = Populated("south");
        var care = c.Accounts.Economy.Care;
        c.MinistryBudget.HealthcareAllocation = 0;
        care.MedicineHours = 0;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(1, care.ComplaintDays);
        Assert.True(care.MobilizedHours > 0);
        Assert.Contains(c.History.Events, item => item.Category == "Healthcare" && item.Minister != null);
        OfficeEconomy.Advance(c, 172800);
        OfficeEconomy.Advance(healthy, 172800);
        Assert.Contains("opposition", care.Bulletin);
        Assert.True(care.Emergency);
        Assert.True(care.Deaths > healthy.Accounts.Economy.Care.Deaths);
        Assert.Equal(care.Births - care.Deaths, c.Accounts.Economy.BirthsLessDeaths);
        Assert.True(c.Accounts.Health < healthy.Accounts.Health);
        Assert.True(c.Accounts.LifeExpectancy < healthy.Accounts.LifeExpectancy);
        Assert.True(c.History.Career.Accountability(c).Points < healthy.History.Career.Accountability(healthy).Points);
        var hearing = CareOrder("north", "hearing");
        Assert.NotNull(_host.SubmitOfficeAction("north", hearing, "hearing"));
        Assert.Null(_host.SubmitOfficeAction("north", hearing, "repeat"));
        c = CountryOf("north");
        care = c.Accounts.Economy.Care;
        Assert.True(care.HearingHeld);
        Assert.True(care.Emergency);
        c.MinistryBudget.HealthcareAllocation = 650000000;
        care.Insurance = true;
        OfficeEconomy.Advance(c, 345600);
        Assert.Equal(0, care.ComplaintDays);
        Assert.Contains(c.History.Events, item => item.Headline == "Health services recover");
    }

    [Fact]
    public void ArrearsSuspendHealthSpendingBenefitsAndEmergencyStoresBridgeShortages()
    {
        var c = Populated("north");
        var care = c.Accounts.Economy.Care;
        care.Recruitment = care.Vaccination = care.Preparedness = true;
        care.MedicineHours = 0;
        care.EmergencyHours = 12;
        c.Accounts.Economy.Arrears = 1000000000;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(0, care.EmergencyHours);
        Assert.Equal(0, care.Recruits);
        Assert.True(care.Immunization < .55);
        Assert.InRange(care.DailyCoverage, .2, .4);
        Assert.Equal(1, care.ComplaintDays);
        Assert.Contains("needs a minister", care.Bulletin);
    }

    private string PropertyOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-property" &&
            a.GetProperty("target").GetString()!.EndsWith("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void LandAllocationPersistsAndLevyOnlySettlesAtHourBoundary()
    {
        Populated("north");
        var land = PropertyOrder("north", "mixed");
        var stale = PropertyOrder("north", "homes");
        Assert.NotNull(_host.SubmitOfficeAction("north", land, "land"));
        Assert.NotNull(_host.SubmitOfficeAction("north", land, "land"));
        Assert.Null(_host.SubmitOfficeAction("north", stale, "other"));
        Assert.NotNull(_host.SubmitOfficeAction("north", PropertyOrder("north", "tax/50"), "tax"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        var e = c.Accounts.Economy;
        Assert.Equal(2500, e.Property.ResidentialLand);
        Assert.Equal(200, e.Property.CommercialLand);
        Assert.Equal(99750000, c.Treasury.Balance);
        OfficeEconomy.Advance(c, 3599);
        Assert.Equal(0, e.Property.Receipts);
        OfficeEconomy.Advance(c, 3600);
        var tax = e.Statements.Single().PropertyTax;
        Assert.True(tax > 0);
        Assert.Equal(99750000 + e.Statements.Single().Net, c.Treasury.Balance, 2);
        OfficeEconomy.Advance(c, 3600);
        Assert.Equal(tax, e.Property.Receipts);
    }

    [Fact]
    public void PrivateBuildersWaitForDeliveryAndHighRatesDelayStarts()
    {
        var c = Populated("north");
        var expensive = Populated("south");
        expensive.CentralBank.BenchmarkInterestRate = 23;
        OfficeEconomy.Advance(expensive, 86400);
        Assert.Empty(expensive.Accounts.Economy.Property.Sites);
        var market = c.Accounts.Economy.Property;
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(2, market.Sites.Count);
        var homes = market.Sites.Single(s => !s.Commercial);
        var shops = market.Sites.Single(s => s.Commercial);
        Assert.Equal(1500 - homes.Units, market.ResidentialLand);
        Assert.Equal(60000000 - homes.Cost, market.ResidentialCapital, 2);
        Assert.Equal(0, market.Homes);
        OfficeEconomy.Advance(c, 172799);
        Assert.Equal(0, market.Homes);
        OfficeEconomy.Advance(c, 172800);
        Assert.Equal(homes.Units, market.Homes);
        Assert.Equal(0, market.Premises);
        Assert.Contains(c.Accounts.Recent, item => item.Title.Contains("Orchard Homes") && item.Cash == 0 && item.Output > 0);
        OfficeEconomy.Advance(c, 259200);
        Assert.Equal(shops.Units, market.Premises);
        Assert.Equal(1500, market.Homes + market.ResidentialLand + market.Sites.Where(s => !s.Commercial).Sum(s => s.Units));
    }

    [Fact]
    public void AffordableHomesImprovePovertyMigrationAndVoterSentiment()
    {
        var a = Populated("north");
        var b = Populated("south");
        var e = a.Accounts.Economy;
        var other = b.Accounts.Economy;
        e.Property.Homes = 100000;
        Assert.True(e.Labour.Measure(a).Rent < other.Labour.Measure(b).Rent);
        Assert.True(e.Labour.Measure(a).Poverty < other.Labour.Measure(b).Poverty);
        Assert.True(a.History.Career.Accountability(a).Points > b.History.Career.Accountability(b).Points);
        OfficeEconomy.Advance(a, 86400);
        OfficeEconomy.Advance(b, 86400);
        Assert.True(e.NetMigration > other.NetMigration);
        Assert.True(a.HappinessRating > b.HappinessRating);
        Assert.DoesNotContain(e.Property.Sites, s => !s.Commercial);
    }

    private string BankOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-bank" &&
            a.GetProperty("target").GetString()!.Contains("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void BanksReconcileBusinessLoansAndHigherRatesReduceMortgages()
    {
        var easy = Populated("north");
        var tight = Populated("south");
        tight.CentralBank.BenchmarkInterestRate = 16;
        foreach (var c in new[] { easy, tight })
        {
            OfficeEconomy.Advance(c, 86400);
            var e = c.Accounts.Economy;
            Assert.Equal(e.Market.Industries.Sum(s => s.Loans), e.Banking.Banks.Sum(b => b.Business), 2);
            var cash = e.Banking.Banks.Sum(b => b.Cash);
            OfficeEconomy.Advance(c, 86400);
            Assert.Equal(cash, e.Banking.Banks.Sum(b => b.Cash));
        }
        var low = easy.Accounts.Economy.Banking;
        var high = tight.Accounts.Economy.Banking;
        Assert.True(low.Banks.Sum(b => b.NewMortgages) > high.Banks.Sum(b => b.NewMortgages));
        Assert.True(low.MonthlyHousingCost(easy) < high.MonthlyHousingCost(tight));
        Assert.True(low.DepositRate(easy) < high.DepositRate(tight));
    }

    [Fact]
    public void RunStopsLendingAndLiquiditySupportIsAnAdvance()
    {
        var c = Populated("north");
        c.BusinessConfidence.Score = 20;
        OfficeEconomy.Advance(c, 86400);
        var b = c.Accounts.Economy.Banking.Banks[0];
        Assert.True(b.Run && b.Pending > 0 && !b.Insolvent);
        Assert.All(c.Accounts.Economy.Market.Industries, s => Assert.Equal(0, s.NewLoans));
        var cash = c.Treasury.Balance;
        var advance = BankOrder("north", "liquidity/STFC");
        Assert.NotNull(_host.SubmitOfficeAction("north", advance, "aid"));
        Assert.NotNull(_host.SubmitOfficeAction("north", advance, "aid"));
        var supported = CountryOf("north");
        Assert.Equal(cash - 25000000, supported.Treasury.Balance, 2);
        var after = supported.Accounts.Economy.Banking.Banks[0];
        Assert.Equal(b.Equity, after.Equity, 2);
        Assert.Equal(25000000, after.PublicAdvance);
        supported.BusinessConfidence.Score = 75;
        for (var i = 0; i < 3; i++)
            Assert.NotNull(_host.SubmitOfficeAction("north", BankOrder("north", "liquidity/STFC"), $"recovery-{i}"));
        var recovering = CountryOf("north");
        OfficeEconomy.Advance(recovering, 172800);
        var recovered = recovering.Accounts.Economy.Banking.Banks[0];
        Assert.False(recovered.Run);
        Assert.Equal(0, recovered.Pending);
        Assert.True(recovered.Capacity > 0);
        Assert.True(recovering.Accounts.Economy.Banking.Recovered > 0);
    }

    [Fact]
    public void InsurancePaysOnlyAvailableFundsAndRecapitalizationRepairsEquity()
    {
        Populated("north");
        Assert.NotNull(_host.SubmitOfficeAction("north", BankOrder("north", "insurance"), "cover"));
        var c = CountryOf("north");
        var b = c.Accounts.Economy.Banking.Banks[0];
        b.Cash = 0;
        c.Accounts.Economy.Arrears = 10000000000;
        OfficeEconomy.Advance(c, 86400);
        Assert.True(b.Insolvent);
        Assert.True(b.Pending > 0);
        Assert.Equal(0, b.InsurancePaid);
        c.Accounts.Economy.Arrears = 0;
        c.Treasury.Deposit(200000000);
        OfficeEconomy.Advance(c, 172800);
        Assert.Equal(10000000, b.InsurancePaid);
        Assert.True(b.Pending > 0);
        Assert.NotNull(_host.SubmitOfficeAction("north", BankOrder("north", "capital/STFC"), "recap"));
        var restored = CountryOf("north").Accounts.Economy.Banking.Banks[0];
        Assert.True(restored.CapitalRatio >= .1);
        Assert.False(restored.Insolvent);
    }

    [Fact]
    public void RoadFinancePaysContractorOnceAndRecoversAtMaturityAcrossRestart()
    {
        Populated("north");
        var road = BankOrder("north", "road/STFC");
        Assert.NotNull(_host.SubmitOfficeAction("north", road, "road"));
        Assert.Null(_host.SubmitOfficeAction("north", road, "duplicate"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        Assert.Single(c.Projects);
        Assert.Equal(100000000, c.Treasury.Balance);
        Assert.Equal(250500000, c.Debt.TotalDebt);
        var b = c.Accounts.Economy.Banking.Banks[0];
        Assert.Equal(89500000, b.Cash);
        Assert.True(b.RoadDue > 500000);
        c.History.Career.PlayedSeconds = 719 * 3600;
        OfficeEconomy.Advance(c, 720 * 3600);
        Assert.Equal(0, b.RoadDue);
        Assert.Equal(250000000, c.Debt.TotalDebt);
        Assert.Single(c.Accounts.Recent, x => x.Title == "STFC road loan repaid");
    }

    private string ExchangeOrder(string id, string operation) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-exchange" &&
            a.GetProperty("target").GetString()!.Contains("/" + operation, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void SovereignFundPersistsAndCannotTradeAtStaleForeignPrices()
    {
        Populated("north");
        var peer = Populated("south");
        var fund = ExchangeOrder("north", "fund");
        Assert.NotNull(_host.SubmitOfficeAction("north", fund, "fund"));
        Assert.NotNull(_host.SubmitOfficeAction("north", fund, "fund"));
        var stale = ExchangeOrder("north", "buy/peer-south-ONET");
        OfficeEconomy.Advance(peer, 86400, _host.World.Countries);
        Assert.Null(_host.SubmitOfficeAction("north", stale, "stale"));
        var buy = ExchangeOrder("north", "buy/peer-south-ONET");
        Assert.NotNull(_host.SubmitOfficeAction("north", buy, "buy"));
        Assert.Null(_host.SubmitOfficeAction("north", buy, "again"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var saved = restored.World.Countries.Single(n => n.Id == "north");
        var exchange = saved.Accounts.Economy.Exchange;
        Assert.Equal(95000000, saved.Treasury.Balance);
        Assert.Equal(5000000, exchange.Cash + exchange.Portfolio.Single().Value.Cost, 2);
        OfficeEconomy.Advance(saved, 86400, restored.World.Countries);
        Assert.Equal(0, exchange.Dividends);
        OfficeEconomy.Advance(peer, 172800, _host.World.Countries);
        Act("north", "Sanctioned", "south");
        Assert.Throws<InvalidOperationException>(() => ExchangeOrder("north", "buy/peer-south-APEX"));
        var sell = ExchangeOrder("north", "sell/peer-south-ONET");
        Assert.NotNull(_host.SubmitOfficeAction("north", sell, "sell"));
        Assert.NotNull(_host.SubmitOfficeAction("north", sell, "sell"));
        var closed = CountryOf("north").Accounts.Economy.Exchange;
        Assert.Empty(closed.Portfolio);
        Assert.True(closed.Dividends > 0);
        Assert.Equal(5000000 + closed.Dividends + closed.Realized, closed.Cash, 2);
    }

    [Fact]
    public void PrimaryOfferingAndPrivatizationHaveDistinctBeneficiaries()
    {
        var gdp = Populated("north").GDP;
        Assert.NotNull(_host.SubmitOfficeAction("north", ExchangeOrder("north", "list"), "ipo"));
        var c = CountryOf("north");
        Assert.Equal(10000000, c.Accounts.Economy.Exchange.CapitalRaised);
        Assert.Equal(gdp + 2000000, c.GDP);
        Assert.Equal(100000000, c.Treasury.Balance);
        Assert.NotNull(_host.SubmitOfficeAction("north", ExchangeOrder("north", "privatize"), "sale"));
        c = CountryOf("north");
        Assert.Equal(108000000, c.Treasury.Balance);
        OfficeEconomy.Advance(c, 86400);
        var account = c.Accounts.Economy.Exchange;
        Assert.Equal(Math.Round(account.Distributions["GRID"] * 750000, 2), account.PublicIncome);
        var cash = c.Treasury.Balance;
        Assert.NotNull(_host.SubmitOfficeAction("north", ExchangeOrder("north", "income"), "income"));
        Assert.Equal(cash + account.PublicIncome, CountryOf("north").Treasury.Balance, 2);
        Assert.Equal(0, CountryOf("north").Accounts.Economy.Exchange.PublicIncome);
    }

    [Fact]
    public void MarketCrashSuspendsIssuanceAndOnlyAllowsOneRescue()
    {
        var c = Populated("north");
        c.BaselineStability = 10;
        c.CentralBank.BenchmarkInterestRate = 22;
        OfficeEconomy.Advance(c, 86400);
        Assert.True(c.Accounts.Economy.Exchange.Crash);
        Assert.Throws<InvalidOperationException>(() => ExchangeOrder("north", "privatize"));
        var cash = c.Treasury.Balance;
        var support = ExchangeOrder("north", "support");
        Assert.NotNull(_host.SubmitOfficeAction("north", support, "rescue"));
        Assert.Null(_host.SubmitOfficeAction("north", support, "twice"));
        Assert.Equal(cash - 2000000, CountryOf("north").Treasury.Balance, 2);
        Assert.True(CountryOf("north").Accounts.Economy.Exchange.Supported);
    }

    private string InvestmentOrder(string id, string verb) =>
        Read(id).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-market" &&
            a.GetProperty("target").GetString()!.StartsWith($"market/{verb}/Verdant Mills/", StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void FactoryInvitationAndGrantSurviveRestartAndSettleProfitsOnlyOnce()
    {
        Populated("north");
        Assert.NotNull(_host.SubmitOfficeAction("north", InvestmentOrder("north", "invite"), "bid"));
        var grant = InvestmentOrder("north", "promote");
        Assert.NotNull(_host.SubmitOfficeAction("north", grant, "grant"));
        Assert.NotNull(_host.SubmitOfficeAction("north", grant, "grant"));
        Assert.Null(_host.SubmitOfficeAction("north", grant, "again"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var c = restored.World.Countries.Single(n => n.Id == "north");
        Assert.Equal(99500000, c.Treasury.Balance);
        var site = c.Accounts.Economy.Market.Investments["Verdant Mills"];
        Assert.Equal(48, site.IncentiveUntil);
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(1200, site.Jobs);
        Assert.Equal(25200000, site.Output, 2);
        Assert.Equal(0, site.Taxes);
        var reserves = c.CentralBank.ForeignReserves;
        OfficeEconomy.Advance(c, 172800);
        Assert.True(site.Taxes > 0);
        Assert.True(site.Remitted > 0);
        Assert.Equal(reserves - site.Remitted, c.CentralBank.ForeignReserves, 2);
        var paid = site.Taxes;
        OfficeEconomy.Advance(c, 172800);
        Assert.Equal(paid, site.Taxes);
        Assert.Equal(0, site.Pending);
    }

    [Fact]
    public void BidWithoutAvailableWorkersCannotBlockAnotherCountry()
    {
        Populated("north");
        Populated("south");
        foreach (var who in new[] { "north", "south" })
            Assert.NotNull(_host.SubmitOfficeAction(who, InvestmentOrder(who, "invite"), "bid"));
        var rival = CountryOf("south");
        rival.Accounts.Unemployment = 0;
        rival.CorruptionIndex = 0;
        rival.BaselineStability = 100;
        var c = CountryOf("north");
        OfficeEconomy.Advance(c, 86400, _host.World.Countries);
        Assert.Equal(1200, c.Accounts.Economy.Market.Investments["Verdant Mills"].Jobs);
    }

    [Fact]
    public void CompetingFactoryRelocatesOnlyAfterTwoWeakReviews()
    {
        Populated("north");
        Populated("south");
        Assert.NotNull(_host.SubmitOfficeAction("north", InvestmentOrder("north", "invite"), "first"));
        var n = CountryOf("north");
        var worlds = _host.World.Countries;
        OfficeEconomy.Advance(n, 86400, worlds);
        var original = n.Accounts.Economy.Market.Investments["Verdant Mills"];
        Assert.Equal(1200, original.Jobs);
        Assert.NotNull(_host.SubmitOfficeAction("south", InvestmentOrder("south", "invite"), "second"));
        var s = CountryOf("south");
        var challenger = s.Accounts.Economy.Market.Investments["Verdant Mills"];
        n.BaselineStability = 5;
        n.CorruptionIndex = 95;
        s.BaselineStability = 95;
        s.CorruptionIndex = 1;
        OfficeEconomy.Advance(n, 172800, worlds);
        Assert.Equal(1, original.WeakDays);
        OfficeEconomy.Advance(s, 86400, worlds);
        Assert.Equal(0, challenger.Jobs);
        OfficeEconomy.Advance(n, 259200, worlds);
        Assert.Equal(0, original.Jobs);
        Assert.Equal(0, original.Output);
        Assert.Contains("south", original.Review);
        OfficeEconomy.Advance(s, 172800, worlds);
        Assert.Equal(1200, challenger.Jobs);
        Assert.Equal(25200000, challenger.Output, 2);
    }

    private string DebtOrder(string who, string prefix) =>
        Read(who).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-debt" &&
            a.GetProperty("target").GetString()!.StartsWith("debt/" + prefix, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void BondsRefinancingAndRepaymentAffectTheExistingDebtLedgerOnce()
    {
        Populated("north");
        var issue = DebtOrder("north", "issue/False");
        Assert.NotNull(_host.SubmitOfficeAction("north", issue, "bonds"));
        Assert.NotNull(_host.SubmitOfficeAction("north", issue, "bonds"));
        var c = CountryOf("north");
        Assert.Equal(150000000, c.Treasury.Balance);
        Assert.Equal(200000000, c.Debt.DomesticDebt);
        Assert.Equal(.050625, c.Debt.DomesticInterestRate, 6);
        Assert.NotNull(_host.SubmitOfficeAction("north", DebtOrder("north", "refinance/True"), "swap"));
        Assert.NotNull(_host.SubmitOfficeAction("north", DebtOrder("north", "pay/False"), "pay"));
        c = CountryOf("north");
        Assert.Equal(139750000, c.Treasury.Balance);
        Assert.Equal(190000000, c.Debt.DomesticDebt);
        Assert.Equal(.06, c.Debt.ExternalInterestRate, 6);
        OfficeEconomy.Advance(c, 21600);
        Assert.Equal(Math.Round(c.Debt.QuarterlyDebtService / 2160, 2), c.Accounts.Economy.Statements.First().Debt);
        Assert.NotNull(_host.SubmitOfficeAction("north", DebtOrder("north", "issue/True"), "bank"));
        Assert.Equal(150000000, CountryOf("north").Debt.ExternalDebt);
    }

    [Fact]
    public void NegotiatedLoanIsAtomicSurvivesRestartAndPaysLenderOnce()
    {
        Populated("north");
        Populated("south");
        Act("north", "loan-request", "south");
        Act("south", "loan-counter", "north");
        var accept = Move("north", "loan-accept", "south");
        _host.SaveFilePath = Path.Combine(_path, "bad.sav");
        Assert.Null(_host.SubmitOfficeAction("north", accept, "accept"));
        Assert.Equal(100000000, CountryOf("south").Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitOfficeAction("north", accept, "accept"));
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.Equal(255000000, restored.World.Countries.Single(n => n.Id == "north").Debt.TotalDebt);
        var c = CountryOf("north");
        Assert.Equal(105000000, c.Treasury.Balance);
        Assert.Equal(95000000, CountryOf("south").Treasury.Balance);
        OfficeEconomy.Advance(c, 86400);
        Assert.Equal(5100000, c.Accounts.Economy.CreditOffice.Escrow);
        Assert.Equal(0, c.Debt.BilateralPrincipal);
        var collect = Move("south", "loan-collect", "north");
        Assert.NotNull(_host.SubmitOfficeAction("south", collect, "collect"));
        Assert.NotNull(_host.SubmitOfficeAction("south", collect, "collect"));
        Assert.Equal(100100000, CountryOf("south").Treasury.Balance);
    }

    [Fact]
    public void UnpaidInterestTriggersDefaultAndRepaymentStartsRecovery()
    {
        var c = Populated("north");
        var credit = c.Accounts.Economy.CreditOffice;
        c.Accounts.Economy.Arrears = 1000000000;
        OfficeEconomy.Advance(c, 21600);
        Assert.True(credit.Defaulted);
        Assert.DoesNotContain(Read("north").GetProperty("actions").EnumerateArray(),
            a => a.GetProperty("target").GetString()?.StartsWith("debt/issue/") == true);
        c.Treasury.Deposit(2000000000);
        OfficeEconomy.Advance(c, 25200);
        Assert.False(credit.Defaulted);
        Assert.Equal(31, credit.RestrictedUntil);
    }

    private string CommodityOrder(string who, string prefix) =>
        Read(who).GetProperty("actions").EnumerateArray().First(a =>
            a.GetProperty("verb").GetString() == "home-commodity" &&
            a.GetProperty("target").GetString()!.StartsWith("commodity/" + prefix, StringComparison.Ordinal))
            .GetProperty("id").GetString()!;

    [Fact]
    public void StrategicStocksSurviveRestartAndCoverOnlyDeficitsBeforeImports()
    {
        var c = Populated("north");
        c.AddResource("Grain", 25);
        c.AddResource("Fuel", 25);
        foreach (var prefix in new[] { "store/Grain/", "store/Fuel/", "relief/", "clean/" })
            Assert.NotNull(_host.SubmitOfficeAction("north", CommodityOrder("north", prefix), prefix));
        using var restored = new RepublicHost(saveFilePath: _path);
        var saved = restored.World.Countries.Single(n => n.Id == "north");
        var s = saved.Accounts.Economy.Commodities;
        Assert.Equal(25, s.GrainStock);
        Assert.Equal(0, saved.GetResourceQuantity("Fuel"));
        s.Conserve = true;
        OfficeEconomy.Advance(saved, 21600);
        Assert.Equal(21, s.GrainStock);
        Assert.Equal(3, s.FuelStock);
        Assert.Equal(30, s.ContractPower);
        Assert.Equal(1, s.FoodCoverage);
        Assert.Equal(1, s.PowerCoverage);
        Assert.Equal(1, s.FuelCoverage);
        Assert.Equal(0, s.ReliefCost);
        Assert.DoesNotContain("Imported 25 Grain", s.SupplyLog);
        var paid = saved.Treasury.Balance;
        OfficeEconomy.Advance(saved, 21600);
        Assert.Equal(paid, saved.Treasury.Balance);
    }

    [Fact]
    public void ShortagesCompoundAndReliefClearsTheStreak()
    {
        var c = Populated("north");
        var s = c.Accounts.Economy.Commodities;
        s.Conserve = true;
        OfficeEconomy.Advance(c, 43200);
        Assert.Equal(2, s.ShortageCycles);
        Assert.True(s.ApprovalLoss > 0);
        s.Conserve = false;
        OfficeEconomy.Advance(c, 64800);
        Assert.Equal(0, s.ShortageCycles);
        Assert.Equal(0, s.ApprovalLoss);
    }

    [Fact]
    public void EmergencyOrdersReflectEmbargoCostsAndRequireFunds()
    {
        var c = Populated("north");
        var other = Populated("south");
        foreach (var nation in new[] { c, other })
            nation.Accounts.Economy.Commodities.EmergencyImports = true;
        OfficeEconomy.Advance(c, 21600, blockedPartners: 1);
        OfficeEconomy.Advance(other, 21600);
        var s = c.Accounts.Economy.Commodities;
        Assert.True(s.ReliefCost > 0);
        Assert.Equal(other.Accounts.Economy.Commodities.ReliefCost * 1.1, s.ReliefCost, 1);
        Assert.True(c.Treasury.TryWithdraw(c.Treasury.Balance));
        s.Conserve = s.CleanPower = true;
        c.Accounts.Economy.Arrears = 1000000000;
        OfficeEconomy.Advance(c, 43200);
        Assert.Equal(0, s.ContractPower);
        Assert.Equal(0, s.ReliefCost);
        Assert.Contains("Insufficient funds", s.SupplyLog);
    }

    [Fact]
    public void ProductionUsesFiniteInputsAndOnlySettlesOncePerBoundary()
    {
        var c = Populated("north");
        c.AddResource("Industrial supplies", 100);
        OfficeEconomy.Advance(c, 21599);
        var supply = c.Accounts.Economy.Commodities;
        Assert.Equal(0, supply.Cycle);
        OfficeEconomy.Advance(c, 21600);
        Assert.Equal(1, supply.Cycle);
        Assert.Equal(55, supply.CrudeOutput);
        Assert.Equal(50, supply.Refined);
        Assert.Equal(5, c.GetResourceQuantity("Petroleum"));
        Assert.Equal(21, supply.FactoryOutput);
        Assert.Equal(1, c.GetResourceQuantity("Manufactured goods"));
        Assert.Equal(4, c.GetResourceQuantity("Iron"));
        Assert.Equal(.5, c.GetResourceQuantity("Fuel"));
        Assert.Equal(100, c.GetResourceQuantity("Industrial supplies"));
        var reserve = supply.OilReserve;
        OfficeEconomy.Advance(c, 21600);
        Assert.Equal(reserve, supply.OilReserve);
        OfficeEconomy.Advance(c, 25200);
        Assert.Equal(supply.HourlyRoyalties, c.Accounts.Economy.Statements[0].Programs, 2);
    }

    [Fact]
    public void ImportedFuelRestartsFactoriesAfterDomesticDepositsRunOut()
    {
        var c = Populated("north");
        c.AssociateResourceNode(new() { Id = "small", ResourceType = "Petroleum", CountryId = c.Id,
            Abundance = 5, ExtractionRate = 50 });
        OfficeEconomy.Advance(c, 21600);
        var supply = c.Accounts.Economy.Commodities;
        Assert.Equal(5, supply.CrudeOutput);
        Assert.Equal(0, c.ResourceNodes.Single().Abundance);
        Assert.Equal(0, supply.FactoryOutput);
        var before = c.Accounts.Economy.Labour.Measure(c);
        var import = CommodityOrder("north", "buy/Fuel/");
        Assert.NotNull(_host.SubmitOfficeAction("north", import, "fuel"));
        Assert.NotNull(_host.SubmitOfficeAction("north", CommodityOrder("north", "buy/Petroleum/"), "oil"));
        c = CountryOf("north");
        OfficeEconomy.Advance(c, 43200);
        Assert.Equal(0, c.Accounts.Economy.Commodities.CrudeOutput);
        Assert.True(c.Accounts.Economy.Commodities.FactoryOutput > 0);
        Assert.True(c.Accounts.Economy.Labour.Measure(c).Transport < before.Transport);
    }

    [Fact]
    public void OrdersAreAtomicAndExpireOnRepricingAcrossRestart()
    {
        Populated("north");
        var buy = CommodityOrder("north", "buy/Grain/");
        var stale = CommodityOrder("north", "buy/Fuel/");
        _host.SaveFilePath = Path.Combine(_path, "bad.sav");
        Assert.Null(_host.SubmitOfficeAction("north", buy, "grain"));
        Assert.Equal(0, CountryOf("north").GetResourceQuantity("Grain"));
        Assert.Equal(100000000, CountryOf("north").Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitOfficeAction("north", buy, "grain"));
        Assert.NotNull(_host.SubmitOfficeAction("north", buy, "grain"));
        Assert.Null(_host.SubmitOfficeAction("north", buy, "repeat"));
        using var restored = new RepublicHost(saveFilePath: _path);
        var saved = restored.World.Countries.Single(c => c.Id == "north");
        Assert.Equal(25, saved.GetResourceQuantity("Grain"));
        Assert.Equal(100000000 - saved.Accounts.Economy.Commodities.MarketPurchases, saved.Treasury.Balance, 2);
        Assert.Contains("Grain", saved.Accounts.Economy.Commodities.Traded);
        var c = CountryOf("north");
        c.AddResource("Grain", 25);
        OfficeEconomy.Advance(c, 21600);
        Assert.Null(_host.SubmitOfficeAction("north", stale, "stale"));
        var cash = c.Treasury.Balance;
        var stock = c.GetResourceQuantity("Grain");
        Assert.NotNull(_host.SubmitOfficeAction("north", CommodityOrder("north", "sell/Grain/"), "sell"));
        c = CountryOf("north");
        Assert.Equal(stock - 25, c.GetResourceQuantity("Grain"));
        Assert.Equal(cash + c.Accounts.Economy.Commodities.MarketSales, c.Treasury.Balance, 2);
    }

    [Fact]
    public void ConservationAndProductionPrioritiesAffectCostsAndEmployment()
    {
        Populated("north");
        Populated("south");
        var west = Populated("west");
        Act("north", "home-commodity", "commodity/conserve/True");
        Act("south", "home-commodity", "commodity/priority/True");
        var n = CountryOf("north");
        var s = CountryOf("south");
        foreach (var c in new[] { n, s, west }) OfficeEconomy.Advance(c, 21600);
        Assert.Equal(18000, n.Accounts.Economy.Commodities.OilReserve);
        Assert.True(s.Accounts.Economy.Commodities.FactoryOutput > west.Accounts.Economy.Commodities.FactoryOutput);
        Assert.True(s.Accounts.Economy.Labour.Measure(s).Electricity > west.Accounts.Economy.Labour.Measure(west).Electricity);
        Assert.True(n.Accounts.Economy.Labour.Measure(n).Transport > west.Accounts.Economy.Labour.Measure(west).Transport);
        foreach (var c in new[] { n, west }) OfficeEconomy.Advance(c, 86400);
        Assert.True(n.Accounts.Unemployment > west.Accounts.Unemployment);
        Assert.True(n.Accounts.Economy.Receipts < west.Accounts.Economy.Receipts);
    }

    private void Tick(ulong tick)
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = tick });
        Assert.NotNull(_host.ActiveOffice("north"));
    }

    [Fact]
    public void LosingOfficeWithdrawsAuthorityAndOppositionCanReturn()
    {
        var c = CountryOf("north");
        c.ApprovalRating = 10;
        c.History.Career.PlayedSeconds = ElectoralCareer.Period - 5;
        var stale = Move("north", "produce");
        Tick(10);
        Tick(15);
        Assert.True(CountryOf("north").History.Career.Opposition);
        Assert.Null(_host.SubmitOfficeAction("north", stale, "stale"));
        Assert.Null(_host.SubmitStoryChoice("north", "north", "story-oil-discovery", "auction", "gas"));
        Act("north", "scrutiny");
        Assert.Empty(Read("north").GetProperty("actions").EnumerateArray());
        CountryOf("north").History.Career.PlayedSeconds = ElectoralCareer.Period * 2 - 5;
        Tick(20);
        Assert.False(CountryOf("north").History.Career.Opposition);
        Assert.Equal("Union", CountryOf("north").RulingParty!.Name);
        Act("north", "produce");
    }

    [Fact]
    public void CounteredContractResumesAfterSanctionsAndRestartWithoutPrepayment()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        Assert.True(_host.AdvanceOffices(time, 10));
        Act("north", "produce");
        Act("north", "list");
        Act("south", "bid-3", "north");
        var stale = Move("north", "sell-accept", "south");
        Act("north", "counter", "south");
        Assert.Null(_host.SubmitOfficeAction("north", stale, "old"));
        Assert.Equal(100_000_000, CountryOf("south").Treasury.Balance);
        Act("south", "purchase-accept", "north");
        Assert.Equal(99_000_000, CountryOf("south").Treasury.Balance);
        Assert.True(_host.AdvanceOffices(time, 909));
        Assert.Equal(25, CountryOf("south").Inventory.GetQuantity("Industrial supplies"));
        Act("south", "Sanctioned", "north");
        Assert.True(_host.AdvanceOffices(time, 910));
        Assert.Equal(99_000_000, CountryOf("south").Treasury.Balance);
        Act("south", "Recognized", "north");
        _host.SaveFilePath = Path.Combine(_path, "bad.sav");
        Assert.False(_host.AdvanceOffices(time, 911));
        Assert.Equal(99_000_000, CountryOf("south").Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.True(_host.AdvanceOffices(time, 911));
        Assert.True(_host.AdvanceOffices(time, 911));
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.True(restored.AdvanceOffices(time, 1811));
        Assert.True(restored.AdvanceOffices(time, 2711));
        var seller = restored.World.Countries.Single(c => c.Id == "north");
        var buyer = restored.World.Countries.Single(c => c.Id == "south");
        Assert.Empty(seller.SupplyOrders);
        Assert.Equal(102_000_000, seller.Treasury.Balance);
        Assert.Equal(96_000_000, buyer.Treasury.Balance);
        Assert.Equal(100, buyer.Inventory.GetQuantity("Industrial supplies"));
        Assert.Equal(0, seller.Inventory.GetQuantity("Industrial supplies"));
    }

    [Fact]
    public void FirstAcceptedBidClosesRivalBidsAndCancellationStopsDelivery()
    {
        Act("north", "produce");
        Act("north", "list");
        Act("west", "bid-4", "north");
        Act("south", "bid-3", "north");
        Act("north", "sell-accept", "south");
        Assert.Single(CountryOf("north").SupplyOrders);
        Assert.Empty(Read("west").GetProperty("orders").EnumerateArray());
        Act("north", "sell-cancel", "south");
        Assert.True(_host.AdvanceOffices(RepublicClock.CreateControlled().CurrentTime, 900));
        Assert.Equal(99_250_000, CountryOf("south").Treasury.Balance);
        Assert.Equal(75, CountryOf("north").Inventory.GetQuantity("Industrial supplies"));
    }

    [Fact]
    public void ReconChangesAnEqualContestAndBattleSettlesOnceAfterRestart()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        Assert.True(_host.AdvanceOffices(time, 10));
        Act("north", "recon", "south");
        Assert.DoesNotContain("estimated strength", Read("south").ToString());
        Act("north", "Sanctioned", "south");
        Act("north", "challenge", "south");
        Assert.NotNull(CountryOf("south").Frontier.Contest);
        Assert.True(_host.AdvanceOffices(time, 609));
        using var restored = new RepublicHost(saveFilePath: _path);
        var readiness = CountryOf("north").ArmedForces.CompositeReadiness;
        Assert.True(restored.AdvanceOffices(time, 610));
        Assert.True(restored.AdvanceOffices(time, 610));
        var north = restored.World.Countries.Single(c => c.Id == "north");
        var south = restored.World.Countries.Single(c => c.Id == "south");
        Assert.Equal(readiness - 6, north.ArmedForces.CompositeReadiness, 4);
        Assert.Equal(readiness - 12, south.ArmedForces.CompositeReadiness, 4);
        Assert.Null(north.Frontier.Contest);
        Assert.Equal(92_000_000, north.Treasury.Balance);
    }

    [Fact]
    public void ScreenDetectsSurveyAndMediationPreventsBattle()
    {
        Act("south", "screen");
        Act("north", "recon", "south");
        Assert.Null(CountryOf("north").Frontier.ReconTarget);
        Assert.Contains("detected a survey", Read("south").ToString());
        Act("north", "Sanctioned", "south");
        Act("north", "challenge", "south");
        Act("south", "mediate", "north");
        Act("north", "stand-down", "south");
        Assert.True(_host.AdvanceOffices(RepublicClock.CreateControlled().CurrentTime, 600));
        Assert.Null(CountryOf("north").Frontier.Contest);
        Assert.Equal(36, CountryOf("north").ApprovalRating);
        Assert.Contains("without combat", CountryOf("south").Frontier.LastOutcome);
    }

    [Fact]
    public void FortificationCountersReconAndFailedSaveDoesNotApplyLosses()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        Act("north", "recon", "south");
        Act("north", "Sanctioned", "south");
        Act("north", "challenge", "south");
        Act("south", "fortify", "north");
        _host.SaveFilePath = Path.Combine(_path, "bad.sav");
        Assert.False(_host.AdvanceOffices(time, 600));
        Assert.NotNull(CountryOf("south").Frontier.Contest);
        Assert.Equal(38, CountryOf("south").ApprovalRating);
        _host.SaveFilePath = _path;
        Assert.True(_host.AdvanceOffices(time, 600));
        Assert.Equal(40, CountryOf("south").ApprovalRating);
        Assert.Equal(32, CountryOf("north").ApprovalRating);
    }

    public void Dispose()
    {
        _host.Dispose();
        File.Delete(_path);
        File.Delete(_path + ".tmp");
    }
}
