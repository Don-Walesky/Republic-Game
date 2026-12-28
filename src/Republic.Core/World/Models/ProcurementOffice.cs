namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;

public sealed class ProcurementOffice
{
    private sealed record Firm(string Name, int Skill, int Reputation, double Capacity, double Rate);
    private static readonly Firm[] Firms =
    [
        new("Meridian Civil", 80, 76, 4000000, 1),
        new("Unity Construction", 62, 56, 2000000, .90),
        new("Atlas Engineering", 90, 87, 7000000, 1.07),
        new("Horizon International", 96, 92, 15000000, 1.14)
    ];

    public int Revision { get; set; }
    public string Selection { get; set; } = "";
    public List<string> Blacklist { get; init; } = [];
    public string Bulletin { get; set; } = "Select a project to compare tender prices with direct awards.";

    private static double Load(Country c, Firm f) =>
        c.Projects.Where(p => p.IsActive && p.Contractor == f.Name).Sum(p => p.ContractPrice ?? p.Cost);
    internal string Automatic(Country c, double cost, int index) =>
        Enumerable.Range(0, Firms.Length).Select(i => Firms[(index % 3 + i) % Firms.Length])
            .FirstOrDefault(f => !Blacklist.Contains(f.Name) && Load(c, f) + cost <= f.Capacity)?.Name ?? "Public Works crews";

