namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

public sealed class FiscalPlan
{
    public int Revision { get; set; }
    public string Stage { get; set; } = "Idle";
    public long Start { get; set; } = -1;
    public long End { get; set; }
    public bool Enacted => Start >= 0;
    public bool Locked => Enacted || Stage != "Idle";
    public bool Compromise { get; set; }
    public Dictionary<string, double> Draft { get; set; } = new();
    public double Capital { get; set; }
    public double Committed { get; set; }
    public double Reserve { get; set; }
    public double Recurrent { get; set; }
    public Dictionary<string, double> Approved { get; set; } = new();
    public double DebtDue { get; set; }
    public double Paid { get; set; }
    public string Finding { get; set; } = "";
    public double Actual { get; set; }
    public double Collected { get; set; }
    public double Investigated { get; set; }
    public double Variance { get; set; }
    public int Supplements { get; set; }
    public string Decision { get; set; } = "Current appropriations continue until the first annual vote.";
    public string Requests { get; set; } = "Departments review service needs daily.";
    public string Previous { get; set; } = "";
    public bool Closed { get; set; }
    public double Available => Closed ? 0 : Enacted ? Math.Max(0, Capital - Committed) : double.MaxValue;
    internal bool Fund(Country c, double cost)
    {
        if (cost > Available || !c.Treasury.TryWithdraw(cost)) return false;
        if (Enacted) Committed += cost;
        return true;
    }

    private static long Hour(Country c) => c.History.Career.PlayedSeconds / 3600;
    private bool Annual(Country c) => !Enacted || Hour(c) >= End;

    private static Dictionary<string, double> Lines(Country c)
    {
        var b = c.MinistryBudget;
        return new() { ["Health"] = b.HealthcareAllocation, ["Education"] = b.EducationAllocation,
            ["Infrastructure"] = b.InfrastructureAllocation, ["Defense"] = b.DefenseAllocation,
            ["Science"] = b.ScienceAllocation };
    }

    private double Change(Country c) => Draft.Count == 0 ? 0 :
        Lines(c).Sum(pair => Draft[pair.Key] - pair.Value);
    private double Projected(Country c) => c.Accounts.Economy.Forecast(c).Outlays * 4 +
        Change(c) * 4 * c.Accounts.Economy.CreditOffice.BudgetFactor;
    private double Balance(Country c) => c.Accounts.Economy.Forecast(c).Revenue * 4 -
        Projected(c) - Draft["Capital"] - Draft["Reserve"];
    private int Votes(Country c)
    {
        var house = c.Legislature;
        var cuts = Draft["Health"] < c.MinistryBudget.HealthcareAllocation ||
            Draft["Education"] < c.MinistryBudget.EducationAllocation;
        var deficit = Balance(c) < 0;
        var independents = Math.Min(house.IndependentSeats, cuts ? 0 : deficit ? 1 : 3);
        return house.RulingPartySeats + independents + (Compromise ? Math.Min(6, house.OppositionSeats) : 0);
    }

    private string[] Exceptions(Country c) => Lines(c).Where(p => Approved.TryGetValue(p.Key, out var limit) &&
        p.Value > limit).Select(p => $"{p.Key} exceeds authorization by R{p.Value - Approved[p.Key]:N0} quarterly").ToArray();

