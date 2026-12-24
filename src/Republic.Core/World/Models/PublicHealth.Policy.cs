namespace Republic.Core.World.Models;

public sealed partial class PublicHealth
{
    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"care/{Revision}";
        NationalAccounts.ManagementOption Toggle(string id, string label, bool active, double amount) =>
            new($"{key}/{id}", $"{(active ? "Stop" : "Fund")} {label} / {(active ? "Save" : "Pay")} R{Cost(c, amount):N2} per active hour", 0);
        yield return Toggle("insurance", "public health insurance", Insurance, 40000);
        yield return Toggle("vaccines", "vaccination programme", Vaccination, 12000);
        if (Recruitment || Staff(c) < Required(c))
            yield return Toggle("staff", "health worker training", Recruitment, 20000);
        yield return Toggle("reserve", "emergency medicine reserve", Preparedness, 10000);
        if (ComplaintDays >= 2 && !HearingHeld)
            yield return new($"{key}/hearing", "Hold a public health hearing / Address the opposition demand / Recover 0.5 approval without resolving the shortage", 0);
        var cost = Cost(c, 200000);
        if (MedicineHours <= 96 && c.Treasury.Balance >= cost)
            yield return new($"{key}/medicine/{cost}", $"Buy 24 hours of medicine at normal demand / Pay R{cost:N2} now", cost);
    }

    internal string? Decide(Country c, string key)
    {
        var choice = Options(c).FirstOrDefault(o => o.Key == key);
        if (choice == null || (choice.Cost > 0 && !c.Treasury.TryWithdraw(choice.Cost))) return null;
        switch (key.Split('/')[2])
        {
            case "insurance": Insurance = !Insurance; break;
            case "vaccines": Vaccination = !Vaccination; break;
            case "staff": Recruitment = !Recruitment; break;
            case "reserve": Preparedness = !Preparedness; break;
            case "medicine": MedicineHours += 24; break;
            case "hearing":
                HearingHeld = true;
                c.HappinessRating = Math.Min(100, c.HappinessRating + .5);
                Bulletin = "Patients and opposition members presented their concerns at a public hearing. Care shortages remain under review.";
                c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds)),
                    "Healthcare", "Public hearing on healthcare access", Bulletin);
                break;
        }
        Revision++;
        return choice.Text;
    }

    internal object Report(Country c)
    {
        var e = c.Accounts.Economy;
        var facilities = e.Services(c).Single(s => s.Name == "Healthcare");
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Health services",
            $"Hospital capacity {facilities.Capacity:N0} residents / Demand {facilities.Demand:N0} / Staff {Staff(c):N0} of {Required(c):N0}",
            $"Health ministry R{c.MinistryBudget.HealthcareAllocation:N0} per quarter before austerity / Added programmes and salaries R{HourlyCost(c):N2} per hour",
            $"Medicine {MedicineHours:N1} hours at normal demand / Emergency stock {EmergencyHours:N1} of 48 hours / Vaccination coverage {Immunization:P1}",
            $"Workers recruited {Recruits:N0} / Training {TrainingHours} of 24 funded hours / Permanent staff cost R{Recruits * 2:N0} per hour",
            "Hospitals and upgrades expand capacity. Training stops at full staffing. Recruits stay on payroll at R2 per worker per hour.",
            "Insurance improves access. Emergency stocks cover medicine shortfalls automatically. Arrears interrupt programmes and regular deliveries.");
        Group("Population health",
            $"Disease burden {Burden:P1} / Workforce productivity factor {Productivity:P2} / Life expectancy {c.Accounts.LifeExpectancy:N2} years",
            $"Last day / Care needs met {DailyCoverage:P1} / Births {Births:N0} / Deaths {Deaths:N0} / Vote impact {Vote:+0.00;-0.00;0} points",
            $"{(Emergency ? "Emergency" : "Service review")} / Consecutive complaint days {ComplaintDays} / Staff redeployment {MobilizedHours} hours remaining",
            Bulletin);
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
