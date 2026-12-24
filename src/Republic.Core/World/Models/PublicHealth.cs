namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

// Abstract service demand and coverage. All rates are gameplay parameters.
public sealed partial class PublicHealth
{
    public bool Insurance { get; set; }
    public bool Vaccination { get; set; }
    public bool Recruitment { get; set; }
    public bool Preparedness { get; set; }
    public double MedicineHours { get; set; } = 24;
    public double EmergencyHours { get; set; }
    public double Immunization { get; set; } = .55;
    public double Burden { get; set; } = .12;
    public long Recruits { get; set; }
    public int TrainingHours { get; set; }
    public int MobilizedHours { get; set; }
    public double CoverageSum { get; set; }
    public int Samples { get; set; }
    public double DailyCoverage { get; set; } = .9;
    public long Births { get; set; }
    public long Deaths { get; set; }
    public bool HearingHeld { get; set; }
    public int ComplaintDays { get; set; }
    public long Revision { get; set; }
    public double HealthEffect { get; set; }
    public double LifeEffect { get; set; }
    public double Vote { get; set; }
    public double Productivity { get; set; } = 1;
    public string Bulletin { get; set; } = "First review after 24 active hours.";
    public bool Emergency => Burden >= .3 || DailyCoverage < .7;

    private static double Scale(Country c) => Math.Max(.01, c.Profile.Population / 10000000d);
    private static double Funding(Country c) => Math.Clamp(c.MinistryBudget.HealthcareAllocation *
        c.Accounts.Economy.CreditOffice.BudgetFactor / 400000000, 0, 2);
    private static double Cost(Country c, double amount) => Math.Round(Scale(c) * amount, 2);
    internal double HourlyCost(Country c) =>
        (Insurance ? Cost(c, 40000) : 0) + (Vaccination ? Cost(c, 12000) : 0) +
        (Recruitment && Staff(c) < Required(c) ? Cost(c, 20000) : 0) + (Preparedness ? Cost(c, 10000) : 0) + Recruits * 2;
    private static long Required(Country c) => Math.Max(1, (long)Math.Ceiling(c.Profile.Population / 250d));
    private long Staff(Country c) => (long)Math.Round((c.Accounts.Economy.BasePopulation ?? c.Profile.Population) /
        250d * .95 * Math.Clamp(Funding(c), .4, 1.2)) + Recruits;

    internal void CloseHour(Country c, long hour)
    {
        var e = c.Accounts.Economy;
        var paid = e.Arrears <= 0;
        if (paid)
        {
            MedicineHours = Math.Min(120, MedicineHours + Funding(c) * 1.02);
            if (Preparedness) EmergencyHours = Math.Min(48, EmergencyHours + .5);
            if (Recruitment && Staff(c) < Required(c) && ++TrainingHours >= 24)
            {
                Recruits += Math.Min(Math.Max(0, Required(c) - Staff(c)), (long)Math.Ceiling(Required(c) * .02));
                TrainingHours = 0;
            }
        }
        if (Recruitment && Staff(c) >= Required(c))
        {
            Recruitment = false;
            TrainingHours = 0;
            Revision++;
        }
        Immunization = Math.Clamp(Immunization + (paid && Vaccination ? .002 : -.0001), 0, .98);
        var demand = .88 + Burden;
        var medicines = Math.Min(demand, MedicineHours);
        MedicineHours -= medicines;
        if (medicines < demand && EmergencyHours > 0)
        {
            var released = Math.Min(EmergencyHours, demand - medicines);
            medicines += released;
            EmergencyHours -= released;
        }
        var beds = e.Services(c).Single(s => s.Name == "Healthcare").Coverage;
        var staffed = Math.Min(1, (double)Staff(c) / Required(c));
        var surge = MobilizedHours > 0 ? .1 : 0;
        if (MobilizedHours > 0) MobilizedHours--;
        var access = paid && Insurance ? 1 : .95;
        CoverageSum += (.8 + .2 * e.Commodities.PowerCoverage) * Math.Min(1, Math.Min(medicines, Math.Min(beds, staffed) + surge) / demand) * access * (paid ? 1 : .65);
        Samples++;
        if (hour % 24 != 0) return;
        DailyCoverage = CoverageSum / Samples;
        Samples = 0;
        CoverageSum = 0;
        Review(c, hour);
    }

    private void Review(Country c, long hour)
    {
        var e = c.Accounts.Economy;
        var water = e.Services(c).Single(s => s.Name == "Clean water").Coverage;
        var shortage = 1 - DailyCoverage;
        var crowding = Math.Max(0, e.Property.Measure(c).Pressure);
        var target = .035 + .12 * (1 - Immunization) + .35 * shortage +
            .12 * crowding + .15 * (1 - water) + .12 * (1 - e.Commodities.FoodCoverage) + .1 * e.Farms.NutritionRisk + .2 * e.Ecology.Exposure + .08 * e.Ecology.Impact;
        Burden = Math.Clamp(.6 * Burden + .4 * target, .02, .85);
        Productivity = Math.Clamp(1 + (.12 - Burden) * .25, .8, 1.025);
        var outcome = Math.Clamp((DailyCoverage - .85) + (.12 - Burden), -1, .25);
        // Apply a bounded adjustment without repeatedly crediting infrastructure gains.
        var nextHealth = .85 * HealthEffect + .15 * outcome * .1;
        var nextLife = .85 * LifeEffect + .15 * outcome * 5;
        c.Accounts.Health += nextHealth - HealthEffect;
        c.Accounts.LifeExpectancy = Math.Clamp(c.Accounts.LifeExpectancy + nextLife - LifeEffect, 30, 95);
        HealthEffect = nextHealth;
        LifeEffect = nextLife;
        var population = c.Profile.Population;
        Births = (long)Math.Round(population * .02 * e.People.BirthFactor(c) / 360);
        var mortality = Math.Clamp(.008 - outcome * .01 - (c.Accounts.LifeExpectancy - 64) * .0002, .002, .03);
        Deaths = (long)Math.Round(population * mortality / 360);
        var prior = ComplaintDays;
        ComplaintDays = DailyCoverage < .8 || Burden >= .3 ? prior + 1 : 0;
        Vote = Math.Round(Math.Clamp(outcome * 4 - Math.Min(2, ComplaintDays * .5), -4, 1), 2);
        c.HappinessRating = Math.Clamp(c.HappinessRating + Vote * .5, 0, 100);
        Revision++;
        var minister = c.GetMinister(CabinetPortfolio.Health);
        if (ComplaintDays == 0)
        {
            HearingHeld = false;
            Bulletin = "Health services are meeting the minimum coverage target.";
            if (prior == 0) return;
            Bulletin = "Patient groups report improved access. The service complaint has closed.";
        }
        else
        {
            Bulletin = $"Citizen groups report unmet care needs. Coverage {DailyCoverage:P1}.";
            if (minister?.IsAppointed == true)
            {
                MobilizedHours = (int)Math.Ceiling(24 * minister.Competence);
                Bulletin += $" Health Minister {minister.Name} redeployed staff for {MobilizedHours} hours.";
            }
            else Bulletin += " The health ministry needs a minister to coordinate relief.";
            if (ComplaintDays >= 2) Bulletin += HearingHeld
                ? " The opposition is monitoring the public response."
                : " The opposition demands a hearing on service failures.";
            if (ComplaintDays > 2 && ComplaintDays % 7 != 0) return;
        }
        c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Healthcare",
            ComplaintDays == 0 ? "Health services recover" : "Patients petition the government", Bulletin);
    }
}
