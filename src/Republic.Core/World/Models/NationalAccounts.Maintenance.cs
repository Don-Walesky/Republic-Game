namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed partial class NationalAccounts
{
    private const long ServiceInterval = 12 * 3600;
    private static bool PublicAsset(DevelopmentProject p) => Catalogue.Any(w => w.Model.ProjectType == p.ProjectType);
    internal static double Fee(double cost) => Math.Max(1, Math.Round(cost * .01));
    internal static long Delay(Country c, TimeSpan duration, bool connected = false) =>
        connected || c.CorruptionIndex >= 50 ? (long)Math.Ceiling(duration.TotalSeconds / 4) : 0;

    internal static string CheckContract(Country c, DevelopmentProject p, bool connected = false)
    {
        if (p.ContractorDelay != 0) return "";
        var delay = Delay(c, p.FinishBoundary - p.StartedBoundary, connected);
        if (delay == 0) return "";
        p.ContractorDelay = delay;
        p.FinishBoundary = p.FinishBoundary.Add(TimeSpan.FromSeconds(delay));
        return $" Inflated contractor invoices delayed delivery by {delay / 3600d:0.##} hours. Review the contract in Public works.";
    }

    internal static bool NeedsCheckpoint(Country c, long delta) => c.Projects.Any(p =>
        p.IsActive && Remaining(c, p) <= delta ||
        p.IsActive && p.ContractPrice.HasValue && p.DisputedAt == null && p.StartedPlayingSecond is long start &&
        start + (p.FinishBoundary - p.StartedBoundary).TotalSeconds / 2 > c.History.Career.PlayedSeconds &&
        start + (p.FinishBoundary - p.StartedBoundary).TotalSeconds / 2 <= c.History.Career.PlayedSeconds + delta ||
        p.Completed && (p.ServiceDue <= c.History.Career.PlayedSeconds + delta || p.ServiceDue == null && PublicAsset(p)));

    private static void ServiceAssets(Country c, long now)
    {
        // Service in deadline order so a larger checkpoint cannot change which asset gets funded.
        while (c.Projects.Where(p => p.Completed && p.ServiceDue <= now).MinBy(p => p.ServiceDue) is { } p)
        {
            p.ServiceDue += ServiceInterval;
            if (p.Condition == 0) continue;
            var fee = Fee(p.Cost);
            if (p.MaintenancePlan && c.Treasury.TryWithdraw(fee))
                c.Accounts.Book(c, p.Name + " maintenance", -fee, 0);
            else if (p.Condition > 0)
                ChangeCondition(c, p, Math.Max(0, p.Condition - 10));
        }
    }

    internal static int DisasterDamage(Country c, int damage)
    {
        if (damage <= 0) return 0;
        var assets = c.Projects.Where(p => p.Completed && p.Condition > 0 && PublicAsset(p)).ToArray();
        foreach (var asset in assets)
            ChangeCondition(c, asset, Math.Max(0, asset.Condition - damage));
        return assets.Length;
    }

    private static void ChangeCondition(Country c, DevelopmentProject p, int condition)
    {
        var w = Catalogue.Single(w => w.Model.ProjectType == p.ProjectType);
        var potential = Math.Round(w.Return * p.Cost);
        var change = Math.Round(potential * condition / 100) - Math.Round(potential * p.Condition / 100);
        p.Condition = condition;
        ReviewService(c, p);
        if (condition == 0) p.MaintenancePlan = false;
        c.Accounts.ProjectOutput += change;
        c.Accounts.Book(c, $"{p.Name} condition {condition}%", 0, change);
    }

    internal static IEnumerable<string> AssetReports(Country c)
    {
        foreach (var p in c.Projects.Where(PublicAsset))
        {
            if (p.Abandoned) yield return $"{p.Name} / Abandoned / R{(p.ContractPrice.HasValue ? p.Released : p.Cost):N0} spent";
            else if (p.IsActive && p.ContractorDelay > 0)
                yield return $"{p.Name} / Inflated invoices / {p.ContractorDelay / 3600d:0.##} hours added";
            else if (p.Completed)
            {
                var left = (p.ServiceDue ?? c.History.Career.PlayedSeconds + ServiceInterval) - c.History.Career.PlayedSeconds;
                yield return $"{p.Name} / Condition {p.Condition}% / Maintenance {(p.MaintenancePlan ? "on" : "off")} / R{Fee(p.Cost):N0} due in {left / 3600d:0.##} hours";
            }
        }
    }

    internal sealed record ManagementOption(string Key, string Text, double Cost);
    internal static IEnumerable<ManagementOption> Management(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var uncovered = Uncovered(c);
        if (uncovered.Length >= 2 && c.GetMinister(Cabinet.Models.CabinetPortfolio.Infrastructure) is { IsAppointed: true } minister)
        {
            var ids = string.Join(",", uncovered.Select(a => a.Id));
            yield return new($"plan/{ids}", $"Approve {minister.Name}'s maintenance plan / Cover all {uncovered.Length} remaining operating assets for an additional R{uncovered.Sum(a => Fee(a.Cost)):N0} every 12 active hours", 0);
        }
        foreach (var p in c.Projects.Where(PublicAsset))
        {
            if (p.Abandoned && !p.SiteCleared)
                yield return new($"clear/{p.Id}", $"Clear abandoned site / {p.Name} / {Location(p)} / R{2 * Fee(p.Cost):N0} / Close committee inquiry", 2 * Fee(p.Cost));
            if (p.IsActive)
            {
                if (p.ContractPrice is double price)
                    yield return new($"abandon/{p.Id}", $"Abandon {p.Name} / Return R{price - p.Released:N2} from escrow / Lose 2 approval", 0);
                else yield return new($"abandon/{p.Id}", $"Abandon {p.Name} ({Location(p)}) / No refund of R{p.Cost:N0} / Lose 2 approval", 0);
                if (!p.SiteConfirmed)
                    foreach (var i in Regions(c).Where(i => i != p.District))
                        yield return new($"site/{p.Id}/{i}", $"Move {p.Name} from {Location(p)} to {NationalHistory.Stories[i].Name} / Final site decision", 0);
                if (p.ContractorDelay > 0 && Remaining(c, p) > p.ContractorDelay)
                    yield return new($"replace/{p.Id}", $"Replace contractor on {p.Name} ({Location(p)}) / R{Fee(p.Cost):N0} / Restore original timetable", Fee(p.Cost));
            }
            else if (p.Completed)
            {
                if (p.MaintenancePlan)
                    yield return new($"stop/{p.Id}", $"Stop automatic maintenance for {p.Name} ({Location(p)})", 0);
                else if (p.Condition > 0)
                    yield return new($"maintain/{p.Id}", $"Maintain {p.Name} ({Location(p)}) / R{Fee(p.Cost):N0} every 12 active hours", 0);
                if (p.Condition < 100)
                {
                    var cost = Fee(p.Cost) * (100 - p.Condition) / 5;
                    yield return new($"repair/{p.Id}/{p.Condition}", $"Restore {p.Name} ({Location(p)}) to 100% / R{cost:N0}", cost);
                }
            }
        }
    }

    private static DevelopmentProject[] Uncovered(Country c) =>
        c.Projects.Where(p => PublicAsset(p) && p.Completed && p.Condition > 0 && !p.MaintenancePlan).ToArray();

    internal static string? Manage(Country c, string key)
    {
        if (key.StartsWith("procure/", StringComparison.Ordinal)) return c.Accounts.Economy.Procurement.Decide(c, key);
        if (key.StartsWith("budget/", StringComparison.Ordinal)) return c.Accounts.Economy.Plan.Decide(c, key);
        if (key.StartsWith("tax/", StringComparison.Ordinal)) return c.Accounts.Economy.Revenue.Decide(c, key);
        if (key.StartsWith("people/", StringComparison.Ordinal)) return c.Accounts.Economy.People.Decide(c, key);
        if (key.StartsWith("eco/", StringComparison.Ordinal)) return c.Accounts.Economy.Ecology.Decide(c, key);
        if (key.StartsWith("farm/", StringComparison.Ordinal)) return c.Accounts.Economy.Farms.Decide(c, key);
        if (key.StartsWith("grid/", StringComparison.Ordinal)) return c.Accounts.Economy.Grid.Decide(c, key);
        if (key.StartsWith("transport/", StringComparison.Ordinal)) return c.Accounts.Economy.Transport.Decide(c, key);
        if (key.StartsWith("safety/", StringComparison.Ordinal)) return c.Accounts.Economy.Safety.Decide(c, key);
        if (key.StartsWith("schools/", StringComparison.Ordinal)) return c.Accounts.Economy.Schools.Decide(c, key);
        if (key.StartsWith("care/", StringComparison.Ordinal)) return c.Accounts.Economy.Care.Decide(c, key);
        if (key.StartsWith("property/", StringComparison.Ordinal)) return c.Accounts.Economy.Property.Decide(c, key);
        if (key.StartsWith("exchange/", StringComparison.Ordinal)) return c.Accounts.Economy.Exchange.Decide(c, key);
        if (key.StartsWith("debt/", StringComparison.Ordinal)) return c.Accounts.Economy.CreditOffice.Decide(c, key);
        if (key.StartsWith("commodity/", StringComparison.Ordinal)) return c.Accounts.Economy.Commodities.Decide(c, key);
        if (key.StartsWith("labour/", StringComparison.Ordinal)) return c.Accounts.Economy.Labour.Decide(c, key);
        if (key.StartsWith("market/", StringComparison.Ordinal)) return c.Accounts.Economy.Market.Decide(c, key);
        if (key.StartsWith("economy/", StringComparison.Ordinal)) return c.Accounts.Economy.Decide(c, key);
        var option = Management(c).FirstOrDefault(o => o.Key == key);
        if (option == null || option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost)) return null;
        var parts = key.Split('/');
        if (parts[0] == "plan")
        {
            foreach (var asset in Uncovered(c)) asset.MaintenancePlan = true;
            return option.Text;
        }
        var p = c.Projects.Single(p => p.Id == parts[1]);
        switch (parts[0])
        {
            case "site":
                p.District = int.Parse(parts[2]);
                p.SiteConfirmed = true;
                break;
            case "clear":
                p.SiteCleared = true;
                break;
            case "abandon":
                p.Abandoned = true;
                if (p.ContractPrice is double price)
                {
                    var refund = Math.Round(price - p.Released, 2);
                    if (refund > 0) c.Treasury.Deposit(refund);
                    var plan = c.Accounts.Economy.Plan;
                    if (plan.Enacted && !plan.Closed && p.EscrowYear == plan.Start)
                        plan.Committed = Math.Max(0, plan.Committed - Math.Min(refund, p.CurrentCommitment));
                    c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds)),
                        "Procurement", "Residents protest abandoned works", $"{p.Name} / Escrow returned R{refund:N2}. A committee inquiry is open.");
                }
                c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
                break;
            case "replace":
                p.FinishBoundary = p.StartedBoundary.Add((p.FinishBoundary - p.StartedBoundary) - TimeSpan.FromSeconds(p.ContractorDelay));
                p.ContractorDelay = 0;
                p.ContractorReplaced = true;
                c.AdjustCorruption(-2, "Contractor replaced after invoice audit");
                break;
            case "maintain": p.MaintenancePlan = true; break;
            case "stop": p.MaintenancePlan = false; break;
            case "repair": ChangeCondition(c, p, 100); break;
        }
        return option.Text;
    }
}
