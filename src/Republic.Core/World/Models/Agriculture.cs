namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed class Agriculture
{
    public int Revision { get; set; }
    public int Pasture { get; set; }
    public bool Inputs { get; set; }
    public bool Support { get; set; }
    public int LoanHours { get; set; }
    public int? Duty { get; set; }
    public double Crops { get; set; }
    public double Livestock { get; set; }
    public double Fish { get; set; }
    public double Stored { get; set; }
    public double Released { get; set; }
    public double Spoiled { get; set; }
    public double NutritionRisk { get; set; }
    public int Jobs { get; set; }
    public string Season { get; set; } = "Growing";
    public string Weather { get; set; } = "Normal";
    public double HourlyCost => (Inputs ? 8000 : 0) + (Support ? 12000 : 0);
    public double Repayment => LoanHours > 0 ? 1750 : 0;
    public double Vote => -Math.Min(5, NutritionRisk * 12);
    internal double Tariff(Country c) => Duty / 100d ?? c.TaxPolicy.ImportTariffRate;
    internal double BlendedDuty(Country c) => Duty == null ? c.TaxPolicy.ImportTariffRate :
        .9 * c.TaxPolicy.ImportTariffRate + .1 * Tariff(c);

    private static double Units(Country c, DevelopmentProjectType kind) => c.Projects
        .Where(p => p.Completed && p.ProjectType == kind).Sum(p => p.Condition / 100d);

    internal double Harvest(Country c, long hour, double baseline, double work, double irrigation)
    {
        var day = (hour - 1) / 24;
        var season = (int)(day / 3 % 4);
        Season = new[] { "Growing", "Harvest", "Dry", "Wet" }[season];
        Weather = (day % 12) switch { 8 => "Drought", 11 => "Flood", _ => "Normal" };
        var climate = season switch { 1 => 1.2, 2 => .85, 3 => 1.05, _ => 1 };
        var e = c.Accounts.Economy;
        var impact = e.Ecology.Impact;
        if (Weather == "Drought") climate *= 1 - .5 * impact;
        if (Weather == "Flood") climate *= 1 - .4 * impact;
        climate *= e.Ecology.CropFactor;
        var funded = e.Arrears <= 0;
        var land = Units(c, DevelopmentProjectType.Farmland);
        var pasture = land * Pasture / 100;
        var machinery = Math.Min(1, Units(c, DevelopmentProjectType.Machinery)) * e.Commodities.FuelCoverage;
        var yieldFactor = 1 + machinery * .18 + (Inputs && funded ? .15 : 0) +
            (Support && funded ? .08 : 0) + (LoanHours > 0 ? .1 : 0);
        Crops = Math.Floor((baseline + work * (irrigation * 45 + (land - pasture) * 30)) * climate * yieldFactor);
        Livestock = Math.Floor(24 * pasture * work * yieldFactor * (Weather == "Drought" ? 1 - .35 * impact : 1));
        Fish = Math.Floor(20 * Units(c, DevelopmentProjectType.Fishery) * work * (Weather == "Flood" ? 1 - .6 * impact : 1));
        var extra = Crops - baseline;
        if (extra > 0) c.Inventory.Add("Grain", extra);
        if (extra < 0) c.Inventory.Remove("Grain", -extra);
        return Crops;
    }

    internal double Serve(Country c, double demand)
    {
        // Fresh food is eaten first. Preserve only excess perishable output.
        var fresh = Livestock + Fish;
        var eaten = Math.Min(demand, fresh);
        var capacity = 60 * Units(c, DevelopmentProjectType.Processing);
        var preserved = Math.Min(fresh - eaten, Math.Max(0, capacity - Stored) *
            c.Accounts.Economy.Commodities.PowerCoverage);
        Stored += preserved;
        Spoiled = fresh - eaten - preserved;
        Released = Math.Min(Stored, Math.Max(0, demand - eaten - c.Inventory.GetQuantity("Grain")));
        Stored -= Released;
        return eaten + Released;
    }

    internal void Review(Country c, long hour, double coverage)
    {
        var prior = NutritionRisk;
        NutritionRisk = .75 * prior + .25 * (1 - coverage);
        if ((prior >= .15) != (NutritionRisk >= .15))
            c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Agriculture",
                NutritionRisk >= .15 ? "Residents protest food shortages" : "Food shortages ease",
                $"Food coverage {coverage:P1}. Estimated malnutrition risk {NutritionRisk:P1}.");
        if (hour % 24 != 0) return;
        c.InflationRate = Math.Min(35, c.InflationRate + NutritionRisk * .3);
        c.HappinessRating = Math.Max(0, c.HappinessRating - NutritionRisk);
        var force = Math.Max(1, c.Accounts.Economy.Labour.Measure(c).LabourForce);
        var target = (int)Math.Round(1800 * Units(c, DevelopmentProjectType.Farmland) +
            950 * Units(c, DevelopmentProjectType.Fishery) + 650 * Units(c, DevelopmentProjectType.Processing));
        var delta = (int)Math.Min(target - Jobs, force * c.Accounts.Unemployment / 100);
        Jobs += delta;
        c.Accounts.Unemployment = Math.Clamp(c.Accounts.Unemployment - 100d * delta / force, 0, 100);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var prefix = $"farm/{Revision}/";
        yield return new(prefix + "inputs", Inputs ? "Stop seedling and fertilizer deliveries" :
            "Supply seedlings and fertilizer / R8,000 per hour / Add 15% to yields", 0);
        yield return new(prefix + "support", Support ? "Stop farmer subsidies" :
            "Fund farmer subsidies / R12,000 per hour / Add 8% to yields", 0);
        if (LoanHours == 0 && c.Treasury.Balance >= 120000)
            yield return new(prefix + "loan", "Lend farmers R120,000 / Receive R1,750 hourly for 72 hours / Add 10% to yields", 120000);
        if (Units(c, DevelopmentProjectType.Farmland) > 0)
            foreach (var share in new[] { 0, 50, 100 })
                if (Pasture != share) yield return new(prefix + "land/" + share, $"Allocate {share}% of new farmland to pasture and {100 - share}% to crops", 0);
        foreach (var rate in new[] { 0, 10, 20 })
            if (rate != Duty) yield return new(prefix + "duty/" + rate, $"Set food import tariff to {rate}%", 0);
        if (Duty != null) yield return new(prefix + "reset", "Restore general import tariff for food", 0);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        var parts = key.Split('/');
        switch (parts[2])
        {
            case "inputs": Inputs = !Inputs; break;
            case "support": Support = !Support; break;
            case "loan": LoanHours = 72; break;
            case "land": Pasture = int.Parse(parts[3]); break;
            case "duty": Duty = int.Parse(parts[3]); break;
            case "reset": Duty = null; break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var s = c.Accounts.Economy.Commodities;
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Six-hour food supply",
            $"{Season} season / {Weather} / Each season lasts three active days",
            $"Grain {Crops:N0} / Livestock {Livestock:N0} / Fish {Fish:N0} / Food needs met {s.FoodCoverage:P1}",
            $"Preserved {Stored:N1} / Released {Released:N1} / Spoiled {Spoiled:N1} / Strategic grain {s.GrainStock:N1}",
            $"Estimated malnutrition risk {NutritionRisk:P1} / Electoral impact {Vote:N2} points / Rural jobs {Jobs:N0}");
        Group("Rural development",
            $"Developed farmland {Units(c, DevelopmentProjectType.Farmland):N1} units / Pasture {Pasture}% / Cropland {100 - Pasture}%",
            "Irrigation offsets drought. Machinery depends on fuel. Processing plants preserve surplus meat and fish using electricity.",
            $"Hourly programmes R{HourlyCost:N0} / Loan collections R{Repayment:N0} per hour for {LoanHours} more hours",
            $"Food tariff {Tariff(c):P1} on an estimated 10% of private imports. Government grain orders are exempt.");
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
