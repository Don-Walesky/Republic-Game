namespace Republic.Core.Government.Campaign;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.Projects;
using Republic.Core.Time;
using Republic.Core.World.Models;

public sealed class RuralRoadCommitment
{
    public const string StakeholderId = "ig_unions";
    public const string CampaignPledge = "Deliver a rural road program within three days of taking office";
    public const double FullCost = NationalRoadProject.StandardCost;
    public const double StagedCost = 350_000;

    public string Status { get; set; } = "Pledged";
    public DateTimeOffset? DueAt { get; set; }
    public string? ProjectId { get; set; }
    public string? DeliveryMinisterName { get; set; }
    public string? DeliveryMinisterId { get; set; }
    public bool CreditDecisionPending { get; set; }
    public List<string> Record { get; set; } = new();

    public void BeginTerm(RepublicTime now)
    {
        if (DueAt.HasValue) return;

        DueAt = now.UtcTimestamp.AddDays(3);
        Status = "Awaiting funding";
        Record.Add("Inauguration: The trade unions asked for a funding decision on the promised rural roads.");
    }

    public (bool Success, string Message) Decide(Country country, RepublicTime now, string option)
    {
        Advance(country, now);
        if (CreditDecisionPending && option is ("share_credit" or "claim_credit"))
        {
            country.History.Publish(country, now, "Development", "Rural road program opens on schedule", Record[^1]);
            var minister = country.GetMinister(CabinetPortfolio.Infrastructure);
            if (minister?.Id != DeliveryMinisterId)
            {
                CreditDecisionPending = false;
                return RecordDecision("The former minister left office before the ceremony. The road opening remains part of the national record.");
            }

            CreditDecisionPending = false;
            if (option == "share_credit")
            {
                minister!.PoliticalConnections += 0.06;
                minister.Loyalty += 0.02;
                return RecordDecision($"{minister.Name} shared the podium at the road opening and gained an independent political following.");
            }

            minister!.Loyalty -= 0.06;
            country.HappinessRating = Math.Min(100, country.HappinessRating + 0.5);
            return RecordDecision($"The presidency took sole credit at the road opening. {minister.Name} lost confidence in the administration.");
        }

        if (Status is not ("Awaiting funding" or "Renegotiated"))
        {
            return (false, "This commitment is closed or already under construction.");
        }

        if (option == "renegotiate" && Status == "Awaiting funding")
        {
            DueAt = DueAt!.Value.AddDays(2);
            Status = "Renegotiated";
            ChangeRelations(country, -3m);
            return RecordDecision("The unions accepted a later deadline and withdrew some political support.");
        }

        if (option is not ("fund" or "stage"))
        {
            return (false, "Choose full funding, staged delivery, or renegotiation before construction.");
        }

        bool staged = option == "stage";
        var cost = staged ? StagedCost : FullCost;
        var duration = staged ? TimeSpan.FromHours(48) : TimeSpan.FromHours(24);
        if (now.UtcTimestamp + duration > DueAt!.Value)
        {
            return (false, "This schedule would miss the deadline. Renegotiate before committing funds.");
        }

        var project = country.StartRoadProject(now, cost, duration);
        if (project == null)
        {
            return (false, "Construction is unavailable. Check Treasury funds and active road projects in Development.");
        }

        ProjectId = project.Id;
        Status = "Under construction";
        if (staged)
        {
            ChangeRelations(country, -2m);
            return RecordDecision("The Finance Office released the lower-cost staged package. The unions welcomed the start but criticized the slower timetable.");
        }

        return RecordDecision("The Finance Office released full funding. The unions welcomed the faster delivery schedule.");
    }

    public void Advance(Country country, RepublicTime now)
    {
        if (DueAt is not { } due || Status is "Delivered" or "Missed") return;
        if (Status == "Pledged") Status = "Awaiting funding";

        var project = country.Projects.FirstOrDefault(p => p.Id == ProjectId);
        if (project is NationalRoadProject { Completed: true } road && road.FinishBoundary.UtcTimestamp <= due)
        {
            Status = "Delivered";
            ChangeRelations(country, 8m);
            country.HappinessRating = Math.Min(100, country.HappinessRating + 1.0);
            Record.Add("The rural road program opened on schedule. Union confidence and national approval improved.");
            var minister = country.GetMinister(CabinetPortfolio.Infrastructure);
            if (minister is { IsAppointed: true })
            {
                DeliveryMinisterId = minister.Id;
                DeliveryMinisterName = minister.Name;
                CreditDecisionPending = true;
                Record.Add($"{minister.Name} requested a joint appearance at the opening ceremony.");
            }
        }
        else if (now.UtcTimestamp > due)
        {
            Status = "Missed";
            ChangeRelations(country, -12m);
            country.HappinessRating = Math.Max(0, country.HappinessRating - 1.0);
            Record.Add("The delivery deadline passed. The unions publicly criticized the broken promise and national approval fell.");
            country.History.Publish(country, now, "Development", "Unions protest missed road deadline", Record[^1]);
        }
    }

    private (bool Success, string Message) RecordDecision(string message)
    {
        Record.Add(message);
        return (true, message);
    }

    private static void ChangeRelations(Country country, decimal delta)
    {
        var stakeholder = country.CampaignOffice?.InterestGroups?.FirstOrDefault(group => group.Id == StakeholderId);
        if (stakeholder != null)
        {
            stakeholder.PlayerReputation = Math.Clamp(stakeholder.PlayerReputation + delta, 0m, 100m);
        }
    }
}
