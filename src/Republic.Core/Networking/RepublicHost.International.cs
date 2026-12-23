namespace Republic.Core.Networking;

using Republic.Core.Economy.Treasury;
using Republic.Core.World;
using Republic.Core.World.Models;

public sealed record WorldBulletin(int Sequence, ulong Tick, string Category, string From, string To, string Summary);

public sealed partial class RepublicHost
{
    private List<WorldBulletin> _bulletins => World.Bulletins;
    public IReadOnlyList<WorldBulletin> Bulletins
    {
        get { lock (_saveLock) return _bulletins.ToArray(); }
    }

    public bool SubmitDiplomacy(string playerId, DiplomaticSnapshot decision)
    {
        lock (_saveLock)
        {
            var from = decision.FromCountryId;
            var to = decision.ToCountryId;
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) ||
                from.Equals(to, StringComparison.OrdinalIgnoreCase) || !IsOwner(playerId, from) ||
                decision.Status is not ("Recognized" or "Unrecognized" or "Sanctioned" or "AllianceOffered"))
                return false;
            if (_diplomacy.TryGetValue($"{from}:{to}", out var current) && current.Status == decision.Status)
                return false;
            BroadcastDiplomacy(decision);
            return true;
        }
    }

    public bool AreAllied(string a, string b) =>
        _diplomacy.TryGetValue($"{a}:{b}", out var first) && first.Status == "AllianceOffered" &&
        _diplomacy.TryGetValue($"{b}:{a}", out var second) && second.Status == "AllianceOffered";

    private int BlockedPartners(Country c) => World.Countries.Count(other =>
        other.Id != c.Id && Embargoed(c.Id, other.Id));

    private bool Embargoed(string a, string b) =>
        (_diplomacy.TryGetValue($"{a}:{b}", out var first) && first.Status == "Sanctioned") ||
        (_diplomacy.TryGetValue($"{b}:{a}", out var second) && second.Status == "Sanctioned");

    /// <summary>Publish a server announcement without granting clients an announcement route.</summary>
    public void PublishDeveloperNews(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (message.Length > 1000) throw new ArgumentOutOfRangeException(nameof(message));
        lock (_saveLock)
        {
            PublishBulletin("Developer update", string.Empty, string.Empty, message.Trim());
        }
    }

    private void PublishBulletin(string category, string from, string to, string summary)
    {
        var story = new WorldBulletin(_bulletins.Count + 1, _currentClock.Tick, category, from, to, summary);
        _bulletins.Add(story);
        foreach (var nation in World.Countries.Where(c => c.Id == from || c.Id == to))
        {
            var time = _currentClock.SimulationTime ?? nation.FoundingTime;
            nation.History.Publish(nation, time, category, $"{from} and {to} ? {category}", summary,
                category == "Trade" ? 0.01 : 0);
        }
        _ = BroadcastMessageAsync(new NetworkMessage { Type = "rgnn", SenderId = "host", Bulletin = story });
    }

    // Recurring contracts need a delivery scheduler. Do not charge for undelivered cycles.
    private static bool ValidSpotOffer(FlexibleTradeTerms t) =>
        !t.IsRecurring && double.IsFinite(t.CurrencyPayment) &&
        double.IsFinite(t.OfferedQuantity) && t.OfferedQuantity >= 0 &&
        double.IsFinite(t.RequestedQuantity) && t.RequestedQuantity >= 0 &&
        (t.OfferedQuantity == 0 || !string.IsNullOrWhiteSpace(t.OfferedResourceType)) &&
        (t.RequestedQuantity == 0 || !string.IsNullOrWhiteSpace(t.RequestedResourceType)) &&
        (t.CurrencyPayment != 0 || t.OfferedQuantity > 0 || t.RequestedQuantity > 0);

    private bool SettleSpot(FlexibleTradeTerms t, RepuTreasury proposer, RepuTreasury target)
    {
        if (!ValidSpotOffer(t)) return false;
        var payer = t.CurrencyPayment >= 0 ? proposer : target;
        var receiver = t.CurrencyPayment >= 0 ? target : proposer;
        var payment = Math.Abs(t.CurrencyPayment);
        if (payment > 0 && !CanMove(payer.Balance, receiver.Balance, payment)) return false;

        var a = World.Countries.FirstOrDefault(c => c.Id == t.ProposerCountryId)?.Inventory;
        var b = World.Countries.FirstOrDefault(c => c.Id == t.TargetCountryId)?.Inventory;
        var offered = t.OfferedResourceType?.Trim();
        var requested = t.RequestedResourceType?.Trim();
        if (t.OfferedQuantity > 0 || t.RequestedQuantity > 0)
        {
            if (a == null || b == null || ReferenceEquals(a, b)) return false;
            if (t.OfferedQuantity > 0 && t.RequestedQuantity > 0 &&
                string.Equals(offered, requested, StringComparison.OrdinalIgnoreCase)) return false;
            if (t.OfferedQuantity > 0 && !CanMove(a.GetQuantity(offered!), b.GetQuantity(offered!), t.OfferedQuantity)) return false;
            if (t.RequestedQuantity > 0 && !CanMove(b.GetQuantity(requested!), a.GetQuantity(requested!), t.RequestedQuantity)) return false;
        }

        // All legs validated under the same host lock before the first debit.
        if (payment > 0)
        {
            payer.Withdraw(payment);
            receiver.Deposit(payment);
            if ((t.OfferedQuantity > 0 || t.RequestedQuantity > 0) &&
                World.Countries.FirstOrDefault(c => c.Id == t.ProposerCountryId) is { } first &&
                World.Countries.FirstOrDefault(c => c.Id == t.TargetCountryId) is { } second)
            {
                if (t.CurrencyPayment >= 0) Republic.Core.World.Models.OfficeEconomy.Trade(second, first, payment);
                else Republic.Core.World.Models.OfficeEconomy.Trade(first, second, payment);
            }
        }
        if (t.OfferedQuantity > 0)
        {
            a!.Remove(offered!, t.OfferedQuantity);
            b!.Add(offered!, t.OfferedQuantity);
        }
        if (t.RequestedQuantity > 0)
        {
            b!.Remove(requested!, t.RequestedQuantity);
            a!.Add(requested!, t.RequestedQuantity);
        }
        return true;
    }

    private static bool CanMove(double source, double destination, double amount) =>
        source >= amount && source - amount < source &&
        double.IsFinite(destination + amount) && destination + amount > destination;
}
