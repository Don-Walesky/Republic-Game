namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;

public sealed record OperatingStatement(long Hour, double Income, double Corporate, double Duties,
    double Firms, double Programs, double Ministries, double Debt, double Credit, double Capacity,
    double InfrastructureTax, double Sales, double Purchases)
{
    public double Electricity { get; init; }
    public double Fares { get; init; }
    public double Tourism { get; init; }
    public double PropertyTax { get; init; }
    public TaxBreakdown? AdditionalTaxes { get; init; }
    public double Gross => (AdditionalTaxes?.Total ?? 0) + Income + Corporate + Duties + Firms + Programs + PropertyTax + Tourism + Fares + Electricity;
    public double Spending => Ministries + Debt;
    public double Net => Math.Round(Gross - Spending, 2);
}

// Active presidency time is separate from the legacy simulation calendar.
public sealed partial class OfficeEconomy
{
    private const int Hour = 3600;
    private const int QuarterHours = 90 * 24;
    public ProcurementOffice Procurement { get; init; } = new();
    public FiscalPlan Plan { get; init; } = new();
    public RevenueService Revenue { get; init; } = new();
    public PopulationPolicy People { get; init; } = new();
    public EnvironmentOffice Ecology { get; init; } = new();
    public Agriculture Farms { get; init; } = new();
    public ElectricGrid Grid { get; init; } = new();
    public TransportSystem Transport { get; init; } = new();
    public PublicSafety Safety { get; init; } = new();
    public EducationSystem Schools { get; init; } = new();
    public PublicHealth Care { get; init; } = new();
    public PropertyMarket Property { get; init; } = new();
    public BankingSystem Banking { get; init; } = new();
    public CapitalMarket Exchange { get; init; } = new();
    public SovereignCredit CreditOffice { get; init; } = new();
    public CommodityEconomy Commodities { get; init; } = new();
    public LabourMarket Labour { get; init; } = new();
    public PrivateEconomy Market { get; init; } = new();
    public double Arrears { get; set; }
    public double Receipts { get; set; }
    public double Paid { get; set; }
    public double ExportSales { get; set; }
    public double ImportPurchases { get; set; }
    public double LastCashChange { get; set; }
    public List<OperatingStatement> Statements { get; init; } = [];
    public long? BasePopulation { get; set; }
    public double UrbanShare { get; set; } = .48;
    public long BirthsLessDeaths { get; set; }
    public long NetMigration { get; set; }
    public long RuralToUrban { get; set; }
    public long LastMeeting { get; set; } = -1;
    public string LastDecision { get; set; } = "";

    internal static void Trade(Country seller, Country buyer, double price)
    {
        seller.Accounts.Economy.ExportSales += price;
        buyer.Accounts.Economy.ImportPurchases += price;
    }

    public static void Advance(Country c, long checkpoint, IEnumerable<Country>? peers = null, int blockedPartners = 0)
    {
        var played = c.History.Career.PlayedSeconds;
        if (checkpoint <= played) return;
        var economy = c.Accounts.Economy;
        // Start from the saved play clock. Upgrading an old save never pays historical hours.
        for (var hour = played / Hour + 1; hour <= checkpoint / Hour; hour++)
        {
            var at = hour * Hour;
            NationalAccounts.Advance(c, at - 1);
            if (c.Profile.Population > 0) economy.CloseHour(c, hour, peers);
            else if (economy.CreditOffice.Due > 0 || economy.CreditOffice.Defaulted || c.Debt.InfrastructurePrincipal > 0) economy.CreditOffice.Settle(c, hour, 0);
            NationalAccounts.Advance(c, at);
            if (c.Profile.Population > 0 && hour % 6 == 0) economy.Commodities.Produce(c, hour, peers, blockedPartners);
            if (c.Profile.Population > 0 && economy.Farms.LoanHours > 0 && --economy.Farms.LoanHours == 0)
                economy.Farms.Revision++;
        }
        NationalAccounts.Advance(c, checkpoint);
    }

    internal sealed record Service(string Name, double Demand, double Capacity)
    {
        public double Coverage => Demand <= 0 ? 1 : Math.Clamp(Capacity / Demand, 0, 1);
    }

