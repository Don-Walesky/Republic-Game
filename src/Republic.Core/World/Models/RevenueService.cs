namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

public sealed record TaxBreakdown(double Vat, double Excise, double Luxury, double Gains, double Dividends,
    double Estates, double Exports)
{
    public double Total => Math.Round(Vat + Excise + Luxury + Gains + Dividends + Estates + Exports, 2);
}

public sealed class RevenueService
{
    public int Revision { get; set; }
    public Dictionary<string, int> Rates { get; init; } = new();
    public bool Progressive { get; set; }
    public bool ExemptFood { get; set; }
    public bool Registration { get; set; }
    public double Receipts { get; set; }
    public string Advice { get; set; } = "First review after six active hours.";
    public long ReviewHour { get; set; }
    public double Cost => Registration ? 6000 : 0;
    private static readonly (string Key, string Label)[] Taxes =
    [
        ("vat", "VAT"), ("excise", "excise duty"), ("luxury", "luxury tax"),
        ("gains", "capital gains tax"), ("dividends", "dividend tax"),
        ("estate", "inheritance tax"), ("exports", "export duty")
    ];
    private double Rate(string key) => Rates.GetValueOrDefault(key) / 100d;
    internal double FoodRate => ExemptFood ? 0 : Rate("vat");
    internal double OtherRate => Rate("vat");
    internal double FuelRate => Rate("vat") + Rate("excise");
    internal double Pressure => Rate("vat") + .4 * Rate("excise") + .3 * Rate("luxury") +
        .5 * (Rate("gains") + Rate("dividends")) + Rate("exports");
    internal double Basic(Country c) => c.TaxPolicy.IncomeTaxRate * (Progressive ? .5 : 1);
    internal double Top(Country c) => Math.Min(.6, c.TaxPolicy.IncomeTaxRate + (Progressive ? .12 : 0));
    internal double Payroll(Country c)
    {
        var middle = c.TaxPolicy.IncomeTaxRate;
        // Bands contain shares of taxable payroll, not shares of households.
        return Progressive ? .3 * Basic(c) + .4 * middle + .3 * Top(c) : middle;
    }

    internal TaxBreakdown Assess(Country c, double output, double credit)
    {
        var e = c.Accounts.Economy;
        var registered = e.Market.PayrollCoverage(c);
        var sales = Math.Max(0, output / 2160) * .45 * registered * Math.Max(.5, 1 - Pressure * .4);
        var wealth = Math.Max(0, c.GDP) * .2;
        var gain = wealth * Math.Max(0, e.Exchange.Change / 100) * .02 / 24;
        var profit = Math.Max(0, output / 2160) * .1 * credit;
        var estate = e.Care.Deaths * Math.Max(0, c.GDP) / Math.Max(1, c.Profile.Population) * .25 / 24;
        double Tax(double basis, string key) => Math.Round(basis * Rate(key), 2);
        return new(Tax(sales * (ExemptFood ? .7 : 1), "vat"), Tax(sales * .12, "excise"),
            Tax(sales * .05, "luxury"), Tax(gain * registered, "gains"),
            Tax(profit * .4 * registered, "dividends"), Tax(estate * registered, "estate"),
            Tax(Math.Max(0, c.QuarterlyExports) / 2160, "exports"));
    }

    internal void Review(Country c, OperatingStatement s)
    {
        if (s.Hour % 6 != 0) return;
        ReviewHour = s.Hour;
        var e = c.Accounts.Economy;
        var jobless = e.Labour.Measure(c).Unemployment;
        var adviser = c.GetMinister(CabinetPortfolio.Finance) is { IsAppointed: true } minister ?
            minister.Name : "Finance ministry staff";
        var advice = c.InflationRate > 6 && FoodRate > 0 ? "Exempt food from VAT to ease household costs." :
            Pressure > .25 ? "Reduce consumption or investment taxes to limit evasion and capital flight." :
            e.Arrears > 0 || s.Net < 0 ? "Expand registration and audit unpaid business tax before raising rates." :
            jobless > 20 && (s.Credit < 1 || s.Corporate < s.Income) ? "Target investment incentives at employers to support hiring." :
            "Hold rates and monitor the next settlement.";
        Advice = $"{adviser} / {advice} Hourly balance R{s.Net:N2}, unemployment {jobless:N1}%, inflation {c.InflationRate:N1}%.";
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var prefix = $"tax/{Revision}/";
        yield return new(prefix + "bands", Progressive ? "Restore flat income tax" : "Adopt progressive income tax", 0);
        yield return new(prefix + "food", ExemptFood ? "Restore VAT on food" : "Exempt food from VAT", 0);
        yield return new(prefix + "register", Registration ? "Stop business registration support" :
            "Fund business registration / R6,000 per hour", 0);
        foreach (var (key, label) in Taxes)
            foreach (var step in new[] { -5, 5 })
            {
                var next = Rates.GetValueOrDefault(key) + step;
                if (next is >= 0 and <= 20)
                    yield return new(prefix + key + "/" + next, $"Set {label} to {next}%", 0);
            }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var parts = key.Split('/');
        switch (parts[2])
        {
            case "bands": Progressive = !Progressive; break;
            case "food": ExemptFood = !ExemptFood; break;
            case "register": Registration = !Registration; break;
            default: Rates[parts[2]] = int.Parse(parts[3]); break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c, OperatingStatement next)
    {
        var t = next.AdditionalTaxes!;
        var market = c.Accounts.Economy.Market;
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group($"Finance review / Hour {ReviewHour:N0} / Every six active hours", Advice);
        Group("Next hourly assessment",
            $"Income R{next.Income:N2} / Corporate R{next.Corporate:N2} / Property R{next.PropertyTax:N2} / Customs R{next.Duties:N2}",
            $"Income bands at 1 and 3 minimum wages / {Basic(c):P1}, {c.TaxPolicy.IncomeTaxRate:P1}, {Top(c):P1} / Blended {Payroll(c):P1}",
            "Estimated payroll shares by band are 30%, 40% and 30%. The Revenue screen sets the middle rate.",
            $"Registered payroll collected {market.PayrollCoverage(c):P1} / Unpaid business tax R{market.Industries.Sum(s => s.Unpaid):N2}",
            $"VAT R{t.Vat:N2} / Excise R{t.Excise:N2} / Luxury R{t.Luxury:N2} / Exports R{t.Exports:N2}",
            $"Private gains R{t.Gains:N2} / Dividends R{t.Dividends:N2} / Inheritance R{t.Estates:N2}",
            $"Additional taxes R{t.Total:N2} per hour / Collected R{Receipts:N2} / Registration costs R{Cost:N2} per hour",
            "Private sales, estates and investment returns are estimates. Heavy taxes discourage compliance, investment and migration.");
        Group("Current rates", Taxes.Select(x => $"{x.Label} {Rate(x.Key):P0}").ToArray());
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
