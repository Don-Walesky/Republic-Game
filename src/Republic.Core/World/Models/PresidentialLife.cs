namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Time;

// Districts belong to this save. The regional map is schematic, without real-world boundaries.
public sealed record DistrictStory(string Name, string Citizen, string Request, string Project,
    string FirstReport, string Alternative, string SecondReport, string Resolution);

public sealed class DistrictRecord
{
    public string Decision { get; set; } = "";
    public long ReturnDay { get; set; }
    public string Ending { get; set; } = "";
    public double Trust { get; set; } = 50;
    public int Development { get; set; }
}

public sealed record ElectionReturn(long Day, string Winner, double Support, string RunnerUp, double RunnerSupport,
    string Incoming, string Outgoing);

public sealed partial class NationalHistory
{
    internal static readonly DistrictStory[] Stories =
    [
        new("North Ridge", "Ada, a teacher", "My pupils cross the river in a canoe. When it rains, I teach half a class.",
            "Build a footbridge", "The bridge is open. Children from the far bank are arriving before I do.",
            "Move lessons to the riverbank", "We teach on both banks now. My colleague and I still share a single set of books.",
            "The village council has offered to run a book exchange."),
        new("Lake Ward", "Ife, a midwife", "I deliver babies by lantern light when the power goes out.",
            "Install solar storage", "The ward lights stayed on all night. We need someone to look after the batteries.",
            "Pool backup generators", "The district shares a generator. Fuel deliveries are still uncertain.",
            "The technical college can train clinic staff to maintain the equipment."),
        new("East Fields", "Tomi, a grower", "Half my tomatoes spoiled while I waited for a buyer.",
            "Open a cold store", "We held the harvest until prices recovered. Small farms need space too.",
            "Organize market days", "Buyers come on Fridays. A missed bus still costs a week of sales.",
            "The growers have drafted a shared transport rota."),
        new("Old Capital", "Zainab, a tenant", "The rent doubled. My children and I now sleep at my sister’s shop.",
            "Fund transitional housing", "We have a room for three months. Our old landlord has asked to meet.",
            "Convene a rent tribunal", "The landlord agreed to mediation. Other families are queuing for a hearing.",
            "Tenants have proposed a permanent advice desk."),
        new("Mill District", "Efe, an apprentice", "The factory wants experience. Nobody will take me on to get it.",
            "Sponsor apprenticeships", "I started on Monday. The workshop can take a second trainee.",
            "Create a skills register", "Three firms invited me for interviews. They all want the same certificate.",
            "The union has offered evening certification classes."),
        new("South Harbour", "Sola, a fish seller", "High tides wash through the market. Our stalls are rotting.",
            "Raise the market floor", "The new floor stayed dry. Traders want to keep the drains clear.",
            "Relocate the stalls", "We moved inland. Customers are slowly finding us again.",
            "The traders want to form a market maintenance cooperative.")
    ];

    public List<DistrictRecord> Districts { get; init; } = Stories.Select(_ => new DistrictRecord()).ToList();
    public Dictionary<string, List<string>> Recollections { get; init; } = new();
    public ElectoralCareer Career { get; init; } = new();
    public ElectionReturn? LastReturn { get; set; }

    private static string Disposition(Minister m) =>
        m.PoliticalConnections >= 0.75 ? "Power broker" :
        m.Integrity >= 0.85 ? "Reformer" :
        m.Competence >= 0.85 ? "Technocrat" : "Coalition builder";

    private static string Priority(Minister m) => Disposition(m) switch
    {
        "Power broker" => "Wants a public role and a path to the presidency.",
        "Reformer" => "Expects open hearings and publication of the audit.",
        "Technocrat" => "Prefers funded projects and independent reviews.",
        _ => "Prefers shared programs and private negotiations."
    };

    private static IEnumerable<Minister> Officeholders(Country c) =>
        c.Cabinet.Values.OfType<Minister>().Where(m => m.IsAppointed).DistinctBy(m => m.Id);

