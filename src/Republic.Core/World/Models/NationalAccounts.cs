namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;
using Republic.Core.Politics;

// Estimates in game currency. Output is annual value added, never a treasury deposit.
// Health and education are simulated access indices, not observed UN statistics.
public sealed class NationalAccounts
{
    public sealed record Entry(string Title, double Cash, double Output, double Health, double Education);
    public sealed record Policy(string Title, string Effect, double Cash, double Output, double Health, double Education);
    internal sealed record Works(string Key, DevelopmentProject Model, TimeSpan Duration, string Minister,
        string Effect, double Return, double Health, double Education);

    // The return factors are balancing assumptions for a completed, operating asset.
    internal static readonly Works[] Catalogue =
    [
        new("Roads", new NationalRoadProject(), NationalRoadProject.Duration, "",
            "Better road access and infrastructure", 0.18, 0.001, 0.001),
        new("University", new NationalUniversityProject(), NationalUniversityProject.Duration, "Education",
            "Human capital and research capacity", 0.14, 0, 0.005),
        new("PowerPlant", new NationalPowerPlantProject(), NationalPowerPlantProject.Duration, "",
            "Energy capacity and reliable power", 0.22, 0.001, 0.001),
        new("Refinery", new NationalRefineryProject(), NationalRefineryProject.Duration, "OilAndGas",
            "Fuel production and industrial capacity. Air pollution risk", 0.25, -0.001, 0),
        new("Mine", new NationalMineProject(), NationalMineProject.Duration, "Resources",
            "Industrial capacity and infrastructure. Occupational health risk", 0.21, -0.001, 0),
        new("HighSpeedRail", new NationalHighSpeedRailProject(), NationalHighSpeedRailProject.Duration, "Infrastructure",
            "Transport capacity, trade and stability", 0.2, 0.001, 0.001),
        new("DeepwaterPort", new NationalDeepwaterPortProject(), NationalDeepwaterPortProject.Duration, "Infrastructure",
            "Export capacity and trade", 0.26, 0, 0),
        new("RenewableEnergy", new NationalRenewableEnergyProject(), NationalRenewableEnergyProject.Duration, "Resources",
            "Clean power and energy capacity", 0.19, 0.002, 0),
        new("Hospital", new NationalHospitalProject(), NationalHospitalProject.Duration, "Health",
            "Healthcare access, approval and stability", 0.09, 0.006, 0),
        new("EconomicZone", new NationalEconomicZoneProject(), NationalEconomicZoneProject.Duration, "Finance",
            "Manufacturing and exports", 0.3, 0, 0.001),
        new("Supercomputer", new NationalSupercomputerProject(), NationalSupercomputerProject.Duration, "Education",
            "Science, innovation and administration", 0.17, 0, 0.003),
        new("IrrigationDam", new NationalIrrigationDamProject(), NationalIrrigationDamProject.Duration, "Resources",
            "Food security, power and stability", 0.16, 0.002, 0),
        new("InvestigativeBureau", new NationalInvestigativeBureauProject(), NationalInvestigativeBureauProject.Duration, "Defense or Interior",
            "Intelligence capacity and corruption control", 0.04, 0, 0),
    ];

    public static readonly Dictionary<string, Policy> Policies = new()
    {
        ["Infrastructure"] = new("National Infrastructure Modernization Act", "Infrastructure condition +5 points", -350000, 56000, .001, .001),
        ["Health"] = new("Public Health Access Act", "Approval +3 points", -200000, 18000, .004, 0),
        ["Security"] = new("Border Security Act", "Stability +4 points", -400000, 12000, 0, 0),
        ["Economy"] = new("Tax Revenue Act", "Approval −2 points. Higher levies reduce private output", 450000, -65000, 0, 0),
        ["Energy"] = new("Energy Grid Act", "Energy capacity +5", -300000, 57000, .001, 0),
        ["Education"] = new("School Access Act", "Science capacity +5", -250000, 35000, 0, .004),
        ["Governance"] = new("Civil Service Reform Act", "Civil service quality +3 points", -150000, 15000, 0, 0)
    };

    public List<Entry> Recent { get; init; } = [];
    public double? OpeningGdp { get; set; }
    public double Health { get; set; } = .71;
    public double Education { get; set; } = .63;
    public double ProjectOutput { get; set; }
    public double PolicyOutput { get; set; }

    public void Book(Country c, string title, double cash, double output, double health = 0, double education = 0)
    {
        OpeningGdp ??= c.GDP;
        output = Math.Max(-c.GDP, output);
        c.GDP += output;
        Health += health;
        Education += education;
        Recent.Insert(0, new(title, cash, output, health, education));
        if (Recent.Count > 30) Recent.RemoveAt(30);
    }

