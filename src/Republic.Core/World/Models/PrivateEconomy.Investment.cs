namespace Republic.Core.World.Models;

public sealed class InvestmentSite
{
    public bool Invited { get; set; }
    public long IncentiveUntil { get; set; }
    public int Jobs { get; set; }
    public double Output { get; set; }
    public double Taxes { get; set; }
    public double Remitted { get; set; }
    public double Pending { get; set; }
    public int WeakDays { get; set; }
    public long Revision { get; set; }
    public string Review { get; set; } = "Awaiting invitation";
}

public sealed partial class PrivateEconomy
{
    private sealed record Company(string Name, string Sector, int Jobs, double Capital, double Threshold);
    private static readonly Company[] Companies =
    [
        new("Verdant Mills", "Agriculture", 1200, 18000000, 48),
        new("Meridian Motors", "Manufacturing", 2400, 65000000, 55),
        new("Solara Circuits", "Technology", 1600, 90000000, 62)
    ];

    public Dictionary<string, InvestmentSite> Investments { get; init; } = new();
    internal int ForeignJobs => Investments.Values.Sum(s => s.Jobs);
    internal double ForeignOutput => Investments.Values.Sum(s => s.Output);

    private InvestmentSite Site(Company firm) => Investments.GetValueOrDefault(firm.Name) ?? new();
    private double CompanyRate(Country c, Company firm) => Industries.Single(i => i.Name == firm.Sector).Rate(c);
    private double Score(Country c, Company firm, long hour)
    {
        var e = c.Accounts.Economy;
        var labour = e.Labour.Measure(c);
        var skills = Math.Min(1, labour.SkilledSupply / Math.Max(1d, labour.SkilledDemand));
        var roads = e.Services(c).Single(s => s.Name == "Road access").Coverage;
        var power = e.Commodities.PowerCoverage;
        var credit = e.CreditOffice.Rating(c) switch { "AAA" => 10, "A" => 7, "BBB" => 4, "CCC" => -5, _ => -20 };
        var industry = firm.Sector switch
        {
            "Agriculture" => e.Commodities.FoodCoverage,
            "Manufacturing" => e.Commodities.IndustrialUtilization,
            _ => skills * power
        };
        return Math.Round(Math.Clamp(Attraction(c) * .35 + roads * 12 + skills * 10 + power * 16 +
            credit + industry * 10 - CompanyRate(c, firm) * 40 + (Site(firm).IncentiveUntil > hour ? 10 : 0), 0, 100), 1);
    }

    private IEnumerable<NationalAccounts.ManagementOption> InvestmentOptions(Country c)
    {
        foreach (var firm in Companies)
        {
            var site = Site(firm);
            var suffix = $"{firm.Name}/{site.Revision}";
            if (!site.Invited)
                yield return new($"market/invite/{suffix}", $"Invite {firm.Name} / Compete for up to {firm.Jobs:N0} jobs", 0);
            else if (site.Jobs == 0)
                yield return new($"market/withdraw/{suffix}", $"Withdraw invitation to {firm.Name} / No refund", 0);
            if (site.Invited && site.IncentiveUntil <= SovereignCredit.Hour(c) && c.Treasury.Balance >= 500000)
                yield return new($"market/promote/{suffix}", $"Offer {firm.Name} R500,000 / +10 appeal for 48 active hours / No guarantee or refund", 500000);
        }
    }

    private static double Profit(Country c, InvestmentSite site) =>
        site.Output * .18 * c.Accounts.Economy.Commodities.SupplyFactor / (360 * 24);

    internal double ForeignTax(Country c, bool settle = false)
    {
        var total = 0d;
        foreach (var firm in Companies)
        {
            if (!Investments.TryGetValue(firm.Name, out var site) || site.Jobs == 0) continue;
            var profit = Profit(c, site);
            var tax = Math.Round(profit * CompanyRate(c, firm), 2);
            total += tax;
            if (!settle) continue;
            site.Taxes += tax;
            site.Pending += Math.Round((profit - tax) * .6, 2);
        }
        return total;
    }

    private static int AvailableWorkers(Country c, Company firm)
    {
        var workforce = c.Accounts.Economy.Labour.Measure(c);
        return (int)Math.Clamp(Math.Floor(workforce.LabourForce * workforce.Unemployment / 100), 0, firm.Jobs);
    }

