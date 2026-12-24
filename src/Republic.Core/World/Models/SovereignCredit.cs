namespace Republic.Core.World.Models;

public sealed class SovereignCredit
{
    public bool Austerity { get; set; }
    public long NextIssue { get; set; }
    public int MissedHours { get; set; }
    public bool Defaulted { get; set; }
    public long RestrictedUntil { get; set; }
    public string? Partner { get; set; }
    public string? Proposal { get; set; }
    public long Revision { get; set; }
    public long Maturity { get; set; }
    public double Due { get; set; }
    public double Escrow { get; set; }

    internal static long Hour(Country c) => c.History.Career.PlayedSeconds / 3600;
    private static double Ratio(Country c) => c.Debt.TotalDebt / Math.Max(1, c.GDP);
    private int Risk(Country c) => Defaulted ? 4 :
        MissedHours > 0 || Hour(c) < RestrictedUntil || Ratio(c) >= .7 ? 3 :
        Ratio(c) >= .4 ? 2 : Ratio(c) >= .2 ? 1 : 0;
    internal string Rating(Country c) => new[] { "AAA", "A", "BBB", "CCC", "D" }[Risk(c)];
    internal bool Eligible(Country c, double amount) => Risk(c) < 3 &&
        c.Debt.TotalDebt + amount <= c.GDP * .7 && Hour(c) >= NextIssue;
    internal double Rate(Country c, bool external) =>
        Math.Round((c.CentralBank.BenchmarkInterestRate + (external ? 1.5 : .75) + Risk(c) * 2) / 100, 5);
    internal void BlendRate(Country c, bool external, double amount)
    {
        var d = c.Debt;
        var balance = external ? d.ExternalDebt : d.DomesticDebt;
        var old = external ? d.ExternalInterestRate : d.DomesticInterestRate;
        var rate = (old * balance + amount * Rate(c, external)) / (balance + amount);
        if (external) d.ExternalInterestRate = rate;
        else d.DomesticInterestRate = rate;
    }

    internal double BudgetFactor => Austerity ? .9 : 1;

    internal void Settle(Country c, long hour, double unpaidInterest)
    {
        if (Due > 0 && hour >= Maturity && c.Treasury.TryWithdraw(Due))
        {
            Escrow = Due;
            Due = c.Debt.BilateralPrincipal = 0;
        }
        var roadOverdue = c.Accounts.Economy.Banking.CollectRoadDebt(c, hour);
        MissedHours = roadOverdue || unpaidInterest > 0 || (Due > 0 && hour >= Maturity) ? MissedHours + 1 : 0;
        if (!Defaulted && MissedHours >= 6)
        {
            Defaulted = true;
            c.HappinessRating = Math.Max(0, c.HappinessRating - 8);
        }
        if (Defaulted && MissedHours == 0)
        {
            Defaulted = false;
            RestrictedUntil = hour + 24;
        }
        if (hour % 24 != 0) return;
        if (Austerity) c.HappinessRating = Math.Max(0, c.HappinessRating - 1);
        var risk = Risk(c);
        if (risk < 2) return;
        c.BusinessConfidence.Score = Math.Max(0, c.BusinessConfidence.Score - (risk - 1));
        if (c.CentralBank.CurrencyRegime != "PeggedToUSD")
            c.CentralBank.ExchangeRateToUSD = Math.Min(2.5, c.CentralBank.ExchangeRateToUSD * (1 + .005 * (risk - 1)));
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        yield return new($"debt/cuts/{!Austerity}", Austerity ? "Restore ministry budgets" :
            "Adopt austerity / Reduce ministry spending 10% / Lose one approval point per active day", 0);
        foreach (var external in new[] { false, true })
        {
            var name = external ? "development bank" : "government bond";
            var balance = external ? c.Debt.ExternalDebt : c.Debt.DomesticDebt;
            var old = external ? c.Debt.ExternalInterestRate : c.Debt.DomesticInterestRate;
            var rate = Rate(c, external);
            var amount = Math.Min(10000000, balance);
            if (amount > 0 && c.Treasury.Balance >= amount)
                yield return new($"debt/pay/{external}/{amount}", $"Repay R{amount:N0} of {(external ? "external" : "domestic")} principal", amount);
            if (Eligible(c, 50000000))
                yield return new($"debt/issue/{external}/{rate}/{NextIssue}",
                    (external ? "Borrow from international development bank" : "Issue government bonds") +
                    $" / R50,000,000 at {rate:P2} annually / Hourly interest until repaid / Six-hour borrowing cooldown", 0);
            var fee = Math.Round(balance * .0025, 2);
            if (balance > 0 && rate < old && Risk(c) < 3 && c.Treasury.Balance >= fee)
                yield return new($"debt/refinance/{external}/{rate}/{balance}/{old}",
                    $"Refinance {name} portfolio from {old:P2} to {rate:P2} / Fee R{fee:N2} / Annual savings R{balance * (old - rate):N2}", fee);
        }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        var parts = key.Split('/');
        var external = parts[2] == "True";
        var d = c.Debt;
        var rate = Rate(c, external);
        switch (parts[1])
        {
            case "cuts": Austerity = !Austerity; break;
            case "pay":
                if (external) d.ExternalDebt -= option.Cost;
                else d.DomesticDebt -= option.Cost;
                break;
            case "issue":
                const double amount = 50000000;
                BlendRate(c, external, amount);
                if (external) d.ExternalDebt += amount;
                else d.DomesticDebt += amount;
                c.Treasury.Deposit(amount);
                NextIssue = Hour(c) + 6;
                break;
            case "refinance":
                if (external) d.ExternalInterestRate = rate;
                else d.DomesticInterestRate = rate;
                break;
        }
        return option.Text;
    }

    internal object Report(Country c, IEnumerable<Country>? peers)
    {
        var d = c.Debt;
        var lines = new List<string>
        {
            $"Rating {Rating(c)} / Debt R{d.TotalDebt:N2} / Debt to GDP {Ratio(c):P2} / Quarterly interest R{d.QuarterlyDebtService:N2}",
            $"Road finance R{d.InfrastructurePrincipal:N0} / Domestic R{d.DomesticDebt:N0} at {d.DomesticInterestRate:P2} / External R{d.ExternalDebt:N0} at {d.ExternalInterestRate:P2}",
            $"Austerity {(Austerity ? "active" : "off")} / Missed payments {MissedHours} active hours / Borrowing cooldown {Math.Max(0, Math.Max(NextIssue, RestrictedUntil) - Hour(c))} hours",
            "Default follows six consecutive unpaid hours. Clear overdue payments to start a 24-hour recovery. CCC and D suspend borrowing. Debt ceiling 70% of GDP.",
            "BBB or worse reduces daily business confidence and weakens unpegged currencies. Lower policy rates can unlock cheaper refinancing."
        };
        if (Partner != null) lines.Add($"Partner {Partner} / {Proposal ?? "Loan"} / Principal R{d.BilateralPrincipal:N0} / Due R{Due:N2} in {Math.Max(0, Maturity - Hour(c))} active hours / Held for collection R{Escrow:N2}");
        foreach (var borrower in peers ?? [])
        {
            var loan = borrower.Accounts.Economy.CreditOffice;
            if (loan.Partner != c.Id || loan.Proposal != null) continue;
            lines.Add($"Lent to {borrower.Name} / Rating {loan.Rating(borrower)} / R{loan.Due:N2} due in {Math.Max(0, loan.Maturity - Hour(borrower))} borrower hours / Collectible R{loan.Escrow:N2}");
        }
        return new { rating = Rating(c), groups = new[] { new { title = "Sovereign credit", lines } },
            options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