    // Rate changes are fractions of baseline output. Using a fixed base keeps reversals symmetric.
    public void AdjustPolicy(Country c, string title, double output, double health = 0, double education = 0)
    {
        if (output == 0 && health == 0 && education == 0) return;
        var before = c.GDP;
        Book(c, title, 0, output, health, education);
        PolicyOutput += c.GDP - before;
    }

    public void Deliver(Country c, DevelopmentProject p)
    {
        var works = Catalogue.FirstOrDefault(w => w.Model.ProjectType == p.ProjectType);
        if (works == null) return;
        var output = Math.Round(works.Return * p.Cost);
        ProjectOutput += output;
        Book(c, p.Name + " completed", 0, output, works.Health, works.Education);
    }

    public void Legislate(Country c, CountryBill bill, bool veto)
    {
        var effect = Policies.GetValueOrDefault(bill.Category, Policies["Governance"]);
        var sign = veto ? -1 : 1;
        PolicyOutput += sign * effect.Output;
        Book(c, bill.Title + (veto ? " vetoed" : " enacted"), sign * effect.Cash,
            sign * effect.Output, sign * effect.Health, sign * effect.Education);
    }

    public static long Remaining(Country c, DevelopmentProject p) => Math.Max(0,
        (long)(p.FinishBoundary - p.StartedBoundary).TotalSeconds -
        (c.History.Career.PlayedSeconds - (p.StartedPlayingSecond ?? c.History.Career.PlayedSeconds)));

    public static void Advance(Country c, long checkpoint)
    {
        foreach (var p in c.Projects.Where(p => p.IsActive && p.ProjectType != DevelopmentProjectType.PrivateInvestment))
            p.StartedPlayingSecond ??= c.History.Career.PlayedSeconds;
        c.History.Career.PlayedSeconds = checkpoint;
        foreach (var p in c.Projects.Where(p => p.IsActive && p.StartedPlayingSecond.HasValue && Remaining(c, p) == 0).ToArray())
            p.Complete(c, p.FinishBoundary);
    }

    public object Report(Country c)
    {
        long population = c.Profile.Population;
        double Income(double gdp) => population <= 0 ? 0 : Math.Clamp(Math.Log(Math.Max(100, gdp / population) / 100) / Math.Log(750), 0, 1);
        double Index(double output, double health, double education) => Math.Cbrt(
            Math.Clamp(Health + health, 0, 1) * Math.Clamp(Education + education, 0, 1) * Income(c.GDP + output));
        var hdi = Index(0, 0, 0);
        var baseline = OpeningGdp ?? c.GDP;
        return new
        {
            quarterly_budget = c.MinistryBudget.TotalQuarterlyExpenditures, gdp = c.GDP, opening = baseline, change = c.GDP - baseline, per_person = population > 0 ? c.GDP / population : (double?)null,
            population, hdi, health = Math.Clamp(Health, 0, 1), education = Math.Clamp(Education, 0, 1), income = Income(c.GDP),
            works_output = ProjectOutput, policy_output = PolicyOutput,
            other_output = c.GDP - baseline - ProjectOutput - PolicyOutput,
            history = Recent.Select(x => new { title = x.Title, cash = x.Cash, output = x.Output }),
            projects = Catalogue.Select(w =>
            {
                var active = c.Projects.FirstOrDefault(p => p.ProjectType == w.Model.ProjectType && p.IsActive);
                double cost = active?.Cost ?? w.Model.Cost;
                double output = Math.Round(w.Return * cost);
                return new { key = w.Key, title = w.Model.Name, cost, hours = w.Duration.TotalHours, minister = w.Minister,
                    effect = w.Effect, output, hdi = Index(output, w.Health, w.Education), active = active != null,
                    remaining = active == null ? 0 : Remaining(c, active),
                    commissioned = w.Key == "InvestigativeBureau" && c.Projects.Any(p => p.ProjectType == w.Model.ProjectType && p.Completed) };
            }).ToArray(),
            policies = Policies.Select(kv =>
            {
                var p = kv.Value;
                var bill = c.Bills.LastOrDefault(b => b.Category == kv.Key);
                return new { title = bill?.Title ?? p.Title, category = kv.Key, cash = p.Cash, effect = p.Effect,
                    output = p.Output, hdi = Index(p.Output, p.Health, p.Education), status = bill?.Status.ToString() ?? "Draft" };
            }).ToArray()
        };
    }
}
