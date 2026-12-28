namespace Republic.Core.World.Models;

using Republic.Core.Economy.Businesses.Models;

public sealed class IndustryAccount
{
    public string Name { get; init; } = "";
    public int InitialFirms { get; init; }
    public double InformalShare { get; set; }
    public int Firms { get; set; }
    public int Opened { get; set; }
    public int Bankrupt { get; set; }
    public int TaxAdjustment { get; set; }
    public double Unpaid { get; set; }
    public double Recovered { get; set; }
    public double Loans { get; set; }
    public double ForeignCapital { get; set; }
    public double Inflow { get; set; }
    public double Flight { get; set; }
    public double Defaults { get; set; }
    public double NewLoans { get; set; }
    public double Interest { get; set; }
    public double PrincipalPaid { get; set; }
    public double JobsPerFirm { get; init; }
    public int Informal => (int)Math.Round(Firms * InformalShare);
    public double Rate(Country c) => Math.Clamp(c.TaxPolicy.CorporateTaxRate + TaxAdjustment / 100d, 0, .6);
}

// Sector totals represent the domestic business population. Named investors retain their own records.
public sealed partial class PrivateEconomy
{
    public string Commissioner { get; set; } = "";
    public long AppointmentTerm { get; set; } = -1;
    public bool Enforcement { get; set; }
    public long NextAudit { get; set; }
    public double AuditReceipts { get; set; }
    public double LastInvestmentBenchmark { get; set; } = 50;
    public string LastReview { get; set; } = "";
    public List<IndustryAccount> Industries { get; init; } =
    [
        Sector("Agriculture", 3200, .45, 8),
        Sector("Manufacturing", 2100, .18, 32),
        Sector("Technology", 1400, .12, 15),
        Sector("Resources", 800, .20, 41),
        Sector("Services", 4500, .35, 10)
    ];

    private static IndustryAccount Sector(string name, int firms, double informal, int jobs) => new()
    {
        Name = name, Firms = firms, InitialFirms = firms, InformalShare = informal,
        Loans = firms * 50000d, ForeignCapital = firms * 25000d, JobsPerFirm = jobs
    };

    public double HourlyBudget => Enforcement ? 12000 : 0;
    private bool Auditor => Commissioner == "Amina Bello";
    private bool Registrar => Commissioner == "Daniel Obi";
    private double CollectionEffort => (Auditor ? .09 : Registrar ? .04 : 0) + (Enforcement ? .07 : 0);

    public double LendingRate(Country c, IndustryAccount s) => Math.Round(
        c.CentralBank.BenchmarkInterestRate + c.Accounts.Economy.Banking.Spread + 2 + s.InformalShare * 4 +
        Math.Max(0, c.InflationRate - 4) * .25 + Math.Min(6, s.Defaults / Math.Max(1, s.Loans) * 100), 2);

    public double Compliance(Country c, IndustryAccount s) => Math.Clamp(.96 + CollectionEffort -
        c.CorruptionIndex * .002 - c.Accounts.Economy.Revenue.Pressure * .25 - Math.Max(0, s.Rate(c) - .2) * 1.6 -
        Math.Max(0, c.TaxPolicy.IncomeTaxRate - .25) * .6, .25, .995);

    private double Weight(IndustryAccount s) => s.Firms * s.JobsPerFirm;
    private double Share(IndustryAccount s) => Weight(s) / Math.Max(1, Industries.Sum(Weight));
    public double PayrollCoverage(Country c) => Industries.Sum(s => Share(s) * (1 - s.InformalShare) * Compliance(c, s));
    public double EffectiveTax(Country c) => Industries.Sum(s => Share(s) * (1 - s.InformalShare) * Compliance(c, s) * s.Rate(c));
    public double AverageLoanRate(Country c) => Industries.Sum(s => Share(s) * LendingRate(c, s));

    internal void Assess(Country c, double hourlyProfit)
    {
        foreach (var s in Industries)
        {
            // Only evasion on registered profits is collectible through a later audit.
            var unpaid = hourlyProfit * Share(s) * (1 - s.InformalShare) * s.Rate(c) * (1 - Compliance(c, s));
            s.Unpaid += Math.Round(unpaid, 2);
        }
    }

