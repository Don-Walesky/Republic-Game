namespace Republic.Core.World.Models;

using Republic.Core.Economy.Businesses.Models;
using Republic.Core.Economy.Treasury;

/// <summary>Quarterly projection used by the economic cycle and active office receipts.</summary>
public readonly record struct QuarterlyForecast(double Revenue, double Outlays)
{
    public double Balance => Revenue - Outlays;
    public string BalanceLabel => Math.Round(Balance, 2) switch
    {
        > 0 => $"+{RepuTreasury.Format(Balance)} Surplus",
        < 0 => $"{RepuTreasury.Format(Balance)} Deficit",
        _ => "R0 Balanced"
    };

    internal static double BusinessTaxes(Country country) => country.GlobalBusinesses?
        .Where(b => b.Status == GlobalBusinessDecisionStatus.Accepted).Sum(b => b.QuarterlyTaxContribution) ?? 0;

    public static QuarterlyForecast For(Country country, double? output = null)
    {
        // Office careers use annual national accounts. Calendar-only simulations retain their fiscal basis.
        if (country.History.Career.PlayerParty.Length > 0 && country.Profile.Population > 0 &&
            (!output.HasValue || output.Value == country.GDP))
            return country.Accounts.Economy.Forecast(country);
        var gdp = output ?? country.GDP;
        var tax = country.TaxPolicy;
        var business = BusinessTaxes(country);
        var revenue = gdp * .15 * tax.IncomeTaxRate + gdp * .10 * tax.CorporateTaxRate
            + country.QuarterlyImports * tax.ImportTariffRate + business + country.AdditionalQuarterlyRevenue;
        return new(revenue, country.MinistryBudget.TotalQuarterlyExpenditures + country.Debt.QuarterlyDebtService);
    }
}
