namespace Republic.Core.World.Models;

public sealed partial class PropertyMarket
{
    public long NextRelease { get; set; }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        foreach (var rate in new[] { 0, 25, 50, 100 })
            if (rate != TaxBasisPoints)
                yield return new($"property/{Revision}/tax/{rate}",
                    $"Set annual property tax to {rate / 100d:0.00}% / Half the residential levy passes into rent", 0);
        if (NextRelease > SovereignCredit.Hour(c) || c.Treasury.Balance < 250000) yield break;
        yield return new($"property/{Revision}/homes", "Service land for 2,000 homes / R250,000 / One release per active day", 250000);
        yield return new($"property/{Revision}/shops", "Service land for 200 commercial premises / R250,000 / One release per active day", 250000);
        yield return new($"property/{Revision}/mixed", "Service land for 1,000 homes and 100 commercial premises / R250,000 / One release per active day", 250000);
    }

    internal string? Decide(Country c, string key)
    {
        var choice = Options(c).FirstOrDefault(o => o.Key == key);
        if (choice == null || (choice.Cost > 0 && !c.Treasury.TryWithdraw(choice.Cost))) return null;
        var parts = key.Split('/');
        if (parts[2] == "tax") TaxBasisPoints = int.Parse(parts[3]);
        else
        {
            ResidentialLand += parts[2] switch { "homes" => 2000, "mixed" => 1000, _ => 0 };
            CommercialLand += parts[2] switch { "shops" => 200, "mixed" => 100, _ => 0 };
            NextRelease = SovereignCredit.Hour(c) + 24;
        }
        Revision++;
        return choice.Text;
    }

    internal object Report(Country c)
    {
        var m = Measure(c);
        var hour = SovereignCredit.Hour(c);
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Urban housing",
            $"Homes needed {m.RequiredHomes:N0} / Available {m.AvailableHomes:N0} / Shortfall {m.Gap:N0}",
            $"Estimated residents without shelter {m.Homeless:N0} / Extra residents sharing crowded homes {m.Crowded:N0}",
            $"Typical home R{m.HomePrice:N2} / Monthly rent R{m.Rent:N2} / Last daily rent change {RentChange:+0.00%;-0.00%;0%}",
            $"Housing including average mortgage costs uses {m.Burden:P1} of net minimum wage / Electoral impact {Vote(c):+0.00;-0.00;0} points",
            "Public housing and private completions increase supply. Higher housing costs raise poverty and discourage migration.");
        Group("Commercial property and revenue",
            $"Firms {m.Firms:N0} / Premises {m.Shops:N0} / Typical price R{m.ShopPrice:N2}",
            $"Annual property tax {TaxRate:P2} / Next hour R{m.HourlyTax:N2} / Total collected R{Receipts:N2}",
            "New public estates are exempt. Servicing land provides building sites. Private developers decide whether to build.");
        Group("Land and construction",
            $"Serviced sites left / Residential {ResidentialLand:N0} / Commercial {CommercialLand:N0} / Next release in {Math.Max(0, NextRelease - hour)} active hours",
            $"Roads, power and water coverage {m.Access:P1} / Next developer review in {24 - hour % 24} active hours",
            $"Last delivery {DeliveredHomes:N0} homes and {DeliveredPremises:N0} premises / Construction workers requested {ConstructionJobs:N0}",
            HousingReview, BusinessReview);
        if (Sites.Count > 0) Group("Private construction", Sites.Select(s =>
            $"{s.Developer} / {s.Units:N0} units / R{s.Cost:N0} private investment / {Math.Max(0, s.DueHour - hour)} active hours left").ToArray());
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
