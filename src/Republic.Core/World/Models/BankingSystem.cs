namespace Republic.Core.World.Models;

public sealed class CommercialBank
{
    public string Ticker { get; init; } = "";
    public double Share { get; init; }
    public double Cash { get; set; }
    public double Deposits { get; set; }
    public double Business { get; set; }
    public double Mortgages { get; set; }
    public double PublicAdvance { get; set; }
    public double RoadPrincipal { get; set; }
    public double RoadDue { get; set; }
    public long Maturity { get; set; }
    public double Pending { get; set; }
    public double Losses { get; set; }
    public double Savings { get; set; }
    public double Withdrawals { get; set; }
    public double NewMortgages { get; set; }
    public double InsurancePaid { get; set; }
    public bool Run { get; set; }
    public double Assets => Cash + Business + Mortgages + RoadPrincipal;
    public double Equity => Assets - Deposits - PublicAdvance;
    public double CapitalRatio => Equity / Math.Max(1, Assets);
    public double Liquidity => Cash / Math.Max(1, Deposits);
    public bool Insolvent => Equity <= 0;
    public double Capacity => Run || Pending > 0 || CapitalRatio < .06 ? 0 : Math.Max(0, Cash - Deposits * .08);
}

public sealed partial class BankingSystem
{
    public List<CommercialBank> Banks { get; init; } =
    [
        new() { Ticker = "STFC", Share = .55, Cash = 90000000, Business = 330000000, Mortgages = 90000000, Deposits = 450000000 },
        new() { Ticker = "RCBK", Share = .45, Cash = 55000000, Business = 270000000, Mortgages = 60000000, Deposits = 345000000 }
    ];
    public bool Insured { get; set; }
    public bool Prudent { get; set; }
    public long Revision { get; set; }
    public long Day { get; set; }
    public double SupportPaid { get; set; }
    public double Recovered { get; set; }
    public double DepositRate(Country c) => Math.Max(.25, c.CentralBank.BenchmarkInterestRate - 2);
    public double MortgageRate(Country c) => c.CentralBank.BenchmarkInterestRate + 2.5 + Spread;
    public double Spread => Banks.Sum(b => b.Share * (b.Insolvent ? 10 : b.Run ? 6 : b.Liquidity < .08 ? 3 : 0)) + (Prudent ? .5 : 0);
    public double MonthlyHousingCost(Country c) => Banks.Sum(b => b.Mortgages) *
        (MortgageRate(c) / 1200 + 1d / 240) / Math.Max(1, c.Profile.Population / 4d);
    internal double Valuation(string ticker)
    {
        var b = Banks.FirstOrDefault(b => b.Ticker == ticker);
        return b == null ? 1 : b.Insolvent ? 0 : Math.Clamp(b.CapitalRatio / .12, .1, 1.3) * (b.Run ? .5 : 1);
    }

    internal bool CollectRoadDebt(Country c, long hour)
    {
        var late = false;
        foreach (var b in Banks.Where(b => b.RoadDue > 0 && hour >= b.Maturity))
        {
            if (!c.Treasury.TryWithdraw(b.RoadDue)) { late = true; continue; }
            b.Cash += b.RoadDue;
            c.Debt.InfrastructurePrincipal = Math.Max(0, c.Debt.InfrastructurePrincipal - b.RoadPrincipal);
            c.Accounts.Book(c, b.Ticker + " road loan repaid", -b.RoadDue, 0);
            b.RoadDue = b.RoadPrincipal = 0;
            Revision++;
        }
        return late;
    }

