namespace Republic.Core.Networking;

using Republic.Core.Crises.Models;
using Republic.Core.Crises.Services;
using Republic.Core.Time;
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
            foreach (var c in World.Countries)
            {
                var episode = c.NationalCrises.LastOrDefault(x => x.Category == CrisisCategory.Political && x.TargetEntityId == c.Id);
                if (episode != null && tick <= episode.StageTick) continue;
                var before = episode?.Copy();
                var created = CrisisTriggerEngine.ObserveEpisode(c.NationalCrises, tick, CrisisCategory.Political,
                    c.Id, "Civil unrest", "Approval fell below 35%. Citizens are calling for relief.", c.ApprovalRating < 35);
                if (created != null || episode?.Stage != before?.Stage)
                    changes.Add((c, created == null ? before : null));
            }
            if (changes.Count == 0 || TrySaveWorld()) return true;
            _currentClock = old;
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
            if (!_playerCountries.TryGetValue(player, out var id) || GoverningCountry(player, id) is not { } c)
                return null;
            var strength = c.GetNationalStrength();
            return new
            {
                c.Name, c.Treasury.Balance, c.ApprovalRating, _currentClock.Tick, _currentClock.TimeString,
                strength.Lines, strength.Explanation, strength.Provisional,
                crises = c.NationalCrises.Where(x => !x.IsResolved)
                    .Select(x => new { x.Title, stage = x.Stage.ToString(), x.TriggeredAtTick }).ToArray(),
                decisions = PendingStories(c, _currentClock.Tick).ToList(),
                recent = c.StoryReceipts.TakeLast(5).Reverse().ToArray()
            };
        }
    }
}
