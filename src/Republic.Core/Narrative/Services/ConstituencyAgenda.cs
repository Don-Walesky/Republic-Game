namespace Republic.Core.Narrative.Services;

using Republic.Core.Cabinet.Models;
using Republic.Core.Narrative.Models;
using Republic.Core.World.Models;

internal static class ConstituencyAgenda
{
    // Hosted office ticks count elapsed seconds. Receipts are the durable cursor.
    public static StoryEvent? Pending(Country country, ulong tick)
    {
        var history = country.StoryReceipts.Where(r => r.StoryId.StartsWith("district-", StringComparison.Ordinal)).ToList();
        var last = history.LastOrDefault();
        var phase = history.Count % 3;
        var start = last?.Tick ?? (ulong)Math.Max(0, country.FoundingTime.ElapsedDuration.TotalSeconds);
        ulong delay = last == null ? 60UL : phase == 0 ? 86400UL : 300UL;
        if (tick < start || tick - start < delay) return null;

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
            var pressure = urgent ? "Residents have called a protest." : "Residents have submitted a petition.";
            var cost = works == null ? 12_000_000 : 10_000_000;
            var advice = country.Treasury.Balance < cost ? "advises against an unfunded commitment" : "confirms funds are available";
            var overdue = tick - start - delay >= 900;
            if (overdue)
                pressure += " The local paper published the unanswered petition. The budget committee has offered a smaller emergency contract.";
            var petition = Motion($"{id}-petition", $"Petition from {district} on {issue}",
                $"{pressure} {member?.Name ?? "The district clerk"} asks for help with {issue}. " +
                $"{works?.Name ?? "The public works director"} proposes a contract. Delivery pauses below 35% approval. {finance} {advice}.",
                Option("fund", "Fund permanent work (10 min, +2 infrastructure points on delivery)", -cost, urgent ? 4 : 2),
                Option("defer", "Defer spending", 0, urgent ? -3 : -1));
            if (overdue)
                petition.Choices.Add(Option("temporary", "Authorize temporary repairs only (3 min)", -3_000_000, 1));
            return petition;
        }

        var opposition = members.FirstOrDefault(m => m.CurrentParty == "Opposition" && !m.HasDefectedToRulingParty);
        var challenger = chamber.OppositionSeats > 0
            ? opposition?.Name ?? country.OppositionParty?.Name ?? "The opposition caucus"
            : "The public accounts committee";
        if (phase == 1)
        {
            var funded = last!.ChoiceId is "fund" or "temporary";
            var demand = funded ? "requests the contractor records" : "demands an explanation for the delay";
            return Motion($"{id}-hearing", $"Assembly hearing on {district}",
                $"{challenger} {demand} after your decision on {issue}. {finance} offers to testify.",
                Option("public", "Open the hearing to residents", -500_000, 1),
                Option("written", "Send a written response only", 0, chamber.HasWorkingMajority ? 0 : -2));
        }

        var project = country.DistrictProjects.FirstOrDefault(p => p.PetitionId == history[^2].StoryId);
        var delivered = project is { Temporary: false, Completed: not null };
        var open = last!.ChoiceId == "public";
        var report = project switch
        {
            { Completed: null } => "report unfinished work and request a new delivery date",
            { Temporary: false } => "inspect the completed work",
            { Temporary: true } => "warn that the temporary repairs will not last",
            _ => "document the outstanding repairs"
        };
        var source = open ? "testimony from the hearing" : "the written response";
        return Motion($"{id}-report", $"Citizen report from {district}",
            $"Using {source}, residents {report}. The local paper asks {works?.Name ?? "the works department"} for a statement on {issue}.",
            Option("publish", "Publish the findings and hold a town hall", -250_000, delivered && open ? 2 : 1),
            Option("file", "File the report without comment", 0, delivered && open ? 0 : -1));
    }

    private static StoryEvent Motion(string id, string title, string text, StoryChoice first, StoryChoice second) =>
        new() { Id = id, Category = "Constituency", Title = title, NarrativeText = text, IsTriggered = true, Choices = [first, second] };

    private static StoryChoice Option(string id, string text, double cash, double approval) =>
        new() { Id = id, Text = text, Effects = [
            new() { TargetMetric = "Treasury", DeltaValue = cash },
            new() { TargetMetric = "Approval", DeltaValue = approval }
        ] };
}
