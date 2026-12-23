namespace Republic.Core.World.Models;

using Republic.Core.Economy.PrivateSector.Services;
using Republic.Core.Time;
using Republic.Core.World.Factories;

public sealed record Compact(string Key, string Sponsor, string Aim, string Terms, int Cost,
    int Output, double Approval, double Stability, int Influence);
public sealed record Venture(string FirmId, string Name, string Market, double Capital, int Profit,
    double TaxRate, DateOnly Settled, double TaxPaid = 0);

public sealed class CivicEconomy
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(1)).DateTime);
    public DateOnly? Founded { get; set; }
    public DateOnly? GiftDate { get; set; }
    public string Receipt { get; set; } = "";
    public Dictionary<string,string> Decisions { get; init; } = new();
    public List<Venture> Ventures { get; init; } = new();
    public double Reinvested { get; set; }
    public int Output { get; set; }

    internal static readonly Compact[] Offers =
    [
        new("steel","Vanguard Heavy Industries","Guaranteed orders for its mills","Equip a steelworks in exchange for priority public contracts.",85000,14000,-1,1,3),
        new("capital","Billionaire investor Nene Balogun","Exclusive access to industrial land","Provide a serviced site for privately financed workshops. Small firms fear exclusion.",40000,20000,-2,-1,5),
        new("union","National Workers’ Union","Higher wages and bargaining rights","Fund safety inspections and paid training. Factories lose shifts during training.",55000,-2500,3,2,-2),
        new("traders","Market Traders Association","Lower stall fees","Underwrite shared warehouses and waive local fees for members.",30000,4500,2,-1,1),
        new("agro","Aethelgard Agro-Industrialists","Preferential irrigation access","Build processing depots. Water allocation may displace smaller farms.",70000,11000,-1,-2,2),
        new("tech","Meridian founder Kemi Dada","A public logistics licence","Sponsor a digital freight exchange. Incumbent carriers resist the licence.",60000,10500,1,-2,3)
    ];

    public void Settle(Country c, RepublicTime time, DateOnly day)
    {
        Founded ??= day;
        if (day < Founded || GiftDate >= day) return;

        const int cash = 10000;
        const int gems = 2;
        c.Treasury.Deposit(cash);
        c.SovereignGems += gems;
        GiftDate = day;
        double taxes = 0;
        for (var i = 0; i < Ventures.Count; i++)
        {
            var deal = Ventures[i];
            var days = day.DayNumber - deal.Settled.DayNumber;
            if (days <= 0) continue;
            var amount = Math.Round(deal.Profit * deal.TaxRate * days, 2);
            taxes += amount;
            Ventures[i] = deal with { Settled = day, TaxPaid = deal.TaxPaid + amount,
                TaxRate = Math.Clamp(c.TaxPolicy.CorporateTaxRate,0,1) };
        }
        if (taxes > 0) c.Treasury.Deposit(taxes);
        Receipt = $"{day:dd MMM yyyy} · Independence Day gift · R {cash:N0} and {gems} gems. Overseas tax received R {taxes:N2}.";
        if (taxes > 0) c.History.Publish(c,time,"Economy","Foreign earnings taxed at home",Receipt);
    }

    public static Country[] Markets(Country c, IEnumerable<Country>? world, RepublicTime time)
    {
        var foreign = world?.Where(x => x.Id != c.Id).ToArray() ?? [];
        if (foreign.Length > 0) return foreign;
        var factory = new CountryProfileFactory();
        return Enumerable.Range(101,5).Select(seed => factory.CreateCountry(seed,time)).ToArray();
    }

    // Quote market size at opening. Settled ventures retain their contracted profit.
    public static double MarketRate(Country market) => market.Profile.Population switch
    {
        >= 50_000_000 => 0.025,
        >= 10_000_000 => 0.020,
        _ => 0.015
    };

    public object Report(Country c, DateOnly day)
    {
        var birth = Founded ?? day;
        var available = Math.Max(0,Ventures.Sum(v => v.TaxPaid) - Reinvested);
        return new
        {
            independence = birth.ToString("yyyy-MM-dd"), today = day.ToString("yyyy-MM-dd"),
            receipt = Receipt, paid_date = GiftDate?.ToString("yyyy-MM-dd"), gift_due = GiftDate == null || day > GiftDate,
            output = Output, reinvested = Reinvested, available,
            offers = Offers.Select((o,i) => new
            {
                id = o.Key, sponsor = o.Sponsor, aim = o.Aim, terms = o.Terms, cost = o.Cost,
                output = o.Output, approval = o.Approval, stability = o.Stability, influence = o.Influence,
                inbound = (day.DayNumber + i) % 3 == 0, decision = Decisions.GetValueOrDefault(o.Key,"")
            }).ToArray(),
            firms = c.PrivateInvestors.Where(i => i.InvestorType != "ForeignDirectInvestor" && !Ventures.Any(v => v.FirmId == i.Id))
                .Select(i => new { id = i.Id, name = i.Name, sector = i.Sector, capital = i.CapitalCapacity * 0.1 }).ToArray(),
            ventures = Ventures.Select(v => new { name = v.Name, market = v.Market, profit = v.Profit, tax = v.TaxRate, paid = v.TaxPaid }).ToArray()
        };
    }

    private void Produce(Country c, int change)
    {
        Output += change;
        c.Accounts.Book(c, "Domestic enterprise", 0, change);
    }

    public string? Act(Country c, RepublicTime time, IEnumerable<Country>? world, string action, string id, string destination, DateOnly day)
    {
        if (c.History.Career.Opposition) return null;
        var investors = new PrivateSectorService().EnsureCountryPrivateInvestors(c);
        string headline, summary;
        if (action == "expand")
        {
            var firm = investors.FirstOrDefault(i => i.Id == id && i.InvestorType != "ForeignDirectInvestor");
            var markets = Markets(c,world,time);
            var index = Array.FindIndex(markets,m => m.Id == destination);
            if (index < 0 || firm == null || firm.CapitalCapacity <= 0 || Ventures.Any(v => v.FirmId == id) || c.Treasury.Balance < 20000) return null;
            var investment = firm.CapitalCapacity * 0.1;
            var profit = (int)Math.Round(investment * MarketRate(markets[index]), MidpointRounding.AwayFromZero);
            c.Treasury.Withdraw(20000);
            firm.CapitalCapacity -= investment;
            firm.GovernmentRelationship = Math.Min(100,firm.GovernmentRelationship+5);
            Ventures.Add(new(id,firm.Name,markets[index].Name,investment,profit,Math.Clamp(c.TaxPolicy.CorporateTaxRate,0,1),day));
            headline = $"{firm.Name} expands into {markets[index].Name}";
            summary = $"The company invested R {investment:N0}. Trade promotion cost R 20,000. Daily taxable profit is R {profit:N0}.";
        }
        else if (action == "reinvest")
        {
            var funds = Math.Floor(Ventures.Sum(v => v.TaxPaid) - Reinvested);
            if (funds < 1 || c.Treasury.Balance < funds) return null;
            c.Treasury.Withdraw(funds);
            Reinvested += funds;
            var output = (int)Math.Round(funds * 1.2);
            Produce(c,output);
            headline = "Overseas taxes fund local production";
            summary = $"R {funds:N0} went to domestic suppliers, adding R {output:N0} to output.";
        }
        else
        {
            var offer = Offers.FirstOrDefault(o => o.Key == id);
            if (offer == null || Decisions.ContainsKey(id) || action is not ("sign" or "safeguard" or "decline")) return null;
            var safeguards = action == "safeguard";
            var cost = offer.Cost + (safeguards ? 15000 : 0);
            if (action != "decline" && c.Treasury.Balance < cost) return null;
            var approved = action != "decline";
            var influence = approved ? (safeguards ? Math.Min(0,offer.Influence) : offer.Influence) : 0;
            var approval = approved ? offer.Approval + (safeguards ? 1 : 0) : -0.5;
            var stability = approved ? offer.Stability : 0;
            if (approved)
            {
                c.Treasury.Withdraw(cost);
                Produce(c,offer.Output);
                if (influence != 0) c.AdjustCorruption(influence,offer.Sponsor);
            }
            c.HappinessRating = Math.Clamp(c.HappinessRating + approval,0,100);
            c.BaselineStability = Math.Clamp(c.BaselineStability + stability,0,100);
            Decisions[id] = !approved ? "Declined" : safeguards ? "Signed with oversight" : "Signed";
            headline = $"{offer.Sponsor} · {Decisions[id]}";
            summary = $"Cost R {(approved ? cost : 0):N0}. Approval {approval:+0.##;-0.##;0}, stability {stability:+0;-0;0}.";
        }
        c.History.Publish(c,time,"Enterprise",headline,summary);
        return headline + ". " + summary;
    }
}
