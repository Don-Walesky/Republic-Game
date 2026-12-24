namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;

public sealed partial class NationalAccounts
{
    private static readonly string[] Builders = ["Meridian Civil", "Unity Construction", "Atlas Engineering"];
    private static IEnumerable<int> Regions(Country c) =>
        Enumerable.Range(0, Math.Min(c.History.Districts.Count, NationalHistory.Stories.Length));

    private static string Location(DevelopmentProject p) =>
        p.District is int i && i >= 0 && i < NationalHistory.Stories.Length
            ? NationalHistory.Stories[i].Name : "Unassigned";

    internal static void AllocateSite(Country c, DevelopmentProject p)
    {
        var spec = Catalogue.FirstOrDefault(w => w.Model.ProjectType == p.ProjectType);
        if (spec == null) return;
        var existing = c.Projects.Where(PublicAsset).ToArray();
        p.Contractor = Builders[existing.Length % Builders.Length];
        if (spec.Requires is { } parent)
        {
            p.District = existing.LastOrDefault(a => a.Completed && a.ProjectType == parent)?.District;
            p.SiteConfirmed = true;
            return;
        }
        p.District = Regions(c).OrderBy(i => existing.Count(a => a.District == i &&
            (a.IsActive || a.Completed && a.Condition > 0))).Cast<int?>().FirstOrDefault();
    }

    private static int[] Coverage(Country c) => Regions(c).Select(i =>
        c.Projects.Count(p => p.District == i && p.Completed && p.Condition > 0 && PublicAsset(p))).ToArray();

    internal static int InfrastructureVote(Country c)
    {
        var counts = Coverage(c);
        var gap = counts.Length == 0 ? 0 : counts.Max() - counts.Min();
        var abandoned = c.Projects.Count(p => p.Abandoned && !p.SiteCleared && PublicAsset(p));
        return -Math.Min(4, Math.Max(0, gap - 2) + abandoned);
    }

    private static void ReviewService(Country c, DevelopmentProject p)
    {
        if (p.District is not int i || !Regions(c).Contains(i)) return;
        var district = c.History.Districts[i];
        if (p.Condition <= 70 && !p.ServiceComplaint)
        {
            p.ServiceComplaint = true;
            district.Trust = Math.Max(0, district.Trust - 3);
        }
        else if (p.ServiceComplaint && p.Condition == 100)
        {
            p.ServiceComplaint = false;
            district.Trust = Math.Min(100, district.Trust + 3);
        }
    }