    public object LifeReport(Country c, long day) => new
    {
        regions = Stories.Select((story, i) =>
        {
            var district = Districts[i];
            var waiting = district.Decision != "" && day < district.ReturnDay;
            var report = district.Decision == "fund" ? story.FirstReport : story.SecondReport;
            return new
            {
                id = i, name = story.Name, citizen = story.Citizen, request = story.Request,
                project = story.Project, alternative = story.Alternative, trust = district.Trust,
                development = district.Development, decision = district.Decision,
                due = district.ReturnDay, ending = district.Ending,
                report = waiting || district.Decision == "" ? "" : report + " " + story.Resolution
            };
        }).ToArray(),
        ministers = Officeholders(c).Select(m => new
        {
            id = m.Id, name = m.Name, disposition = Disposition(m), priority = Priority(m),
            ambition = Math.Round((m.PoliticalConnections * 0.65 + m.Experience * 0.35) * 100),
            memories = Recollections.GetValueOrDefault(m.Id)?.ToArray() ?? Array.Empty<string>()
        }).ToArray(),
        career = Career.Report(c),
        result = LastReturn is { } r ? new
        {
            day = r.Day, winner = r.Winner, support = r.Support, runner = r.RunnerUp,
            runner_support = r.RunnerSupport, incoming = r.Incoming, outgoing = r.Outgoing
        } : null
    };

    private void Respond(Country c, RepublicTime time, string topic, string headline)
    {
        var choice = topic.Split(':')[0];
        foreach (var m in Officeholders(c).ToArray())
        {
            var reaction = Disposition(m) switch
            {
                "Power broker" => choice == "hearing" ? 2 : 0,
                "Reformer" => choice is "release_findings" or "hearing" ? 3 : choice is "internal_review" or "decline" ? -4 : 0,
                "Technocrat" => choice is "audit" or "fund" ? 2 : choice == "redirect" ? -2 : 0,
                _ => choice is "coordination" or "partner" ? 3 : choice == "decline" ? -2 : 0
            };
            if (reaction == 0) continue;
            if (!Recollections.TryGetValue(m.Id, out var memories)) Recollections[m.Id] = memories = new();
            if (reaction < 0 && memories.LastOrDefault()?.Contains("opposed") == true) reaction -= 2;
            m.Loyalty += reaction / 100.0;
            memories.Add($"Day {time.DayNumber} · {(reaction > 0 ? "backed" : "opposed")} — {headline}");
            if (memories.Count > 5) memories.RemoveAt(0);
            if (reaction < 0 && m.Loyalty < 0.2)
            {
                c.VacatePortfolio(m.Portfolio);
                c.RecalculateCabinetStateCapacity();
                Publish(c, time, "Cabinet", $"{m.Name} resigns", $"The {m.Portfolio} portfolio is vacant after a dispute over {headline}.");
            }
        }
    }

    private string? SpecialSession(Country c, RepublicTime time, string topic)
    {
        var fields = topic.Split(':');
        if (fields.Length != 2) return null;
        if (!int.TryParse(fields[1], out var id) || id < 0 || id >= Stories.Length) return null;
        var story = Stories[id];
        var district = Districts[id];
        var action = fields[0];
        var first = district.Decision == "";
        if (first ? action is not ("fund" or "redirect") :
            action is not ("partner" or "decline") || time.DayNumber < district.ReturnDay || district.Ending != "") return null;
        var cost = action switch { "fund" => 75000, "partner" => 15000, _ => 0 };
        if (c.Treasury.Balance < cost) return null;
        if (cost > 0) c.Treasury.Withdraw(cost);
        var change = action switch { "fund" => 8, "redirect" => 2, "partner" => 6, _ => -5 };
        district.Trust += change;
        district.Development += action switch { "fund" => 2, "decline" => 0, _ => 1 };
        c.HappinessRating = Math.Clamp(c.HappinessRating + change / 10.0, 0, 100);
        if (first)
        {
            district.Decision = action;
            district.ReturnDay = time.DayNumber + 1;
        }
        else district.Ending = action == "partner" ? "The community partnership received funding." : "The partnership was declined.";
        var headline = story.Name + " · " + (first ? action == "fund" ? story.Project : story.Alternative : district.Ending);
        var summary = story.Citizen + " — " + (first ? story.Request : story.Resolution);
        Publish(c, time, "Petition", headline, summary);
        Respond(c, time, topic, headline);
        return headline;
    }

}