    private static int Rating(Country c, Firm f) => Math.Clamp(f.Reputation +
        c.Projects.Where(p => p.Contractor == f.Name).Sum(p => (p.Completed ? 2 : 0) -
            (p.Abandoned ? 10 : 0) - (p.FraudFound ? 20 : 0)), 0, 100);
    private static double Price(NationalAccounts.Works w, Firm f, bool direct) =>
        Math.Round(w.Model.Cost * f.Rate * (direct ? 1.08 : 1), 2);
    private static TimeSpan Duration(NationalAccounts.Works w, Firm f) =>
        TimeSpan.FromHours(Math.Max(2, Math.Ceiling(w.Duration.TotalHours * 80 / f.Skill)));
    private IEnumerable<Firm> Bidders(Country c, NationalAccounts.Works w, bool direct) =>
        Firms.Where(f => !Blacklist.Contains(f.Name) && Load(c, f) + Price(w, f, direct) <= f.Capacity)
            .OrderByDescending(f => f.Skill + Rating(c, f) - 100 * f.Rate);
    private static IEnumerable<NationalAccounts.Works> Eligible(Country c) =>
        NationalAccounts.Catalogue.Where(w => w.Repeatable && w.Staffed(c) && w.Missing(c) == "");
    private static void Publish(Country c, string headline, string detail) =>
        c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds)),
            "Procurement", headline, detail);

    internal void Advance(Country c, DevelopmentProject p, long now)
    {
        if (p.ContractPrice is not double price || p.StartedPlayingSecond is not long start) return;
        if (p.DisputedAt != null) return;
        var duration = (long)(p.FinishBoundary - p.StartedBoundary).TotalSeconds;
        if (now - start < duration / 2) return;
        if (p.Claim > 0 && !p.Reviewed)
        {
            p.DisputedAt = start + duration / 2;
            Bulletin = $"Reporters question {p.Contractor}'s R{p.Claim:N2} variation on {p.Name}. Legislators demand an audit. Work suspended.";
            Publish(c, "Invoice dispute", Bulletin);
            Revision++;
            return;
        }
        p.Released = now - start >= duration ? price : Math.Round(price * .7, 2);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var prefix = $"procure/{Revision}/";
        foreach (var p in c.Projects.Where(p => p.ContractPrice.HasValue))
        {
            var label = $"{p.Name} / {p.Contractor} / {p.Id[..6]}";
            if (p.DisputedAt != null && p.IsActive && p.Claim <= Math.Min(c.Treasury.Balance, c.Accounts.Economy.Plan.Available))
                yield return new(prefix + "accept/" + p.Id, $"Approve R{p.Claim:N2} variation / {label}", p.Claim);
            if (!p.Audited && (p.DisputedAt != null || p.Reviewed || p.Completed || p.Abandoned))
                yield return new(prefix + "audit/" + p.Id, $"Order independent audit / {label} / R{NationalAccounts.Fee(p.Cost):N0}", NationalAccounts.Fee(p.Cost));
            if (p.FraudFound && !Blacklist.Contains(p.Contractor!))
                yield return new(prefix + "bar/" + p.Id, $"Blacklist {p.Contractor} from future public awards", 0);
            if (p.FraudFound && !p.Prosecuted && c.InvestigativeBureau.IsCommissioned)
                yield return new(prefix + "case/" + p.Id, $"Refer {label} for prosecution / R25,000", 25000);
        }
        if (Selection == "")
        {
            foreach (var w in Eligible(c))
                yield return new(prefix + "select/" + w.Key, $"Compare bids / {w.Model.Name} / Estimate R{w.Model.Cost:N0}", 0);
            yield break;
        }
        yield return new(prefix + "cancel", "Close bidding without an award", 0);
        var works = Eligible(c).FirstOrDefault(w => w.Key == Selection);
        if (works == null) yield break;
        foreach (var direct in new[] { false, true })
        {
            var bidders = Bidders(c, works, direct).ToArray();
            if (!direct && bidders.Length < 2) continue;
            foreach (var f in bidders)
            {
                var price = Price(works, f, direct);
                if (price > Math.Min(c.Treasury.Balance, c.Accounts.Economy.Plan.Available)) continue;
                yield return new(prefix + (direct ? "direct/" : "award/") + Array.IndexOf(Firms, f),
                    $"{(direct ? "Direct award" : "Tender")} / {f.Name} / R{price:N2} escrow / {Duration(works, f).TotalHours} hours", price);
            }
        }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var parts = key.Split('/');
        var op = parts[2];
        var message = option.Text;
        if (op == "select") Selection = parts[3];
        else if (op == "cancel") Selection = "";
        else if (op is "direct" or "award")
        {
            var works = Eligible(c).Single(w => w.Key == Selection);
            var f = Firms[int.Parse(parts[3])];
            if (!c.Accounts.Economy.Plan.Fund(c, option.Cost)) return null;
            var now = c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds));
            var project = works.Model.NewContract(c, now, Duration(works, f));
            NationalAccounts.AllocateSite(c, project);
            project.Contractor = f.Name;
            project.EscrowYear = c.Accounts.Economy.Plan.Start;
            project.CurrentCommitment = option.Cost;
            project.ContractPrice = option.Cost;
            project.Released = Math.Round(option.Cost * .3, 2);
            project.DirectAward = op == "direct";
            project.FraudRisk = project.DirectAward && (Rating(c, f) < 70 || c.CorruptionIndex >= 50);
            if (project.DirectAward || f.Skill < 70 || c.CorruptionIndex >= 50)
                project.Claim = Math.Round(option.Cost * (project.FraudRisk ? .2 : .08), 2);
            c.Projects.Add(project);
            Selection = "";
            message += $" / Mobilization R{project.Released:N2}";
            Publish(c, works.Model.Name + " awarded", message);
        }
        else
        {
            var p = c.Projects.Single(x => x.Id == parts[3]);
            if (op == "accept")
            {
                if (!c.Accounts.Economy.Plan.Fund(c, option.Cost)) return null;
                var year = c.Accounts.Economy.Plan.Start;
                p.CurrentCommitment = (p.EscrowYear == year ? p.CurrentCommitment : 0) + option.Cost;
                p.EscrowYear = year;
                p.ContractPrice += option.Cost;
                if (p.FraudRisk) c.AdjustCorruption(5, "Inflated contractor invoice paid");
            }
            else if (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost)) return null;
            if (op == "audit")
            {
                p.Audited = true;
                p.FraudFound = p.FraudRisk;
                message = p.FraudFound ? $"Auditors found bribery and inflated invoices at {p.Contractor}. Legislators demand prosecution." :
                    $"Audit cleared {p.Contractor}. Any outstanding variation is resolved within the existing contract.";
                if (p.FraudFound) c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
            }
            if (op == "bar") Blacklist.Add(p.Contractor!);
            if (op == "case")
            {
                p.Prosecuted = true;
                c.Accounts.Economy.Safety.PendingCases++;
                c.AdjustCorruption(-2, "Procurement prosecution");
                message = $"Investigative Bureau referred {p.Contractor} to prosecutors for bribery.";
            }
            if (p.DisputedAt is long paused && p.IsActive && op is ("audit" or "accept"))
            {
                p.StartedPlayingSecond += c.History.Career.PlayedSeconds - paused;
                p.DisputedAt = null;
                p.Reviewed = true;
                Advance(c, p, c.History.Career.PlayedSeconds);
            }
            Publish(c, "Contract oversight", message);
            Bulletin = message;
        }
        Revision++;
        return message;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Contract payments", Bulletin,
            "The treasury reserves the full award. Contractors receive 30% at mobilization, 40% halfway and 30% on completion.",
            "Direct awards cost 8% more and trigger a variation review. Low reputation or high corruption raises bribery risk.",
            "Audit disputed claims to resume at the agreed price. Prosecution requires a commissioned Investigative Bureau.");
        Group("Contractors", Firms.Select(f =>
            $"{f.Name} / Skill {f.Skill} / Reputation {Rating(c, f)} / Available capacity R{Math.Max(0, f.Capacity - Load(c, f)):N0} {(Blacklist.Contains(f.Name) ? "Blacklisted" : "")}").ToArray());
        var works = Eligible(c).FirstOrDefault(w => w.Key == Selection);
        if (works != null)
        {
            var bidders = Bidders(c, works, false).ToArray();
            var adviser = c.GetMinister(CabinetPortfolio.Infrastructure) is { IsAppointed: true } minister ? minister.Name : "Public Works staff";
            Group(works.Model.Name, $"{adviser} recommends {bidders.FirstOrDefault()?.Name ?? "no eligible firm"} based on capacity, skill, reputation and price.",
                "Competitive tender requires two bids. Only affordable awards can be authorized.");
        }
        Group("Contract register", c.Projects.Where(p => p.ContractPrice.HasValue).Select(p =>
            $"{p.Name} / {p.Contractor} / {p.Id[..6]} / R{p.Released:N2} released of R{p.ContractPrice:N2} / " +
            (p.Abandoned ? "Abandoned" : p.Completed ? "Delivered" : p.DisputedAt != null ? $"Paused for R{p.Claim:N2} claim" :
            $"{NationalAccounts.Remaining(c,p) / 3600d:N2} hours left")).ToArray());
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
