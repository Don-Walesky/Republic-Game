namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;
using Republic.Core.Economy.Trade.Models;
using Republic.Core.NationalYield;
using Republic.Core.World.Services;

public sealed partial class CommodityEconomy
{
    // Use the same inventory keys as scenario deposits and negotiated resource trades.
    private const string Grain = "Grain", Oil = "Petroleum", Ore = "Iron", Fuel = "Fuel", Goods = "Manufactured goods";
    private static readonly Dictionary<string, double> Reference = new()
    {
        [Grain] = CommodityPrice.Reference(CommodityType.Grain),
        [Oil] = CommodityPrice.Reference(CommodityType.Oil),
        [Ore] = CommodityPrice.Reference(CommodityType.IndustrialMetals),
        [Fuel] = 150, [Goods] = 340
    };

    public long Cycle { get; set; }
    public double OilReserve { get; set; } = 18000;
    public double IronReserve { get; set; } = 15000;
    public bool IndustryFirst { get; set; }
    public bool Conserve { get; set; }
    public double FarmOutput { get; set; }
    public double CrudeOutput { get; set; }
    public double MineOutput { get; set; }
    public double Refined { get; set; }
    public double Generation { get; set; }
    public double FactoryOutput { get; set; }
    public double FoodCoverage { get; set; } = 1;
    public double PowerCoverage { get; set; } = 1;
    public double FuelCoverage { get; set; } = 1;
    public double GoodsCoverage { get; set; } = 1;
    public double HourlyRoyalties { get; set; }
    public double MarketSales { get; set; }
    public double MarketPurchases { get; set; }
    public double PreviousImports { get; set; }
    public double PreviousExports { get; set; }
    public Dictionary<string, double> Prices { get; init; } = new();
    public List<string> Traded { get; init; } = [];
    public double IndustrialUtilization { get; set; } = 1;
    public double SupplyFactor => .8 + .1 * PowerCoverage + .05 * FuelCoverage + .05 * GoodsCoverage;

    private static double Asset(Country c, params DevelopmentProjectType[] kinds) =>
        c.Projects.Where(p => p.Completed && kinds.Contains(p.ProjectType)).Sum(p => p.Condition / 100d);

    private static double Demand(Country c) => Math.Max(1, Math.Ceiling(c.Profile.Population / 100000d));

    private static string Canonical(string key) => key.Trim().ToLowerInvariant() switch
    {
        "petroleum" or "crude oil" or "oil" => Oil,
        "iron" or "iron ore" or "industrial metals" or "industrialmetals" => Ore,
        "grain" or "wheat" => Grain,
        _ => key
    };

    private static double Use(Country c, string key, double quantity)
    {
        var taken = Math.Min(c.Inventory.GetQuantity(key), quantity);
        if (taken > 0) c.Inventory.Remove(key, taken);
        return taken;
    }

