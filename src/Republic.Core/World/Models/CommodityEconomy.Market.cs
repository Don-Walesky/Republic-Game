namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed partial class CommodityEconomy
{
    private double Price(string key) => Prices.GetValueOrDefault(key, Reference[key]);
    private double Reserve(Country c, string key)
    {
        var nodes = c.ResourceNodes.Where(n => Canonical(n.ResourceType) == key && n.IsAssociatedWith(c.Id)).ToArray();
        return nodes.Length > 0 ? nodes.Sum(n => n.Abundance) : key == Oil ? OilReserve : IronReserve;
    }

    private void UpdatePrices(Country c, IEnumerable<Country>? peers)
    {
        var markets = peers?.Where(n => n.Id != c.Id && n.Profile.Population > 0).ToArray() ?? [];
        foreach (var (key, basis) in Reference)
        {
            var shortage = key switch
            {
                Grain => 1 - FoodCoverage,
                Fuel => 1 - FuelCoverage,
                Goods => 1 - GoodsCoverage,
                Oil => Refined < Demand(c) * .45 ? .5 : 0,
                _ => 1 - IndustrialUtilization
            };
            double InventoryRatio(Country n) => Math.Min(2, n.Inventory.GetQuantity(key) / Demand(n));
            var external = markets.Length == 0 ? .5 : markets.Average(InventoryRatio);
            var pressure = shortage * .65 + (.5 - InventoryRatio(c)) * .2 + (.5 - external) * .15;
            Prices[key] = Math.Round(basis * Math.Clamp(1 + pressure, .6, 1.9), 2);
        }
    }

    internal double FoodIndex => 1 + (1 - FoodCoverage) * .55 + .25 * (Price(Grain) / Reference[Grain] - 1);
    internal double TransportIndex => 1 + (1 - FuelCoverage) * .65 + .25 * (Price(Fuel) / Reference[Fuel] - 1);
    internal double ElectricityIndex => 1 + (1 - PowerCoverage) * .8;
    internal double IndustryStress(string name) => name switch
    {
        "Manufacturing" => (1 - IndustrialUtilization) * .004,
        "Agriculture" => (1 - FoodCoverage) * .002,
        "Resources" => Conserve ? .002 : 0,
        _ => (1 - PowerCoverage) * .002
    };

    private double ImportPremium => Math.Min(.5, BlockedPartners * .1);

    private double Quote(Country c, string key, bool buying)
    {
        var freight = Math.Max(.025, .10 - .025 * Asset(c, DevelopmentProjectType.DeepwaterPort,
            DevelopmentProjectType.PortUpgrade, DevelopmentProjectType.Airport, DevelopmentProjectType.AirportUpgrade));
        var multiplier = buying ? (1 + freight) * (1 + ImportPremium) * c.CentralBank.ImportCostMultiplier :
            (1 - freight) * c.CentralBank.ExportCompetitivenessMultiplier;
        return Math.Round(Price(key) * 25 * multiplier, 2);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        yield return new($"commodity/priority/{!IndustryFirst}", IndustryFirst ?
            "Serve households first / Reserve transport fuel and home electricity before factory production" :
            "Serve factories first / Household fuel and electricity may run short", 0);
        yield return new($"commodity/conserve/{!Conserve}", Conserve ?
            "Resume crude and metal extraction next cycle" : "Pause crude and metal extraction / Use existing stocks and imports", 0);
        foreach (var policy in SecurityOptions(c)) yield return policy;
        foreach (var key in Reference.Keys.Where(k => !Traded.Contains(k)))
        {
            var buy = Quote(c, key, true);
            var sell = Quote(c, key, false);
            if (c.Treasury.Balance >= buy)
                yield return new($"commodity/buy/{key}/{Cycle}/{(long)Math.Round(buy * 100)}",
                    $"Import 25 {key} / Pay R{buy:N2} including freight / Uses this cycle's {key} order", buy);
            if (c.Inventory.HasSufficient(key, 25))
                yield return new($"commodity/sell/{key}/{Cycle}/{(long)Math.Round(sell * 100)}",
                    $"Export 25 {key} / Receive R{sell:N2} after freight / Reduces domestic stocks", 0);
        }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var parts = key.Split('/');
        var item = parts[2];
        switch (parts[1])
        {
            case "priority": IndustryFirst = !IndustryFirst; break;
            case "conserve": Conserve = !Conserve; break;
            case "relief": EmergencyImports = !EmergencyImports; break;
            case "clean": CleanPower = !CleanPower; break;
            case "store":
                if (!c.Inventory.TryRemove(item, 25)) return null;
                if (item == Grain) GrainStock += 25;
                else FuelStock += 25;
                break;
            case "release":
                var quantity = Math.Min(25, item == Grain ? GrainStock : FuelStock);
                if (item == Grain) GrainStock -= quantity;
                else FuelStock -= quantity;
                c.Inventory.Add(item, quantity);
                break;
            case "buy":
                if (!c.Treasury.TryWithdraw(option.Cost)) return null;
                c.Inventory.Add(item, 25);
                MarketPurchases += option.Cost;
                Traded.Add(item);
                break;
            case "sell":
                if (!c.Inventory.TryRemove(item, 25)) return null;
                var price = Quote(c, item, false);
                c.Treasury.Deposit(price);
                MarketSales += price;
                Traded.Add(item);
                break;
            default: return null;
        }
        return option.Text;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Production and reserves",
            $"Next cycle in {Math.Ceiling((21600 - c.History.Career.PlayedSeconds % 21600) / 60d)} active minutes / {(IndustryFirst ? "Factories" : "Households")} first / Extraction {(Conserve ? "paused" : "active")}",
            $"Underground reserves / Petroleum {Reserve(c, Oil):N1} / Iron {Reserve(c, Ore):N1}",
            Cycle == 0 ? "Awaiting first production cycle." : $"Last harvest {FarmOutput:N1} grain / Crude {CrudeOutput:N1} / Iron {MineOutput:N1}",
            $"Fuel refined {Refined:N1} / Power generated {Generation:N1} / Finished goods {FactoryOutput:N1} / Factory utilization {IndustrialUtilization:P1}");
        Group("Household supply",
            $"Grain {FoodCoverage:P1} / Transport fuel {FuelCoverage:P1} / Power {PowerCoverage:P1} / Goods {GoodsCoverage:P1}",
            "One crude yields one fuel. Each fuel burned generates three power units. Each finished good uses one iron, half a fuel and one power unit.",
            "Irrigation, mines, refineries, power plants and economic zones expand capacity. Renewables supply power without fuel. Ports and airports cut freight.");
        Group("Food and energy security",
            $"Strategic grain {GrainStock:N1} / Refined petroleum {FuelStock:N1} fuel / Reserve stock in lots of 25 from available inventory",
            "Reserves cover grain, transport and home power gaps before emergency imports. Factory priority can divert fuel and electricity.",
            $"Emergency imports {(EmergencyImports ? "on" : "off")} / Last settlement R{ReliefCost:N2} / Renewable contract {(CleanPower ? "on" : "off")} / Last delivery {ContractPower:N0} power",
            $"Embargoed partners at settlement {BlockedPartners} / Import surcharge {ImportPremium:P0}",
            $"Consecutive cycles below 90% essential coverage {ShortageCycles} / Approval lost this cycle {ApprovalLoss:N2}",
            SupplyLog.Length == 0 ? "No reserve or emergency import activity last cycle." : SupplyLog);
        Group("Commodity exchange", Reference.Keys.Select(k =>
            $"{k} / Stock {c.Inventory.GetQuantity(k):N1} / Reference R{Price(k):N2} per unit / {(Traded.Contains(k) ? "Order filled" : "Order available")}").ToArray());
        Group("Treasury",
            $"Extraction royalties R{HourlyRoyalties:N2} per hour / Imports this cycle R{MarketPurchases:N2} / Exports R{MarketSales:N2}",
            $"Previous cycle / Imports R{PreviousImports:N2} / Exports R{PreviousExports:N2}",
            "One 25-unit order per commodity per six active hours. External market orders settle immediately. Bilateral supply agreements are separate.");
        return new { groups, cycle = Cycle, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }).ToArray() };
    }
}