    internal void ReviewInvestments(Country c, IEnumerable<Country>? peers, long hour)
    {
        foreach (var firm in Companies)
        {
            if (!Investments.TryGetValue(firm.Name, out var site)) continue;
            var transfer = Math.Min(c.CentralBank.ForeignReserves, site.Pending);
            if (transfer > 0 && c.CentralBank.WithdrawForeignReserves(transfer))
            {
                site.Remitted += transfer;
                site.Pending -= transfer;
            }
            if (!site.Invited) continue;
            var score = Score(c, firm, hour);
            var rivals = (peers ?? []).Where(n => n.Id != c.Id && n.Profile.Population > 0)
                .Select(n => (Nation: n, Market: n.Accounts.Economy.Market))
                .Where(r => r.Market.Site(firm).Invited && (r.Market.Site(firm).Jobs > 0 || AvailableWorkers(r.Nation, firm) > 0))
                .Select(r => (r.Nation, Site: r.Market.Site(firm), Score: r.Market.Score(r.Nation, firm, SovereignCredit.Hour(r.Nation))))
                .OrderByDescending(r => r.Score).ThenBy(r => r.Nation.Id, StringComparer.Ordinal).ToArray();
            var rival = rivals.FirstOrDefault();
            var occupied = rivals.FirstOrDefault(r => r.Site.Jobs > 0);
            if (site.Jobs == 0)
            {
                if (occupied.Nation != null)
                {
                    site.Review = $"Operating in {occupied.Nation.Name}. Awaiting host review";
                    continue;
                }
                if (score < firm.Threshold || (rival.Nation != null && (rival.Score > score ||
                    (rival.Score == score && string.CompareOrdinal(rival.Nation.Id, c.Id) < 0))))
                {
                    site.Review = score < firm.Threshold ? "Below entry threshold" : $"Leading bid from {rival.Nation!.Name}";
                    continue;
                }
                site.Jobs = AvailableWorkers(c, firm);
                if (site.Jobs == 0) { site.Review = "No available workers"; continue; }
                var workforce = c.Accounts.Economy.Labour.Measure(c);
                site.Output = site.Jobs * (18000d + firm.Capital * .2 / firm.Jobs);
                c.Accounts.Book(c, firm.Name + " opened", 0, site.Output);
                c.Accounts.Unemployment = Math.Max(0, c.Accounts.Unemployment - site.Jobs * 100d / workforce.LabourForce);
                site.Review = "Factory opened";
                site.Revision++;
                continue;
            }
            var outbid = rival.Nation != null && rival.Score >= Math.Max(firm.Threshold, score + 5);
            site.WeakDays = score < firm.Threshold - 5 || outbid ? site.WeakDays + 1 : 0;
            site.Review = site.WeakDays == 0 ? "Operating" : outbid
                ? $"At risk next review. {rival.Nation!.Name} leads by {rival.Score - score:0.0} points"
                : "At risk next review. Below retention threshold";
            if (site.WeakDays < 2) continue;
            c.Accounts.Book(c, firm.Name + " closed", 0, -site.Output);
            c.Accounts.Unemployment = Math.Min(100, c.Accounts.Unemployment + site.Jobs * 100d / Math.Max(1, (double)c.Accounts.Economy.People.Workforce(c.Profile.Population)));
            site.Jobs = site.WeakDays = 0;
            site.Output = 0;
            site.Invited = false;
            site.Revision++;
            site.Review = outbid ? $"Closed. Preferred destination {rival.Nation!.Name}" : "Closed after sustained weakness";
        }
    }

    private IEnumerable<string> InvestmentReport(Country c)
    {
        var hour = SovereignCredit.Hour(c);
        var capital = Companies.Where(f => Site(f).Jobs > 0).Sum(f => f.Capital);
        yield return $"Foreign factories / Installed capital R{capital:N0} / {ForeignJobs:N0} jobs / Annual GDP R{ForeignOutput:N0} / Corporate tax R{ForeignTax(c):N2} per hour";
        yield return "Daily decisions consider taxes, stability, credit, roads, skills and power. A rival needs a five-point lead for two reviews. Winners open at their own review.";
        yield return "60% of after-tax profit is sent abroad daily from foreign reserves. Unpaid transfers carry forward.";
        foreach (var firm in Companies)
        {
            var s = Site(firm);
            yield return $"{firm.Name} / {firm.Sector} / R{firm.Capital:N0} private plant / Appeal {Score(c, firm, hour):0.0} of 100 / Needs {firm.Threshold} / Tax {CompanyRate(c, firm):P1}";
            yield return $"{s.Review} / {s.Jobs:N0} jobs / Incentive {Math.Max(0, s.IncentiveUntil - hour)} hours / Tax paid R{s.Taxes:N2} / Sent abroad R{s.Remitted:N2} / Pending R{s.Pending:N2}";
        }
    }
}
