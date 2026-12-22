namespace Republic.Core.Networking;

using Republic.Core.World;
using Republic.Core.World.Models;

public sealed partial class RepublicHost
{
    private const ulong ShipmentInterval = 900;

    private IEnumerable<(Country Seller, Country Buyer, SupplyOrder Order)> Orders()
    {
        foreach (var seller in World.Countries)
        foreach (var order in seller.SupplyOrders)
            if (World.Countries.FirstOrDefault(n => n.Id == order.Buyer) is { } buyer)
                yield return (seller, buyer, order);
    }

    private string? Blocked(Country seller, Country buyer, SupplyOrder order)
    {
        if (Facing(seller, buyer)) return "border conflict";
        if (Embargoed(seller.Id, buyer.Id)) return "sanctions";
        if (buyer.Treasury.Balance < order.Payment || seller.Inventory.GetQuantity(Supplies) < 25)
            return "settlement unavailable";
        return null;
    }

    private IEnumerable<string> OrderReport(Country c)
    {
        foreach (var (seller, buyer, order) in Orders())
        {
            if (seller != c && buyer != c) continue;
            var status = order.Countered ? "seller counteroffer" : "buyer bid";
            if (order.Delivered > 0)
            {
                var wait = order.Due > _currentClock.Tick ? (order.Due - _currentClock.Tick + 59) / 60 : 0;
                status = $"{order.Delivered}/4 delivered. " + (Blocked(seller, buyer, order) is { } reason
                    ? $"Paused ({reason})" : $"Next shipment in {wait} min");
            }
            yield return $"{seller.Name} to {buyer.Name}   /   R{order.Payment:N0} per 25 units   /   {status}";
        }
    }

    private IEnumerable<OfficeAction> TradeActions(Country c)
    {
        foreach (var seller in World.Countries.Where(n => n != c && n.ExportListing != null &&
            _countryOwners.ContainsKey(n.Id) && !n.History.Career.Opposition && !Facing(n, c) && !Embargoed(n.Id, c.Id)))
        {
            if (seller.SupplyOrders.Any(o => o.Buyer == c.Id)) continue;
            foreach (var price in new[] { 3, 4 })
                yield return Offer(c, "Contracts", $"bid-{price}",
                    $"Bid R{price}m for 100 units from {seller.Name}. Four paid shipments, first on acceptance then every 15 min.",
                    seller.Id, seller.ExportListing);
        }
        foreach (var (seller, buyer, order) in Orders())
        {
            if (c != seller && c != buyer) continue;
            var selling = c == seller;
            var peer = selling ? buyer : seller;
            var side = selling ? "sell" : "purchase";
            var description = $"{seller.Name} to {buyer.Name} at R{order.Payment:N0} per 25 units";
            yield return Offer(c, "Contracts", side + "-cancel", $"Cancel remaining terms: {description}", peer.Id, order.Revision);
            if (order.Delivered != 0 || peer.History.Career.Opposition || Facing(c, peer) || Embargoed(c.Id, peer.Id)) continue;
            if (selling == order.Countered) continue;
            yield return Offer(c, "Contracts", side + "-accept", $"Accept {description}. Four shipments, first now then every 15 min.",
                peer.Id, order.Revision);
            if (selling)
                yield return Offer(c, "Contracts", "counter", $"Counter {buyer.Name} at R{order.Millions + 1}m total. Four shipments.",
                    peer.Id, order.Revision);
        }
    }

    private string? Negotiate(Country c, Country peer, OfficeAction action)
    {
        var selling = action.Verb.StartsWith("sell-", StringComparison.Ordinal) || action.Verb == "counter";
        var seller = selling ? c : peer;
        var buyer = selling ? peer : c;
        var orders = seller.SupplyOrders;
        var revision = Guid.NewGuid().ToString("N");
        if (action.Verb is "bid-3" or "bid-4")
        {
            var price = action.Verb == "bid-3" ? 3 : 4;
            orders.Add(new(buyer.Id, revision, price, false));
            NotifyPartner(seller, $"{buyer.Name} bid R{price}m for four shipments", 0);
            return $"Bid submitted to {seller.Name} for R{price}m";
        }
        var order = orders.Single(o => o.Buyer == buyer.Id);
        if (action.Verb.EndsWith("-cancel", StringComparison.Ordinal))
        {
            orders.Remove(order);
            NotifyPartner(peer, $"{c.Name} closed the remaining supply terms", 0);
            return $"Supply terms with {peer.Name} closed";
        }
        if (action.Verb == "counter")
        {
            orders[orders.IndexOf(order)] = order with { Revision = revision, Millions = order.Millions + 1, Countered = true };
            NotifyPartner(buyer, $"{seller.Name} countered at R{order.Millions + 1}m", 0);
            return $"Counteroffer sent to {buyer.Name}";
        }
        if (seller.ExportListing == null || seller.Inventory.GetQuantity(Supplies) < 100) return null;
        seller.ExportListing = null;
        orders.RemoveAll(o => o != order);
        return Ship(seller, buyer, order, c);
    }

    private string? Ship(Country seller, Country buyer, SupplyOrder order, Country? actor)
    {
        if (Blocked(seller, buyer, order) != null) return null;
        var terms = new FlexibleTradeTerms(seller.Id, buyer.Id, Supplies, 25, currencyPayment: -order.Payment,
            createdAt: _currentClock.SimulationTime ?? seller.FoundingTime);
        if (!SettleSpot(terms, seller.Treasury, buyer.Treasury)) return null;
        seller.SupplyOrders.Remove(order);
        var count = order.Delivered + 1;
        if (count < 4)
            seller.SupplyOrders.Add(order with { Delivered = count, Due = _currentClock.Tick + ShipmentInterval,
                Revision = Guid.NewGuid().ToString("N") });
        var headline = $"Shipment {count}/4: {seller.Name} delivered 25 units to {buyer.Name}";
        foreach (var party in new[] { seller, buyer })
        {
            if (party == actor) continue; // The submitting office books its own receipt.
            var cash = party == seller ? order.Payment : -order.Payment;
            party.Accounts.Book(party, headline, cash, 0);
            NotifyPartner(party, headline, cash);
        }
        return headline;
    }

    private bool DeliverOrders(ulong tick)
    {
        foreach (var (seller, buyer, order) in Orders().Where(x => x.Order.Delivered > 0 && x.Order.Due <= tick).ToArray())
        {
            // Another settlement may have replaced a participating country earlier this tick.
            var from = World.Countries.Single(n => n.Id == seller.Id);
            var to = World.Countries.Single(n => n.Id == buyer.Id);
            if (Blocked(from, to, order) != null) continue;
            if (!CommitOffice(from, to, (a,b) => Ship(a, b!, order, null) != null)) return false;
        }
        return true;
    }
}
