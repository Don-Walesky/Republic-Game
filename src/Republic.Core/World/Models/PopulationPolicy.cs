namespace Republic.Core.World.Models;

public sealed class PopulationPolicy
{
    public long? Children { get; set; }
    public long? Seniors { get; set; }
    public int Retirement { get; set; } = 65;
    public string Entry { get; set; } = "Standard";
    public bool Childcare { get; set; }
    public bool FamilyAid { get; set; }
    public bool Asylum { get; set; }
    public bool RuralSupport { get; set; }
    public long Residents { get; set; }
    public long Refugees { get; set; }
    public long Naturalized { get; set; }
    public long ExternalNet { get; set; }
    public long Arrivals { get; set; }
    public long Departures { get; set; }
    public long SkilledBalance { get; set; }
    public int Revision { get; set; }
    public string Bulletin { get; set; } = "No regional moves recorded.";

    internal long Young(long n) => Math.Clamp(Children ?? (long)Math.Round(n * .22), 0, n);
    internal long Old(long n) => Math.Clamp(Seniors ?? (long)Math.Round(n * .18), 0, n - Young(n));
    private long Adults(long n) => n - Young(n) - Old(n);
    internal long Pensioners(long n) => Retirement switch
    {
        60 => Old(n) + (long)Math.Round(Adults(n) * 5d / 47),
        70 => Old(n) - (long)Math.Round(Old(n) * .25),
        _ => Old(n)
    };
    internal long Workforce(long n) => n - Young(n) - Pensioners(n);
    internal double Pension(long n) => Math.Round(Pensioners(n) * 10d / 720, 2);
    internal double HourlyCost(long n) => Pension(n) + (Childcare ? 12000 : 0) + (FamilyAid ? 15000 : 0)
        + (RuralSupport ? 8000 : 0) + Math.Round(Refugees * .1, 2);
    internal double BirthFactor(Country c) => c.Accounts.Economy.Arrears > 0 ? 1 :
        1 + (FamilyAid ? .12 : 0) + (Childcare ? .08 : 0);
    internal long Admit(long amount, bool skilled) => amount <= 0 ? amount : Entry switch
    {
        "Restricted" => 0,
        "Skilled" => skilled ? amount + amount / 2 : 0,
        _ => amount
    };

    internal long Update(Country c, long migration)
    {
        var n = c.Profile.Population;
        var e = c.Accounts.Economy;
        var young = Young(n);
        var old = Old(n);
        var growing = (long)Math.Round(young / (18d * 360));
        var ageing = (long)Math.Round(Adults(n) / (47d * 360));
        var admitted = Asylum && e.Arrears <= 0 ? n / 100000 : 0;
        migration = Math.Max(migration, -Math.Max(0, Adults(n) - ageing - 1));
        var next = Math.Max(1, n + e.BirthsLessDeaths + migration + admitted);
        Children = Math.Clamp(young + e.Care.Births - growing, 0, next);
        Seniors = Math.Clamp(old + ageing - e.Care.Deaths, 0, next - Children.Value);
        Refugees = Math.Min(next, Refugees + admitted);
        Residents = Math.Clamp(Residents + migration, 0, next - Refugees);
        if (e.Arrears <= 0 && FamilyAid) c.HappinessRating = Math.Min(100, c.HappinessRating + .25);
        ExternalNet = migration + admitted;
        return ExternalNet;
    }

    private static double Appeal(Country c)
    {
        var e = c.Accounts.Economy;
        var h = e.Labour.Measure(c);
        return -e.Revenue.Pressure * 25 - Math.Max(0, e.Revenue.Top(c) - .25) * 30 + c.HappinessRating * .25 + c.BusinessConfidence.Score * .2 + Math.Min(2, h.PurchasingPower) * 15
            - h.Unemployment * .35 - e.Property.Measure(c).Pressure * 4 - c.PoliceForce.CrimeRateIndex * .25
            - e.Ecology.Impact * 15 - e.Farms.NutritionRisk * 20;
    }

    internal static Country? Destination(Country source, IEnumerable<Country> countries, long checkpoint)
    {
        if (source.Profile.Population <= 0 || checkpoint / 86400 <= source.History.Career.PlayedSeconds / 86400)
            return null;
        var score = Appeal(source);
        return countries.Where(p => p.Id != source.Id && p.Profile.Population > 0 &&
                !string.IsNullOrEmpty(p.History.Career.PlayerParty) && p.Accounts.Economy.People.Entry != "Restricted")
            .Select(p => (country: p, gain: Appeal(p) - score))
            .Where(p => p.gain > 3).OrderByDescending(p => p.gain)
            .ThenBy(p => p.country.Id, StringComparer.Ordinal).Select(p => p.country).FirstOrDefault();
    }

