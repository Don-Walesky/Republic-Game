namespace Republic.Core.Networking;

using Republic.Core.Cabinet.Models;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    // Finance and Infrastructure have competitive nominations in CabinetAgenda.
    private static readonly Dictionary<CabinetPortfolio, string> Nominees = new()
    {
        [CabinetPortfolio.Defense] = "Binta Yusuf",
        [CabinetPortfolio.ForeignAffairs] = "Efe Ekanem",
        [CabinetPortfolio.Interior] = "Isa Musa",
        [CabinetPortfolio.Health] = "Ada Eze",
        [CabinetPortfolio.Education] = "Femi Ojo",
        [CabinetPortfolio.OilAndGas] = "Nengi George",
        [CabinetPortfolio.Resources] = "Luka Danjuma"
    };

    private IEnumerable<object> DomesticReport(Country c)
    {
        var day = (_currentClock.SimulationTime ?? c.FoundingTime).DayNumber;
        var h = c.History;
        yield return new { section = "Districts", text = $"Day {day} / Two personal meetings per day, including district visits. Audit due: {h.AuditDueDay?.ToString() ?? "none"}" };
        for (var i = 0; i < h.Districts.Count && i < NationalHistory.Stories.Length; i++)
        {
            var d = h.Districts[i];
            var s = NationalHistory.Stories[i];
            var message = d.Decision == "" ? s.Request : d.Ending != "" ? d.Ending :
                day < d.ReturnDay ? $"Report due day {d.ReturnDay}" :
                (d.Decision == "fund" ? s.FirstReport : s.SecondReport) + " " + s.Resolution;
            yield return new { section = "Districts", text = $"{s.Name} / {s.Citizen} / Trust {d.Trust}% / {message}" };
        }
        yield return new { section = "Works", text = $"Annual project output R{c.Accounts.ProjectOutput:N0} / GDP R{c.GDP:N0} / HDI {c.Accounts.Index(c):F6} / Unemployment {c.Accounts.Unemployment:F2}% / Life expectancy {c.Accounts.LifeExpectancy:F2} years" };
        yield return new { section = "Works", text = "Every 12 active hours, missed maintenance costs 10 condition points and 10% of original annual output. Restoration costs twice the missed fees." };
        foreach (var line in NationalAccounts.AssetReports(c))
            yield return new { section = "Works", text = line };
        foreach (var p in c.Projects.Where(p => p.IsActive))
            yield return new { section = "Works", text = $"{p.Name} / {Math.Ceiling(NationalAccounts.Remaining(c, p) / 60d)} active minutes left" };
        foreach (var w in NationalAccounts.Catalogue.Where(w => w.Missing(c) != ""))
            yield return new { section = "Works", text = $"{w.Model.Name} requires {w.Missing(c)}" };
        foreach (var w in NationalAccounts.Catalogue.Where(w => !w.Staffed(c)))
            yield return new { section = "Works", text = $"{w.Model.Name} requires {w.Minister}" };
    }

    private IEnumerable<OfficeAction> DomesticActions(Country c)
    {
        foreach (var o in CivicEconomy.Offers.Where(o => !c.History.Enterprise.Decisions.ContainsKey(o.Key)))
        {
            if (c.Treasury.Balance >= o.Cost)
                yield return Offer(c, "Enterprise", "home-sign",
                    $"{o.Sponsor} / {o.Terms} R{o.Cost:N0} / Output {o.Output:+#,0;-#,0;0} / Approval {o.Approval:+0;-0;0} / Stability {o.Stability:+0;-0;0} / Corruption {o.Influence:+0;-0;0}", o.Key);
            if (c.Treasury.Balance >= o.Cost + 15000)
                yield return Offer(c, "Enterprise", "home-safeguard",
                    $"{o.Sponsor} / Sign with oversight for R{o.Cost + 15000:N0} / Prevent corruption increases, gain one extra approval", o.Key);
            yield return Offer(c, "Enterprise", "home-decline", $"Decline {o.Sponsor} / {o.Aim} / -0.5 approval", o.Key);
        }
        foreach (var (portfolio, name) in Nominees)
            if (c.GetMinister(portfolio)?.IsAppointed != true)
                yield return Offer(c, "Cabinet", "home-appoint", $"Appoint {name} / {portfolio} / 85% competence", portfolio.ToString());
        foreach (var option in c.Accounts.Economy.Procurement.Options(c))
            yield return Offer(c, "Procurement", "home-procure", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Plan.Options(c))
            yield return Offer(c, "Budget", "home-budget", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Revenue.Options(c))
            yield return Offer(c, "Taxation", "home-tax", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.People.Options(c))
            yield return Offer(c, "Population", "home-people", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Ecology.Options(c))
            yield return Offer(c, "Environment", "home-eco", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Farms.Options(c))
            yield return Offer(c, "Agriculture", "home-farm", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Grid.Options(c, World.Countries, id => Embargoed(c.Id, id)))
            yield return Offer(c, "Grid", "home-grid", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Transport.Options(c))
            yield return Offer(c, "Transport", "home-transport", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Safety.Options(c))
            yield return Offer(c, "Safety", "home-safety", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Schools.Options(c))
            yield return Offer(c, "Education", "home-schools", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Care.Options(c))
            yield return Offer(c, "Healthcare", "home-care", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Property.Options(c))
            yield return Offer(c, "Housing", "home-property", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Banking.Options(c))
            yield return Offer(c, "Banking", "home-bank", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Exchange.Options(c, World.Countries, id => Embargoed(c.Id, id)))
            yield return Offer(c, "Exchange", "home-exchange", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.CreditOffice.Options(c))
            yield return Offer(c, "Debt", "home-debt", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Commodities.Options(c))
            yield return Offer(c, "Commodities", "home-commodity", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Labour.Options(c))
            yield return Offer(c, "Labour", "home-labour", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Market.Options(c))
            yield return Offer(c, "Business", "home-market", option.Text, option.Key);
        foreach (var option in c.Accounts.Economy.Options(c))
            yield return Offer(c, "Revenue", "home-economy", option.Text, option.Key);
        foreach (var option in NationalAccounts.Management(c))
            yield return Offer(c, option.Key.StartsWith("site/") || option.Key.StartsWith("clear/") ? "Infrastructure" : "Works", "home-manage", option.Text, option.Key);
        foreach (var w in NationalAccounts.Catalogue)
        {
            if (!w.Staffed(c) || w.Commissioned(c) || w.Missing(c) != "" || w.Model.Cost > Math.Min(c.Treasury.Balance, c.Accounts.Economy.Plan.Available) ||
                !w.Repeatable && c.Projects.Any(p => p.ProjectType == w.Model.ProjectType && p.IsActive)) continue;
            var output = Math.Round(w.Return * w.Model.Cost);
            var index = c.Accounts.Index(c, output, w.Health, w.Education);
            yield return Offer(c, "Works", "home-build",
                $"{w.Model.Name} / R{w.Model.Cost:N0} / {w.Duration.TotalHours:0.##} active hours / Contractor delay {NationalAccounts.Delay(c, w.Duration) / 3600d:0.##}h / Maintenance R{NationalAccounts.Fee(w.Model.Cost):N0} per 12h / {w.Effect}" +
                $" / Annual GDP +R{output:N0} / HDI to {index:F6} / Unemployment to {Math.Max(0, c.Accounts.Unemployment - w.Employment):F2}% / Life expectancy to {Math.Clamp(c.Accounts.LifeExpectancy + w.Years, 30, 95):F2} years", w.Key);
            if (w.Repeatable && Math.Min(c.Treasury.Balance, c.Accounts.Economy.Plan.Available) >= 2 * w.Model.Cost)
                yield return Offer(c, "Works", "home-pair",
                    $"Start two / {w.Model.Name} / R{2 * w.Model.Cost:N0} total / {w.Duration.TotalHours} active hours each plus {NationalAccounts.Delay(c, w.Duration) / 3600d:0.##}h delay / Annual GDP +R{2 * output:N0}", w.Key);
        }

        var h = c.History;
        var day = (_currentClock.SimulationTime ?? c.FoundingTime).DayNumber;
        List<string> held = h.AgendaDay == day ? h.Meetings : [];
        var personal = held.Count - (held.Contains("delegated") ? 2 : 0) < 2;
        var deputy = !held.Contains("delegated") && c.GetMinister(CabinetPortfolio.Finance)?.IsAppointed == true;
        var topics = new Dictionary<string, string>
        {
            ["hearing"] = "Cost of living hearing",
            ["coordination"] = "Coordinate ministry programs"
        };
        if (h.AuditDueDay == null && c.Treasury.Balance >= 25000) topics["audit"] = "Commission spending review / R25,000";
        if (h.AuditDueDay <= day)
        {
            topics["release_findings"] = "Publish audit findings";
            topics["internal_review"] = "Send findings to cabinet";
        }
        foreach (var (topic, title) in topics)
        {
            if (held.Contains(topic)) continue;
            if (personal) yield return Offer(c, "Meetings", "home-meet", title, topic, day.ToString());
            if (deputy && topic is "hearing" or "coordination" or "audit")
                yield return Offer(c, "Meetings", "home-delegate", "Delegate to Finance / " + title, topic, day.ToString());
        }
        if (!personal) yield break;
        for (var i = 0; i < h.Districts.Count && i < NationalHistory.Stories.Length; i++)
        {
            var d = h.Districts[i];
            var s = NationalHistory.Stories[i];
            OfficeAction Visit(string topic, string title) =>
                Offer(c, "Districts", "home-meet", $"{s.Name} / {title}", $"{topic}:{i}", day.ToString());
            if (d.Decision == "")
            {
                if (c.Treasury.Balance >= 75000) yield return Visit("fund", s.Project + " / R75,000");
                yield return Visit("redirect", s.Alternative);
            }
            else if (d.Ending == "" && day >= d.ReturnDay)
            {
                if (c.Treasury.Balance >= 15000) yield return Visit("partner", "Fund partnership / R15,000");
                yield return Visit("decline", "Decline partnership");
            }
        }
    }

    private string? DomesticDecision(Country c, OfficeAction action)
    {
        var time = _currentClock.SimulationTime ?? c.FoundingTime;
        var key = action.Target!;
        if (action.Verb is "home-sign" or "home-safeguard" or "home-decline")
            return c.History.Enterprise.Act(c, time, World.Countries, action.Verb[5..], key, "", CivicEconomy.Today);
        if (action.Verb == "home-appoint")
        {
            var portfolio = Enum.Parse<CabinetPortfolio>(key);
            var minister = c.AppointMinister(new Minister
            {
                Id = "office-" + key, Name = Nominees[portfolio], Portfolio = portfolio,
                Competence = .85, Experience = .8, Integrity = .85
            });
            return $"{minister.Name} appointed to {portfolio}";
        }
        if (action.Verb is "home-meet" or "home-delegate")
            return c.History.Convene(c, time, key, action.Verb == "home-delegate");
        if (action.Verb == "home-procure") return c.Accounts.Economy.Procurement.Decide(c, key);
        if (action.Verb == "home-budget") return c.Accounts.Economy.Plan.Decide(c, key);
        if (action.Verb == "home-tax") return c.Accounts.Economy.Revenue.Decide(c, key);
        if (action.Verb == "home-people") return c.Accounts.Economy.People.Decide(c, key);
        if (action.Verb == "home-eco") return c.Accounts.Economy.Ecology.Decide(c, key);
        if (action.Verb == "home-farm") return c.Accounts.Economy.Farms.Decide(c, key);
        if (action.Verb == "home-grid") return c.Accounts.Economy.Grid.Decide(c, key, World.Countries, id => Embargoed(c.Id, id));
        if (action.Verb == "home-transport") return c.Accounts.Economy.Transport.Decide(c, key);
        if (action.Verb == "home-safety") return c.Accounts.Economy.Safety.Decide(c, key);
        if (action.Verb == "home-schools") return c.Accounts.Economy.Schools.Decide(c, key);
        if (action.Verb == "home-care") return c.Accounts.Economy.Care.Decide(c, key);
        if (action.Verb == "home-property") return c.Accounts.Economy.Property.Decide(c, key);
        if (action.Verb == "home-bank") return c.Accounts.Economy.Banking.Decide(c, key, time);
        if (action.Verb == "home-exchange") return c.Accounts.Economy.Exchange.Decide(c, key, World.Countries, id => Embargoed(c.Id, id));
        if (action.Verb == "home-debt") return c.Accounts.Economy.CreditOffice.Decide(c, key);
        if (action.Verb == "home-commodity") return c.Accounts.Economy.Commodities.Decide(c, key);
        if (action.Verb == "home-labour") return c.Accounts.Economy.Labour.Decide(c, key);
        if (action.Verb == "home-market") return c.Accounts.Economy.Market.Decide(c, key);
        if (action.Verb == "home-economy") return c.Accounts.Economy.Decide(c, key);
        if (action.Verb == "home-manage") return NationalAccounts.Manage(c, key);
        if (action.Verb == "home-pair") return NationalAccounts.OrderWorks(c, key, 2, time);
        if (action.Verb != "home-build") return null;
        if (NationalAccounts.Catalogue.Any(w => w.Key == key && w.Repeatable))
            return NationalAccounts.OrderWorks(c, key, 1, time);
        Economy.Projects.DevelopmentProject? project = key == "InvestigativeBureau"
            ? c.StartInvestigativeBureauProject(time)
            : NationalAccounts.StartInfrastructure(c, NationalAccounts.Catalogue.Single(w => w.Key == key), time);
        return project == null ? null : $"Construction started / {project.Name}" + NationalAccounts.CheckContract(c, project);
    }
}
