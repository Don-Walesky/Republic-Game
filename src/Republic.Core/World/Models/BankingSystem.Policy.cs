namespace Republic.Core.World.Models;

using Republic.Core.Time;

public sealed partial class BankingSystem
{
    private static double Rescue(CommercialBank b) => Math.Ceiling(Math.Max(0, (.1 * b.Assets - b.Equity) / .9));
    private static double RoadRate(Country c) => c.Accounts.Economy.CreditOffice.Rate(c, false) + .02;

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var id = $"bank/{Revision}";
        yield return new($"{id}/insurance", Insured ? "End deposit insurance" :
            "Insure deposits / Pay 80% of unmet withdrawals up to R10m per bank each day from available treasury funds", 0);
        yield return new($"{id}/standards", Prudent ? "Restore normal credit standards" :
            "Tighten credit / 25% fewer new business loans and 50% fewer mortgages / Lower default risk", 0);
        var road = NationalAccounts.Catalogue.Single(w => w.Key == "Roads");
        foreach (var b in Banks)
        {
            var cost = Rescue(b);
            if (b.CapitalRatio < .08 && cost > 0 && c.Treasury.Balance >= cost)
                yield return new($"{id}/capital/{b.Ticker}/{cost}", $"Recapitalize {b.Ticker} to 10% / R{cost:N0} from treasury / Lose 2 approval", cost);
            if (!b.Insolvent && (b.Run || b.Liquidity < .08) && c.Treasury.Balance >= 25000000 && b.PublicAdvance < 100000000)
                yield return new($"{id}/liquidity/{b.Ticker}", $"Advance R25m to {b.Ticker} from treasury / Recover from cash above 15% of deposits after the run", 25000000);
            var amount = road.Model.Cost;
            if (b.RoadPrincipal == 0 && b.Capacity >= amount && road.Staffed(c) && c.Accounts.Economy.CreditOffice.Eligible(c, amount))
                yield return new($"{id}/road/{b.Ticker}/{RoadRate(c)}/{c.Projects.Count}",
                    $"Finance a national road through {b.Ticker} / R{amount:N0} at {RoadRate(c):P2} annual / Repay R{Math.Round(amount * (1 + RoadRate(c) / 12), 2):N2} in 30 active days", 0);
        }
    }

    internal string? Decide(Country c, string key, RepublicTime time)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        var parts = key.Split('/');
        if (parts[2] == "insurance") Insured = !Insured;
        else if (parts[2] == "standards") Prudent = !Prudent;
        else
        {
            var b = Banks.Single(bank => bank.Ticker == parts[3]);
            if (parts[2] == "road")
            {
                var amount = NationalAccounts.Catalogue.Single(w => w.Key == "Roads").Model.Cost;
                var rate = RoadRate(c);
                c.Treasury.Deposit(amount);
                if (NationalAccounts.OrderWorks(c, "Roads", 1, time) == null)
                {
                    c.Treasury.Withdraw(amount);
                    return null;
                }
                b.Cash -= amount;
                b.RoadPrincipal = amount;
                b.RoadDue = Math.Round(amount * (1 + rate / 12), 2);
                b.Maturity = SovereignCredit.Hour(c) + 720;
                c.Debt.InfrastructurePrincipal += amount;
                c.Accounts.Economy.CreditOffice.NextIssue = SovereignCredit.Hour(c) + 6;
            }
            else
            {
                b.Cash += option.Cost;
                SupportPaid += option.Cost;
                if (parts[2] == "liquidity") b.PublicAdvance += option.Cost;
                else c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
            }
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Bank supervision",
            $"Deposit rate {DepositRate(c):N2}% / Mortgage rate {MortgageRate(c):N2}% / Additional lending spread {Spread:N2} points",
            $"Insurance {(Insured ? "on" : "off")} / Credit standards {(Prudent ? "strict" : "normal")} / Monthly mortgage burden R{MonthlyHousingCost(c):N2} per household",
            $"Treasury support R{SupportPaid:N2} / Recovered R{Recovered:N2} / Outstanding advances R{Banks.Sum(b => b.PublicAdvance):N2}",
            "Banks review deposits and loans every 24 active hours. Runs, insolvency or capital below 6% stop new lending. Cash below 8% of deposits cannot fund new loans.",
            "Support solvent banks with liquidity. Recapitalize insolvent banks. Unmet withdrawals carry forward to the next review.");
        foreach (var b in Banks)
        {
            var status = b.Insolvent ? "Insolvent" : b.Run ? "Bank run" : b.CapitalRatio < .08 ? "Low capital" : b.Liquidity < .08 ? "Low cash" : "Operating";
            Group((b.Ticker == "STFC" ? "Sovereign Trust Financial" : "Republic Commercial Bank") + $" / {b.Ticker} / {status}",
                $"Cash R{b.Cash:N2} / Deposits R{b.Deposits:N2} / Equity R{b.Equity:N2} / Capital {b.CapitalRatio:P1} / Liquidity {b.Liquidity:P1}",
                $"Business loans R{b.Business:N2} / Mortgages R{b.Mortgages:N2} / Available lending R{b.Capacity:N2}",
                $"Last day / Savings R{b.Savings:N2} / Withdrawals R{b.Withdrawals:N2} / Insurance R{b.InsurancePaid:N2} / Waiting R{b.Pending:N2}",
                $"New mortgages R{b.NewMortgages:N2} / Loan losses R{b.Losses:N2} / Public advances R{b.PublicAdvance:N2}",
                b.RoadDue > 0 ? $"Road debt R{b.RoadDue:N2} payable in {Math.Max(0, b.Maturity - SovereignCredit.Hour(c))} active hours" : "No outstanding road loan");
        }
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