    // Both countries are copies installed by the same hosted save transaction.
    internal static void Transfer(Country source, Country? target)
    {
        if (target == null) return;
        var a = source.Accounts.Economy;
        var b = target.Accounts.Economy;
        var from = a.People;
        var to = b.People;
        var n = source.Profile.Population;
        var m = target.Profile.Population;
        var gain = Appeal(target) - Appeal(source);
        if (gain <= 3 || to.Entry == "Restricted") return;
        var movers = Math.Min(Math.Max(0, Math.Min(from.Adults(n), n - from.Refugees) - 1),
            (long)Math.Floor(n * Math.Min(.0001, gain / 500000)));
        var skilled = Math.Min(a.Labour.Measure(source).SkilledSupply, movers / 3);
        if (to.Entry == "Skilled") movers = skilled;
        if (movers <= 0) return;
        b.BasePopulation ??= m;
        to.Children ??= to.Young(m);
        to.Seniors ??= to.Old(m);
        source.Profile = source.Profile with { Population = n - movers };
        target.Profile = target.Profile with { Population = m + movers };
        a.NetMigration -= movers;
        b.NetMigration += movers;
        from.Departures += movers;
        to.Arrivals += movers;
        from.Residents = Math.Max(0, from.Residents - movers);
        to.Residents += movers;
        from.SkilledBalance -= skilled;
        to.SkilledBalance += skilled;
        a.Labour.SkilledMigrants -= skilled;
        b.Labour.SkilledMigrants += skilled;
        from.Bulletin = to.Bulletin = $"{movers:N0} adults moved from {source.Name} to {target.Name}, including {skilled:N0} skilled workers.";
    }

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var key = $"people/{Revision}/";
        foreach (var age in new[] { 60, 65, 70 })
            if (age != Retirement) yield return new(key + "age/" + age, $"Set retirement age to {age}", 0);
        foreach (var policy in new[] { "Standard", "Skilled", "Restricted" })
            if (Entry != policy) yield return new(key + "entry/" + policy, $"Set immigration policy to {policy}", 0);
        NationalAccounts.ManagementOption Toggle(string id, string label, bool active, int cost) =>
            new(key + id, $"{(active ? "Stop" : "Fund")} {label} / {(active ? "Save" : "Pay")} R{cost:N0} per hour", 0);
        yield return Toggle("child", "childcare", Childcare, 12000);
        yield return Toggle("family", "family allowances", FamilyAid, 15000);
        yield return Toggle("rural", "rural services", RuralSupport, 8000);
        yield return new(key + "refuge", Asylum ? "Pause refugee resettlement / Existing assistance continues" :
            "Accept refugees daily / R0.10 per person hourly until citizenship", 0);
        if (Residents + Refugees >= 100 && c.Treasury.Balance >= 10000)
            yield return new(key + "citizen", "Grant citizenship to 100 residents / Refugees first / Pay R10,000", 10000);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null || (option.Cost > 0 && !c.Treasury.TryWithdraw(option.Cost))) return null;
        var parts = key.Split('/');
        switch (parts[2])
        {
            case "age": Retirement = int.Parse(parts[3]); break;
            case "entry": Entry = parts[3]; break;
            case "child": Childcare = !Childcare; break;
            case "family": FamilyAid = !FamilyAid; break;
            case "rural": RuralSupport = !RuralSupport; break;
            case "refuge": Asylum = !Asylum; break;
            case "citizen":
                var count = Math.Min(100, Refugees);
                Refugees -= count;
                Residents -= 100 - count;
                Naturalized += 100;
                break;
        }
        Revision++;
        return option.Text;
    }

    internal object Report(Country c)
    {
        var n = c.Profile.Population;
        var e = c.Accounts.Economy;
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Population and age distribution",
            $"Population {n:N0} / Under 18 {Young(n):N0} / Ages 18 to 64 {Adults(n):N0} / Age 65+ {Old(n):N0}",
            $"Births {e.Care.Births:N0} / Deaths {e.Care.Deaths:N0} / Net migration {e.NetMigration:N0}",
            $"Urban {e.UrbanShare:P2} / Rural to urban {e.RuralToUrban:N0}",
            $"Workforce {Workforce(n):N0} / Retirement age {Retirement} / Pensioners {Pensioners(n):N0}",
            "Monthly pension R10 per eligible resident. Earlier retirement reduces labour supply and increases pension costs.",
            $"Hourly pensions R{Pension(n):N2} / All population spending R{HourlyCost(n):N2}");
        Group("Immigration and citizenship",
            $"Entry policy {Entry} / Noncitizen residents {Residents:N0} / Refugees {Refugees:N0} / Citizenship grants {Naturalized:N0}",
            "Childcare and family allowances raise births when funded. Rural services reduce moves to cities.",
            "Restricted blocks labour and general entry. Skilled admits skilled workers only. Humanitarian entry is separate.",
            $"Last daily migration outside the region {ExternalNet:+#,0;-#,0;0} / Includes humanitarian admissions",
            $"Regional arrivals {Arrivals:N0} / Departures {Departures:N0} / Skilled balance {SkilledBalance:N0}",
            Bulletin);
        return new { groups, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }) };
    }
}
