namespace Republic.Core.Narrative.Services;

using Republic.Core.Cabinet.Models;
using Republic.Core.Narrative.Models;
using Republic.Core.World.Models;

internal static class ConstituencyAgenda
{
    private const ulong ResponseWindow = 3600;
    private static ulong Opens(Country country, StoryReceipt? last, int phase)
    {
        var start = last?.Tick ?? (ulong)Math.Max(0, country.FoundingTime.ElapsedDuration.TotalSeconds);
        var opens = start + (last == null ? 60UL : phase == 0 ? 86400UL : 300UL);
        if (phase == 2 && last != null)
        {
            var petition = last.StoryId.Replace("-hearing", "-petition", StringComparison.Ordinal);
            var contract = country.DistrictProjects.FirstOrDefault(p => p.PetitionId == petition);
            if (contract != null) opens = Math.Max(opens, contract.Due);
        }
        return Math.Max(opens, country.History.Career.ReturnedToOfficeAt);
    }

    // No spending or presidential signature is implied by a stakeholder closing a case.
    public static StoryReceipt? Expired(Country country, ulong tick)
    {
        var count = 0;
        StoryReceipt? last = null;
        foreach (var receipt in country.StoryReceipts)
        {
            if (!receipt.StoryId.StartsWith("district-", StringComparison.Ordinal)) continue;
            count++;
            last = receipt;
        }
        var phase = count % 3;
        if (tick < Opens(country, last, phase) + ResponseWindow) return null;
        var (step, actor, action, penalty) = phase switch
        {
            0 => ("petition", "Residents", "Residents march after the petition goes unanswered", 3),
            1 when country.Legislature.OppositionSeats > 0 =>
                ("hearing", "Opposition caucus", "Opposition convenes an inquiry without the presidency", 4),
            1 => ("hearing", "Public accounts committee", "Committee opens an independent inquiry", 2),
            _ => ("report", "Local press", "Newspaper publishes the citizen report without presidential comment", 2)
        };
        var id = $"district-{count / 3}-{step}";
        return new StoryReceipt("system:" + id, id, "unanswered", tick, 0,
            -Math.Min(country.ApprovalRating, penalty), null, actor, action);
    }

