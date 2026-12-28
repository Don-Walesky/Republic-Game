namespace Republic.Core.World.Models;

using Republic.Core.Economy.Projects;

// Household amounts are monthly REPU. Program costs use 30 days of 24 active hours.
public sealed partial class LabourMarket
{
    private const int Hour = 3600;
    public double MinimumWage { get; set; } = 1200;
    public double PublicRaise { get; set; }
    public bool FoodSupport { get; set; }
    public bool PowerSupport { get; set; }
    public bool Welfare { get; set; }
    public bool Apprenticeships { get; set; }
    public long SkilledMigrants { get; set; }
    public long LastMigration { get; set; }
    public long Graduates { get; set; }
    public long NextWageReview { get; set; }
    public long NextUnionReview { get; set; } = 6 * Hour;
    public long Deadline { get; set; }
    public long StrikeUntil { get; set; }
    public double RequestedWage { get; set; }
    public int Strikes { get; set; }
    public string LastEvent { get; set; } = "";
    public double LastApprovalChange { get; set; }
    public long PermanentJobs { get; set; }
    public double PriceIndex { get; set; } = 1;

    public sealed record Household(double Food, double Rent, double Electricity, double Transport,
        double TakeHome, double Poverty, double LabourForce, long TemporaryJobs, long SkilledSupply,
        long SkilledDemand, double Unemployment, double FoodBudget, double PowerBudget,
        double WelfareBudget, double TrainingBudget, double SalaryBudget)
    {
        public double Basket => Food + Rent + Electricity + Transport;
        public double PurchasingPower => TakeHome / Basket;
        public double HourlyCost => FoodBudget + PowerBudget + WelfareBudget + TrainingBudget + SalaryBudget;
        public long Shortage => Math.Max(0, SkilledDemand - SkilledSupply);
    }

    private static bool UnionPact(Country c) =>
        c.History.Enterprise.Decisions.GetValueOrDefault("union") is "Signed" or "Signed with oversight";

    public Household Measure(Country c)
    {
        var economy = c.Accounts.Economy;
        var services = economy.Services(c);
        double Gap(string name) => 1 - services.First(s => s.Name == name).Coverage;
        var force = (double)economy.People.Workforce(c.Profile.Population);
        var sites = c.Projects.Where(p => p.IsActive && p.ProjectType != DevelopmentProjectType.PrivateInvestment).ToArray();
        var requested = economy.Property.ConstructionJobs + sites.Sum(p => Math.Round(p.Cost / 200));
        var supply = (long)Math.Clamp(Math.Round(force * (.15 + (c.Accounts.Education - .63) * .3)) +
            Graduates + SkilledMigrants, 0, force);
        var demand = (long)Math.Round(force * .155 + requested * .3 + PermanentJobs * .2 + economy.Market.ForeignJobs * .35);
        var fill = demand == 0 ? 1 : Math.Min(1, (double)supply / demand);
        var temporary = (long)Math.Min(Math.Floor(force * c.Accounts.Unemployment / 100), Math.Floor(requested * fill));
        var unemployment = force > 0 ? c.Accounts.Unemployment - 100 * temporary / force : c.Accounts.Unemployment;
        var paid = economy.Arrears <= 0;
        var food = 320 * (1 + .25 * (economy.Farms.Tariff(c) - c.TaxPolicy.ImportTariffRate)) * economy.Commodities.FoodIndex * PriceIndex * (1 + .5 * Gap("Clean water") + .6 * Gap("Road access") +
            .5 * (c.TaxPolicy.ImportTariffRate - .05));
        var rent = economy.Property.Measure(c).Rent + economy.Banking.MonthlyHousingCost(c);
        var electricity = 95 * economy.Grid.ConsumerRate / 120d * economy.Commodities.ElectricityIndex * PriceIndex * (1 + 1.5 * Gap("Power"));
        var transport = 125 * economy.Commodities.TransportIndex * PriceIndex * (1 + Gap("Road access") + .5 * Gap("Power"));
        var households = c.Profile.Population / 4d;
        double Monthly(double amount) => Math.Round(amount * households / 720, 2);
        var foodBudget = FoodSupport ? Monthly(food * .15) : 0;
        var powerBudget = PowerSupport ? Monthly(electricity * .25) : 0;
        var welfareBudget = Welfare ? Monthly(180 * unemployment / 100) : 0;
        if (paid && FoodSupport) food *= .85;
        if (paid && PowerSupport) electricity *= .75;
        food *= 1 + economy.Revenue.FoodRate;
        electricity *= 1 + economy.Revenue.OtherRate;
        transport *= 1 + economy.Revenue.FuelRate;
        var basket = food + rent + electricity + transport;
        var net = MinimumWage * (1 - economy.Revenue.Basic(c));
        // Estimate households below the essentials basket across employed and jobless income bands.
        var jobless = unemployment / 100;
        var lowIncome = Math.Clamp((basket / Math.Max(1, net) - .85) / 1.4, 0, 1);
        var unemployedPoor = Math.Clamp((basket - (paid && Welfare ? 180 : 0)) / (1.15 * basket), 0, 1);
        var poverty = 100 * ((1 - jobless) * lowIncome + jobless * unemployedPoor);
        return new(food, rent, electricity, transport, net, poverty, force, temporary, supply, demand,
            unemployment, foodBudget, powerBudget, welfareBudget, Apprenticeships ? 18000 : 0,
            Math.Round(c.MinistryBudget.CivilServiceSalariesAllocation * PublicRaise / 2160, 2));
    }

