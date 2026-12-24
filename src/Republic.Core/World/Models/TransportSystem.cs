namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

public sealed class TransportSystem
{
    public int Fare { get; set; } = 2;
    public bool Transit { get; set; }
    public bool Promotion { get; set; }
    public int Revision { get; set; }
    public int Jobs { get; set; }
    public double HourlyCost => (Transit ? 18000 : 0) + (Promotion ? 6000 : 0);

    internal record Flow(double Congestion, double Minutes, int Bus, int Rail, double FreightCost,
        double Cargo, double AirSeats, double Visitors, double Spending, double Access)
    {
        public double Productivity => 1 + (100 - FreightCost) / 500;
        public double Tax => Math.Round(Spending * .1, 2);
    }

    internal Flow Measure(Country c)
    {
        double Units(DevelopmentProjectType kind) => Math.Min(5, c.Projects
            .Where(p => p.Completed && p.ProjectType == kind).Sum(p => p.Condition / 100d));
        var roads = Units(DevelopmentProjectType.Road) + .6 * Units(DevelopmentProjectType.RoadUpgrade);
        var rail = Units(DevelopmentProjectType.HighSpeedRail);
        var port = Units(DevelopmentProjectType.DeepwaterPort) + .6 * Units(DevelopmentProjectType.PortUpgrade);
        var air = Units(DevelopmentProjectType.Airport);
        var corridor = Units(DevelopmentProjectType.LegacyCorridor);
        var trips = Math.Max(0, c.Profile.Population * .005);
        var operating = c.Accounts.Economy.Arrears <= 0;
        var bus = Transit && operating ? (int)Math.Min(5000, trips * .025 * (5 - Fare)) : 0;
        var train = (int)Math.Min(3000 * rail, (trips - bus) * .4);
        var access = (bus + train) / Math.Max(1, trips);
        var congestion = (trips - bus - train) / (Math.Max(10000, (c.Accounts.Economy.BasePopulation ?? c.Profile.Population) * .005) + 3200 * roads + 2500 * corridor);
        var freight = Math.Max(60, 100 - 3 * roads - 4 * rail - 4 * port - 5 * corridor
            - 2 * Units(DevelopmentProjectType.AirportUpgrade) - 12 * access);
        var cargo = Math.Min(c.QuarterlyImports / 2160d, 50000 * port);
        var seats = 200 * air;
        var hotels = Units(DevelopmentProjectType.Hotel);
        var demand = c.Accounts.Economy.Ecology.VisitorFactor * c.Accounts.Economy.Safety.VisitorDemand(c) * (1 + .1 * air + .05 * roads +
            .05 * rail + .1 * Units(DevelopmentProjectType.Attraction) + .12 * access +
            (Promotion && operating ? .25 : 0));
        // Existing operators serve baseline demand. New facilities absorb additional visitors.
        var baseline = Math.Max(250, c.Accounts.Economy.Safety.VisitorDemand(c) * 1.15);
        var visitors = Math.Min(demand, Math.Min(baseline + seats + 50 * rail, baseline * 1.2 + 150 * hotels));
        return new(congestion, 20 + 25 * congestion, bus, train, freight, cargo, seats, visitors,
            visitors * (500 + 60 * hotels), access);
    }

    internal void ReviewJobs(Country c)
    {
        var flow = Measure(c);
        var workforce = Math.Max(1, c.Accounts.Economy.Labour.Measure(c).LabourForce);
        var target = (int)Math.Round(flow.Visitors * 12 + flow.Bus / 10d + flow.Rail / 8d);
        var change = (int)Math.Min(target - Jobs, workforce * c.Accounts.Unemployment / 100);
        Jobs += change;
        c.Accounts.Unemployment = Math.Clamp(c.Accounts.Unemployment - change * 100d / workforce, 0, 100);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"transport/{Revision}";
        yield return new($"{key}/bus", Transit ? "Stop bus service / Save R18,000 per hour and forgo fares" :
            "Start bus service / R18,000 per hour before fares", 0);
        foreach (var fare in new[] { 1, 2, 4 })
            if (fare != Fare) yield return new($"{key}/{fare}", $"Set bus fare to R{fare} per trip", 0);
        yield return new($"{key}/promote", Promotion ? "Stop tourism campaign / Save R6,000 per hour" :
            "Launch tourism campaign / R6,000 per hour / Increase visitor demand by 25% of baseline", 0);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        switch (key.Split('/')[2])
        {
            case "bus": Transit = !Transit; break;
            case "promote": Promotion = !Promotion; break;
            default: Fare = int.Parse(key.Split('/')[2]); break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var f = Measure(c);
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Hourly passenger services",
            $"Road demand {f.Congestion:P0} of capacity / Average drive {f.Minutes:N1} minutes",
            $"Bus trips {f.Bus:N0} at R{Fare} / Rail trips {f.Rail:N0} / Transit share {f.Access:P1}",
            $"Fares R{f.Bus * Fare:N0} / Net bus subsidy R{(Transit ? 18000 : 0) - f.Bus * Fare:N0}",
            c.Accounts.Economy.Arrears > 0 ? "Bus operations and promotion paused until arrears clear. Contract costs continue." : "Lower fares attract more riders until buses fill.");
        Group("Freight and customs",
            $"Freight cost index {f.FreightCost:N1} (base 100) / Productivity gain {f.Productivity - 1:P1}",
            $"Port cargo R{f.Cargo:N2} per hour / Additional duties R{f.Cargo * c.Accounts.Economy.Farms.BlendedDuty(c) * .05:N2}");
        Group("Tourism per hour",
            $"Airport seats {f.AirSeats:N0} / Expected visitors across all routes {f.Visitors:N1}",
            $"Visitor spending R{f.Spending:N2} / Treasury share R{f.Tax:N2} / Tourism and transit jobs {Jobs:N0} at last daily review",
            "Attractions increase demand. Hotels raise guest capacity and spending. Crime discourages visitors.");
        return new { groups, flow = f, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
