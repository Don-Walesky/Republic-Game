namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;
using Republic.Core.Media.Models;
using Republic.Core.Time;

public sealed record PresidentialTerm(string President, string Party, DateTimeOffset? StartedAt,
    double? Support, DateTimeOffset? EndedAt = null);

public sealed record NationalEvent(int Sequence, DateTimeOffset OccurredAt, string Category,
    string Headline, string Summary, string Spokesperson, double Treasury, double Approval,
    string? Minister, double LoyaltyChange);

public sealed partial class NationalHistory
{
    public CivicEconomy Enterprise { get; init; } = new();
    public long? AuditDueDay { get; set; }
    public long AgendaDay { get; set; } = -1;
    public List<string> Meetings { get; init; } = new();

    public string? Convene(Country country, RepublicTime time, string topic, bool delegateMeeting)
    {
        if (AgendaDay != time.DayNumber)
        {
            Meetings.Clear();
            AgendaDay = time.DayNumber;
        }
        var personal = Meetings.Count - (Meetings.Contains("delegated") ? 2 : 0);
        if (Meetings.Contains(topic) || (!delegateMeeting && personal >= 2)) return null;
        var minister = country.GetMinister(CabinetPortfolio.Finance);
        if (delegateMeeting && (minister?.IsAppointed != true || Meetings.Contains("delegated"))) return null;
        var scale = delegateMeeting ? Math.Clamp(minister!.Competence, 0, 1) : 1.0;
        string headline, summary;
        double approval, stability;
        switch (topic)
        {
            case "hearing":
                headline = "Public hearing on the cost of living";
                summary = "Citizen groups gained a hearing. A divisive debate strained public order.";
                approval = 1.5;
                stability = -0.5;
                break;
            case "coordination":
                headline = "Ministries agree on a common program";
                summary = "Departments settled their differences behind closed doors. Critics questioned the secrecy.";
                approval = -0.5;
                stability = 1.5;
                break;
            case "audit":
                if (AuditDueDay.HasValue || country.Treasury.Balance < 25000) return null;
                AuditDueDay = time.DayNumber + 1;
                country.Treasury.Withdraw(25000);
                headline = "Presidency commissions an independent spending review";
                summary = "The audit cost R 25,000. Citizens welcomed the scrutiny.";
                approval = 1;
                stability = 1;
                break;
            case "release_findings":
            case "internal_review":
                if (delegateMeeting || AuditDueDay is not long due || time.DayNumber < due) return null;
                var release = topic == "release_findings";
                var delayed = time.DayNumber > due + 1;
                AuditDueDay = null;
                headline = release ? "Spending review made public" : "Cabinet gets first look at spending review";
                summary = release
                    ? "Unexplained invoices went on the public record. Citizen groups welcomed disclosure while departments disputed the findings."
                    : "The cabinet agreed to reconcile unexplained invoices before publication. Citizen groups accused the presidency of withholding the report.";
                approval = release ? 2 : -1;
                stability = release ? -1 : 2;
                if (delayed)
                {
                    approval -= 1;
                    summary += " The delay cost the presidency public trust.";
                }
                break;
            default:
                if (delegateMeeting) return null;
                var result = SpecialSession(country, time, topic);
                if (result != null) Meetings.Add(topic);
                return result;
        }
        Meetings.Add(topic);
        if (delegateMeeting) Meetings.Add("delegated");
        country.HappinessRating = Math.Clamp(country.HappinessRating + approval * scale, 0, 100);
        country.BaselineStability = Math.Clamp(country.BaselineStability + stability * scale, 0, 100);
        var chair = delegateMeeting ? minister!.Name : "The president";
        Publish(country, time, "Agenda", headline, $"{chair} chaired the session. {summary}",
            delegateMeeting ? 0.02 : topic switch
            {
                "audit" => -0.01,
                "internal_review" => 0.02,
                "release_findings" => -0.02,
                _ => 0
            });
        var report = Events[^1].Summary;
        Respond(country, time, topic, headline);
        return report;
    }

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
        var minister = country.GetMinister(category switch
        {
            "Healthcare" => CabinetPortfolio.Health,
            "Education" => CabinetPortfolio.Education,
            "Public safety" => CabinetPortfolio.Interior,
            _ => CabinetPortfolio.Finance
        });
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
