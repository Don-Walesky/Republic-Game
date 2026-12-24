namespace Republic.Core.Networking;

using System.Text.Json;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private readonly Dictionary<string, ulong> _lastActivity = new();

    private Country? OwnedOffice(string player)
    {
        if (!_playerCountries.TryGetValue(player, out var id) || !IsOwner(player, id)) return null;
        var country = World.Countries.FirstOrDefault(c => c.Id == id);
        if (country == null) return null;
        var career = country.History.Career;
        var party = career.Opposition ? country.OppositionParty : country.RulingParty;
        return !string.IsNullOrWhiteSpace(career.PlayerParty) && career.PlayerParty == party?.Name ? country : null;
    }

    // Heartbeats supply no client time. A gap longer than two refresh intervals gives no credit.
    public object? ActiveOffice(string player)
    {
        lock (_saveLock)
        {
            if (HasCorruptSaveDetected || OwnedOffice(player) is not { } c) return null;
            var now = _currentClock.Tick;
            var previous = _lastActivity.GetValueOrDefault(player, now);
            _lastActivity[player] = now;
            var delta = now > previous && now - previous <= 10 ? (long)(now - previous) : 0;
            var career = c.History.Career;
            if (career.Remaining <= delta)
            {
                if (!CommitOffice(c, PopulationPolicy.Destination(c, World.Countries, career.PlayedSeconds + career.Remaining), ResolveBallot))
                {
                    _lastActivity[player] = previous;
                    return null;
                }
            }
            else if (delta > 0 && (NationalAccounts.NeedsCheckpoint(c, delta) ||
                career.PlayedSeconds / 3600 != (career.PlayedSeconds + delta) / 3600))
            {
                if (!CommitOffice(c, PopulationPolicy.Destination(c, World.Countries, career.PlayedSeconds + delta), (nation, destination) =>
                {
                    OfficeEconomy.Advance(nation, career.PlayedSeconds + delta, World.Countries, BlockedPartners(nation));
                    PopulationPolicy.Transfer(nation, destination);
                    return true;
                }))
                {
                    _lastActivity[player] = previous;
                    return null;
                }
            }
            else if (delta > 0)
            {
                var before = career.PlayedSeconds;
                career.PlayedSeconds += delta;
                if (before / 60 != career.PlayedSeconds / 60 && !TrySaveWorld())
                {
                    career.PlayedSeconds = before;
                    _lastActivity[player] = previous;
                    return null;
                }
            }
            return ReadOffice(player);
        }
    }

    private bool ResolveBallot(Country c, Country? destination)
    {
        var time = _currentClock.SimulationTime ?? c.FoundingTime;
        if (c.LastElection is { } prior && time.UtcTimestamp <= prior.Boundary.UtcTimestamp)
            time = prior.Boundary.Add(TimeSpan.FromSeconds(1));
        var career = c.History.Career;
        OfficeEconomy.Advance(c, career.PlayedSeconds + career.Remaining, World.Countries, BlockedPartners(c));
        PopulationPolicy.Transfer(c, destination);
        if (c.RulingParty == null) return false;
        c.OppositionParty ??= new() { Name = "Civic Alliance", Support = 45 };
        var outgoing = c.RulingParty.Name;
        var delivered = c.DistrictProjects.Count(p => !p.Temporary && p.Completed != null);
        var delta = delivered - career.ReviewedProjects;
        var bonus = Math.Clamp(delta, 0, 3);
        var trust = career.Opposition ? NationalAccounts.InfrastructureVote(c) + c.Accounts.Economy.Property.Vote(c) + c.Accounts.Economy.Care.Vote + c.Accounts.Economy.Schools.Vote + c.Accounts.Economy.Safety.Vote + c.Accounts.Economy.Farms.Vote + c.Accounts.Economy.Ecology.Vote : career.Accountability(c).Points;
        var support = Math.Clamp((career.Elections == 0 ? 55 : c.RulingParty.Support)
            + (c.ApprovalRating - 50) * 0.2 + bonus + trust, 5, 95);
        c.RulingParty = c.RulingParty with { Support = support };
        c.OppositionParty = c.OppositionParty with { Support = 100 - support };
        var result = c.HoldElection(time);
        if (result == null) return false;
        if (outgoing != result.WinnerPartyName)
        {
            foreach (var seat in c.Cabinet.Keys.ToArray()) c.VacatePortfolio(seat);
            c.ActiveAppointment = null;
            c.ExportListing = null;
            c.SupplyOrders.RemoveAll(o => o.Delivered == 0);
            c.Legislature = new();
        }
        career.ReviewedProjects = delivered;
        career.LastAccountability = $"{result.WinnerPartyName} won with {result.WinnerSupport:0.#}%. Delivered works added {bonus} points to the incumbent. District accountability {trust:+0.#;-0.#;0}.";
        if (career.Opposition && result.WinnerPartyName == career.PlayerParty)
            career.ReturnedToOfficeAt = _currentClock.Tick;
        career.BeginNextTerm(c, result.WinnerPartyName);
        return true;
    }

    // Stage changes on the same serialized country representation used by the host save.
    // Both treasuries and inventories must commit together under _saveLock.
    private bool CommitOffice(Country original, Country? other, Func<Country, Country?, bool> mutate)
    {
        static Country Copy(Country source) =>
            JsonSerializer.Deserialize<Country>(JsonSerializer.SerializeToUtf8Bytes(source, JsonOptions), JsonOptions)!;
        void Install(Country nation)
        {
            World.Countries[World.Countries.FindIndex(n => n.Id == nation.Id)] = nation;
            _treasuries[nation.Id] = nation.Treasury;
        }
        var a = Copy(original);
        var b = other == null ? null : Copy(other);
        var saved = false;
        try
        {
            Install(a);
            if (b != null) Install(b);
            saved = mutate(a, b) && TrySaveWorld();
            return saved;
        }
        finally
        {
            if (!saved)
            {
                Install(original);
                if (other != null) Install(other);
            }
        }
    }
}
