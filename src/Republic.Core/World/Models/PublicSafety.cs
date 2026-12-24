namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;

public sealed partial class PublicSafety
{
    public bool Rehabilitation { get; set; }
    public bool Oversight { get; set; }
    public bool CommunityPolicing { get; set; }
    public int AcademyHours { get; set; }
    public int InvestigationHours { get; set; }
    public string Finding { get; set; } = "No public integrity review completed.";
    public double Independence { get; set; } = new Constitution().JudicialIndependenceRating;
    public double OrganizedCrime { get; set; } = 18;
    public double Inequality { get; set; }
    public long PendingCases { get; set; }
    public long Prisoners { get; set; }
    public long Incidents { get; set; }
    public long Referrals { get; set; }
    public long Heard { get; set; }
    public long Admissions { get; set; }
    public long Released { get; set; }
    public long Rehabilitated { get; set; }
    public long Revision { get; set; }
    public int FundedHours { get; set; }
    public int ReviewHours { get; set; }
    public int PreventionHours { get; set; }
    public int RehabilitationHours { get; set; }
    public int OversightHours { get; set; }
    public int ComplaintDays { get; set; }
    public int OutreachHours { get; set; }
    public bool HearingHeld { get; set; }
    public string Bulletin { get; set; } = "First review after 24 active hours.";
    public double Vote { get; set; }
    public double InvestmentEffect { get; set; }
    public double TourismReceipts { get; set; }

    private static double Scale(Country c) => Math.Max(.01, c.Profile.Population / 10000000d);
    private static double InitialScale(Country c) =>
        Math.Max(.01, (c.Accounts.Economy.BasePopulation ?? c.Profile.Population) / 10000000d);
    private static double Units(Country c, DevelopmentProjectType kind) =>
        c.Projects.Where(s => s.Completed && s.ProjectType == kind).Sum(s => s.Condition / 100d);
    private static long CourtCapacity(Country c) => (long)Math.Ceiling(150 * InitialScale(c) + 90 * Units(c, DevelopmentProjectType.Courthouse));
    private static long Beds(Country c) => (long)Math.Ceiling(3000 * InitialScale(c) + 1200 * Units(c, DevelopmentProjectType.CorrectionalCentre));
    private static double Coverage(Country c) => c.PoliceForce.IsEstablished ?
        Math.Clamp((c.PoliceForce.OfficerCount + 1800 * Units(c, DevelopmentProjectType.PoliceStation)) /
            (32000 * Scale(c)), 0, 1) : 0;
    internal double HourlyCost(Country c) => Math.Round(c.PoliceForce.QuarterlyFunding / 2160 +
        (Oversight ? 14000 : 0) + (CommunityPolicing ? 18000 : 0) + (Rehabilitation ? 10000 : 0), 2);
    internal double Tourism(Country c) => c.Accounts.Economy.Transport.Measure(c).Tax;
    internal double VisitorDemand(Country c) => Math.Max(0, c.GDP) / 8640 * .001 / 50 *
        (1 - c.PoliceForce.CrimeRateIndex / 100) * (1 - OrganizedCrime / 150);