    internal void Close(Country c, OperatingStatement statement, double paid)
    {
        if (Enacted && statement.Hour <= End)
        {
            Actual += statement.Spending;
            DebtDue += statement.Debt;
            Paid += paid;
            Collected += statement.Gross;
            Variance += statement.Spending - Recurrent / 8640;
            if (statement.Hour == End)
            {
                Closed = true;
                Stage = "Idle";
                Draft.Clear();
                Revision++;
                Decision = "Fiscal year closed. Recurrent services continue. Unused capital expires. Submit the next annual plan.";
            }
        }
        if (statement.Hour % 24 != 0) return;
        var needs = new Dictionary<CabinetPortfolio, string>();
        foreach (var service in c.Accounts.Economy.Services(c).Where(s => s.Coverage < .98))
        {
            var portfolio = service.Name switch
            {
                "Healthcare" => CabinetPortfolio.Health,
                "School places" => CabinetPortfolio.Education,
                _ => CabinetPortfolio.Infrastructure
            };
            if (c.GetMinister(portfolio) is { IsAppointed: true } minister)
                needs.TryAdd(portfolio, $"{minister.Name} requests R25m more quarterly for {portfolio} ({service.Name} below 98% coverage).");
        }
        var message = needs.Count == 0 ? "No new ministerial requests." : string.Join(" ", needs.Values);
        if (needs.Count > 0 && Requests != message)
            c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromHours(statement.Hour)), "Budget", "Cabinet funding requests", message);
        Requests = message;
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var prefix = $"budget/{Revision}/";
        NationalAccounts.ManagementOption Offer(string id, string label) => new(prefix + id, label, 0);
        if (Stage == "Idle")
        {
            yield return Offer("open", Annual(c) ? "Prepare annual budget" : "Prepare supplementary budget");
            if (Enacted && !Annual(c) && Reserve > 0)
                yield return Offer("release", $"Transfer R{Math.Min(Reserve, 1000000):N0} of contingency authority to Public Works");
            if (!Closed && (Variance > Investigated + 1 || Exceptions(c).Length > 0))
                yield return Offer("audit", "Investigate spending above the approved schedule");
            yield break;
        }
        yield return Offer("cancel", "Withdraw draft and keep existing allocations");
        if (Stage == "Draft")
        {
            foreach (var (name, amount) in Draft)
            {
                var annual = name is "Capital" or "Reserve";
                var step = annual ? 1000000 : 25000000;
                foreach (var sign in new[] { -1, 1 })
                {
                    var value = amount + sign * step;
                    if (value < 0 || value > 1500000000 || name == "Capital" && !Annual(c) && value < Committed) continue;
                    yield return Offer($"edit/{name}/{sign}", $"Set {name} to R{value:N0} {(annual ? "annually" : "quarterly")}");
                }
            }
            yield return Offer("submit", "Submit draft to the legislature");
        }
        else
        {
            yield return Offer("revise", "Return proposal to cabinet for revision");
            if (!Compromise)
                yield return Offer("amend", "Accept opposition amendment / Protect health and education and add R25m quarterly to health");
            yield return Offer("vote", $"Call budget vote / {Votes(c)} projected votes / {c.Legislature.TotalSeats / 2 + 1} required");
        }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var parts = key.Split('/');
        var now = Hour(c);
        var b = c.MinistryBudget;
        Decision = option.Text;
        switch (parts[2])
        {
            case "open":
                Draft = Lines(c);
                Draft["Capital"] = Annual(c) ? 10000000 : Capital;
                Draft["Reserve"] = Annual(c) ? 2000000 : Reserve;
                Compromise = false;
                Stage = "Draft";
                break;
            case "edit":
                Draft[parts[3]] += int.Parse(parts[4]) * (parts[3] is "Capital" or "Reserve" ? 1000000 : 25000000);
                break;
            case "cancel": Stage = "Idle"; Draft.Clear(); break;
            case "submit": Stage = "Assembly"; break;
            case "revise": Stage = "Draft"; Compromise = false; break;
            case "amend":
                Draft["Health"] = Math.Max(Draft["Health"], b.HealthcareAllocation + 25000000);
                Draft["Education"] = Math.Max(Draft["Education"], b.EducationAllocation);
                Compromise = true;
                break;
            case "vote":
                var votes = Votes(c);
                if (votes <= c.Legislature.TotalSeats / 2 || !Annual(c) && Draft["Capital"] < Committed)
                {
                    Decision = $"Proposal returned for revision with {votes} votes. Check capital commitments and negotiate support.";
                    Stage = "Draft";
                    Compromise = false;
                    break;
                }
                var cuts = Draft["Health"] < b.HealthcareAllocation || Draft["Education"] < b.EducationAllocation;
                var forecast = Projected(c);
                if (Annual(c))
                {
                    if (Enacted) Previous = $"Previous year receipts R{Collected:N0} / Recurrent R{Actual:N0} / Capital R{Committed:N0}";
                    Closed = false;
                    Finding = "";
                    Start = now;
                    End = now + 8640;
                    Actual = Paid = DebtDue = Collected = Committed = Variance = Investigated = 0;
                    Supplements = 0;
                }
                else Supplements++;
                Approved = new(Draft);
                Recurrent = forecast;
                Capital = Draft["Capital"];
                Reserve = Draft["Reserve"];
                b.HealthcareAllocation = Draft["Health"];
                b.EducationAllocation = Draft["Education"];
                b.InfrastructureAllocation = Draft["Infrastructure"];
                b.DefenseAllocation = Draft["Defense"];
                b.ScienceAllocation = Draft["Science"];
                if (cuts) c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
                Decision = $"Budget passed with {votes} votes." + (cuts ? " Residents protest service cuts. Approval falls two points." : "");
                Stage = "Idle";
                Draft.Clear();
                break;
            case "release":
                var amount = Math.Min(1000000, Reserve);
                Reserve -= amount;
                Capital += amount;
                break;
            case "audit":
                Investigated = Variance;
                var issues = Exceptions(c);
                Finding = issues.Length > 0 ? string.Join(" / ", issues) :
                    $"Ministry allocations match the vote. Programmes and debt are R{Variance:N2} above schedule.";
                if (issues.Length > 0)
                {
                    b.HealthcareAllocation = Math.Min(b.HealthcareAllocation, Approved["Health"]);
                    b.EducationAllocation = Math.Min(b.EducationAllocation, Approved["Education"]);
                    b.InfrastructureAllocation = Math.Min(b.InfrastructureAllocation, Approved["Infrastructure"]);
                    b.DefenseAllocation = Math.Min(b.DefenseAllocation, Approved["Defense"]);
                    b.ScienceAllocation = Math.Min(b.ScienceAllocation, Approved["Science"]);
                    Finding += ". Excess authority revoked. Past expenses remain recorded.";
                }
                Decision = "Legislative audit / " + Finding;
                break;
        }
        Revision++;
        if (parts[2] is "vote" or "audit" or "submit" or "amend")
            c.History.Publish(c, c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds)), "Budget", "Fiscal proceedings", Decision);
        return Decision;
    }

    internal object Report(Country c)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Fiscal year / 360 active days", Decision, Requests,
            Enacted ? $"Year starts at hour {Start} / Ends at {End} / Supplements {Supplements}" : "The first successful vote starts the fiscal year.",
            $"Operating receipts R{Collected:N2} / Recurrent spending due R{Actual:N2} / Annual forecast R{Recurrent:N2}",
            $"Capital committed R{Committed:N0} of R{Capital:N0} / Contingency R{Reserve:N0}",
            $"Cash paid R{Paid:N2} / Debt service due R{DebtDue:N2} / Operating cash balance after capital R{Collected - Paid - Committed:N2}",
            $"Recurrent variance R{Variance:N2} / Unauthorized allocations {Exceptions(c).Length}", Finding,
            "Capital and reserves authorize spending. Contracts still require cash. Programme costs and debt continue during review.", Previous);
        Group("Current quarterly allocations", Lines(c).Select(p => $"{p.Key} R{p.Value:N0}").ToArray());
        if (Stage != "Idle")
            Group(Stage, string.Join(" / ", Draft.Select(p => $"{p.Key} R{p.Value:N0}")),
                $"Annualized recurrent costs R{Projected(c):N0} / Projected balance including capital and contingency R{Balance(c):N0}",
                $"Projected votes {Votes(c)} of {c.Legislature.TotalSeats}. Independents consider deficits and service cuts.");
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
