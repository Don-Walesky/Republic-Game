namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed class ElectricGrid
{
    public int Revision { get; set; }
    public int Tariff { get; set; } = 120;
    public bool Subsidy { get; set; }
    public bool Ration { get; set; }
    public bool Export { get; set; }
    public double Pending { get; set; }
    public double Imported { get; set; }
    public double Sold { get; set; }
    public double Surplus { get; set; }
    public double Demand { get; set; }
    public double Gross { get; set; }
    public double Loss { get; set; }
    public double Delivered { get; set; }
    public double Fuel { get; set; }
    public double OutageHours { get; set; }
    public double Gas { get; set; }
    public double Hydro { get; set; }
    public double Solar { get; set; }
    public double Wind { get; set; }
    public double Nuclear { get; set; }
    public int ConsumerRate => Tariff - (Subsidy ? 30 : 0);
    public double HourlyCost => Math.Round(Delivered * (90 + (Subsidy ? 30 : 0)) / 6, 2);
    public double HourlyBills => Math.Round(Delivered * Tariff / 6, 2);

    internal double Generate(Country c, long hour, double existing, double fuel, double gasLimit)
    {
        double Units(DevelopmentProjectType kind) => c.Projects.Where(p => p.Completed && p.ProjectType == kind)
            .Sum(p => p.Condition / 100d);
        Fuel = fuel;
        Gas = 3 * Math.Min(gasLimit, fuel);
        Hydro = 52 * Units(DevelopmentProjectType.Hydro);
        Solar = (hour % 24 is 12 or 18 ? 60 : 0) * Units(DevelopmentProjectType.Solar);
        Wind = (hour % 12 == 0 ? 22 : 38) * Units(DevelopmentProjectType.Wind);
        Nuclear = 110 * Units(DevelopmentProjectType.Nuclear);
        // Legacy station ratings already assume 10% network losses.
        Gross = existing / .9 + Hydro + Solar + Wind + Nuclear;
        Loss = Math.Max(.02, .10 - .03 * Units(DevelopmentProjectType.GridUpgrade));
        Imported = Pending;
        Pending = Sold = 0;
        Export = false;
        Revision++;
        return Math.Floor(Gross * (1 - Loss) + 1e-8) + Imported;
    }

    internal void Settle(Country c, double homes, double capacity, CommodityEconomy supply)
    {
        Demand = homes + capacity;
        Delivered = supply.PowerCoverage * homes + supply.FactoryOutput;
        Surplus = Math.Floor(Math.Max(0, supply.Generation - Delivered) + 1e-8);
        OutageHours = 6 * (1 - supply.PowerCoverage);
        if (OutageHours > 0)
            c.InflationRate = Math.Min(35, c.InflationRate + OutageHours * .005);
    }

    private IEnumerable<(NationalAccounts.ManagementOption Option, Country? Seller)> Orders(Country c,
        IEnumerable<Country>? peers, Func<string, bool>? embargo)
    {
        if (c.History.Career.Opposition) yield break;
        var prefix = $"grid/{Revision}/";
        foreach (var price in new[] { 60, 120, 180 })
            if (price != Tariff) yield return (new(prefix + price, $"Set electricity tariff to R{price} per unit", 0), null);
        yield return (new(prefix + "aid", Subsidy ? "End electricity subsidy" : "Subsidize electricity / Treasury covers R30 per unit", 0), null);
        yield return (new(prefix + "shed", Ration ? "End emergency load shedding" :
            "Allow emergency load shedding / Divert up to 15% of household demand to industry", 0), null);
        if (peers == null) yield break;
        yield return (new(prefix + "offer", Export ? "Withdraw surplus from sale" : "Offer surplus at R100 per unit until next dispatch", 0), null);
        foreach (var other in peers.Where(p => p.Id != c.Id && p.Profile.Population > 0))
        {
            var grid = other.Accounts.Economy.Grid;
            if (!grid.Export || grid.Surplus < 10 || c.Treasury.Balance < 1000 || embargo?.Invoke(other.Id) == true) continue;
            yield return (new(prefix + $"buy/{Uri.EscapeDataString(other.Id)}/{grid.Revision}", $"Import 10 power units from {other.Id} at next dispatch / Pay R1,000 now", 1000), other);
        }
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c, IEnumerable<Country>? peers, Func<string, bool>? embargo) =>
        Orders(c, peers, embargo).Select(x => x.Option);

    internal string? Decide(Country c, string key, IEnumerable<Country>? peers = null, Func<string, bool>? embargo = null)
    {
        var (option, seller) = Orders(c, peers, embargo).FirstOrDefault(x => x.Option.Key == key);
        if (option == null) return null;
        if (seller != null)
        {
            if (!c.Treasury.TryWithdraw(1000)) return null;
            seller.Treasury.Deposit(1000);
            seller.Accounts.Book(seller, $"Electricity export to {c.Id}", 1000, 0);
            var source = seller.Accounts.Economy.Grid;
            source.Surplus -= 10;
            source.Sold += 10;
            source.Revision++;
            Pending += 10;
        }
        else switch (key.Split('/')[2])
        {
            case "aid": Subsidy = !Subsidy; break;
            case "shed": Ration = !Ration; break;
            case "offer": Export = !Export; break;
            default: Tariff = int.Parse(key.Split('/')[2]); break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c, IEnumerable<Country>? peers, Func<string, bool>? embargo)
    {
        var s = c.Accounts.Economy.Commodities;
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Last six-hour dispatch",
            $"Demand {Demand:N0} / Gross generation {Gross:N1} / Network loss {Loss:P1} / Available including imports {s.Generation:N0}",
            $"Thermal fuel burned {Fuel:N1} / Gas output {Gas:N1} included in thermal generation",
            $"Hydro {Hydro:N1} / Solar {Solar:N1} / Wind {Wind:N1} / Nuclear {Nuclear:N1} before losses",
            $"Delivered {Delivered:N1} / Household coverage {s.PowerCoverage:P1} / Equivalent blackout {OutageHours:N2} hours",
            s.IndustryFirst ? "Factory priority overrides emergency limits. Change priority in Commodities." : Ration ? "Emergency shedding enabled" : "Households first");
        Group("Electricity accounts",
            $"Tariff R{Tariff} / Customers pay R{ConsumerRate} / Operating cost R90 per unit",
            $"Hourly bills including subsidy R{HourlyBills:N2} / Operations and subsidy R{HourlyCost:N2}",
            "Bills settle hourly on the last dispatch. Grid upgrades reduce losses. Maintain plants in Public Works.",
            $"Surplus {Surplus:N0} / Sold {Sold:N0} / Imported {Imported:N0} / Incoming {Pending:N0}");
        return new { groups, options = Options(c, peers, embargo).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
