namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;
using Republic.Core.Politics;

// Estimates in game currency. Output is annual value added, never a treasury deposit.
// Health and education are simulated access indices, not observed UN statistics.
public sealed partial class NationalAccounts
{
    public sealed record Entry(string Title, double Cash, double Output, double Health, double Education);
    public sealed record Policy(string Title, string Effect, double Cash, double Output, double Health, double Education);
    internal sealed record Works(string Key, DevelopmentProject Model, TimeSpan Duration, string Minister,
        string Effect, double Return, double Health, double Education,
        double Employment, double Years, DevelopmentProjectType? Requires = null)
    {
        public bool Repeatable => !Requires.HasValue && Key != "InvestigativeBureau";
        public bool Staffed(Country c) => Minister == "" || Minister.Split(" or ").Any(name =>
            c.GetMinister(Enum.Parse<Cabinet.Models.CabinetPortfolio>(name))?.IsAppointed == true);
        public bool Commissioned(Country c) =>
            (Requires.HasValue || Key == "InvestigativeBureau") &&
            c.Projects.Any(p => p.Completed && p.ProjectType == Model.ProjectType);

        public string Missing(Country c) => Requires is { } type &&
            !c.Projects.Any(p => p.Completed && p.ProjectType == type)
                ? Catalogue.Single(w => w.Model.ProjectType == type).Model.Name : "";
    }

