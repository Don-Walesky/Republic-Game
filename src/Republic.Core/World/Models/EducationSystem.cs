namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;

public sealed partial class EducationSystem
{
    public string Priority { get; set; } = "Balanced";
    public bool Scholarships { get; set; }
    public bool Recruiting { get; set; }
    public bool Grants { get; set; }
    public long Hires { get; set; }
    public int HiringHours { get; set; }
    public double Literacy { get; set; } = .78;
    public double Research { get; set; }
    public int Innovations { get; set; }
    public double ResearchOutput { get; set; }
    public long NewGraduates { get; set; }
    public long NewJobs { get; set; }
    public int DisputeDays { get; set; }
    public int StrikeHours { get; set; }
    public int MinisterHours { get; set; }
    public bool Mediated { get; set; }
    public double Vote { get; set; }
    public double EducationEffect { get; set; }
    public long Revision { get; set; }
    public int Samples { get; set; }
    public double PrimarySum { get; set; }
    public double SecondarySum { get; set; }
    public double TertiarySum { get; set; }
    public double ResearchSum { get; set; }
    public string Bulletin { get; set; } = "First education review after 24 active hours.";
    public double Productivity => Math.Clamp(1 + (Literacy - .78) * .25 + Innovations * .002, .9, 1.12);
    public double InvestmentBonus => Math.Clamp((Literacy - .78) * 25 + Innovations * .5, -5, 10);

    private static double Cost(Country c, double amount) =>
        Math.Round(amount * Math.Max(.01, c.Profile.Population / 10000000d), 2);
    private static double Funding(Country c) => Math.Clamp(c.MinistryBudget.EducationAllocation *
        c.Accounts.Economy.CreditOffice.BudgetFactor / 350000000, 0, 2);
    private static long Required(Country c) => (long)Math.Ceiling(c.Accounts.Economy.People.Young(c.Profile.Population) / 30d);
    private long Teachers(Country c) => Hires + (long)Math.Round(
        (c.Accounts.Economy.BasePopulation ?? c.Profile.Population) * .22 / 30 * .91 * Math.Min(1.15, Funding(c)));
    internal double HourlyCost(Country c) => Hires * 2 +
        (Recruiting && Teachers(c) < Required(c) ? Cost(c, 15000) : 0) +
        (Scholarships ? Cost(c, 24000) : 0) + (Grants ? Cost(c, 30000) : 0);

    private sealed record Level(string Name, double Demand, double Seats, double Teachers, double Access);
    private Level[] Levels(Country c)
    {
        var e = c.Accounts.Economy;
        var n = c.Profile.Population;
        var initial = e.BasePopulation ?? n;
        var funded = (.8 + .2 * c.Accounts.Economy.Commodities.PowerCoverage) * Math.Clamp(.75 + .25 * Funding(c), .75, 1.25);
        var school = Units(c, DevelopmentProjectType.School) * 45000;
        var university = Units(c, DevelopmentProjectType.University) * 25000;
        var staff = Teachers(c);
        Level Band(string name, double share, double seats, double barrier)
        {
            var demand = e.People.Young(n) * share / .22;
            var allocation = share / .22;
            if (Priority != "Balanced") allocation = allocation * .94 + (Priority == name ? .06 : 0);
            var teachers = staff * allocation;
            var access = Math.Min(1, Math.Min(seats * funded, 30 * teachers) / Math.Max(1, demand));
            var paid = e.Arrears <= 0;
            access *= paid ? (Scholarships ? 1 : 1 - barrier) : .65;
            if (MinisterHours > 0 && paid) access = Math.Min(1, access + .04);
            if (StrikeHours > 0) access *= .4;
            return new(name, demand, seats * funded, teachers, access);
        }
        return [
            Band("Primary", .11, initial * .106 + school * .6, .025),
            Band("Secondary", .075, initial * .07 + school * .4, .07),
            Band("Tertiary", .035, initial * .028 + university, .15)
        ];
    }

    private static double Units(Country c, DevelopmentProjectType type) =>
        c.Projects.Where(p => p.Completed && p.ProjectType == type).Sum(p => p.Condition / 100d);

    internal double SeatCapacity(Country c) => Levels(c).Sum(l => l.Seats);

    internal void CloseHour(Country c, long hour)
    {
        var paid = c.Accounts.Economy.Arrears <= 0;
        var levels = Levels(c);
        Samples++;
        PrimarySum += levels[0].Access;
        SecondarySum += levels[1].Access;
        TertiarySum += levels[2].Access;
        if (paid)
        {
            var labs = Math.Min(2, 1 + .2 * Units(c, DevelopmentProjectType.University) +
                .35 * Units(c, DevelopmentProjectType.SupercomputingCenter) + .002 * c.Yield.ScienceCapacity);
            var budget = Math.Clamp(c.MinistryBudget.ScienceAllocation * c.Accounts.Economy.CreditOffice.BudgetFactor / 250000000, 0, 2);
            ResearchSum += levels[2].Access * labs * (budget * 5 + (Grants ? 25 : 0)) / 24;
            if (Recruiting && Teachers(c) < Required(c) && ++HiringHours >= 24)
            {
                Hires += Math.Min(Required(c) - Teachers(c), (long)Math.Ceiling(Required(c) * .04));
                HiringHours = 0;
            }
        }
        if (Recruiting && Teachers(c) >= Required(c))
        {
            Recruiting = false;
            HiringHours = 0;
            Revision++;
        }
        if (MinisterHours > 0) MinisterHours--;
        if (StrikeHours > 0) StrikeHours--;
        if (hour % 24 != 0) return;
        Review(c, hour);
        PrimarySum = SecondarySum = TertiarySum = ResearchSum = 0;
        Samples = 0;
    }

    private void Review(Country c, long hour)
    {
        var primary = PrimarySum / Samples;
        var secondary = SecondarySum / Samples;
        var tertiary = TertiarySum / Samples;
        var access = primary * .45 + secondary * .35 + tertiary * .2;
        Literacy = Math.Clamp(Literacy + .012 * (primary * .7 + secondary * .3 - Literacy), .2, .995);
        var nextEffect = .9 * EducationEffect + .1 * ((access - .82) * .14 + (Literacy - .78) * .2);
        c.Accounts.Education += nextEffect - EducationEffect;
        EducationEffect = nextEffect;
        Research += ResearchSum;
        if (Research >= 100)
        {
            Research -= 100;
            Innovations++;
            c.Yield.ScienceCapacity += 1;
            var output = Math.Round(c.Profile.Population * .4);
            ResearchOutput += output;
            c.Accounts.Book(c, "University research adopted by industry", 0, output);
        }
        var labour = c.Accounts.Economy.Labour;
        var h = labour.Measure(c);
        NewGraduates = (long)Math.Min(h.Shortage, Math.Round(h.LabourForce * .00012 * secondary * tertiary));
        labour.Graduates += NewGraduates;
        NewJobs = (long)Math.Min(Math.Floor(h.LabourForce * Math.Max(0, h.Unemployment) / 100),
            Math.Round(NewGraduates * Math.Clamp(c.BusinessConfidence.Score / 100, 0, 1)));
        c.Accounts.Unemployment = Math.Max(0, c.Accounts.Unemployment - NewJobs * 100d / Math.Max(1, h.LabourForce));
        Disputes(c, hour, access);
    }
}
