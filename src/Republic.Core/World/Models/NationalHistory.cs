namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Media.Models;
using Republic.Core.Time;

public sealed record PresidentialTerm(string President, string Party, DateTimeOffset? StartedAt,
    double? Support, DateTimeOffset? EndedAt = null);

public sealed record NationalEvent(int Sequence, DateTimeOffset OccurredAt, string Category,
    string Headline, string Summary, string Spokesperson, double Treasury, double Approval,
    string? Minister, double LoyaltyChange);

public sealed class NationalHistory
{
    public List<PresidentialTerm> Terms { get; init; } = new();
    public List<NationalEvent> Events { get; init; } = new();

    public void Inaugurate(Country country, RepublicTime time, string president, string party, double support)
    {
        if (Terms.Count > 0)
        {
            var outgoing = Terms[^1];
            if (outgoing.StartedAt == time.UtcTimestamp && outgoing.Party == party) return;
            Terms[^1] = outgoing with { EndedAt = time.UtcTimestamp };
        }
        Terms.Add(new(president, party, time.UtcTimestamp, support));
        country.PresidencyStartDay = time.DayNumber;
        Publish(country, time, "Election", $"{president} takes office in {country.Name}",
            $"{party} secured a mandate with {support:0.#}% support.");
    }

    public void Publish(Country country, RepublicTime time, string category, string headline,
        string summary, double financeReaction = 0)
    {
        var minister = country.GetMinister(CabinetPortfolio.Finance);
        if (minister?.IsAppointed != true) minister = null;
        var before = minister?.Loyalty ?? 0;
        if (minister != null && financeReaction != 0)
        {
            minister.Loyalty += financeReaction;
            summary += financeReaction > 0
                ? $" Finance Minister {minister.Name} welcomed the decision."
                : $" Finance Minister {minister.Name} raised concerns.";
        }
        var press = country.PressSecretary;
        var story = new NationalEvent(Events.Count + 1, time.UtcTimestamp, category, headline, summary,
            press.IsAppointed ? press.Name : "Government office", country.Treasury.Balance,
            country.HappinessRating, minister?.Name, (minister?.Loyalty ?? 0) - before);
        Events.Add(story);
        if (press.IsAppointed)
        {
            press.BriefingHeadline = story.Headline;
            press.BriefingSummary = story.Summary;
        }
        country.MediaReports.Insert(0, new MediaReport
        {
            Id = $"rgnn-{country.Id}-{story.Sequence}", OutletId = "rgnn",
            OutletName = "Republic Global News Network", Headline = story.Headline,
            ArticleSummary = story.Summary, Category = category, EventSource = story.Spokesperson,
            PublishedDay = time.DayNumber, Sentiment = MediaReportSentiment.Neutral
        });
    }
}
