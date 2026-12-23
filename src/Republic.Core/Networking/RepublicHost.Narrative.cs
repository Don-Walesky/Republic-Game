namespace Republic.Core.Networking;

using Republic.Core.Crises.Models;
using Republic.Core.Crises.Services;
using Republic.Core.Narrative.Models;
using Republic.Core.Narrative.Services;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private Country? GoverningCountry(string playerId, string countryId)
    {
        if (!IsOwner(playerId, countryId)) return null;
        var country = World.Countries.FirstOrDefault(c => c.Id == countryId);
        if (country == null) return null;
        var career = country.History.Career;
        return !career.Opposition && !string.IsNullOrWhiteSpace(career.PlayerParty)
            && career.PlayerParty == country.RulingParty?.Name ? country : null;
    }

    private static IEnumerable<StoryEvent> PendingStories(Country country, ulong tick)
    {
        foreach (var episode in country.NationalCrises.Where(c => c.TargetEntityId == country.Id &&
            c.Category == CrisisCategory.Political && !c.IsResolved && !c.Responded && country.ApprovalRating < 35))
        {
            yield return new StoryEvent
            {
                Id = episode.Id, Title = episode.Title, Category = "Crisis", IsTriggered = true,
                NarrativeText = episode.Description,
                Choices = [new StoryChoice
                {
                    Id = "relief", Text = "Fund civil reform and public aid",
                    Effects = [new() { TargetMetric = "Treasury", DeltaValue = -30_000_000 },
                               new() { TargetMetric = "Approval", DeltaValue = 10 }]
                }]
            };
        }
        if (ConstituencyAgenda.Pending(country, tick) is { } motion) yield return motion;

        foreach (var proposal in CabinetAgenda.Pending(country, tick)) yield return proposal;

        foreach (var story in StoryCatalogue.Create())
        {
            if (country.StoryReceipts.Any(r => r.StoryId == story.Id)) continue;
            if ((story.PrerequisiteTick > 0 && tick >= story.PrerequisiteTick)
                || country.StoryReceipts.Any(r => r.FollowUpEventId == story.Id))
            {
                if (story.Id == "story-border-skirmish")
                    story.Choices[0] = new StoryChoice
                    {
                        Id = "deploy", Text = "Deploy a task force (+5 military readiness up to 100)",
                        Effects = story.Choices[0].Effects, OutcomeDescription = story.Choices[0].OutcomeDescription
                    };
                story.IsTriggered = true;
                yield return story;
            }
        }
    }

    public IReadOnlyList<StoryEvent> GetPendingStories(string playerId, string countryId)
    {
        lock (_saveLock)
        {
            var country = GoverningCountry(playerId, countryId);
            return country == null ? [] : PendingStories(country, _currentClock.Tick).ToList();
        }
    }

    // Trusted host callers only. Never accept the player identity from a request payload.
    public StoryReceipt? SubmitStoryChoice(string playerId, string countryId, string storyId,
        string choiceId, string requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128 || requestId.StartsWith("system:", StringComparison.Ordinal)) return null;
        lock (_saveLock)
        {
            var country = GoverningCountry(playerId, countryId);
            if (country == null || HasCorruptSaveDetected || string.IsNullOrWhiteSpace(SaveFilePath))
                return null;

            var receipts = country.StoryReceipts;
            var previous = receipts.FirstOrDefault(r => r.RequestId == requestId);
            if (previous != null)
                return previous.StoryId == storyId && previous.ChoiceId == choiceId ? previous : null;

            var tick = _currentClock.Tick;
            var story = PendingStories(country, tick).FirstOrDefault(s => s.Id == storyId);
            var choice = story?.Choices.FirstOrDefault(c => c.Id == choiceId);
            if (story == null || choice == null) return null;

            double cash = 0, approval = 0;
            foreach (var effect in choice.Effects)
            {
                if (!double.IsFinite(effect.DeltaValue) || effect.TargetId != null) return null;
                switch (effect.TargetMetric)
                {
                    case "Treasury": cash += effect.DeltaValue; break;
                    case "Approval": approval += effect.DeltaValue; break;
                    default: return null;
                }
            }

            var before = country.ApprovalRating;
            var after = Math.Clamp(before + approval, 0, 100);
            var receipt = new StoryReceipt(requestId, storyId, choiceId, tick, cash,
                after - before, choice.FollowUpEventId);
            var accounts = country.Accounts;
            var opening = accounts.OpeningGdp;
            var recent = accounts.Recent.ToArray();
            var crisis = country.NationalCrises.FirstOrDefault(c => c.Id == storyId);
            var original = crisis?.Copy();
            var deployment = storyId == "story-border-skirmish" && choiceId == "deploy"
                ? country.ArmedForces.Branches.Select(b => (Branch: b, Before: b.ReadinessScore)).ToArray() : [];
            var nominee = CabinetAgenda.Appointment(story, choiceId);
            var capacity = nominee == null ? null : country.StateCapacity.Clone();
            var hadVacancy = nominee != null && country.Cabinet.ContainsKey(nominee.Portfolio);
            DistrictProject? project = null;
            if (story.Category == "Constituency" && choiceId is "fund" or "temporary")
            {
                var temporary = choiceId == "temporary";
                project = new(storyId, story.Title, temporary, tick, tick + (temporary ? 7200UL : 21600UL));
            }
            CrisisRecord? newUnrest = null;
            var committed = country.Treasury.TrySettle(cash, () =>
            {
                var saved = false;
                try
                {
                    country.ApprovalRating = after;
                    foreach (var unit in deployment) unit.Branch.ReadinessScore = Math.Min(100, unit.Before + 5);
                    receipts.Add(receipt);
                    if (nominee != null) country.AppointMinister(nominee);
                    if (project != null) country.DistrictProjects.Add(project);
                    if (before >= 35 && after < 35 && !country.NationalCrises.Any(c =>
                        c.TargetEntityId == country.Id && c.Category == CrisisCategory.Political && !c.IsResolved))
                        newUnrest = CrisisTriggerEngine.ObserveEpisode(country.NationalCrises, tick, CrisisCategory.Political,
                            country.Id, "Civil unrest", "Approval fell below 35%. Citizens are calling for relief.", true);
                    if (crisis != null)
                    {
                        crisis.Responded = true;
                        crisis.Stage = CrisisStage.Intervention;
                        crisis.StageTick = tick;
                    }
                    if (cash != 0) accounts.Book(country, story.Title, cash, 0);
                    saved = TrySaveWorld();
                    return saved;
                }
                finally
                {
                    if (!saved)
                    {
                        country.ApprovalRating = before;
                        foreach (var unit in deployment) unit.Branch.ReadinessScore = unit.Before;
                        receipts.Remove(receipt);
                        if (nominee != null)
                        {
                            if (hadVacancy) country.Cabinet[nominee.Portfolio] = null;
                            else country.Cabinet.Remove(nominee.Portfolio);
                            country.StateCapacity = capacity!;
                        }
                        if (project != null) country.DistrictProjects.Remove(project);
                        if (newUnrest != null) country.NationalCrises.Remove(newUnrest);
                        if (crisis != null && original != null)
                            country.NationalCrises[country.NationalCrises.IndexOf(crisis)] = original;
                        accounts.OpeningGdp = opening;
                        accounts.Recent.Clear();
                        accounts.Recent.AddRange(recent);
                    }
                }
            });
            return committed ? receipt : null;
        }
    }
}