    public double Attraction(Country c) => Math.Clamp(50 - c.Accounts.Economy.Revenue.Pressure * 35 + c.Accounts.Economy.Ecology.Investment(c) + (c.Accounts.Economy.Transport.Measure(c).Productivity - 1) * 100 + c.Accounts.Economy.Safety.InvestmentEffect + c.Accounts.Economy.Schools.InvestmentBonus + (c.BusinessConfidence.Score - 60) * .3 +
        (c.BaselineStability - 50) * .25 - (c.CorruptionIndex - 25) * .35 -
        (c.TaxPolicy.CorporateTaxRate - .2) * 85 - (AverageLoanRate(c) - 8) * 1.4, 0, 100);

    internal void AdvanceDay(Country c, OperatingStatement statement, double benchmark)
    {
        LastInvestmentBenchmark = benchmark;
        var appeal = Attraction(c);
        var jobs = 0d;
        var netInvestment = 0d;
        var priorJobs = Industries.Sum(Weight);
        var realEstate = c.Accounts.Economy.Property.Measure(c);
        var space = Math.Min(1d, realEstate.Shops / Math.Max(1d, realEstate.Firms));
        foreach (var s in Industries)
        {
            var rate = LendingRate(c, s);
            var tax = s.Rate(c);
            var international = c.GlobalBusinesses?.Count(b => b.Status == GlobalBusinessDecisionStatus.Accepted &&
                string.Equals(b.Industry, s.Name, StringComparison.OrdinalIgnoreCase)) ?? 0;
            var advantage = appeal - benchmark + international * 2 - s.TaxAdjustment * 1.5;
            s.Inflow = Math.Round(Math.Max(0, advantage + 3) * s.Firms * 7);
            s.Flight = Math.Min(s.ForeignCapital, Math.Round(Math.Max(0, 2 - advantage) * s.Firms * 8));
            s.ForeignCapital += s.Inflow - s.Flight;
            netInvestment += s.Inflow - s.Flight;

            var stress = c.Accounts.Economy.Commodities.IndustryStress(s.Name) + c.Accounts.Economy.Labour.WagePressure * .004 + Math.Max(0, rate - 9) * .0004 + Math.Max(0, tax - .22) * .035 +
                Math.Max(0, .94 - statement.Capacity) * .02 + (c.Accounts.Economy.Arrears > 0 ? .002 : 0);
            s.Interest = Math.Round(s.Loans * rate / 36000, 2);
            s.PrincipalPaid = Math.Round(s.Loans / 180, 2);
            var banks = c.Accounts.Economy.Banking;
            var distress = banks.Banks.Sum(b => b.Share * (b.Pending > 0 ? .035 : b.Run ? .005 : 0));
            s.Defaults = Math.Round(Math.Min(s.Loans - s.PrincipalPaid,
                s.Loans * (.0003 + stress * .4 + distress) * (banks.Prudent ? .65 : 1)), 2);
            var access = Math.Clamp((18 - rate) / 10, .05, 1.3) * (1 - s.InformalShare);
            s.NewLoans = banks.Lend(Math.Round(s.Firms * 450 * access * statement.Credit * space));
            s.Loans = Math.Max(0, s.Loans + s.NewLoans - s.PrincipalPaid - s.Defaults);

            s.Opened = (int)Math.Round((s.NewLoans + s.Inflow) / 180000 + s.Firms * .00045);
            s.Bankrupt = Math.Min(s.Firms, (int)Math.Round(s.Firms * (.001 + stress) + s.Flight / 300000));
            s.Firms += s.Opened - s.Bankrupt;
            jobs += (s.Opened - s.Bankrupt) * s.JobsPerFirm;
            s.InformalShare = Math.Clamp(s.InformalShare + (tax - .2) * .04 +
                (c.CorruptionIndex - 25) * .00004 - (Registrar ? .005 : 0) - (c.Accounts.Economy.Revenue.Registration && c.Accounts.Economy.Arrears <= 0 ? .008 : 0) - (Enforcement ? .001 : 0), .03, .8);
        }
        var output = Math.Round(jobs * 12000 + netInvestment * .12);
        if (output != 0) c.Accounts.Book(c, "Business openings, closures and investment", 0, output);
        c.Accounts.Unemployment = Math.Clamp(c.Accounts.Unemployment - jobs * 100 / Math.Max(1, (double)c.Accounts.Economy.People.Workforce(c.Profile.Population)), 0, 100);
        var pressure = Math.Clamp(jobs / Math.Max(1, priorJobs) * 60, -2, 1);
        c.HappinessRating = Math.Clamp(c.HappinessRating + pressure, 0, 100);
        LastReview = $"Net jobs {jobs:+#,0;-#,0;0} / Annual output R{output:+#,0;-#,0;0} / Approval {pressure:+0.##;-0.##;0}";
    }
}