    internal void CloseHour(Country c, long hour)
    {
        ReviewHours++;
        if (c.Accounts.Economy.Arrears <= 0)
        {
            FundedHours++;
            if (CommunityPolicing || OutreachHours > 0) PreventionHours++;
            if (Rehabilitation) RehabilitationHours++;
            if (Oversight) OversightHours++;
            if (AcademyHours > 0 && --AcademyHours == 0)
            {
                c.PoliceForce.ExpandForce(500, 1000000);
                Revision++;
            }
            if (InvestigationHours > 0 && --InvestigationHours == 0)
            {
                var reduction = Math.Min(c.CorruptionIndex, Math.Round(Independence * .4, 2));
                c.AdjustCorruption(-reduction, "Independent public integrity investigation");
                Finding = $"Bureau inquiry concluded. Corruption fell by {reduction:N2} points.";
                c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Public safety",
                    "Investigative bureau reports to the courts", Finding);
                Revision++;
            }
        }
        if (OutreachHours > 0) OutreachHours--;
        if (hour % 24 != 0) return;
        Review(c, hour);
        FundedHours = ReviewHours = PreventionHours = RehabilitationHours = OversightHours = 0;
    }

    private void Review(Country c, long hour)
    {
        var economy = c.Accounts.Economy;
        var police = c.PoliceForce;
        var household = economy.Labour.Measure(c);
        var paid = FundedHours / (double)ReviewHours;
        var prevention = PreventionHours / (double)ReviewHours;
        var treatment = RehabilitationHours / (double)ReviewHours;
        var independent = OversightHours / (double)ReviewHours;
        var reach = Coverage(c) * (.45 + .55 * paid);
        var courts = CourtCapacity(c);
        var crowding = Math.Max(0, Prisoners / (double)Beds(c) - 1);
        // Material disadvantage proxy, not a measured Gini coefficient.
        var gap = 1 - (economy.Labour.Welfare && economy.Arrears <= 0 ? 180 : 0) / Math.Max(1, household.TakeHome);
        Inequality = Math.Clamp(household.Unemployment * gap + Math.Max(0, economy.Property.Measure(c).Burden - .4) * 40, 0, 100);
        Independence = Math.Clamp(Independence + independent * .25 - (1 - paid) * .2 -
            Math.Max(0, c.CorruptionIndex - 40) * .003, 1, 10);
        var justice = Independence / 10;
        var pressure = household.Unemployment * .35 + household.Poverty * .22 + Inequality * .18 +
            (1 - economy.Schools.Literacy) * 24 + c.CorruptionIndex * .16 +
            (1 - paid) * 12 + Math.Max(0, 60 - c.BaselineStability) * .15 + Math.Min(8, crowding * 6) + Math.Min(10, PendingCases / (double)courts) -
            reach * 9 - justice * 6 - prevention * 6 + Math.Min(5, (Released - Rehabilitated) / (10 * Scale(c)));
        OrganizedCrime = Math.Clamp(OrganizedCrime * .8 + .2 * (pressure + c.CorruptionIndex * .3 -
            (c.InvestigativeBureau.IsCommissioned ? 8 : 0)), 0, 100);
        police.CommunityPressure = Math.Clamp(.6 * police.CommunityPressure + .4 * (pressure + OrganizedCrime * .2), -10, 65);
        var crime = police.CrimeRateIndex;
        Incidents = (long)Math.Round(Scale(c) * crime * 14);
        Referrals = (long)Math.Round(Incidents * reach * (.25 + police.CommunityTrustScore / 400));
        PendingCases += Referrals;
        Heard = Math.Min(PendingCases, (long)Math.Floor(courts * paid * (.6 + justice * .4)));
        PendingCases -= Heard;
        Admissions = (long)Math.Round(Heard * .3);
        Released = Math.Min(Prisoners, (long)Math.Ceiling(Prisoners / 90d));
        Rehabilitated = (long)Math.Round(Released * treatment * .75);
        Prisoners += Admissions - Released;
        police.CommunityTrustScore = Math.Clamp(police.CommunityTrustScore + prevention + independent +
            (35 - crime) * .04 - Math.Min(3, crowding), 0, 100);
        InvestmentEffect = Math.Clamp((35 - crime) * .2 + (20 - OrganizedCrime) * .1, -12, 5);
        c.BusinessConfidence.Score = Math.Clamp(c.BusinessConfidence.Score + InvestmentEffect * .2, 0, 100);
        Vote = Math.Clamp(Math.Round((35 - crime) * .08 + (police.CommunityTrustScore - 70) * .02, 2), -4, 2);
        c.HappinessRating = Math.Clamp(c.HappinessRating + Vote * .5, 0, 100);
        Revision++;
        Respond(c, hour, crime >= 45 || PendingCases > courts * 3 || Prisoners > Beds(c));
    }

    private void Respond(Country c, long hour, bool strained)
    {
        var prior = ComplaintDays;
        ComplaintDays = strained ? prior + 1 : 0;
        if (!strained)
        {
            HearingHeld = false;
            Bulletin = "Public safety services are within operating limits.";
            if (prior == 0) return;
            Bulletin = "Resident groups closed their petition after conditions improved.";
        }
        else
        {
            Bulletin = "Residents petition the government over crime or justice delays.";
            if (c.GetMinister(CabinetPortfolio.Interior) is { IsAppointed: true } minister)
            {
                OutreachHours = (int)Math.Ceiling(24 * minister.Competence);
                Bulletin += $" Interior Minister {minister.Name} arranged {OutreachHours} hours of community outreach.";
            }
            if (ComplaintDays >= 2 && !HearingHeld) Bulletin += " The opposition demands a public hearing.";
            if (ComplaintDays > 2 && ComplaintDays % 7 != 0) return;
        }
        c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Public safety",
            strained ? "Residents call for action on public safety" : "Public safety improves", Bulletin);
    }
}