    // The return factors are balancing assumptions for a completed, operating asset.
    internal static readonly Works[] Catalogue =
    [
        new("Roads", new NationalRoadProject(), NationalRoadProject.Duration, "",
            "Better road access and infrastructure", 0.18, 0.001, 0.001, 0.1, 0.04),
        new("University", new NationalUniversityProject(), NationalUniversityProject.Duration, "Education",
            "Human capital and research capacity", 0.14, 0, 0.005, 0.09, 0.06),
        new("PowerPlant", new NationalPowerPlantProject(), NationalPowerPlantProject.Duration, "",
            "Energy capacity and reliable power", 0.22, 0.001, 0.001, 0.17, 0.06),
        new("Refinery", new NationalRefineryProject(), NationalRefineryProject.Duration, "OilAndGas",
            "Fuel production and industrial capacity. Air pollution risk", 0.25, -0.001, 0, 0.19, -0.02),
        new("Mine", new NationalMineProject(), NationalMineProject.Duration, "Resources",
            "Industrial capacity and infrastructure. Occupational health risk", 0.21, -0.001, 0, 0.16, -0.03),
        new("HighSpeedRail", new NationalHighSpeedRailProject(), NationalHighSpeedRailProject.Duration, "Infrastructure",
            "Transport capacity, trade and stability", 0.2, 0.001, 0.001, 0.22, 0.05),
        new("DeepwaterPort", new NationalDeepwaterPortProject(), NationalDeepwaterPortProject.Duration, "Infrastructure",
            "Export capacity and trade", 0.26, 0, 0, 0.25, 0.01),
        new("RenewableEnergy", new NationalRenewableEnergyProject(), NationalRenewableEnergyProject.Duration, "Resources",
            "Clean power and energy capacity", 0.19, 0.002, 0, 0.14, 0.08),
        new("Hospital", new NationalHospitalProject(), NationalHospitalProject.Duration, "Health",
            "Healthcare access, approval and stability", 0.09, 0.006, 0, 0.12, 0.32),
        new("EconomicZone", new NationalEconomicZoneProject(), NationalEconomicZoneProject.Duration, "Finance",
            "Manufacturing and exports", 0.3, 0, 0.001, 0.28, 0.02),
        new("Supercomputer", new NationalSupercomputerProject(), NationalSupercomputerProject.Duration, "Education",
            "Science, innovation and administration", 0.17, 0, 0.003, 0.07, 0.02),
        new("IrrigationDam", new NationalIrrigationDamProject(), NationalIrrigationDamProject.Duration, "Resources",
            "Food security, power and stability", 0.16, 0.002, 0, 0.15, 0.13),
        new("InvestigativeBureau", new NationalInvestigativeBureauProject(), NationalInvestigativeBureauProject.Duration, "Defense or Interior",
            "Intelligence capacity and corruption control", 0.04, 0, 0, 0.03, 0),
        new("RoadRepair", new InfrastructureProject { Kind = DevelopmentProjectType.RoadRepair, Title = "Local road repairs", Cost = 25000 },
            TimeSpan.FromHours(2), "", "Infrastructure condition +0.5 points", 0.06, 0.0001, 0, 0.01, 0.01),
        new("Maintenance", new InfrastructureProject { Kind = DevelopmentProjectType.Maintenance, Title = "Preventive utility maintenance", Cost = 50000 },
            TimeSpan.FromHours(4), "", "Infrastructure condition +1 points", 0.08, 0.0002, 0, 0.02, 0.01),
        new("School", new InfrastructureProject { Kind = DevelopmentProjectType.School, Title = "Community school", Cost = 180000 },
            TimeSpan.FromHours(12), "", "Infrastructure condition +2 points", 0.11, 0.0002, 0.003, 0.04, 0.02),
        new("Water", new InfrastructureProject { Kind = DevelopmentProjectType.Water, Title = "Safe drinking water network", Cost = 320000 },
            TimeSpan.FromHours(18), "", "Infrastructure condition +2 points", 0.12, 0.004, 0, 0.05, 0.18),
        new("Airport", new InfrastructureProject { Kind = DevelopmentProjectType.Airport, Title = "International airport", Cost = 2400000 },
            TimeSpan.FromHours(78), "", "Infrastructure condition +2 points", 0.23, 0, 0, 0.24, 0.01),
        new("RoadUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.RoadUpgrade, Title = "Highway widening", Cost = 260000 },
            TimeSpan.FromHours(16), "", "Infrastructure condition +2 points", 0.16, 0.0004, 0, 0.06, 0.02, DevelopmentProjectType.Road),
        new("GridUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.GridUpgrade, Title = "Power grid upgrade", Cost = 570000 },
            TimeSpan.FromHours(30), "", "Infrastructure condition +2 points", 0.21, 0.001, 0, 0.09, 0.05, DevelopmentProjectType.PowerPlant),
        new("PortUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.PortUpgrade, Title = "Container terminal expansion", Cost = 720000 },
            TimeSpan.FromHours(36), "", "Infrastructure condition +2 points", 0.24, 0, 0, 0.12, 0.01, DevelopmentProjectType.DeepwaterPort),
        new("RefineryUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.RefineryUpgrade, Title = "Cleaner refining equipment", Cost = 650000 },
            TimeSpan.FromHours(32), "", "Infrastructure condition +2 points", 0.18, 0.002, 0, 0.08, 0.09, DevelopmentProjectType.Refinery),
        new("HospitalUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.HospitalUpgrade, Title = "Regional emergency wards", Cost = 400000 },
            TimeSpan.FromHours(22), "", "Infrastructure condition +2 points", 0.09, 0.004, 0.001, 0.07, 0.23, DevelopmentProjectType.TeachingHospital),
        new("AirportUpgrade", new InfrastructureProject { Kind = DevelopmentProjectType.AirportUpgrade, Title = "Air cargo terminal", Cost = 900000 },
            TimeSpan.FromHours(40), "", "Infrastructure condition +2 points", 0.22, 0, 0, 0.13, 0.01, DevelopmentProjectType.Airport),
        new("Housing", new InfrastructureProject { Kind = DevelopmentProjectType.Housing, Title = "Affordable housing estates", Cost = 480000 },
            TimeSpan.FromHours(20), "", "Housing for 120,000 urban residents at full condition", .13, .001, 0, .08, .04),
        new("Drainage", new InfrastructureProject { Kind = DevelopmentProjectType.Drainage, Title = "Flood drainage network", Cost = 420000 },
            TimeSpan.FromHours(24), "", "Reduce flood severity", .06, 0, 0, .01, .01),
        new("FireStation", new InfrastructureProject { Kind = DevelopmentProjectType.FireStation, Title = "Wildfire response station", Cost = 230000 },
            TimeSpan.FromHours(12), "", "Reduce wildfire severity", .06, 0, 0, .01, .01),
        new("Recycling", new InfrastructureProject { Kind = DevelopmentProjectType.Recycling, Title = "Recycling centre", Cost = 350000 },
            TimeSpan.FromHours(20), "", "Recover waste every six hours", .06, 0, 0, .01, .01),
        new("Sanitation", new InfrastructureProject { Kind = DevelopmentProjectType.Sanitation, Title = "Wastewater treatment plant", Cost = 480000 },
            TimeSpan.FromHours(30), "", "Reduce water pollution", .06, 0, 0, .01, .01),
        new("Farmland", new InfrastructureProject { Kind = DevelopmentProjectType.Farmland, Title = "Rural land development", Cost = 200000 },
            TimeSpan.FromHours(12), "", "Allocate land between crops and pasture", .07, 0, 0, .01, .01),
        new("Fishery", new InfrastructureProject { Kind = DevelopmentProjectType.Fishery, Title = "Fishing harbour and aquaculture ponds", Cost = 310000 },
            TimeSpan.FromHours(18), "", "Supply 20 fresh food per cycle", .07, 0, 0, .01, .01),
        new("Processing", new InfrastructureProject { Kind = DevelopmentProjectType.Processing, Title = "Food processing and cold storage", Cost = 390000 },
            TimeSpan.FromHours(24), "", "Preserve up to 60 surplus meat and fish", .07, 0, 0, .01, .01),
        new("Machinery", new InfrastructureProject { Kind = DevelopmentProjectType.Machinery, Title = "Farm machinery centre", Cost = 260000 },
            TimeSpan.FromHours(16), "", "Raise yields by up to 18% with fuel", .07, 0, 0, .01, .01),
        new("Gas", new InfrastructureProject { Kind = DevelopmentProjectType.Gas, Title = "Gas turbine station", Cost = 650000 },
            TimeSpan.FromHours(28), "", "Burn up to 12 fuel for 36 power", .08, 0, 0, .02, .01),
        new("Hydro", new InfrastructureProject { Kind = DevelopmentProjectType.Hydro, Title = "Hydroelectric station", Cost = 1400000 },
            TimeSpan.FromHours(64), "", "52 power per dispatch", .08, 0, 0, .02, .01),
        new("Solar", new InfrastructureProject { Kind = DevelopmentProjectType.Solar, Title = "Solar farm", Cost = 320000 },
            TimeSpan.FromHours(16), "", "60 power during daylight", .08, 0, 0, .02, .01),
        new("Wind", new InfrastructureProject { Kind = DevelopmentProjectType.Wind, Title = "Wind farm", Cost = 460000 },
            TimeSpan.FromHours(22), "", "22 to 38 power per dispatch", .08, 0, 0, .02, .01),
        new("Nuclear", new InfrastructureProject { Kind = DevelopmentProjectType.Nuclear, Title = "Nuclear power station", Cost = 4200000 },
            TimeSpan.FromHours(144), "", "110 power per dispatch", .08, 0, 0, .02, .01),
        new("Hotel", new InfrastructureProject { Kind = DevelopmentProjectType.Hotel, Title = "Tourist hotel", Cost = 550000 },
            TimeSpan.FromHours(32), "", "Adds guest capacity and visitor spending", .08, 0, 0, .01, 0),
        new("Attraction", new InfrastructureProject { Kind = DevelopmentProjectType.Attraction, Title = "Heritage attraction", Cost = 220000 },
            TimeSpan.FromHours(16), "", "Increases visitor demand", .04, 0, 0, .01, 0),
        new("PoliceStation", new InfrastructureProject { Kind = DevelopmentProjectType.PoliceStation, Title = "Community police station", Cost = 240000 },
            TimeSpan.FromHours(12), "", "Improves police coverage and case referrals", .04, 0, 0, .01, 0),
        new("Courthouse", new InfrastructureProject { Kind = DevelopmentProjectType.Courthouse, Title = "District courthouse", Cost = 420000 },
            TimeSpan.FromHours(24), "", "Adds capacity for 90 cases per active day", .05, 0, 0, .02, 0),
        new("CorrectionalCentre", new InfrastructureProject { Kind = DevelopmentProjectType.CorrectionalCentre, Title = "Correctional and rehabilitation centre", Cost = 600000 },
            TimeSpan.FromHours(36), "", "Adds 1,200 correctional places", .04, 0, 0, .02, 0),
        new("LegacyCorridor", new InfrastructureProject { Kind = DevelopmentProjectType.LegacyCorridor, Title = "Legacy rail and port corridor", Cost = 4800000 },
            TimeSpan.FromHours(120), "", "Infrastructure condition +6 points", 0.27, 0.001, 0.002, 0.38, 0.06, DevelopmentProjectType.DeepwaterPort),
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
    public OfficeEconomy Economy { get; init; } = new();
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

    // Simulated national indicators, in percentage points and years.
    public double Unemployment { get; set; } = 28;
    public double LifeExpectancy { get; set; } = 64;

    internal static string? OrderWorks(Country c, string key, int quantity, Republic.Core.Time.RepublicTime now)
    {
        var w = Catalogue.FirstOrDefault(w => w.Key == key);
        if (quantity is < 1 or > 2 || w == null || !w.Repeatable || !w.Staffed(c) ||
            c.History.Career.Opposition || string.IsNullOrWhiteSpace(c.Id)) return null;
        var price = quantity * w.Model.Cost;
        if (!c.Accounts.Economy.Plan.Fund(c, price)) return null;
        var delay = "";
        for (var i = 0; i < quantity; i++)
        {
            var project = w.Model.NewContract(c, now, w.Duration);
            AllocateSite(c, project);
            delay = CheckContract(c, project);
            c.Projects.Add(project);
        }
        return $"{quantity} x {w.Model.Name} funded for R{price:N0}. Each takes {w.Duration.TotalHours} active hours." + delay;
    }

    internal static InfrastructureProject? StartInfrastructure(Country c, Works w, Republic.Core.Time.RepublicTime now)
    {
        if (w.Model is not InfrastructureProject model || w.Missing(c) != "" || w.Commissioned(c)) return null;
        var project = new InfrastructureProject
        {
            Kind = model.Kind, Title = model.Title, CountryId = c.Id, Cost = model.Cost,
            StartedBoundary = now, FinishBoundary = now.Add(w.Duration)
        };
        return c.StartProject(project) ? project : null;
    }

    public void Deliver(Country c, DevelopmentProject p)
    {
        var works = Catalogue.FirstOrDefault(w => w.Model.ProjectType == p.ProjectType);
        if (works == null) return;
        p.ServiceDue = c.History.Career.PlayedSeconds + ServiceInterval;
        var output = Math.Round(works.Return * p.Cost);
        ProjectOutput += output;
        Economy.Labour.PermanentJobs += (long)Math.Round((double)c.Accounts.Economy.People.Workforce(c.Profile.Population) *
            Math.Min(Unemployment, works.Employment) / 100);
        Unemployment = Math.Max(0, Unemployment - works.Employment);
        LifeExpectancy = Math.Clamp(LifeExpectancy + works.Years, 30, 95);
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
        ((p.DisputedAt ?? c.History.Career.PlayedSeconds) - (p.StartedPlayingSecond ?? c.History.Career.PlayedSeconds)));

    public static void Advance(Country c, long checkpoint)
    {
        foreach (var p in c.Projects.Where(p => p.IsActive && p.ProjectType != DevelopmentProjectType.PrivateInvestment))
            p.StartedPlayingSecond ??= c.History.Career.PlayedSeconds;
        if (checkpoint < c.History.Career.PlayedSeconds) return;
        foreach (var p in c.Projects.Where(p => p.Completed && p.ServiceDue == null && PublicAsset(p)))
            p.ServiceDue = c.History.Career.PlayedSeconds + ServiceInterval;
        c.History.Career.PlayedSeconds = checkpoint;
        foreach (var contract in c.Projects.Where(p => p.IsActive && p.ContractPrice.HasValue))
            c.Accounts.Economy.Procurement.Advance(c, contract, checkpoint);
        foreach (var p in c.Projects.Where(p => p.IsActive && p.StartedPlayingSecond.HasValue && Remaining(c, p) == 0).ToArray())
        {
            if (p.Complete(c, p.FinishBoundary) && p.ServiceDue.HasValue)
                p.ServiceDue = p.StartedPlayingSecond + (long)(p.FinishBoundary - p.StartedBoundary).TotalSeconds + ServiceInterval;
        }
        ServiceAssets(c, checkpoint);
    }

    private static double Income(double gdp, long population) => population <= 0 ? 0 :
        Math.Clamp(Math.Log(Math.Max(100, gdp / population) / 100) / Math.Log(750), 0, 1);

    internal double Index(Country c, double output = 0, double health = 0, double education = 0)
    {
        return Math.Cbrt(
            Math.Clamp(Health + health, 0, 1) * Math.Clamp(Education + education, 0, 1) * Income(c.GDP + output, c.Profile.Population));
    }

    public object Report(Country c)
    {
        long population = c.Profile.Population;
        var hdi = Index(c);
        var baseline = OpeningGdp ?? c.GDP;
        return new
        {
            unemployment = Economy.Labour.Measure(c).Unemployment, life_expectancy = LifeExpectancy,
            capital_available = Economy.Plan.Available, quarterly_budget = c.MinistryBudget.TotalQuarterlyExpenditures, gdp = c.GDP, opening = baseline, change = c.GDP - baseline, per_person = population > 0 ? c.GDP / population : (double?)null,
            population, hdi, health = Math.Clamp(Health, 0, 1), education = Math.Clamp(Education, 0, 1), income = Income(c.GDP, population),
            economy = Economy.Report(c),
            infrastructure = Infrastructure(c),
            assets = AssetReports(c).ToArray(), management = Management(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }).ToArray(),
            works_output = ProjectOutput, policy_output = PolicyOutput,
            other_output = c.GDP - baseline - ProjectOutput - PolicyOutput,
            history = Recent.Select(x => new { title = x.Title, cash = x.Cash, output = x.Output }),
            projects = Catalogue.Select(w =>
            {
                var active = c.Projects.FirstOrDefault(p => p.ProjectType == w.Model.ProjectType && p.IsActive);
                double cost = w.Model.Cost;
                var parallel = c.Projects.Where(p => p.ProjectType == w.Model.ProjectType && p.IsActive)
                    .Select(p => $"{Location(p)} / {p.Contractor ?? "Unrecorded"} / {Remaining(c, p) / 3600d:0.##} hours remaining").ToArray();
                double output = Math.Round(w.Return * cost);
                var delay = Delay(c, w.Duration);
                return new { key = w.Key, title = w.Model.Name, cost, hours = w.Duration.TotalHours,
                    repeatable = w.Repeatable, parallel, revision = c.Projects.Count,
                    pair_hdi = Index(c, 2 * output, 2 * w.Health, 2 * w.Education),
                    pair_unemployment = Math.Max(0, Unemployment - 2 * w.Employment),
                    pair_life = Math.Clamp(LifeExpectancy + 2 * w.Years, 30, 95),
                    delay_hours = delay / 3600d, upkeep = Fee(cost), minister = w.Minister,
                    effect = w.Effect, output, hdi = Index(c, output, w.Health, w.Education), active = active != null,
                    remaining = active == null ? 0 : Remaining(c, active),
                    unemployment = Math.Max(0, Unemployment - w.Employment),
                    life_expectancy = Math.Clamp(LifeExpectancy + w.Years, 30, 95),
                    requires = w.Missing(c), commissioned = w.Commissioned(c) };
            }).ToArray(),
            policies = Policies.Select(kv =>
            {
                var p = kv.Value;
                var bill = c.Bills.LastOrDefault(b => b.Category == kv.Key);
                return new { title = bill?.Title ?? p.Title, category = kv.Key, cash = p.Cash, effect = p.Effect,
                    output = p.Output, hdi = Index(c, p.Output, p.Health, p.Education), status = bill?.Status.ToString() ?? "Draft" };
            }).ToArray()
        };
    }
}
