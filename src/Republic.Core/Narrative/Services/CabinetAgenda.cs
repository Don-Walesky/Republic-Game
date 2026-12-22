namespace Republic.Core.Narrative.Services;

using Republic.Core.Cabinet.Models;
using Republic.Core.Narrative.Models;
using Republic.Core.World.Models;
using static Republic.Core.Narrative.Services.ConstituencyAgenda;

internal static class CabinetAgenda
{
    private sealed record Candidate(string Id, string Name, CabinetPortfolio Office, double Skill, double Integrity);
    private static readonly Candidate[] Slate =
    [
        new("adeyemi", "Bisi Adeyemi", CabinetPortfolio.Finance, 0.91, 0.94),
        new("dabo", "Ibrahim Dabo", CabinetPortfolio.Finance, 0.76, 0.72),
        new("okoro", "Amaka Okoro", CabinetPortfolio.Infrastructure, 0.93, 0.88),
        new("bello", "Tunde Bello", CabinetPortfolio.Infrastructure, 0.78, 0.81)
    ];

    public static Minister? Appointment(StoryEvent story, string choice)
    {
        if (story.Category != "Nomination") return null;
        var candidate = Slate.Single(c => c.Id == choice);
        return new Minister
        {
            Id = "office-" + candidate.Id, Name = candidate.Name, Portfolio = candidate.Office,
            Competence = candidate.Skill, Experience = candidate.Skill, Integrity = candidate.Integrity
        };
    }

    public static IEnumerable<StoryEvent> Pending(Country country, ulong tick)
    {
        var start = (ulong)Math.Max(0, country.FoundingTime.ElapsedDuration.TotalSeconds);
        if (tick < start + 120) yield break;
        foreach (var slate in Slate.GroupBy(c => c.Office))
        {
            var id = "nominate-" + slate.Key;
            if (country.History.Career.Elections > 0) id += "-" + country.History.Career.Elections;
            if (country.GetMinister(slate.Key) != null || country.StoryReceipts.Any(r => r.StoryId == id)) continue;
            var finance = slate.Key == CabinetPortfolio.Finance;
            yield return new StoryEvent
            {
                Id = id, Category = "Nomination", Title = $"Appoint a minister for {slate.Key}", IsTriggered = true,
                NarrativeText = finance
                    ? "Finance will review gas revenue. A specialist negotiates a larger return. A coalition nominee brings immediate public support."
                    : "Public works will supervise district contracts. A specialist can secure lower prices. A coalition nominee brings immediate public support.",
                Choices = slate.Select(c => Option(c.Id,
                    $"{c.Name}   /   {c.Skill:P0} competence   /   {c.Integrity:P0} integrity", 0,
                    c.Skill >= 0.85 ? 0 : 2)).ToList()
            };
        }

        var minister = country.GetMinister(CabinetPortfolio.Finance);
        var contract = country.StoryReceipts.FirstOrDefault(r => r.StoryId == "story-oil-discovery");
        if (minister == null || contract == null || tick < contract.Tick + 900 ||
            country.StoryReceipts.Any(r => r.StoryId == "gas-review")) yield break;
        var publicField = contract.ChoiceId == "nationalize";
        var proceeds = (publicField ? 18_000_000 : 6_000_000) + (minister.Integrity >= 0.85 ? 4_000_000 : 0);
        var source = publicField ? "state gas dividends" : "the concession royalty";
        yield return new StoryEvent
        {
            Id = "gas-review", Category = "Finance", Title = "Gas revenue review", IsTriggered = true,
            NarrativeText = $"{minister.Name} has negotiated {source}. Coastal communities want a share. " +
                "The minister recommends " + (country.Treasury.Balance < 50_000_000 ? "rebuilding reserves." : "local investment."),
            Choices = [Option("reserve", "Retain the proceeds in the treasury", proceeds, -2),
                Option("share", "Pay half directly to coastal communities", proceeds / 2, 3)]
        };
    }
}
