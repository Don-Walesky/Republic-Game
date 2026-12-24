namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed class EnvironmentOffice
{
    public int Revision { get; set; }
    public bool Standards { get; set; }
    public bool Collection { get; set; }
    public bool Agency { get; set; }
    public bool Levy { get; set; }
    public bool Grants { get; set; }
    public bool Planting { get; set; }
    public int Relief { get; set; }
    public double Air { get; set; } = 15;
    public double Water { get; set; } = 12;
    public double Waste { get; set; } = 10;
    public double Forest { get; set; } = 60;
    public double ClimateStress { get; set; }
    public double Emissions { get; set; }
    public double Recycled { get; set; }
    public double Impact { get; set; }
    public string Hazard { get; set; } = "None";
    public string Bulletin { get; set; } = "No disasters recorded.";
    public double HourlyCost => (Standards ? 5000 : 0) + (Collection ? 7000 : 0) +
        (Agency ? 9000 : 0) + (Grants ? 8000 : 0) + (Planting ? 4000 : 0);
    public double HourlyTax => Levy ? Math.Round(Emissions * 75 / 6, 2) : 0;
    public double Exposure => Math.Clamp((Air + Water + Waste - 75) / 225, 0, 1);
    public double VisitorFactor => 1 - Exposure * .45 - Impact * .25;
    public double CropFactor => 1 - Math.Max(0, Water - 25) / 300;
    public double Vote => -4 * Exposure - 2 * Impact;

    private static double Units(Country c, DevelopmentProjectType kind) => c.Projects
        .Where(p => p.Completed && p.ProjectType == kind).Sum(p => p.Condition / 100d);
    private static bool Paid(Country c) => c.Accounts.Economy.Arrears <= 0;
    internal double Investment(Country c) => (Grants && Paid(c) ? 3 : 0) - 8 * Exposure - (Levy ? 1 : 0);
    internal double FactoryFactor(Country c) => 1 - (Standards && Paid(c) ? .06 : 0) - (Levy ? .03 : 0);

    // Run once at the first dispatch of each active day, before food production.
    internal void Prepare(Country c, long hour)
    {
        if (hour % 24 != 6) return;
        var day = (hour - 1) / 24 % 12;
        Hazard = day switch
        {
            7 when Forest < 65 => "Wildfire",
            8 => "Drought",
            11 => "Flood",
            _ => "None"
        };
        Impact = 0;
        if (Hazard == "None") return;
        var prevention = Hazard switch
        {
            "Flood" => .45 * Units(c, DevelopmentProjectType.Drainage),
            "Wildfire" => .35 * Units(c, DevelopmentProjectType.FireStation),
            _ => .25 * Units(c, DevelopmentProjectType.IrrigationDam)
        };
        var response = Agency && Paid(c) ? .25 : 0;
        var severity = Math.Clamp(.85 + (60 - Forest) / 100 + Exposure * .2 + ClimateStress * .25 - prevention - response, 0, 1);
        var aid = Math.Min(Relief, (int)Math.Ceiling(severity * 200000));
        Relief -= aid;
        Impact = Math.Max(0, severity - aid / 200000d);
        var damage = Hazard == "Drought" ? 0 : 5 * (int)Math.Ceiling(Impact * 3);
        var affected = NationalAccounts.DisasterDamage(c, damage);
        if (Hazard == "Wildfire")
        {
            Forest = Math.Max(0, Forest - Impact * 8);
            Air = Math.Min(100, Air + Impact * 15);
        }
        if (Hazard == "Flood") Water = Math.Min(100, Water + Impact * 12);
        c.HappinessRating = Math.Max(0, c.HappinessRating - 3 * Impact);
        Bulletin = $"{Hazard} / Remaining severity {Impact:P0} / Relief spent R{aid:N0} / {affected} assets damaged";
        c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Environment", Hazard + " response", Bulletin);
    }

    internal void Review(Country c, CommodityEconomy supply)
    {
        var paid = Paid(c);
        var scale = Math.Max(1, c.Profile.Population / 100000d);
        var intensity = (paid && Standards ? .65 : 1) * (paid && Grants ? .85 : 1) * (Levy ? .9 : 1);
        Emissions = (supply.FactoryOutput + supply.Refined * .5 + c.Accounts.Economy.Grid.Fuel * 2 +
            supply.MineOutput * .4) * intensity;
        var load = Math.Min(4, Emissions / scale);
        // A slow-moving national scenario index, independent of short-term pollution.
        ClimateStress = Math.Clamp(ClimateStress + (load - Forest / 100) / 480, 0, 1);
        var newWaste = 1.2 + .6 * load;
        Recycled = Math.Min(Waste + newWaste, 1.6 * Units(c, DevelopmentProjectType.Recycling));
        Waste = Math.Clamp(Waste + newWaste - Recycled - (paid && Collection ? 2.4 : 1), 0, 100);
        Forest = Math.Clamp(Forest + (paid && Planting ? .3 : 0) - .04 *
            (Units(c, DevelopmentProjectType.Farmland) + Units(c, DevelopmentProjectType.Mine)), 0, 100);
        Air = Math.Clamp(.96 * Air + load * 1.6 - Forest / 100, 0, 100);
        Water = Math.Clamp(.96 * Water + load * .65 + Waste * .018 -
            1.2 * Units(c, DevelopmentProjectType.Sanitation), 0, 100);
        c.HappinessRating = Math.Max(0, c.HappinessRating - Exposure * .3);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"eco/{Revision}/";
        NationalAccounts.ManagementOption Toggle(string id, string text, bool active, int cost) =>
            new(key + id, $"{(active ? "Stop" : "Fund")} {text} / {(active ? "Save" : "Pay")} R{cost:N0} per hour", 0);
        yield return Toggle("rules", "industrial emissions controls", Standards, 5000);
        yield return Toggle("waste", "waste collection", Collection, 7000);
        yield return Toggle("agency", "emergency response agency", Agency, 9000);
        yield return Toggle("green", "clean investment grants", Grants, 8000);
        yield return Toggle("trees", "reforestation", Planting, 4000);
        yield return new(key + "tax", Levy ? "Remove emissions tax" : "Tax emissions at R75 per unit", 0);
        if (c.Treasury.Balance >= 100000 && Relief <= 900000)
            yield return new(key + "aid", "Deposit R100,000 in the disaster relief fund / Automatically spent during disasters", 100000);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        switch (key.Split('/')[2])
        {
            case "rules": Standards = !Standards; break;
            case "waste": Collection = !Collection; break;
            case "agency": Agency = !Agency; break;
            case "green": Grants = !Grants; break;
            case "trees": Planting = !Planting; break;
            case "tax": Levy = !Levy; break;
            case "aid": Relief += 100000; break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Environment and public health",
            $"Pollution out of 100 / Air {Air:N1} / Water {Water:N1} / Waste backlog {Waste:N1}",
            $"Forest cover {Forest:N1}% / Emissions {Emissions:N1} / Waste recycled {Recycled:N1} last six hours",
            $"Hourly tax R{HourlyTax:N2} / Programme costs R{HourlyCost:N2} / Tourism demand loss {1 - VisitorFactor:P1}",
            "Controls cut emissions and factory capacity. Grants attract investment. Benefits pause in arrears.",
            "Mines and farms clear forest. Disaster damage reduces public asset condition. Restore assets in Public Works.");
        Group("Disaster preparedness",
            $"Climate stress {ClimateStress:P1} / Sustained emissions intensify disasters. Forests slow the increase.",
            $"Active hazard {Hazard} / Relief balance R{Relief:N0} / Electoral effect {Vote:N2} points",
            "Each 12-day cycle brings wildfire risk on day 8 below 65% forest cover, drought on day 9 and floods on day 12.",
            "Fire stations, irrigation and drainage reduce damage. Relief covers remaining needs automatically.",
            Bulletin);
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
