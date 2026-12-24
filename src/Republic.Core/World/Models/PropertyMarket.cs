namespace Republic.Core.World.Models;

// One residential unit houses four people. One commercial unit serves one firm.
public sealed partial class PropertyMarket
{
    public sealed record Development(string Developer, bool Commercial, int Units, double Cost, long DueHour);
    public List<Development> Sites { get; init; } = [];
    public int ResidentialLand { get; set; } = 1500;
    public int CommercialLand { get; set; } = 100;
    public int Homes { get; set; }
    public int Premises { get; set; }
    public double ResidentialCapital { get; set; } = 60000000;
    public double CommercialCapital { get; set; } = 15000000;
    public int TaxBasisPoints { get; set; }
    public long Revision { get; set; }
    public long LastDay { get; set; }
    public double Receipts { get; set; }
    public double LastRent { get; set; }
    public double RentChange { get; set; }
    public int DeliveredHomes { get; set; }
    public int DeliveredPremises { get; set; }
    public string HousingReview { get; set; } = "Awaiting daily review";
    public string BusinessReview { get; set; } = "Awaiting daily review";
    public double TaxRate => TaxBasisPoints / 10000d;

    internal sealed record Snapshot(long RequiredHomes, long AvailableHomes, long Homeless, long Crowded,
        double Rent, double HomePrice, double Burden, int Firms, int Shops, double ShopPrice,
        double Access, double HourlyTax, double Pressure)
    {
        public long Gap => Math.Max(0, RequiredHomes - AvailableHomes);
    }

    internal Snapshot Measure(Country c)
    {
        var e = c.Accounts.Economy;
        var services = e.Services(c);
        var housing = services.Single(s => s.Name == "Urban housing");
        var required = (long)Math.Ceiling(housing.Demand / 4);
        var available = (long)Math.Floor(housing.Capacity / 4);
        var access = services.Where(s => s.Name is "Road access" or "Power" or "Clean water").Average(s => s.Coverage);
        var priceIndex = e.Labour.PriceIndex;
        var shortage = 1 - housing.Coverage;
        var excess = Math.Clamp((available - required) / Math.Max(1d, required), 0, .5);
        var homePrice = Math.Round(50000 * priceIndex * Math.Clamp(1 + 1.8 * shortage - .6 * excess +
            (7 - e.Banking.MortgageRate(c)) * .015 + (access - .95) * .3, .45, 3), 2);
        var rent = 360 * priceIndex * (1 + 1.6 * shortage - .5 * excess) + homePrice * TaxRate * .5 / 12;
        var takeHome = e.Labour.MinimumWage * (1 - c.TaxPolicy.IncomeTaxRate);
        var burden = (rent + e.Banking.MonthlyHousingCost(c)) / Math.Max(1, takeHome);
        var displaced = Math.Max(0, (long)Math.Ceiling(housing.Demand - housing.Capacity));
        var homeless = (long)Math.Round(displaced * Math.Clamp(.08 + (burden - .4) * .6 +
            (c.Accounts.Unemployment - 28) * .002, .02, .65));
        var firms = e.Market.Industries.Sum(i => i.Firms);
        var shops = (int)(e.Market.Industries.Sum(i => i.InitialFirms) * .9) + Premises;
        var shopPrice = Math.Round(125000 * priceIndex * Math.Clamp(1 + (firms - shops) / Math.Max(1d, shops) +
            (access - .95) * .5 + (8 - e.Market.AverageLoanRate(c)) * .015, .5, 3), 2);
        // Existing private stock is taxable, completed government estates are exempt.
        var taxable = Math.Floor((e.BasePopulation ?? c.Profile.Population) * .45 / 4) + Homes;
        var tax = Math.Round((taxable * homePrice + shops * shopPrice) * TaxRate / 8640, 2);
        var pressure = required == 0 ? 0 : Math.Clamp((burden - .44) * 2 + (shortage - .0625) * 3, -.5, 1);
        return new(required, available, homeless, displaced - homeless, rent, homePrice, burden, firms,
            shops, shopPrice, access, tax, pressure);
    }

    internal double Vote(Country c) => Math.Round(-3 * Measure(c).Pressure, 2);
    internal int ConstructionJobs => Sites.Sum(s => s.Units * (s.Commercial ? 5 : 2));

    internal void Review(Country c, long hour)
    {
        if (hour / 24 <= LastDay) return;
        LastDay = hour / 24;
        Revision++;
        DeliveredPremises = DeliveredHomes = 0;
        var current = Measure(c);
        foreach (var site in Sites.Where(s => s.DueHour <= hour).ToArray())
        {
            if (site.Commercial)
            {
                DeliveredPremises += site.Units;
                Premises += site.Units;
                CommercialCapital += site.Units * current.ShopPrice;
            }
            else
            {
                DeliveredHomes += site.Units;
                Homes += site.Units;
                ResidentialCapital += site.Units * current.HomePrice;
            }
            c.Accounts.Book(c, $"{site.Developer} delivered {site.Units:N0} units", 0, Math.Round(site.Cost * .08));
            Sites.Remove(site);
        }
        var market = Measure(c);
        RentChange = LastRent > 0 ? market.Rent / LastRent - 1 : 0;
        LastRent = market.Rent;
        HousingReview = Start(c, market, false, hour);
        BusinessReview = Start(c, market, true, hour);
    }

    private string Start(Country c, Snapshot m, bool commercial, long hour)
    {
        var e = c.Accounts.Economy;
        var name = commercial ? "Civic Arcade" : "Orchard Homes";
        if (Sites.Any(s => s.Commercial == commercial)) return $"{name} is building";
        var gap = commercial ? m.Firms - m.Shops : m.Gap;
        if (gap <= 0) return $"{name} sees no unmet demand";
        var land = commercial ? CommercialLand : ResidentialLand;
        if (land == 0) return $"{name} needs more serviced land";
        var rate = commercial ? e.Market.AverageLoanRate(c) : e.Banking.MortgageRate(c);
        var price = commercial ? m.ShopPrice : m.HomePrice;
        var unitCost = Math.Round((commercial ? 100000 : 42000) * e.Labour.PriceIndex *
            (1 + (1 - m.Access) * .8 + rate / 100 + TaxRate), 2);
        if (price < unitCost * 1.05) return $"{name} expects less than a 5% margin";
        var demand = Math.Clamp((20 - rate) / 12, 0, 1);
        var capital = commercial ? CommercialCapital : ResidentialCapital;
        var volume = Math.Min(Math.Min(gap, land), Math.Floor(capital / unitCost));
        var units = (int)Math.Min(volume, Math.Floor((commercial ? 60 : 1000) * m.Access * demand));
        if (units == 0) return $"{name} is waiting for better financing or infrastructure";
        var cost = units * unitCost;
        if (commercial) { CommercialLand -= units; CommercialCapital -= cost; }
        else { ResidentialLand -= units; ResidentialCapital -= cost; }
        Sites.Add(new(name, commercial, units, cost, hour + (commercial ? 48 : 24)));
        return $"{name} started {units:N0} units at an expected {price / unitCost - 1:P1} margin";
    }
}