    // Hosted office ticks count elapsed seconds. Receipts are the durable cursor.
    public static StoryEvent? Pending(Country country, ulong tick)
    {
        var history = country.StoryReceipts.Where(r => r.StoryId.StartsWith("district-", StringComparison.Ordinal)).ToList();
        var last = history.LastOrDefault();
        var phase = history.Count % 3;
        var opens = Opens(country, last, phase);
        if (tick < opens) return null;

        var remaining = (int)Math.Ceiling(((double)opens + ResponseWindow - tick) / 60);
        var penalty = phase == 0 ? 3 : phase == 1 && country.Legislature.OppositionSeats > 0 ? 4 : 2;
        StoryEvent Motion(string id, string title, string text, StoryChoice first, StoryChoice second) =>
            new()
            {
                Id = id, Category = "Constituency", Title = title, IsTriggered = true,
                NarrativeText = $"{text} About {remaining} min left. No response costs {penalty} approval points, even while offline.",
                Choices = [first, second]
            };

        var round = history.Count / 3;
        var chamber = country.Legislature;
        var members = chamber.Lawmakers;
        var member = members.Count == 0 ? null : members[round % members.Count];
        var district = member?.Constituency ?? "the capital";
        var issue = (round % 3) switch
        {
            0 => "repairing the market road",
            1 => "restoring water to local clinics",
            _ => "rebuilding school roofs"
        };
        var finance = country.GetMinister(CabinetPortfolio.Finance)?.Name ?? "The Treasury director";
        var works = country.GetMinister(CabinetPortfolio.Infrastructure);
        var urgent = country.ApprovalRating < 35;
        var id = $"district-{round}";
        if (phase == 0)
        {
            var pressure = last?.ChoiceId == "unanswered" ? "Residents cite the unanswered report and demand action." : urgent ? "Residents have called a protest." : "Residents have submitted a petition.";
            var cost = works == null ? 12_000_000 : works.Competence >= 0.85 ? 9_000_000 : 10_000_000;
            var advice = country.Treasury.Balance < cost ? "advises against an unfunded commitment" : "confirms funds are available";
            var overdue = tick - opens >= 900;
            if (overdue)
                pressure += " The local paper published the unanswered petition. The budget committee has offered a smaller emergency contract.";
            var petition = Motion($"{id}-petition", $"Petition from {district} on {issue}",
                $"{pressure} {member?.Name ?? "The district clerk"} asks for help with {issue}. " +
                $"{works?.Name ?? "The public works director"} proposes a contract. Delivery pauses below 35% approval. {finance} {advice}.",
                Option("fund", "Fund permanent work (6 hours, +2 infrastructure points on delivery)", -cost, urgent ? 4 : 2),
                Option("defer", "Defer spending", 0, urgent ? -3 : -1));
            if (overdue)
                petition.Choices.Add(Option("temporary", "Authorize temporary repairs only (2 hours)", -3_000_000, 1));
            return petition;
        }

        var opposition = members.Where(m => m.CurrentParty == "Opposition" && !m.HasDefectedToRulingParty)
            .OrderBy(m => m == member).ThenByDescending(m => m.LoyaltyToOriginal).FirstOrDefault();
        var challenger = chamber.OppositionSeats > 0
            ? opposition?.Name ?? country.OppositionParty?.Name ?? "The opposition caucus"
            : "The public accounts committee";
        if (phase == 1)
        {
            var funded = last!.ChoiceId is "fund" or "temporary";
            var demand = last.ChoiceId == "unanswered" ? "joins protesting residents to demand an explanation" : funded ? "requests the contractor records" : "demands an explanation for the delay";
            var hearing = Motion($"{id}-hearing", $"Assembly hearing on {district}",
                $"{challenger} {demand} after your decision on {issue}. {finance} offers to testify.",
                Option("public", "Open the hearing to residents", -500_000, 1),
                Option("written", "Send a written response only", 0, chamber.HasWorkingMajority ? 0 : -2));
            if (last.ChoiceId == "unanswered" && chamber.OppositionSeats > 0)
                hearing.Choices.Add(Option("joint", "Accept an opposition and residents' oversight panel", -1_000_000, 3));
            return hearing;
        }

        var project = country.DistrictProjects.FirstOrDefault(p => p.PetitionId == history[^2].StoryId);
        var delivered = project is { Temporary: false, Completed: not null };
        var open = last!.ChoiceId is "public" or "joint";
        var report = project switch
        {
            { Completed: null } => "report unfinished work and request a new delivery date",
            { Temporary: false } => "inspect the completed work",
            { Temporary: true } => "warn that the temporary repairs will not last",
            _ => "document the outstanding repairs"
        };
        var source = last.ChoiceId == "joint" ? "the opposition and residents' joint findings" :
            last.ChoiceId == "unanswered" ? "the independent inquiry" :
            open ? "testimony from the hearing" : "the written response";
        return Motion($"{id}-report", $"Citizen report from {district}",
            $"Using {source}, residents {report}. The local paper asks {works?.Name ?? "the works department"} for a statement on {issue}.",
            Option("publish", "Publish the findings and hold a town hall", -250_000, delivered && open ? 2 : 1),
            Option("file", "File the report without comment", 0, delivered && open ? 0 : -1));
    }

    internal static StoryChoice Option(string id, string text, double cash, double approval) =>
        new() { Id = id, Text = text, Effects = [
            new() { TargetMetric = "Treasury", DeltaValue = cash },
            new() { TargetMetric = "Approval", DeltaValue = approval }
        ] };
}
