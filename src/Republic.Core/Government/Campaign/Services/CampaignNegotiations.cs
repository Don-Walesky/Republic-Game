namespace Republic.Core.Government.Campaign.Services;

using Republic.Core.World.Models;

public static partial class CampaignService
{
    public static (bool Success, string Message, CampaignInterestGroup? Group) CampaignMove(
        Country country, string groupId, string move)
    {
        var office = country.CampaignOffice;
        if (office.ElectionResolved) return (false, "The ballot is closed.", null);
        if (move == "advance") return (true, AdvanceRace(country), null);
        var group = office.InterestGroups.FirstOrDefault(g => g.Id == groupId);
        if (group == null) return (false, "Unknown voting bloc.", null);

        string message;
        var conflict = office.InterestGroups.FirstOrDefault(g => g.Id == group.Conflict);
        switch (move)
        {
            case "open" when group.Offer is "" or "Expired" && group.Agreement == "":
                group.Offer = "Proposal";
                group.RoundsLeft = 3;
                message = $"{group.Name} will discuss an endorsement. They want you to commit to this proposal.";
                break;
            case "counter" when group.Offer is "Proposal" or "Invitation":
                // A delegation with low trust asks for a larger organising budget.
                group.Offer = group.PlayerReputation >= 50 ? "Compromise" : "Hard bargain";
                group.RoundsLeft = 2;
                message = $"{group.Name} will accept a pilot instead of a full pledge. " +
                    (group.Offer == "Compromise" ? "Your relationship secured a discount." : "Below 50 trust, they want extra organising funds.");
                break;
            case "decline" when group.RoundsLeft > 0:
                group.Offer = "Declined";
                group.RoundsLeft = 0;
                group.PlayerReputation = Math.Max(0m, group.PlayerReputation - 5);
                message = $"{group.Name} walked away. Trust fell by 5. You can reopen talks after the next poll.";
                break;
            case "sign" when group.RoundsLeft > 0 && group.Agreement == "":
                bool pilot = group.Offer is "Compromise" or "Hard bargain";
                decimal cost = group.Offer switch { "Compromise" => 100_000m, "Hard bargain" => 350_000m, _ => 250_000m };
                if (!Spend(office, cost)) return (false, "The campaign cannot afford these terms.", group);
                group.Agreement = (pilot ? "Pilot • " : "Pledge • ") + group.Terms;
                group.Offer = "";
                group.RoundsLeft = 0;
                group.PlayerReputation = Math.Clamp(group.PlayerReputation + (pilot ? 15 : 30), 65m, 100m);
                if (!pilot && conflict != null)
                    conflict.PlayerReputation = Math.Max(0m, conflict.PlayerReputation - 20);
                office.Polling += pilot ? 1m : 3m;
                message = $"{group.Name} endorsed you for R {cost:N0}. " +
                    (pilot ? "+1 point. No rival bloc penalty." : $"+3 points. {conflict?.Name} trust fell by 20.");
                break;
            case "organise" when group.EndorsementStatus == "EndorsingPlayer" && !office.InterestGroups.Any(g => g.Organised):
                if (!Spend(office, 75_000m)) return (false, "Organising costs R 75,000.", group);
                group.Organised = true;
                group.PlayerReputation = Math.Min(100m, group.PlayerReputation + 6);
                office.Polling += 0.8m;
                message = $"{group.Name} volunteers canvassed for you. +0.8 points and protection at the next poll.";
                break;
            default:
                return (false, "These terms are no longer available. Review the current offer.", group);
        }
        EvaluateInterestGroupEndorsements(country);
        NormalizeRacePolling(country);
        AddNews(country, group.Name, message, "Coalition desk", "Neutral");
        return (true, message, group);
    }

    private static bool Spend(CampaignOfficeState office, decimal amount)
    {
        if (office.Purse < amount) return false;
        office.Purse -= amount;
        office.AccountantGeneral.TotalExpenditures += amount;
        office.AccountantGeneral.CurrentPurse = office.Purse;
        return true;
    }

    private static string AdvanceRace(Country country)
    {
        var office = country.CampaignOffice;
        var groups = office.InterestGroups;
        var opponents = office.AiOpponents;
        int round = office.Round++;
        var rival = opponents[round % opponents.Count];
        var target = groups[(round * 3 + 2) % groups.Count];
        bool defended = groups.Any(g => g.Organised);
        foreach (var bloc in groups)
        {
            bloc.Organised = false;
            if (bloc.Offer is "Declined" or "Expired") bloc.Offer = "";
            if (bloc.RoundsLeft <= 0 || --bloc.RoundsLeft > 0) continue;
            bloc.Offer = "Expired";
            bloc.PlayerReputation = Math.Max(0m, bloc.PlayerReputation - 4);
            AddNews(country, "Talks lapse", $"{bloc.Name} withdrew its offer. Trust fell by 4.", "Coalition desk", "Warning");
        }

        // Rival campaigns alternate paid pushes, grassroots drives and risky attacks.
        var previous = office.Polling;
        var previousRival = rival.Polling;
        bool backlash = round % 5 == 3;
        bool paid = rival.FundsRepu >= 180_000m && round % 3 != 2;
        decimal pressure = paid ? 1.2m : 0.7m;
        if (paid) rival.FundsRepu -= 180_000m;
        if (target.EndorsementStatus == "EndorsingOpponent") pressure += 0.3m;
        if (target.EndorsementStatus == "EndorsingPlayer") pressure -= 0.3m;
        if (defended) pressure -= 0.9m;
        decimal swing = backlash ? -0.6m : pressure;
        swing = Math.Clamp(swing, -rival.Polling, office.Polling);
        office.Polling -= swing;
        rival.Polling += swing;
        if (!backlash && !defended)
        {
            target.PlayerReputation = Math.Max(0m, target.PlayerReputation - 7);
            if (target.PlayerReputation < 35)
            {
                if (target.EndorsementStatus == "EndorsingPlayer")
                    AddNews(country, "Endorsement lost", target.Name + " switched sides.", "Coalition desk", "Warning");
                target.EndorsementStatus = "EndorsingOpponent";
                target.EndorsedCandidate = rival.Name;
            }
        }
        foreach (var candidate in opponents) candidate.Momentum = 0;
        rival.Momentum = rival.Polling - previousRival;
        var tactic = backlash ? "attack backfired" : paid ? "ad campaign reached voters" : "volunteers held a rally";
        rival.RecentAction = $"{rival.Name} • {tactic} with {target.Name}.";
        var report = $"{rival.RecentAction} Your support {office.Polling - previous:+0.0;-0.0;0.0} points.";
        AddNews(country, "New national poll", report, "Election desk", swing > 0 ? "Warning" : "Positive");

        var partner = groups.Skip(round % groups.Count).Concat(groups.Take(round % groups.Count))
            .FirstOrDefault(g => g.Offer == "" && g.Agreement == "" && g.EndorsementStatus != "EndorsingPlayer");
        if (partner != null && groups.Count(g => g.RoundsLeft > 0) < 2)
        {
            partner.Offer = "Invitation";
            partner.RoundsLeft = 3;
            AddNews(country, "Partnership offered", partner.Name + " requests talks.", "Coalition desk", "Neutral");
        }
        NormalizeRacePolling(country);
        return report;
    }
}