    internal Service[] Services(Country c)
    {
        var n = c.Profile.Population;
        var initial = BasePopulation ?? n;
        var budget = c.MinistryBudget;
        double Units(params DevelopmentProjectType[] types) => c.Projects
            .Where(p => p.Completed && types.Contains(p.ProjectType)).Sum(p => p.Condition / 100d);
        double Funding(double amount, double baseline) => Math.Clamp(1 + .25 * (amount / baseline - 1), .75, 1.25);
        var publicWorks = Funding(budget.InfrastructureAllocation, 600_000_000);
        return [
            new("Urban housing", n * UrbanShare, initial * .45 + Property.Homes * 4d + 120000 * Units(DevelopmentProjectType.Housing)),
            new("School places", People.Young(n), Schools.SeatCapacity(c)),
            new("Healthcare", n, (initial * .92 + 350000 * Units(DevelopmentProjectType.TeachingHospital) +
                160000 * Units(DevelopmentProjectType.HospitalUpgrade)) * Funding(budget.HealthcareAllocation, 400_000_000)),
            new("Power", n * (.8 + .5 * UrbanShare), (initial * .96 + 500000 * Units(DevelopmentProjectType.PowerPlant,
                DevelopmentProjectType.RenewableEnergy, DevelopmentProjectType.Gas, DevelopmentProjectType.Hydro, DevelopmentProjectType.Solar, DevelopmentProjectType.Wind, DevelopmentProjectType.Nuclear) + 180000 * Units(DevelopmentProjectType.GridUpgrade)) * publicWorks),
            new("Road access", n * (.65 + .8 * UrbanShare), (initial * .97 + 300000 * Units(DevelopmentProjectType.Road,
                DevelopmentProjectType.HighSpeedRail) + 120000 * Units(DevelopmentProjectType.RoadUpgrade)) * publicWorks),
            new("Clean water", n, (initial * .94 + 240000 * Units(DevelopmentProjectType.Water,
                DevelopmentProjectType.IrrigationDam)) * publicWorks)
        ];
    }

    internal QuarterlyForecast Forecast(Country c)
    {
        var estimate = Quote(c, 0);
        return new(Math.Round((estimate.Gross - Farms.Repayment) * QuarterHours + Farms.Repayment * Farms.LoanHours, 2),
            c.MinistryBudget.TotalQuarterlyExpenditures * CreditOffice.BudgetFactor + c.Debt.QuarterlyDebtService + (Market.HourlyBudget + Labour.Measure(c).HourlyCost + Care.HourlyCost(c) + Schools.HourlyCost(c) + Safety.HourlyCost(c) + Transport.HourlyCost + Grid.HourlyCost + Farms.HourlyCost + Ecology.HourlyCost + People.HourlyCost(c.Profile.Population) + Revenue.Cost) * QuarterHours);
    }

    private OperatingStatement Quote(Country c, long hour)
    {
        var capacity = Services(c).Average(s => s.Coverage);
        var credit = Math.Clamp(1 + (8 - Market.AverageLoanRate(c)) * .025 +
            (c.BusinessConfidence.Score - 65) / 500 - Math.Max(0, c.InflationRate - 4) * .01, .4, 1.25);
        var household = Labour.Measure(c);
        var duty = Farms.BlendedDuty(c);
        var flow = Transport.Measure(c);
        var productivity = flow.Productivity * (.7 + .3 * capacity) * Commodities.SupplyFactor * Labour.Productivity(c, household);
        var employment = Math.Clamp((100 - household.Unemployment) / 72, 0, 1.25);
        var population = household.LabourForce / Math.Max(1, .6 * (BasePopulation ?? c.Profile.Population));
        var wage = .15 * (1 + .35 * (Labour.MinimumWage / 1200 - 1)) * Revenue.Payroll(c) * Market.PayrollCoverage(c) * employment * Math.Clamp(population, .75, 1.25);
        var profits = .10 * Market.EffectiveTax(c) * credit * (1 - Labour.WagePressure * .25);
        double PerHour(double quarterly) => Math.Round(quarterly / QuarterHours, 2);
        // GDP is annual. Apply the existing wage and profit shares to one quarter of it.
        var output = Math.Max(0, c.GDP - Market.ForeignOutput) / 4 * productivity;
        return new OperatingStatement(hour, PerHour(output * wage), PerHour(output * profits) + Market.ForeignTax(c),
            PerHour(c.QuarterlyImports * duty) + Math.Round(flow.Cargo * duty * .05, 2), PerHour(QuarterlyForecast.BusinessTaxes(c)),
            PerHour(c.AdditionalQuarterlyRevenue) + Commodities.HourlyRoyalties + Farms.Repayment + Ecology.HourlyTax, PerHour(c.MinistryBudget.TotalQuarterlyExpenditures * CreditOffice.BudgetFactor) + Market.HourlyBudget + household.HourlyCost + Care.HourlyCost(c) + Schools.HourlyCost(c) + Safety.HourlyCost(c) + Transport.HourlyCost + Grid.HourlyCost + Farms.HourlyCost + Ecology.HourlyCost + People.HourlyCost(c.Profile.Population) + Revenue.Cost,
            PerHour(c.Debt.QuarterlyDebtService), credit, capacity,
            PerHour(c.Accounts.ProjectOutput / 4 * productivity * (wage + profits)), ExportSales, ImportPurchases)
            { AdditionalTaxes = Revenue.Assess(c, output, credit), PropertyTax = Property.Measure(c).HourlyTax, Tourism = flow.Tax, Fares = flow.Bus * Transport.Fare, Electricity = Grid.HourlyBills };
    }

