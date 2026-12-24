namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

public sealed partial class EducationSystem
{
    private void Disputes(Country c, long hour, double access)
    {
        var prior = DisputeDays;
        DisputeDays = access < .7 ? prior + 1 : 0;
        Vote = Math.Round(Math.Clamp((access - .82) * 5 - Math.Min(2, DisputeDays * .5), -4, 1), 2);
        c.HappinessRating = Math.Clamp(c.HappinessRating + Vote * .5, 0, 100);
        Revision++;
        if (DisputeDays == 0)
        {
            Mediated = false;
            Bulletin = "Student attendance is above the protest threshold.";
            if (prior == 0) return;
            Bulletin = "Classes have resumed. Students and teachers ended the education dispute.";
        }
        else
        {
            Bulletin = $"Students protest restricted access. Attendance averaged {access:P1}.";
            if (c.GetMinister(CabinetPortfolio.Education) is { IsAppointed: true } minister)
            {
                MinisterHours = (int)Math.Ceiling(24 * minister.Competence);
                Bulletin += $" Education Minister {minister.Name} arranged extra classes for {MinisterHours} hours.";
            }
            if (DisputeDays >= 2)
            {
                StrikeHours = Mediated ? 0 : 6;
                Bulletin += Mediated ? " Teachers are observing the settlement." : " Teachers called a six-hour strike.";
                Bulletin += " The opposition challenges the government's education record.";
            }
            if (DisputeDays > 2 && DisputeDays % 7 != 0) return;
        }
        c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(hour)), "Education",
            DisputeDays == 0 ? "School access recovers" : "Students rally over education access", Bulletin);
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"schools/{Revision}";
        foreach (var name in new[] { "Balanced", "Primary", "Secondary", "Tertiary" })
            if (name != Priority)
                yield return new($"{key}/focus/{name}", name == "Balanced" ? "Restore proportional teacher allocation" :
                    $"Prioritize {name} / Reserve 6% of teachers for this level before distributing the rest", 0);
        NationalAccounts.ManagementOption Toggle(string id, string label, bool active, double amount) =>
            new($"{key}/{id}", $"{(active ? "Stop" : "Fund")} {label} / {(active ? "Save" : "Pay")} R{Cost(c, amount):N2} per active hour", 0);
        if (Recruiting || Teachers(c) < Required(c))
            yield return Toggle("hire", "teacher recruitment", Recruiting, 15000);
        yield return Toggle("scholarships", "student scholarships", Scholarships, 24000);
        yield return Toggle("research", "university research grants", Grants, 30000);
        var training = c.Accounts.Economy.Labour.Apprenticeships;
        yield return new($"{key}/training/{!training}", $"{(training ? "Stop" : "Fund")} vocational apprenticeships / R18,000 per hour shared with Labour", 0);
        var fee = Cost(c, 150000);
        if (DisputeDays >= 2 && !Mediated && c.Treasury.Balance >= fee)
            yield return new($"{key}/mediate", $"Settle teacher strike / Pay R{fee:N2} once / Restore classes during this dispute", fee);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        var parts = key.Split('/');
        switch (parts[2])
        {
            case "focus": Priority = parts[3]; break;
            case "hire": Recruiting = !Recruiting; break;
            case "scholarships": Scholarships = !Scholarships; break;
            case "research": Grants = !Grants; break;
            case "training": c.Accounts.Economy.Labour.Apprenticeships = !c.Accounts.Economy.Labour.Apprenticeships; break;
            case "mediate":
                StrikeHours = 0;
                Mediated = true;
                Bulletin = "Teachers accepted the settlement. Student complaints remain open until access improves.";
                break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Schools and universities", Levels(c).Select(l =>
            $"{l.Name} / Students {l.Demand:N0} / Places {l.Seats:N0} / Teachers {l.Teachers:N0} / Attendance {l.Access:P1}").ToArray());
        Group("Teaching and skills",
            $"Priority {Priority} / Teachers {Teachers(c):N0} of {Required(c):N0} / New hires {Hires:N0} / Recruitment {HiringHours} of 24 funded hours",
            $"Literacy {Literacy:P2} / Last review added {NewGraduates:N0} skilled workers and placed {NewJobs:N0} in jobs",
            $"Extra programmes and payroll R{HourlyCost(c):N2} per hour / Apprenticeships billed separately under Labour",
            "Recruitment stops at full staffing. Each hire stays on payroll at R2 per hour. Scholarships reduce attendance costs. Unpaid bills interrupt programmes.");
        Group("Research and innovation",
            $"Research {Research:N1} of 100 / Innovations {Innovations} / Annual GDP contribution R{ResearchOutput:N0}",
            $"Productivity factor {Productivity:P2} / Investor appeal change {InvestmentBonus:+0.00;-0.00;0} points",
            "University attendance, science funding, grants, universities and supercomputing centres drive research. Each 100 points adds science capacity and annual output.");
        Group("Education review",
            $"Student protest days {DisputeDays} / Teacher strike {StrikeHours} hours remaining / Extra classes {MinisterHours} hours / Vote impact {Vote:+0.00;-0.00;0} points",
            Bulletin);
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
