namespace Republic.Core.World.Models;

/// <summary>
/// Domain model representing macro-economic metrics.
/// </summary>
public sealed class EconomicIndicator
{
    internal EconomicIndicator Copy() => (EconomicIndicator)MemberwiseClone();
    [System.Text.Json.Serialization.JsonInclude]
    public double EmergencyReserve { get; private set; }

    public bool SetAsideReserve(double amount)
    {
        if (!double.IsFinite(amount) || amount <= 0 || amount > TreasuryBalance
            || !double.IsFinite(EmergencyReserve + amount)) return false;
        TreasuryBalance -= amount;
        EmergencyReserve += amount;
        return true;
    }

    internal void ReleaseReserve(double amount)
    {
        if (!double.IsFinite(amount) || amount < 0 || amount > EmergencyReserve)
            throw new ArgumentOutOfRangeException(nameof(amount));
        EmergencyReserve -= amount;
        TreasuryBalance += amount;
    }

    internal void Restore(EconomicIndicator source)
    {
        GrossDomesticProduct = source.GrossDomesticProduct;
        TreasuryBalance = source.TreasuryBalance;
        TradeBalance = source.TradeBalance;
        ProductionOutput = source.ProductionOutput;
        InflationRate = source.InflationRate;
        EmergencyReserve = source.EmergencyReserve;
    }

    public double GrossDomesticProduct { get; set; } = 450_000_000_000.0;
    public double TreasuryBalance { get; set; } = 12_500_000_000.0;
    public double TradeBalance { get; set; } = 2_100_000_000.0;
    public double ProductionOutput { get; set; } = 100.0;
    public double InflationRate { get; set; } = 0.025;
}
