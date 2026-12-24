namespace Republic.Core.Networking;

using Republic.Core.Narrative.Models;
using Republic.Core.World;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private const string Supplies = "Industrial supplies";
    private sealed record OfficeAction(string Id, string Section, string Text, string Verb, string? Target);

    // Confirmations expire when the mandate, receipt history or specific offer changes.
    private static OfficeAction Offer(Country c, string section, string verb, string text,
        string? target = null, string? revision = null) =>
        new($"{c.History.Career.Elections}/{c.StoryReceipts.Count}/{verb}/{target}/{revision}",
            section, text, verb, target);

    private string Relation(string from, string to) =>
        _diplomacy.TryGetValue($"{from}:{to}", out var relation) ? relation.Status : "Unrecognized";

    private IEnumerable<OfficeAction> OfficeActions(Country c)
    {
        var career = c.History.Career;
        var used = c.StoryReceipts.Where(r => r.StoryId == "office" &&
                r.ChoiceId.StartsWith($"{career.Elections}/", StringComparison.Ordinal))
            .Select(r => r.ChoiceId.Split('/').ElementAtOrDefault(2)).ToHashSet();
        bool Used(string verb) => used.Contains(verb);

        if (career.Opposition)
        {
            if (career.PlayedSeconds >= career.NextOutreach)
            {
                yield return Offer(c, "Opposition", "listen", "Meet district leaders   /   5 min cooldown");
                yield return Offer(c, "Opposition", "coalition", "Build a coalition   /   15 min cooldown");
                yield return Offer(c, "Opposition", "scrutiny", "Investigate spending   /   10 min cooldown");
            }
            yield break;
        }
        foreach (var option in DomesticActions(c)) yield return option;

        foreach (var defense in FrontierActions(c, Used("challenge"))) yield return defense;
        foreach (var loan in LendingActions(c)) yield return loan;
        foreach (var order in TradeActions(c)) yield return order;
        foreach (var member in c.Legislature.Lawmakers.Where(m => !m.HasDefectedToRulingParty))
        {
            yield return Offer(c, "Assembly", "grant", $"District grant for {member.Name}   /   R250,000   /   +{member.SeatWeight} seats", member.Id);
            if (member.LoyaltyToOriginal <= 50 && !c.Legislature.Lawmakers.Any(m => m.DefectionIncentive.StartsWith("Committee Chairmanship", StringComparison.Ordinal)))
                yield return Offer(c, "Assembly", "chair", $"Offer the committee chair to {member.Name}   /   -1 approval", member.Id);
        }
        if (c.Legislature.HasWorkingMajority && c.PendingBill == null)
        {
            foreach (var (category, policy) in NationalAccounts.Policies)
            {
                var verb = "bill-" + category;
                if (!Used(verb))
                    yield return Offer(c, "Assembly", verb, $"{policy.Title}   /   R{policy.Cash:+#,0;-#,0;0}   /   {policy.Effect}");
            }
        }

        if (!Used("produce"))
            yield return Offer(c, "Industry", "produce", "Manufacture 100 supply units   /   R2m   /   once per term");
        if (c.ExportListing != null)
            yield return Offer(c, "Industry", "withdraw", "Withdraw your export offer");
        else if (!c.SupplyOrders.Any(o => o.Delivered > 0) && c.Inventory.GetQuantity(Supplies) >= 100)
        {
            yield return Offer(c, "Industry", "list", "Offer 100 supply units to the first eligible buyer for R5m");
            if (c.ArmedForces.CompositeReadiness < 100)
                yield return Offer(c, "Defense", "equip", "Equip the armed forces   /   100 supply units   /   +10 readiness up to 100");
        }

        foreach (var peer in World.Countries.Where(n => n.Id != c.Id && _countryOwners.ContainsKey(n.Id)))
        {
            if (Facing(c, peer)) continue;
            var status = Relation(c.Id, peer.Id);
            var revision = $"{peer.History.Career.Elections}-{Relation(peer.Id, c.Id)}";
            if (status != "Recognized")
                yield return Offer(c, "Diplomacy", "Recognized", $"Normalize relations with {peer.Name} and end your sanctions or alliance offer", peer.Id, revision);
            if (status != "Sanctioned")
                yield return Offer(c, "Diplomacy", "Sanctioned", $"Sanction {peer.Name} and block bilateral trade", peer.Id, revision);
            if (!Embargoed(c.Id, peer.Id) && status != "AllianceOffered")
                yield return Offer(c, "Diplomacy", "AllianceOffered", $"Offer a mutual defense alliance to {peer.Name}", peer.Id, revision);
            if (peer.ExportListing is { } listing && !Embargoed(c.Id, peer.Id) && !peer.History.Career.Opposition)
                yield return Offer(c, "Industry", "buy", $"Buy 100 supply units from {peer.Name}   /   R5m", peer.Id, listing);
            yield return Offer(c, "Intelligence", "assess", $"Assess {peer.Name} military readiness   /   " +
                (AreAllied(c.Id, peer.Id) ? "free allied briefing" : "R1m"), peer.Id, revision);
            if (AreAllied(c.Id, peer.Id) && !Used("exercise") && !peer.History.Career.Opposition)
                yield return Offer(c, "Defense", "exercise", $"Joint exercise with {peer.Name}   /   R3m   /   both gain 5 readiness", peer.Id, revision);
        }
    }

    public StoryReceipt? SubmitOfficeAction(string player, string actionId, string requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 128 ||
            requestId.StartsWith("system:", StringComparison.Ordinal)) return null;
        lock (_saveLock)
        {
            if (HasCorruptSaveDetected || OwnedOffice(player) is not { } source) return null;
            var previous = source.StoryReceipts.FirstOrDefault(r => r.RequestId == requestId);
            if (previous != null) return previous.StoryId == "office" && previous.ChoiceId == actionId ? previous : null;
            var action = OfficeActions(source).FirstOrDefault(a => a.Id == actionId);
            if (action == null) return null;
            var target = action.Section == "Assembly" ? null : World.Countries.FirstOrDefault(c => c.Id == action.Target);
            if (action.Verb == "home-grid")
            {
                target = null;
                if (action.Target?.Split('/') is ["grid", _, "buy", var seller, _])
                {
                    target = World.Countries.FirstOrDefault(n => Uri.EscapeDataString(n.Id) == seller);
                    if (target == null) return null;
                }
            }
            var key = $"{source.Id}:{target?.Id}";
            _diplomacy.TryGetValue(key, out var prior);
            StoryReceipt? receipt = null;
            var committed = false;
            try
            {
                committed = CommitOffice(source, action.Section is "Contracts" or "Frontier" || action.Verb.StartsWith("loan-", StringComparison.Ordinal) || action.Verb is "buy" or "exercise" or "recon" or "home-grid" ? target : null, (c, peer) =>
                {
                    var cash = c.Treasury.Balance;
                    var approval = c.ApprovalRating;
                    var headline = ApplyOfficeAction(c, peer ?? target, action);
                    if (headline == null) return false;
                    var delta = c.Treasury.Balance - cash;
                    if (delta != 0 && !action.Verb.StartsWith("bill-", StringComparison.Ordinal)) c.Accounts.Book(c, headline, delta, 0);
                    receipt = new(requestId, "office", actionId, _currentClock.Tick, delta, c.ApprovalRating - approval,
                        null, action.Section, headline);
                    c.StoryReceipts.Add(receipt);
                    return true;
                });
                return committed ? receipt : null;
            }
            finally
            {
                if (!committed && action.Section == "Diplomacy")
                {
                    if (prior == null) _diplomacy.TryRemove(key, out _);
                    else _diplomacy[key] = prior;
                }
            }
        }
    }

    private string? ApplyOfficeAction(Country c, Country? peer, OfficeAction action)
    {
        var time = _currentClock.SimulationTime ?? c.FoundingTime;
        if (action.Verb.StartsWith("home-", StringComparison.Ordinal)) return DomesticDecision(c, action);
        if (action.Verb.StartsWith("loan-", StringComparison.Ordinal) && peer != null)
            return LendingDecision(c, peer, action);
        if (action.Verb == "screen")
        {
            if (!c.Treasury.TryWithdraw(1_000_000)) return null;
            c.Frontier.ScreenUntil = _currentClock.Tick + 1800;
            return "Counterintelligence screen active for 30 minutes";
        }
        if (peer != null && (action.Section == "Frontier" || action.Verb == "recon"))
            return FrontierDecision(c, peer, action.Verb);
        if (action.Section == "Contracts" && peer != null) return Negotiate(c, peer, action);
        switch (action.Verb)
        {
            case "coalition": case "listen": case "scrutiny":
                return c.History.Career.Organize(c, time, action.Verb);
            case "grant": case "chair":
                var result = c.Legislature.CourtLawmaker(action.Target!, action.Verb, c);
                return result.Success ? result.Message : null;
            case string verb when verb.StartsWith("bill-", StringComparison.Ordinal):
                var category = verb[5..];
                var policy = NationalAccounts.Policies[category];
                if (c.Treasury.Balance < -policy.Cash) return null;
                var bill = c.ProposeBill($"{policy.Title} (term {c.History.Career.Elections + 1})");
                if (bill == null || bill.Category != category) return null;
                var voted = c.VoteBill(bill, time);
                return voted is { EffectsFunded: true } ? $"{bill.Title} passed with {voted.AyesCount} votes" : null;
            case "produce":
                if (!c.Treasury.TryWithdraw(2_000_000)) return null;
                c.Inventory.Add(Supplies, 100);
                return "Manufactured 100 supply units";
            case "list":
                c.ExportListing = Guid.NewGuid().ToString("N");
                return "Export offer opened";
            case "withdraw":
                c.ExportListing = null;
                c.SupplyOrders.Clear();
                return "Export offer withdrawn";
            case "equip":
                if (!c.Inventory.TryRemove(Supplies, 100)) return null;
                Train(c, 10);
                return "Forces equipped with industrial supplies";
        }
        if (peer == null) return null;
        switch (action.Verb)
        {
            case "Recognized": case "Sanctioned": case "AllianceOffered":
                // Sanctions suspend commerce without undoing recognition of sovereignty.
                if (action.Verb != "Sanctioned")
                {
                    if (!c.HasRelation(peer.Id)) c.OpenRelation(peer.Id, time);
                    c.RecognizeRelation(peer.Id, time);
                }
                _diplomacy[$"{c.Id}:{peer.Id}"] = new(c.Id, peer.Id, action.Verb);
                return action.Verb switch
                {
                    "Recognized" => $"Relations normalized with {peer.Name}",
                    "Sanctioned" => $"Trade with {peer.Name} suspended",
                    _ => AreAllied(c.Id, peer.Id) ? $"Alliance confirmed with {peer.Name}" : $"Alliance proposed to {peer.Name}"
                };
            case "assess":
                if (!AreAllied(c.Id, peer.Id) && !c.Treasury.TryWithdraw(1_000_000)) return null;
                var rating = peer.ArmedForces.CompositeReadiness;
                var estimate = rating >= 85 ? "high (85-100)" : rating >= 60 ? "moderate (60-84)" : "low (below 60)";
                return $"{peer.Name} readiness estimate at tick {_currentClock.Tick} was {estimate}";
            case "exercise":
                if (!c.Treasury.TryWithdraw(3_000_000)) return null;
                Train(c, 5);
                Train(peer, 5);
                NotifyPartner(peer, $"Joint exercises with {c.Name}", 0);
                return $"Joint exercises with {peer.Name}";
            case "buy":
                var terms = new FlexibleTradeTerms(peer.Id, c.Id, Supplies, 100, currencyPayment: -5_000_000, createdAt: time);
                if (!SettleSpot(terms, peer.Treasury, c.Treasury)) return null;
                peer.ExportListing = null;
                peer.SupplyOrders.Clear();
                var sale = $"Sold 100 supply units to {c.Name}";
                peer.Accounts.Book(peer, sale, 5_000_000, 0);
                NotifyPartner(peer, sale, 5_000_000);
                return $"Purchased 100 supply units from {peer.Name}";
            default: return null;
        }
    }

    private void NotifyPartner(Country peer, string text, double cash, double approval = 0) =>
        peer.StoryReceipts.Add(new("system:" + Guid.NewGuid().ToString("N"), "partner", "settled",
            _currentClock.Tick, cash, approval, null, "International", text));

    private static void Train(Country c, int points)
    {
        foreach (var branch in c.ArmedForces.Branches)
            branch.ReadinessScore = Math.Min(100, branch.ReadinessScore + points);
    }
}