    private void CloseHour(Country c, long hour, IEnumerable<Country>? peers)
    {
        BasePopulation ??= c.Profile.Population;
        var statement = Quote(c, hour);
        var hourlyProfit = Math.Max(0, c.GDP - Market.ForeignOutput) / 4 * (.7 + .3 * statement.Capacity) * .10 * statement.Credit *
            Transport.Measure(c).Productivity * Commodities.SupplyFactor * Labour.Productivity(c, Labour.Measure(c)) * (1 - Labour.WagePressure * .25) / QuarterHours;
        Market.Assess(c, hourlyProfit);
        Market.ForeignTax(c, settle: true);
        var gross = Math.Round(statement.Gross, 2);
        var due = Math.Round(statement.Spending + Arrears, 2);
        LastCashChange = Math.Max(-c.Treasury.Balance, Math.Round(gross - due, 2));
        var paid = gross - LastCashChange;
        if (LastCashChange > 0) c.Treasury.Deposit(LastCashChange);
        else if (LastCashChange < 0) c.Treasury.Withdraw(-LastCashChange);
        Arrears = Math.Round(due - paid, 2);
        // Interest is the last operating expense paid. Outstanding bills carry forward once.
        CreditOffice.Settle(c, hour, Math.Min(Arrears, statement.Debt));
        Property.Receipts += statement.PropertyTax;
        Safety.TourismReceipts += statement.Tourism;
        Revenue.Receipts += statement.AdditionalTaxes!.Total;
        Revenue.Review(c, statement);
        Plan.Close(c, statement, paid);
        Receipts += gross;
        Paid += paid;
        Statements.Insert(0, statement);
        if (Statements.Count > 24) Statements.RemoveAt(24);
        ExportSales = ImportPurchases = 0;
        foreach (var investor in c.PrivateInvestors.Where(i => i.InvestorType != "ForeignDirectInvestor"))
            investor.CapitalCapacity = Math.Max(0, investor.CapitalCapacity * (1 + (statement.Credit - 1) / 1000));
        Care.CloseHour(c, hour);
        Schools.CloseHour(c, hour);
        Safety.CloseHour(c, hour);
        Labour.CloseHour(c, hour * Hour);
        if (hour % 24 == 0)
        {
            PopulationDay(c, statement);
            Transport.ReviewJobs(c);
            var benchmark = peers?.Where(p => p.Id != c.Id && p.Profile.Population > 0)
                .Select(p => p.Accounts.Economy.Market.Attraction(p)).DefaultIfEmpty(50).Average() ?? 50;
            Banking.OpenDay(c, hour);
            Market.AdvanceDay(c, statement, benchmark);
            Banking.CloseDay(c);
            Market.ReviewInvestments(c, peers, hour);
            Property.Review(c, hour);
            Exchange.Close(c, peers, hour);
        }
    }

    private void PopulationDay(Country c, OperatingStatement statement)
    {
        var n = c.Profile.Population;
        BirthsLessDeaths = Care.Births - Care.Deaths;
        var pressure = Property.Measure(c).Pressure;
        NetMigration = (long)Math.Round(n * Math.Clamp((statement.Capacity - .94) * .12 +
            (statement.Credit - 1) * .03 + (28 - c.Accounts.Unemployment) * .0005 +
            (c.HappinessRating - 50) * .00015 - pressure * .01, -.025, .025) / 360);
        NetMigration = People.Update(c, People.Admit(NetMigration, false) + Labour.MoveWorkers(c));
        var next = Math.Max(1, n + BirthsLessDeaths + NetMigration);
        RuralToUrban = (long)Math.Round(next * (1 - UrbanShare) * (People.RuralSupport && Arrears <= 0 ? .015 : .03) / 360);
        UrbanShare = Math.Clamp(UrbanShare + RuralToUrban / (double)next, .1, .95);
        c.Profile = c.Profile with { Population = next };
        c.Accounts.Unemployment = Math.Clamp(c.Accounts.Unemployment + (1 - statement.Credit) * .4 +
            (.94 - statement.Capacity) * .2 + (1 - Commodities.PowerCoverage) * .15, 0, 100);
        c.HappinessRating = Math.Clamp(c.HappinessRating + (statement.Capacity - .95) * 5 -
            (Arrears > 0 ? 1 : 0) - pressure, 0, 100);
    }
}