    internal void Produce(Country c, long hour, IEnumerable<Country>? peers, int blockedPartners)
    {
        if (hour <= 0 || hour % 6 != 0 || hour / 6 <= Cycle) return;
        Cycle = hour / 6;
        BlockedPartners = blockedPartners;
        Traded.Clear();
        PreviousImports = MarketPurchases;
        PreviousExports = MarketSales;
        MarketPurchases = MarketSales = 0;
        var scale = Math.Max(1, Math.Ceiling((c.Accounts.Economy.BasePopulation ?? c.Profile.Population) / 100000d));
        var demand = Demand(c);
        var ecology = c.Accounts.Economy.Ecology;
        ecology.Prepare(c, hour);
        var farm = Asset(c, DevelopmentProjectType.IrrigationDam);
        var mine = Asset(c, DevelopmentProjectType.Mine);
        var refinery = Asset(c, DevelopmentProjectType.Refinery, DevelopmentProjectType.RefineryUpgrade);
        var green = Asset(c, DevelopmentProjectType.RenewableEnergy);
        var plant = Asset(c, DevelopmentProjectType.PowerPlant);
        var zone = Asset(c, DevelopmentProjectType.SpecialEconomicZone);
        var work = c.Accounts.Economy.Labour.StrikeUntil > c.History.Career.PlayedSeconds ? .75 : 1;
        var primary = Canonical(c.Profile.PrimaryResource);
        var boundary = new NationalYieldSchedule().GetNextBoundary(c.FoundingTime.Add(TimeSpan.FromHours(hour - 6)));
        var service = new ResourceProductionService();
        // Existing nodes own their deposits. Do not repeat calendar production or backfill old saves.
        double Extract(string key, double fallback)
        {
            var nodes = c.ResourceNodes.Where(n => Canonical(n.ResourceType) == key && n.IsAssociatedWith(c.Id)).ToArray();
            if (nodes.Length == 0)
            {
                if (fallback > 0) c.Inventory.Add(key, fallback);
                return fallback;
            }
            var total = 0d;
            foreach (var node in nodes)
            {
                if (node.LastProductionBoundary is { } prior && prior >= boundary) continue;
                var result = service.Produce(c, node, boundary);
                if (!result.Success) continue;
                if (!string.Equals(node.ResourceType, key, StringComparison.OrdinalIgnoreCase))
                {
                    c.Inventory.Remove(node.ResourceType, result.QuantityProduced);
                    c.Inventory.Add(key, result.QuantityProduced);
                }
                total += result.QuantityProduced;
            }
            return total;
        }

        FarmOutput = Extract(Grain, Math.Floor(scale * work * (primary == Grain ? 1.25 : .96)));
        var agriculture = c.Accounts.Economy.Farms;
        FarmOutput = agriculture.Harvest(c, hour, FarmOutput, work, farm);
        var fresh = agriculture.Serve(c, demand);
        CrudeOutput = MineOutput = 0;
        if (!Conserve)
        {
            CrudeOutput = Extract(Oil, Math.Min(OilReserve, Math.Floor(scale * work * (primary == Oil ? 1.1 : .55))));
            MineOutput = Extract(Ore, Math.Min(IronReserve, Math.Floor((scale * (primary == Ore ? .55 : .25) + 24 * mine) * work)));
            if (!c.ResourceNodes.Any(n => Canonical(n.ResourceType) == Oil && n.IsAssociatedWith(c.Id))) OilReserve -= CrudeOutput;
            if (!c.ResourceNodes.Any(n => Canonical(n.ResourceType) == Ore && n.IsAssociatedWith(c.Id))) IronReserve -= MineOutput;
        }

        // Crude becomes fuel. Dispatchable power burns fuel, renewables run independently.
        Refined = Use(c, Oil, Math.Floor((scale * .5 + 35 * refinery) * work));
        if (Refined > 0) c.Inventory.Add(Fuel, Refined);
        var transport = Math.Max(1, Math.Ceiling(demand * .18));
        var grid = c.Accounts.Economy.Grid;
        var gasLimit = Math.Floor(12 * Asset(c, DevelopmentProjectType.Gas));
        var thermal = Math.Floor(scale * .21 + 14 * plant) + gasLimit;
        var renewables = scale * 58 / 100 + green * 40;
        SecureSupply(c, demand, transport, thermal, renewables, demand - fresh);
        var householdFuel = IndustryFirst ? 0 : Use(c, Fuel, transport);
        var burned = Use(c, Fuel, Math.Max(0, thermal - ContractPower / 3));
        Generation = grid.Generate(c, hour, renewables + ContractPower + burned * 3, burned, gasLimit);
        var householdPower = IndustryFirst ? 0 : Math.Min(grid.Ration ? demand * .85 : demand, Generation);
        var capacity = Math.Floor((scale * .25 + 20 * zone) * work * ecology.FactoryFactor(c));
        FactoryOutput = Math.Floor(Math.Min(Math.Min(capacity, Generation - householdPower),
            Math.Min(c.Inventory.GetQuantity(Ore), c.Inventory.GetQuantity(Fuel) * 2)));
        if (FactoryOutput > 0)
        {
            Use(c, Ore, FactoryOutput);
            Use(c, Fuel, FactoryOutput * .5);
            c.Inventory.Add(Goods, FactoryOutput);
        }
        householdPower = Math.Min(demand, Generation - FactoryOutput);
        if (IndustryFirst)
        {
            householdFuel = Use(c, Fuel, transport);
        }
        IndustrialUtilization = capacity > 0 ? FactoryOutput / capacity : 0;
        PowerCoverage = householdPower / demand;
        grid.Settle(c, demand, capacity, this);
        FuelCoverage = householdFuel / transport;
        FoodCoverage = Math.Min(1, (fresh + Use(c, Grain, Math.Max(0, demand - fresh))) / demand);
        agriculture.Review(c, hour, FoodCoverage);
        var need = Math.Ceiling(demand * .2);
        GoodsCoverage = Use(c, Goods, need) / need;
        HourlyRoyalties = Math.Round((CrudeOutput * Reference[Oil] + MineOutput * Reference[Ore]) * .08 / 6, 2);
        ecology.Review(c, this);
        AssessShortages(c);
        UpdatePrices(c, peers);
    }
}
