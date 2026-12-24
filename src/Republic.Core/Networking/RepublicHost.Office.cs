namespace Republic.Core.Networking;

using Republic.Core.Crises.Models;
using Republic.Core.Crises.Services;
using Republic.Core.Time;
using Republic.Core.Narrative.Models;
using Republic.Core.Narrative.Services;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    public bool ProvisionOffice(string player, Country nation)
    {
        lock (_saveLock)
        {
            if (HasCorruptSaveDetected || string.IsNullOrWhiteSpace(player)
                || _countryOwners.ContainsKey(nation.Id) || _playerCountries.ContainsKey(player)
                || World.Countries.Any(c => c.Id == nation.Id)) return false;
            _countryOwners[nation.Id] = player;
            _playerCountries[player] = nation.Id;
            _treasuries[nation.Id] = nation.Treasury;
            World.Countries.Add(nation);
            if (TrySaveWorld()) return true;
            World.Countries.Remove(nation);
            _countryOwners.TryRemove(nation.Id, out _);
            _playerCountries.TryRemove(player, out _);
            _treasuries.TryRemove(nation.Id, out _);
            return false;
        }
    }

    public bool AdvanceOffices(RepublicTime time, ulong tick)
    {
        lock (_saveLock)
        {
            if (HasCorruptSaveDetected || tick < _currentClock.Tick) return false;
            var old = _currentClock;
            _currentClock = NetworkClockSnapshot.FromRepublicTime(time, tick);
            var changes = new List<(Country Country, CrisisRecord? Before)>();
            var interventions = new List<(Country Nation, double Approval, StoryReceipt Receipt)>();
            var deliveries = new List<(Country Country, int Index, DistrictProject Before, double? Condition)>();
            foreach (var c in World.Countries)
            {
                if (_countryOwners.ContainsKey(c.Id) && !c.History.Career.Opposition &&
                    ConstituencyAgenda.Expired(c, tick) is { } intervention)
                {
                    interventions.Add((c, c.ApprovalRating, intervention));
                    c.ApprovalRating += intervention.ApprovalChange;
                    c.StoryReceipts.Add(intervention);
                }
                // Work can resume once public order returns. Only permanent repairs improve capacity.
                if (c.ApprovalRating >= 35)
                {
                    for (var i = 0; i < c.DistrictProjects.Count; i++)
                    {
                        var project = c.DistrictProjects[i];
                        if (project.Completed != null || project.Due > tick) continue;
                        var condition = c.StateCapacity.InfrastructureCondition;
                        deliveries.Add((c, i, project, condition));
                        c.DistrictProjects[i] = project with { Completed = tick };
                        if (!project.Temporary)
                            c.StateCapacity.InfrastructureCondition = Math.Min(1, (condition ?? 0.3) + 0.02);
                    }
                }
                var episode = c.NationalCrises.LastOrDefault(x => x.Category == CrisisCategory.Political && x.TargetEntityId == c.Id);
                if (episode != null && tick <= episode.StageTick) continue;
                var before = episode?.Copy();
                var created = CrisisTriggerEngine.ObserveEpisode(c.NationalCrises, tick, CrisisCategory.Political,
                    c.Id, "Civil unrest", "Approval fell below 35%. Citizens are calling for relief.", c.ApprovalRating < 35);
                if (created != null || episode?.Stage != before?.Stage)
                    changes.Add((c, created == null ? before : null));
            }
            if ((changes.Count == 0 && deliveries.Count == 0 && interventions.Count == 0) || TrySaveWorld()) return ResolveContests(tick) && DeliverOrders(tick);
            _currentClock = old;
            foreach (var (nation, approval, receipt) in interventions)
            {
                nation.StoryReceipts.Remove(receipt);
                nation.ApprovalRating = approval;
            }
            foreach (var delivery in deliveries.AsEnumerable().Reverse())
            {
                delivery.Country.DistrictProjects[delivery.Index] = delivery.Before;
                delivery.Country.StateCapacity.InfrastructureCondition = delivery.Condition;
            }
            foreach (var (country, prior) in changes)
            {
                var list = country.NationalCrises;
                if (prior == null) list.RemoveAt(list.Count - 1);
                else list[list.FindIndex(x => x.Id == prior.Id)] = prior;
            }
            return false;
        }
    }

    public object? ReadOffice(string player)
    {
        lock (_saveLock)
        {
            if (OwnedOffice(player) is not { } c)
                return null;
            var strength = c.GetNationalStrength();
            return new
            {
                c.Name, c.Treasury.Balance, c.ApprovalRating, _currentClock.Tick, _currentClock.TimeString,
                cabinet = c.Cabinet.Values.OfType<Republic.Core.Cabinet.Models.Minister>()
                    .Select(m => new { m.Name, portfolio = m.Portfolio.ToString(), m.Competence, m.Integrity }).ToArray(),
                projects = c.DistrictProjects.Where(p => p.Completed == null).Concat(
                    c.DistrictProjects.Where(p => p.Completed != null).TakeLast(3)).ToArray(),
                infrastructure = c.StateCapacity.InfrastructureCondition ?? 0.3,
                strength.Lines, strength.Explanation, strength.Provisional,
                crises = c.NationalCrises.Where(x => !x.IsResolved)
                    .Select(x => new { x.Title, stage = x.Stage.ToString(), x.TriggeredAtTick }).ToArray(),
                career = c.History.Career.Report(c),
                ruling = c.RulingParty?.Name, seats = c.Legislature.RulingPartySeats,
                readiness = c.ArmedForces.CompositeReadiness, supplies = c.Inventory.GetQuantity(Supplies),
                listed = c.ExportListing != null,
                orders = OrderReport(c).ToArray(),
                frontier = FrontierReport(c).ToArray(),
                economy = c.Accounts.Economy.Report(c, World.Countries, id => Embargoed(c.Id, id)),
                infrastructureReport = NationalAccounts.Infrastructure(c),
                domestic = DomesticReport(c).ToArray(),
                actions = OfficeActions(c).ToArray(),
                standings = World.Countries.Where(n => _countryOwners.ContainsKey(n.Id))
                    .Select(n => new { n.Name, strength = n.GetNationalStrength().Total, home = n.Id == c.Id,
                        relation = Relation(c.Id, n.Id), incoming = Relation(n.Id, c.Id) })
                    .OrderByDescending(n => n.strength).ThenBy(n => n.Name).ToArray(),
                decisions = c.History.Career.Opposition ? [] : PendingStories(c, _currentClock.Tick).ToList(),
                recent = c.StoryReceipts.TakeLast(5).Reverse().ToArray()
            };
        }
    }
}
