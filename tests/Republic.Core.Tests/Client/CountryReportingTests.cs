namespace Republic.Core.Tests.Client;

using System.Text.Json;
using Republic.Core.Client;
using Republic.Core.Economy.Budget.Models;
using Republic.Core.Economy.Businesses.Models;
using Republic.Core.Economy.Treasury;
using Republic.Core.NationalYield;
using Republic.Core.Time;
using Republic.Core.World.Models;

public sealed class CountryReportingTests
{
    [Fact]
    public void DeskForecastAndLabelsReconcileWithTheCountry()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        var c = Country.Found("Republic of Nera", time, "nera", treasury: new RepuTreasury(50_000_000),
            grossDomesticProduct: 1_000_000_000, inflationRate: 4.7, happinessRating: .8,
            baselineStability: 1, profile: new CountryProfile("Republic of Nera", population: 250_000, foundingTime: time));
        c.TaxPolicy.IncomeTaxRate = .2;
        c.TaxPolicy.CorporateTaxRate = .1;
        c.TaxPolicy.ImportTariffRate = .1;
        c.QuarterlyImports = 50_000_000;
        c.QuarterlyExports = 30_000_000;
        c.TradeBalance = -80_000_000;
        c.AdditionalQuarterlyRevenue = 120_000_000;
        c.GlobalBusinesses.Add(new GlobalBusinessProposal { Id = "accepted", Status = GlobalBusinessDecisionStatus.Accepted, QuarterlyTaxContribution = 5_000_000 });
        c.GlobalBusinesses.Add(new GlobalBusinessProposal { Id = "pending", QuarterlyTaxContribution = 90_000_000 });
        c.LatestFiscalReport = new FiscalQuarterReport { CountryId = c.Id, QuarterIndex = 2, TotalTaxRevenue = 11_000_000, TotalExpenditures = 9_000_000 };
        c.LatestYieldSnapshot = new NationalYieldSnapshot(c.Id, time, new Republic.Core.NationalYield.NationalYield { RepuTreasuryRevenue = 765_432 });
        c.Debt.DebtToGdpRatio = 88;
        c.StockMarket.PrimaryDrivers = "Import costs";
        c.StockMarket.Sectors = [new() { SectorName = "Logistics", CurrentPoints = 1275.5, PreviousPoints = 1305.5 }];
        Assert.NotNull(c.StartRoadProject(time));
        c.History.Career.PlayedSeconds = 43_200;

        var desk = PresidentialDeskSnapshot.Create(c, time.Add(TimeSpan.FromDays(2)));
        Assert.Equal(49_500_000, desk.TreasuryBalance);
        Assert.Equal("0.8%", desk.Approval);
        Assert.Equal("1%", desk.Stability);
        Assert.Equal("4.7%", desk.InflationRateFormatted);
        Assert.Equal(50d, desk.ActiveProjectProgress);
        Assert.Equal(765_432d, desk.NationalYieldRevenue);
        Assert.Equal("R11M", desk.TaxRevenueFormatted);
        Assert.Equal(170_000_000, desk.BudgetRevenue);
        Assert.Equal(c.MinistryBudget.TotalQuarterlyExpenditures + c.Debt.QuarterlyDebtService, desk.BudgetExpenditure);
        Assert.Equal(desk.BudgetRevenue - desk.BudgetExpenditure, desk.BudgetBalance);
        Assert.Equal("R170M / Qtr", desk.BudgetRevenueFormatted);
        Assert.Equal($"{RepuTreasury.Format(desk.BudgetBalance)} Deficit", desk.BudgetBalanceFormatted);
        Assert.Equal("25.0%", desk.DebtToGdpRatioFormatted);
        Assert.Equal(88, c.Debt.DebtToGdpRatio);
        Assert.Equal(c.StateCapacityScore, desk.StateCapacityScore);
        Assert.Equal(c.GDP, desk.GdpValue);

        var json = JsonSerializer.SerializeToElement(desk);
        Assert.Equal(4000, json.GetProperty("national_accounts").GetProperty("per_person").GetDouble());
        Assert.Equal(1275.5, json.GetProperty("stock_market_sectors")[0].GetProperty("current_points").GetDouble());
        Assert.Equal("R 35.0M", json.GetProperty("available_revenue_activities")[0].GetProperty("setup_cost_formatted").GetString());
        if (Environment.GetEnvironmentVariable("REPUBLIC_REPORT_FIXTURE") is { Length: > 0 } file)
            File.WriteAllText(file, json.GetRawText());
    }

    [Fact]
    public void OtherCountriesReportsAndUnknownPopulationAreNotPresentedAsObservations()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        var c = Country.Found("Republic of Nera", time, "nera");
        c.LatestFiscalReport = new FiscalQuarterReport { CountryId = "other", TotalTaxRevenue = 999_999 };
        c.LatestYieldSnapshot = new NationalYieldSnapshot("other", time, new Republic.Core.NationalYield.NationalYield { RepuTreasuryRevenue = 456_789 });
        var desk = PresidentialDeskSnapshot.Create(c, time);
        Assert.Null(desk.TaxRevenueFormatted);
        Assert.Null(desk.NationalYieldRevenue);
        Assert.DoesNotContain("999", desk.FiscalReportSummary);
        Assert.Equal("No settled quarter", desk.FiscalDeficitFormatted);
        var accounts = JsonSerializer.SerializeToElement(desk.NationalAccountsReport);
        Assert.Equal(0, accounts.GetProperty("population").GetInt64());
        Assert.Equal(JsonValueKind.Null, accounts.GetProperty("per_person").ValueKind);
    }
}
