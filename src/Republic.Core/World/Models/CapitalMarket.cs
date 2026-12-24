namespace Republic.Core.World.Models;

using Republic.Core.Economy.Businesses.Models;

public sealed record EquityHolding(double Cost, double DividendMark);

public sealed partial class CapitalMarket
{
    private const int Lot = 10000;
    public long Day { get; set; }
    public long Revision { get; set; }
    public bool FundOpen { get; set; }
    public double Cash { get; set; }
    public double Dividends { get; set; }
    public double Realized { get; set; }
    public double CapitalRaised { get; set; }
    public int SoldQuarters { get; set; }
    public double PublicIncome { get; set; }
    public double LastClose { get; set; } = 2500;
    public double Change { get; set; }
    public bool Supported { get; set; }
    public bool Crash => Change <= -15;
    public Dictionary<string, EquityHolding> Portfolio { get; init; } = new();
    public Dictionary<string, double> Prices { get; init; } = new();
    public Dictionary<string, double> Distributions { get; init; } = new();

    private sealed record Equity(string Key, string Label, double Price, double Distributed, long Session, string? Issuer = null);

    private static double Earnings(Country c, string ticker)
    {
        var e = c.Accounts.Economy;
        var sector = ticker switch
        {
            "ONET" or "APEX" => "Technology",
            "VELO" or "TITN" or "FAB" => "Manufacturing",
            "NVCF" => "Agriculture",
            "SOLI" or "GRID" => "Resources",
            _ => "Services"
        };
        var industry = e.Market.Industries.Single(i => i.Name == sector);
        var utilization = sector == "Manufacturing" ? e.Commodities.IndustrialUtilization : e.Commodities.SupplyFactor;
        return Math.Clamp((1 - industry.Rate(c)) * utilization * industry.Firms / Math.Max(1d, industry.InitialFirms) *
            c.BusinessConfidence.Score / 52, 0, 1.6);
    }

    private IEnumerable<Equity> Local(Country c, string prefix)
    {
        Equity Quote(string ticker, string name, double initial) => new(prefix + ticker, $"{ticker} / {name}",
            Prices.GetValueOrDefault(ticker, initial), Distributions.GetValueOrDefault(ticker), Day);
        foreach (var firm in c.StockMarket.Sectors.SelectMany(s => s.RepresentativeCompanies))
            yield return Quote(firm.Ticker, firm.Name, firm.SharePriceRepu);
        if (CapitalRaised > 0) yield return Quote("FAB", "Foundry Automation", Prices["FAB"]);
        if (SoldQuarters > 0) yield return Quote("GRID", "National Grid Services", Prices["GRID"]);
    }

    private IEnumerable<Equity> Quotes(Country c, IEnumerable<Country>? peers)
    {
        foreach (var share in Local(c, "home-")) yield return share;
        yield return new("world-ORBT", "ORBT / Overseas Orbital Freight", Prices.GetValueOrDefault("ORBT", 40),
            Distributions.GetValueOrDefault("ORBT"), Day);
        foreach (var peer in peers ?? [])
        {
            if (peer.Id == c.Id) continue;
            var exchange = peer.Accounts.Economy.Exchange;
            var prefix = "peer-" + Uri.EscapeDataString(peer.Id) + "-";
            foreach (var share in exchange.Local(peer, prefix))
                yield return share with { Issuer = peer.Id, Label = $"{peer.Name} / {share.Label}" };
        }
    }

    private void Collect(Equity equity, EquityHolding holding)
    {
        var amount = Math.Round(Math.Max(0, equity.Distributed - holding.DividendMark) * Lot, 2);
        Cash += amount;
        Dividends += amount;
        Portfolio[equity.Key] = holding with { DividendMark = equity.Distributed };
    }

    internal void Close(Country c, IEnumerable<Country>? peers, long hour)
    {
        if (hour / 24 <= Day) return;
        Day = hour / 24;
        Revision++;
        var index = c.StockMarket;
        index.UpdateIndex(c.BaselineStability, c.InflationRate, c.CorruptionIndex, c.TaxPolicy.CorporateTaxRate,
            c.CentralBank.BenchmarkInterestRate, c.CentralBank.ExchangeRateToUSD, c.TaxPolicy.ImportTariffRate,
            c.GlobalBusinesses?.Where(b => b.Status == GlobalBusinessDecisionStatus.Accepted).Select(b => b.Industry).ToArray());
        Change = (index.CurrentPoints / LastClose - 1) * 100;
        LastClose = index.CurrentPoints;
        Supported = false;
        if (Crash)
        {
            c.BusinessConfidence.Score = Math.Max(0, c.BusinessConfidence.Score - 10);
            c.HappinessRating = Math.Max(0, c.HappinessRating - 3);
        }

        void Mark(string ticker, double basis, double indexFactor, double profits)
        {
            Prices[ticker] = Math.Max(.01, Math.Round(basis * indexFactor * (.5 + .5 * profits), 2));
            // Annual earnings yield of 10% at baseline, 40% distributed over 360 game days.
            var dividend = Math.Round(basis * profits * .04 / 360, 8);
            Distributions[ticker] = Distributions.GetValueOrDefault(ticker) + dividend;
            if (ticker == "GRID") PublicIncome += Math.Round(dividend * (4 - SoldQuarters) * 250000, 2);
        }

        foreach (var sector in index.Sectors)
            foreach (var firm in sector.RepresentativeCompanies)
                Mark(firm.Ticker, firm.SharePriceRepu, sector.CurrentPoints / 2500, Earnings(c, firm.Ticker) * c.Accounts.Economy.Banking.Valuation(firm.Ticker));
        if (CapitalRaised > 0) Mark("FAB", 20, LastClose / 2500, Earnings(c, "FAB"));
        Mark("GRID", 32, LastClose / 2500, Earnings(c, "GRID"));
        Mark("ORBT", 40, c.CentralBank.ExchangeRateToUSD / 1.25, 1);
        if (Portfolio.Count == 0) return;
        foreach (var equity in Quotes(c, peers))
            if (Portfolio.TryGetValue(equity.Key, out var holding)) Collect(equity, holding);
    }
}