    // Reconcile the existing sector loan book when loading a pre-banking save.
    internal void OpenDay(Country c, long hour)
    {
        Day = hour / 24;
        Revision++;
        var e = c.Accounts.Economy;
        var difference = e.Market.Industries.Sum(s => s.Loans) - Banks.Sum(b => b.Business);
        var h = e.Labour.Measure(c);
        foreach (var b in Banks)
        {
            if (Math.Abs(difference) > .01)
            {
                var actual = e.Market.Industries.Sum(s => s.Loans) * b.Share;
                b.Deposits = Math.Max(0, b.Deposits + actual - b.Business);
                b.Business = actual;
            }
            b.Losses = b.InsurancePaid = b.NewMortgages = 0;
            var stress = Math.Max(0, h.Unemployment - 25) / 100 + Math.Max(0, 1 - h.PurchasingPower) +
                Math.Max(0, MortgageRate(c) - 10) / 20;
            var principal = b.Mortgages / 7200;
            b.Cash += principal + b.Mortgages * MortgageRate(c) / 36000;
            b.Losses = Math.Min(b.Mortgages - principal, b.Mortgages * (.0001 + .002 * stress) * (Prudent ? .65 : 1));
            b.Mortgages -= principal + b.Losses;
            b.Deposits += b.Deposits * DepositRate(c) / 36000;
            var panic = e.CreditOffice.Defaulted || e.Exchange.Crash || c.BusinessConfidence.Score < 35 ||
                b.CapitalRatio < .05 || b.Liquidity < .035;
            // A restored bank still owes queued withdrawals, but the queue alone
            // must not start another wave of panic withdrawals.
            b.Run = panic;
            var savings = Math.Clamp((h.PurchasingPower - 1) * .005 + DepositRate(c) / 10000, -.002, .002);
            b.Savings = b.Run ? 0 : Math.Max(0, savings) * b.Deposits;
            b.Deposits += b.Savings;
            b.Cash += b.Savings;
            var requested = Math.Min(b.Deposits, b.Pending + (b.Run ? (Insured ? .10 : .30) : Math.Max(0, -savings)) * Math.Max(0, b.Deposits - b.Pending));
            b.Withdrawals = Math.Min(requested, b.Cash);
            b.Cash -= b.Withdrawals;
            b.Pending = requested - b.Withdrawals;
            if (Insured && b.Pending > 0)
            {
                b.InsurancePaid = Math.Min(c.Treasury.Balance, Math.Min(10000000, b.Pending * .8));
                if (b.InsurancePaid > 0 && c.Treasury.TryWithdraw(b.InsurancePaid))
                {
                    b.PublicAdvance += b.InsurancePaid;
                    b.Pending -= b.InsurancePaid;
                    SupportPaid += b.InsurancePaid;
                    c.Accounts.Book(c, b.Ticker + " insured withdrawals", -b.InsurancePaid, 0);
                }
            }
            b.Deposits = Math.Max(0, b.Deposits - b.Withdrawals - b.InsurancePaid);
            b.Run |= b.Pending > .01;
        }
    }

    internal double Lend(double requested)
    {
        var available = Banks.Sum(b => b.Capacity);
        if (available <= 0) return 0;
        var amount = Math.Min(available, requested * (Prudent ? .75 : 1));
        foreach (var b in Banks)
        {
            var part = amount * b.Capacity / available;
            b.Business += part;
            b.Cash -= part;
        }
        return amount;
    }

    internal void CloseDay(Country c)
    {
        var industries = c.Accounts.Economy.Market.Industries;
        var outstanding = Banks.Sum(b => b.Business);
        var h = c.Accounts.Economy.Labour.Measure(c);
        foreach (var b in Banks)
        {
            var weight = b.Business / Math.Max(1, outstanding);
            var losses = industries.Sum(s => s.Defaults) * weight;
            var repaid = industries.Sum(s => s.PrincipalPaid) * weight;
            b.Business = Math.Max(0, b.Business - losses - repaid);
            b.Losses += losses;
            b.Cash += repaid + industries.Sum(s => s.Interest) * weight;
            if (!b.Run && b.PublicAdvance > 0 && !b.Insolvent)
            {
                var refund = Math.Min(b.PublicAdvance, Math.Max(0, b.Cash - .15 * b.Deposits));
                if (refund > 0)
                {
                    b.Cash -= refund;
                    b.PublicAdvance -= refund;
                    c.Treasury.Deposit(refund);
                    Recovered += refund;
                    c.Accounts.Book(c, b.Ticker + " public advance recovered", refund, 0);
                }
            }
            var demand = h.LabourForce * .1 * b.Share * Math.Clamp((18 - MortgageRate(c)) / 12, 0, 1) *
                Math.Clamp(h.PurchasingPower, 0, 1) * (Prudent ? .5 : 1);
            b.NewMortgages = Math.Min(b.Capacity, Math.Round(demand, 2));
            b.Cash -= b.NewMortgages;
            b.Mortgages += b.NewMortgages;
            if (b.Pending > 0 || b.Insolvent)
            {
                c.HappinessRating = Math.Max(0, c.HappinessRating - (b.Insolvent ? 3 : 1));
                c.BusinessConfidence.Score = Math.Max(0, c.BusinessConfidence.Score - 2);
            }
        }
    }
}