    internal static object Infrastructure(Country c)
    {
        var projects = c.Projects.Where(PublicAsset).ToArray();
        var assets = projects.Where(p => p.Completed).ToArray();
        var active = projects.Where(p => p.IsActive).ToArray();
        var covered = assets.Where(p => p.MaintenancePlan).ToArray();
        var budget = covered.Sum(p => Fee(p.Cost));
        var full = assets.Sum(p => Fee(p.Cost));
        var repairs = assets.Sum(p => Fee(p.Cost) * (100 - p.Condition) / 5);
        var cleanup = projects.Where(p => p.Abandoned && !p.SiteCleared).Sum(p => Fee(p.Cost) * 2);
        var forecast = budget * 2;
        var potential = assets.Sum(p => Math.Round(Catalogue.Single(w => w.Model.ProjectType == p.ProjectType).Return * p.Cost));
        var counts = Coverage(c);
        var groups = new List<object>();
        void Group(string title, IEnumerable<string> lines) => groups.Add(new { title, lines = lines.ToArray() });
        Group("National condition", [
            $"{assets.Length} delivered / {active.Length} under construction / {assets.Count(p => p.Condition == 0)} out of service",
            assets.Length == 0 ? "No delivered assets yet" :
                $"Average condition {assets.Average(p => p.Condition):0.#}% / Annual output lost R{Math.Max(0, potential - c.Accounts.ProjectOutput):N0}",
            $"Maintenance enabled on {covered.Length} of {assets.Length} assets"
        ]);
        Group("Maintenance budget", [
            $"Every 12 active hours / Planned R{budget:N0} / Full coverage R{full:N0}",
            $"Next 24 active hours / Scheduled R{forecast:N0} / Treasury R{c.Treasury.Balance:N0} / Shortfall R{Math.Max(0, forecast - c.Treasury.Balance):N0}",
            $"Optional restoration R{repairs:N0} / Site clearance R{cleanup:N0}",
            "Forecast assumes current plans, no other spending and no new income. Construction is prepaid."
        ]);
        var responses = new List<string>();
        var minister = c.GetMinister(CabinetPortfolio.Infrastructure);
        if (assets.Length > covered.Length || repairs > 0)
            responses.Add($"{(minister?.IsAppointed == true ? minister.Name : "Infrastructure ministry")} requests R{repairs:N0} in repairs and R{full - budget:N0} more per service cycle.");
        foreach (var p in assets.Where(p => p.ServiceComplaint && p.District.HasValue))
            responses.Add($"{NationalHistory.Stories[p.District!.Value].Citizen} petitions for repairs to {p.Name} in {Location(p)}. Restore service to recover 3 trust.");
        foreach (var p in projects.Where(p => p.Abandoned && !p.SiteCleared))
            responses.Add($"Public accounts committee demands clearance of {p.Name} in {Location(p)}.");
        if (counts.Length > 0 && counts.Max() - counts.Min() > 2)
            responses.Add($"{c.OppositionParty?.Name ?? "Opposition"} challenges unequal development. Direct new construction to {NationalHistory.Stories[Array.IndexOf(counts, counts.Min())].Name}.");
        responses.Add($"Current election impact on incumbent {InfrastructureVote(c)} points from unresolved sites and regional gaps. District trust is counted separately.");
        Group("Public accountability", responses);
        var districts = Regions(c).Select(i => {
            var local = projects.Where(p => p.District == i).ToArray();
            var gap = counts[i] == 0 ? " / No operating national asset" : "";
            return $"{NationalHistory.Stories[i].Name} / Trust {c.History.Districts[i].Trust:0.#}% / {counts[i]} operating / {local.Count(p => p.IsActive)} building / R{local.Sum(p => p.Cost):N0} invested{gap}";
        }).ToList();
        districts.Add($"Unassigned contracts / {projects.Count(p => p.District == null)}");
        Group("District investment", districts);
        var gaps = new Dictionary<string, DevelopmentProjectType[]>
        {
            ["Environment"] = [DevelopmentProjectType.Drainage, DevelopmentProjectType.FireStation, DevelopmentProjectType.Recycling, DevelopmentProjectType.Sanitation],
            ["Agriculture"] = [DevelopmentProjectType.Farmland, DevelopmentProjectType.Fishery, DevelopmentProjectType.Processing, DevelopmentProjectType.Machinery, DevelopmentProjectType.IrrigationDam],
            ["Tourism"] = [DevelopmentProjectType.Hotel, DevelopmentProjectType.Attraction],
            ["Transport"] = [DevelopmentProjectType.Road, DevelopmentProjectType.HighSpeedRail, DevelopmentProjectType.Airport, DevelopmentProjectType.DeepwaterPort],
            ["Power"] = [DevelopmentProjectType.PowerPlant, DevelopmentProjectType.RenewableEnergy, DevelopmentProjectType.Gas, DevelopmentProjectType.Hydro, DevelopmentProjectType.Solar, DevelopmentProjectType.Wind, DevelopmentProjectType.Nuclear],
            ["Healthcare"] = [DevelopmentProjectType.TeachingHospital],
            ["Education"] = [DevelopmentProjectType.School, DevelopmentProjectType.University],
            ["Housing"] = [DevelopmentProjectType.Housing],
            ["Police"] = [DevelopmentProjectType.PoliceStation],
            ["Courts"] = [DevelopmentProjectType.Courthouse],
            ["Corrections"] = [DevelopmentProjectType.CorrectionalCentre],
            ["Drinking water"] = [DevelopmentProjectType.Water]
        };
        Group("Service shortages", gaps.Select(pair => {
            var count = assets.Count(p => pair.Value.Contains(p.ProjectType) && p.Condition > 0);
            var building = active.Count(p => pair.Value.Contains(p.ProjectType));
            return $"{pair.Key} / {(count == 0 ? "No operating facility" : $"{count} operating")} / {building} under construction";
        }));
        Group("Contractor performance", projects.GroupBy(p => p.Contractor ?? "Unrecorded").Select(g =>
            $"{g.Key} / {g.Count()} awards / {g.Count(p => p.Completed)} delivered / {g.Count(p => p.ContractorDelay > 0)} delayed / {g.Count(p => p.ContractorReplaced)} replaced / {g.Count(p => p.Abandoned)} abandoned")
            .DefaultIfEmpty("No construction contracts awarded"));
        Group("Asset register", projects.Select(p => $"{Location(p)} / {p.Name} / {p.Contractor ?? "Unrecorded"} / " +
            (p.Abandoned ? (p.SiteCleared ? "Site cleared" : "Abandoned") :
            p.IsActive ? $"{Remaining(c, p) / 3600d:0.##} hours left" : $"{p.Condition}% / Maintenance {(p.MaintenancePlan ? "on" : "off")}")));
        return new { groups, budget, forecast, repairs, cleanup, coverage = counts, vote = InfrastructureVote(c) };
    }
}
