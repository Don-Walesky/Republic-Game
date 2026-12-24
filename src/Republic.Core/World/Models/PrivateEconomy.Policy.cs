namespace Republic.Core.World.Models;

public sealed partial class PrivateEconomy
{
    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        var career = c.History.Career;
        if (career.Opposition) yield break;
        foreach (var bid in InvestmentOptions(c)) yield return bid;
        if (AppointmentTerm != career.Elections)
        {
            yield return new($"market/director/audit/{career.Elections}", "Appoint Amina Bello / Stronger audits and compliance / One commissioner per term", 0);
            yield return new($"market/director/register/{career.Elections}", "Appoint Daniel Obi / Register informal firms and improve compliance / One commissioner per term", 0);
        }
        if (Commissioner != "")
            yield return new(Enforcement ? "market/stop" : "market/fund",
                Enforcement ? "Stop enhanced enforcement / Save R12,000 per hour" :
                    "Fund enforcement / R12,000 per active hour / Higher compliance", 0);
        foreach (var s in Industries)
        {
            if (Commissioner != "" && career.PlayedSeconds >= NextAudit && s.Unpaid >= 1 && c.Treasury.Balance >= 25000)
                yield return new($"market/audit/{s.Name}/{NextAudit}",
                    $"Audit {s.Name} / Pay R25,000 / Recover R{Recovery(s):N2} / Six active hours until next audit / -0.5 approval", 25000);
            foreach (var step in new[] { -2, 2 })
            {
                var adjustment = s.TaxAdjustment + step;
                var rate = c.TaxPolicy.CorporateTaxRate + adjustment / 100d;
                if (Math.Abs(adjustment) > 10 || rate < 0 || rate > .6) continue;
                yield return new($"market/tax/{s.Name}/{adjustment}/{(int)Math.Round(c.TaxPolicy.CorporateTaxRate * 10000)}",
                    $"{s.Name} / Set corporate tax to {rate:P1} / National rate {adjustment:+0;-0;0} points", 0);
            }
        }
    }

    private double Recovery(IndustryAccount s) => Math.Round(s.Unpaid * (Auditor ? .65 : .45), 2);

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var fields = key.Split('/');
        switch (fields[1])
        {
            case "invite": case "withdraw": case "promote":
                if (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost)) return null;
                if (!Investments.TryGetValue(fields[2], out var site)) Investments[fields[2]] = site = new();
                site.Revision++;
                if (fields[1] == "promote") site.IncentiveUntil = SovereignCredit.Hour(c) + 48;
                else
                {
                    site.Invited = fields[1] == "invite";
                    site.Review = site.Invited ? "Bid submitted" : "Invitation withdrawn";
                }
                break;
            case "director":
                Commissioner = fields[2] == "audit" ? "Amina Bello" : "Daniel Obi";
                AppointmentTerm = c.History.Career.Elections;
                break;
            case "fund": Enforcement = true; break;
            case "stop": Enforcement = false; break;
            case "tax": Industries.Single(s => s.Name == fields[2]).TaxAdjustment = int.Parse(fields[3]); break;
            case "audit":
                if (!c.Treasury.TryWithdraw(option.Cost)) return null;
                var sector = Industries.Single(s => s.Name == fields[2]);
                var recovered = Recovery(sector);
                sector.Unpaid -= recovered;
                sector.Recovered += recovered;
                AuditReceipts += recovered;
                c.Treasury.Deposit(recovered);
                NextAudit = c.History.Career.PlayedSeconds + 21600;
                c.HappinessRating = Math.Max(0, c.HappinessRating - .5);
                break;
            default: return null;
        }
        return option.Text;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Revenue authority",
            $"Commissioner / {(Commissioner == "" ? "Vacant" : Commissioner)} / Enhanced enforcement R{HourlyBudget:N0} per hour",
            $"Unpaid registered company tax R{Industries.Sum(s => s.Unpaid):N2} / Recovered R{AuditReceipts:N2} before fees",
            $"Next audit in {Math.Ceiling(Math.Max(0, NextAudit - c.History.Career.PlayedSeconds) / 60d)} active minutes. One audit per six active hours.");
        Group("Commercial banks",
            $"MPR {c.CentralBank.BenchmarkInterestRate:0.##}% / Average lending rate {AverageLoanRate(c):0.##}% / Outstanding loans R{Industries.Sum(s => s.Loans):N0}",
            $"Last day / Lending R{Industries.Sum(s => s.NewLoans):N0} / Principal repaid R{Industries.Sum(s => s.PrincipalPaid):N0} / Interest R{Industries.Sum(s => s.Interest):N0} / Defaults R{Industries.Sum(s => s.Defaults):N0}");
        Group("Private investment",
            $"Investor appeal {Attraction(c):0.#} / Last market benchmark {LastInvestmentBenchmark:0.#} / Foreign capital R{Industries.Sum(s => s.ForeignCapital):N0}",
            $"Last day / Foreign inflow R{Industries.Sum(s => s.Inflow):N0} / Capital flight R{Industries.Sum(s => s.Flight):N0}",
            LastReview == "" ? "Firms and loans update every 24 active hours." : LastReview);
        Group("Foreign direct investment", InvestmentReport(c).ToArray());
        Group("Business register", Industries.Select(s =>
            $"{s.Name} / {s.Firms - s.Informal:N0} registered / {s.Informal:N0} informal / {s.Opened} new / {s.Bankrupt} bankrupt / Loans at {LendingRate(c, s):0.##}% / Tax {s.Rate(c):P1} / Compliance {Compliance(c, s):P1} / Unpaid R{s.Unpaid:N2}").ToArray());
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }).ToArray() };
    }
}