    internal double Productivity(Country c, Household h) =>
        c.Accounts.Economy.Schools.Productivity * c.Accounts.Economy.Care.Productivity * (StrikeUntil > c.History.Career.PlayedSeconds ? .75 : 1) *
        (1 - .2 * h.Shortage / Math.Max(1d, h.SkilledDemand));

    internal double WagePressure => Math.Clamp(MinimumWage / (1200 * PriceIndex) - 1, 0, 1);

    internal void CloseHour(Country c, long now)
    {
        if (StrikeUntil != 0 && now >= StrikeUntil)
        {
            StrikeUntil = 0;
            LastEvent = "Workers returned after the two-hour stoppage.";
        }
        if (Deadline != 0 && now >= Deadline)
        {
            Deadline = 0;
            StrikeUntil = now + 2 * Hour;
            Strikes++;
            LastEvent = "The union deadline passed. Workers called a two-hour strike.";
            c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
        }
        if (now % (6 * Hour) != 0) return;
        var h = Measure(c);
        LastApprovalChange = Math.Clamp((35 - h.Poverty) * .08 + (h.PurchasingPower - 1) * 2, -2, 1);
        c.HappinessRating = Math.Clamp(c.HappinessRating + LastApprovalChange, 0, 100);
        if (now < NextUnionReview || Deadline != 0 || StrikeUntil != 0) return;
        NextUnionReview = now + 6 * Hour;
        if (h.PurchasingPower >= 1 && h.Poverty < 40 || MinimumWage >= 3000) return;
        RequestedWage = Math.Min(3000, Math.Ceiling(MinimumWage * 1.10));
        Deadline = now + (UnionPact(c) ? 4 : 3) * Hour;
        LastEvent = "The National Workers' Union requested a higher minimum wage and a public salary review.";
    }

    internal long MoveWorkers(Country c)
    {
        PriceIndex = Math.Clamp(PriceIndex * (1 + c.InflationRate / 36000), .6, 5);
        var h = Measure(c);
        if (c.Accounts.Economy.Arrears == 0)
            Graduates += (long)Math.Min(h.Shortage, Math.Round(h.LabourForce *
                ((Apprenticeships ? .00025 : 0) + (UnionPact(c) ? .0001 : 0))));
        var pull = (h.PurchasingPower - 1) * .0002 + (25 - h.Unemployment) * .000002 +
            .001 * h.Shortage / Math.Max(1, h.LabourForce);
        LastMigration = c.Accounts.Economy.People.Admit((long)Math.Clamp(Math.Round(h.LabourForce * pull), -h.SkilledSupply, h.LabourForce * .001), true);
        SkilledMigrants += LastMigration;
        return LastMigration;
    }
}
