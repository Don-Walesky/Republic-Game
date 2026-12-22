namespace Republic.Core.World.Models;

using Republic.Core.Economy.Businesses.Models;
using Republic.Core.Economy.Treasury;

/// <summary>Current operating projection. Posted receipts come only from the fiscal report.</summary>
public readonly record struct QuarterlyForecast(double Revenue, double Outlays)
{
    public double Balance => Revenue - Outlays;
    public string BalanceLabel => Math.Round(Balance, 2) switch
    {
        > 0 => $"+{RepuTreasury.Format(Balance)} Surplus",
        < 0 => $"{RepuTreasury.Format(Balance)} Deficit",
        _ => "R0 Balanced"
    };

    public static QuarterlyForecast For(Country country, double? output = null)
    {
        var gdp = output ?? country.GDP;
        var tax = country.TaxPolicy;
        var business = country.GlobalBusinesses?.Where(b => b.Status == GlobalBusinessDecisionStatus.Accepted)
            .Sum(b => b.QuarterlyTaxContribution) ?? 0;
        var revenue = gdp * .15 * tax.IncomeTaxRate + gdp * .10 * tax.CorporateTaxRate
            + country.QuarterlyImports * tax.ImportTariffRate + business + country.AdditionalQuarterlyRevenue;
        return new(revenue, country.MinistryBudget.TotalQuarterlyExpenditures + country.Debt.QuarterlyDebtService);
    }
}
