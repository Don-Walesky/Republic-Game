namespace Republic.Core.World.Models;

public sealed partial class CapitalMarket
{
    private sealed record Order(string Key, string Text, double Cost, Action Execute);

    private IEnumerable<Order> Orders(Country c, IEnumerable<Country>? peers, Func<string, bool>? embargo)
    {
        if (c.History.Career.Opposition) yield break;
        Order Offer(string id, string text, Action execute, double cost = 0) =>
            new($"exchange/{Revision}/{id}", text, cost, execute);

        if (Crash && !Supported)
        {
            if (c.Treasury.Balance >= 2000000)
                yield return Offer("support", "Fund market stabilization / R2m treasury cost / Restore 7 confidence and 1 approval", () =>
                {
                    Supported = true;
                    c.BusinessConfidence.Score = Math.Min(100, c.BusinessConfidence.Score + 7);
                    c.HappinessRating = Math.Min(100, c.HappinessRating + 1);
                }, 2000000);
        }
        if (!Crash)
        {
            if (CapitalRaised == 0)
            {
                var price = Math.Round(20 * LastClose / 2500, 2);
                yield return Offer("list", $"Approve Foundry Automation IPO / 500,000 shares at R{price:N2} / Private proceeds R{500000 * price:N0}", () =>
                {
                    Prices["FAB"] = price;
                    CapitalRaised = price * 500000;
                    c.Accounts.Book(c, "Foundry Automation expansion", 0, CapitalRaised * .2);
                });
            }
            if (SoldQuarters < 4)
            {
                var price = Prices.GetValueOrDefault("GRID", 32);
                var proceeds = price * 250000;
                yield return Offer("privatize", $"Sell 25% of National Grid Services / Treasury receives R{proceeds:N2} / State retains {75 - SoldQuarters * 25}% / Lose 2 approval", () =>
                {
                    Prices["GRID"] = price;
                    SoldQuarters++;
                    c.Treasury.Deposit(proceeds);
                    c.HappinessRating = Math.Max(0, c.HappinessRating - 2);
                });
            }
        }
        if (PublicIncome > 0)
            yield return Offer("income", $"Transfer state dividends of R{PublicIncome:N2} to treasury", () =>
            {
                c.Treasury.Deposit(PublicIncome);
                PublicIncome = 0;
            });
        if (c.Treasury.Balance >= 5000000)
            yield return Offer("fund", FundOpen ? "Add R5m from treasury to sovereign fund" : "Establish sovereign wealth fund / Transfer R5m from treasury", () =>
            {
                FundOpen = true;
                Cash += 5000000;
            }, 5000000);
        if (!FundOpen) yield break;
        if (Cash >= .01)
        {
            var draw = Math.Min(5000000, Cash);
            yield return Offer("draw", $"Return R{draw:N2} of fund cash to treasury", () =>
            {
                Cash -= draw;
                c.Treasury.Deposit(draw);
            });
        }
        foreach (var equity in Quotes(c, peers))
        {
            var quote = $"{equity.Key}/{equity.Session}/{(long)Math.Round(equity.Price * 100)}";
            var gross = equity.Price * Lot;
            if (Portfolio.TryGetValue(equity.Key, out var holding))
            {
                var proceeds = Math.Round(gross * .995, 2);
                yield return Offer("sell/" + quote, $"Sell {equity.Label} / R{proceeds:N2} to fund after fee", () =>
                {
                    Collect(equity, holding);
                    Cash += proceeds;
                    Realized += proceeds - holding.Cost;
                    Portfolio.Remove(equity.Key);
                });
            }
            else
            {
                if (equity.Issuer != null && embargo?.Invoke(equity.Issuer) == true) continue;
                var total = Math.Round(gross * 1.005, 2);
                if (Cash >= total)
                    yield return Offer("buy/" + quote, $"Buy {equity.Label} / 10,000 shares for R{total:N2} from fund including fee", () =>
                    {
                        Cash -= total;
                        Portfolio[equity.Key] = new(total, equity.Distributed);
                    });
            }
        }
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c, IEnumerable<Country>? peers, Func<string, bool>? embargo) =>
        Orders(c, peers, embargo).Select(o => new NationalAccounts.ManagementOption(o.Key, o.Text, o.Cost));

    internal string? Decide(Country c, string key, IEnumerable<Country>? peers = null, Func<string, bool>? embargo = null)
    {
        var order = Orders(c, peers, embargo).FirstOrDefault(o => o.Key == key);
        if (order == null || (order.Cost > 0 && !c.Treasury.TryWithdraw(order.Cost))) return null;
        order.Execute();
        Revision++;
        return order.Text;
    }

    internal object Report(Country c, IEnumerable<Country>? peers, Func<string, bool>? embargo)
    {
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        var shares = Quotes(c, peers).ToArray();
        var value = shares.Where(s => Portfolio.ContainsKey(s.Key)).Sum(s => s.Price * Lot);
        Group("Republic Composite Index",
            $"Day {Day} / {LastClose:N1} points / Daily change {Change:+0.00;-0.00;0}%",
            Crash ? (Supported ? "Stabilization funded. Listings reopen after a normal close." : "Crash. Confidence and approval fell. New offerings suspended.") :
                "Markets close every 24 active hours. A fall of 15% triggers a crash. Rates, taxes, stability and profits affect valuations.",
            $"Foundry capital raised R{CapitalRaised:N2} / National Grid state ownership {100 - 25 * SoldQuarters}% / State dividends R{PublicIncome:N2}");
        Group("Sovereign wealth fund",
            FundOpen ? $"Cash R{Cash:N2} / Shares R{value:N2} / Total R{Cash + value:N2}" : "Establish a fund to buy domestic and foreign shares.",
            $"Lifetime dividends R{Dividends:N2} / Realized trading gain R{Realized:N2}",
            "One 10,000-share lot per listing. Each trade costs 0.5%. Dividends settle daily or at sale. ORBT tracks the exchange rate.");
        Group("Market prices", shares.Select(s =>
            $"{s.Label} / R{s.Price:N2}" + (s.Issuer != null && embargo?.Invoke(s.Issuer) == true ? " / Purchases suspended" : "") + (Portfolio.TryGetValue(s.Key, out var h) ?
            $" / Held / Gain before sale fee R{s.Price * Lot - h.Cost:N2}" : "")).ToArray());
        return new { groups, options = Options(c, peers, embargo).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
