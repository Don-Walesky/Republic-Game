namespace Republic.Core.World.Models;

public sealed partial class CommodityEconomy
{
    public double GrainStock { get; set; }
    public double FuelStock { get; set; }
    public bool EmergencyImports { get; set; }
    public bool CleanPower { get; set; }
    public int BlockedPartners { get; set; }
    public int ShortageCycles { get; set; }
    public double ApprovalLoss { get; set; }
    public double ContractPower { get; set; }
    public double ReliefCost { get; set; }
    public string SupplyLog { get; set; } = "";

    private IEnumerable<NationalAccounts.ManagementOption> SecurityOptions(Country c)
    {
        foreach (var key in new[] { Grain, Fuel })
        {
            var stock = key == Grain ? GrainStock : FuelStock;
            if (c.Inventory.HasSufficient(key, 25))
                yield return new($"commodity/store/{key}/{Cycle}/{stock}", $"Reserve 25 {key} / Release automatically during shortages", 0);
            if (stock > 0)
                yield return new($"commodity/release/{key}/{Cycle}/{stock}", $"Return {Math.Min(stock, 25):N1} {key} to available inventory", 0);
        }
        yield return new($"commodity/relief/{!EmergencyImports}", EmergencyImports ?
            "Stop emergency imports" : "Authorize emergency imports / Up to one extra 25-unit shipment each of grain and fuel per cycle at a 25% premium", 0);
        yield return new($"commodity/clean/{!CleanPower}", CleanPower ?
            "Cancel renewable power contract" : "Contract renewable power / 30 units for R15,000 every six active hours / Displaces up to 10 fuel", 0);
    }

    private double Protect(Country c, string key, double stock, double need)
    {
        var deficit = Math.Max(0, need - c.Inventory.GetQuantity(key));
        var released = Math.Min(stock, deficit);
        if (released > 0)
        {
            c.Inventory.Add(key, released);
            SupplyLog += $"Released {released:N1} {key}. ";
        }
        if (EmergencyImports && deficit > released)
        {
            var cost = Math.Round(Quote(c, key, true) * 1.25, 2);
            if (c.Treasury.TryWithdraw(cost))
            {
                c.Inventory.Add(key, 25);
                MarketPurchases += cost;
                ReliefCost += cost;
                SupplyLog += $"Imported 25 {key}. ";
            }
            else SupplyLog += $"Insufficient funds for {key}. ";
        }
        return stock - released;
    }

    private void SecureSupply(Country c, double demand, double transport, double thermal, double renewables, double grainNeed)
    {
        SupplyLog = "";
        ReliefCost = ContractPower = 0;
        if (CleanPower)
        {
            if (c.Treasury.TryWithdraw(15000)) ContractPower = 30;
            else SupplyLog += "Renewable contract unpaid. ";
        }
        GrainStock = Protect(c, Grain, GrainStock, grainNeed);
        var powerFuel = Math.Min(Math.Max(0, thermal - ContractPower / 3),
            Math.Max(0, Math.Ceiling((demand - renewables - ContractPower) / 3)));
        FuelStock = Protect(c, Fuel, FuelStock, transport + powerFuel);
    }

    private void AssessShortages(Country c)
    {
        var gap = 1 - Math.Min(FoodCoverage, Math.Min(PowerCoverage, FuelCoverage));
        ShortageCycles = gap > .1 ? ShortageCycles + 1 : 0;
        ApprovalLoss = Math.Min(2, Math.Max(0, ShortageCycles - 1) * gap * .25);
        c.HappinessRating = Math.Max(0, c.HappinessRating - ApprovalLoss);
    }
}
