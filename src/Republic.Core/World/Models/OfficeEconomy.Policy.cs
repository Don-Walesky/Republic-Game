namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

public sealed partial class OfficeEconomy
{
    private static long Meeting(Country c) => c.History.Career.PlayedSeconds / (6 * Hour);
    private static int Advice(Country c) => c.InflationRate > 5 ? 1 :
        c.InflationRate < 4 && (c.Accounts.Economy.Labour.Measure(c).Unemployment >= 15 || c.BusinessConfidence.Score < 55) ? -1 : 0;
    private static string Motion(int step) => step < 0 ? "Cut" : step > 0 ? "Raise" : "Hold";
    private static string Adviser(Country c) =>
        c.GetMinister(CabinetPortfolio.Finance) is { IsAppointed: true } minister ? minister.Name : "Central bank staff";

    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var rate = c.CentralBank.BenchmarkInterestRate;
        if (Meeting(c) > LastMeeting)
        {
            foreach (var step in new[] { -1, 0, 1 })
            {
                var target = rate + step * .5;
                if (target < .5 || target > 25) continue;
                var label = target == Math.Clamp(rate + Advice(c) * .5, .5, 25) ? $" / Recommended by {Adviser(c)}" : "";
                yield return new($"economy/mpr/{step}/{Meeting(c)}/{(int)Math.Round(rate * 100)}",
                    $"{Motion(step)} MPR at {target:0.##}%{label} / Closes this six-hour meeting", 0);
            }
        }
        foreach (var (name, value) in new[] { ("income", c.TaxPolicy.IncomeTaxRate),
            ("corporate", c.TaxPolicy.CorporateTaxRate), ("tariff", c.TaxPolicy.ImportTariffRate) })
        {
            foreach (var step in new[] { -1, 1 })
            {
                var target = Math.Round(value * 100 + step, 2);
                if (target < 1 || target > 40) continue;
                yield return new($"economy/{name}/{step}/{(int)Math.Round(value * 10000)}",
                    $"Set {name} rate to {target:0.##}% / Changes the next hourly assessment", 0);
            }
        }
        if (Plan.Locked) yield break;
        var budget = c.MinistryBudget;
        foreach (var (name, allocation) in new[] { ("education", budget.EducationAllocation),
            ("science", budget.ScienceAllocation), ("health", budget.HealthcareAllocation), ("infrastructure", budget.InfrastructureAllocation) })
            foreach (var step in new[] { -1, 1 })
            {
                var target = allocation + step * 25000000;
                if (target < 0 || target > 1500000000) continue;
                yield return new($"economy/{name}/{step}/{(long)allocation}",
                    $"Set quarterly {name} spending to R{target:N0} / Hourly cost change R{step * 25000000d / QuarterHours:+#,0;-#,0}", 0);
            }
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var parts = key.Split('/');
        var step = int.Parse(parts[2]);
        var time = c.FoundingTime.Add(TimeSpan.FromSeconds(c.History.Career.PlayedSeconds));
        var tax = c.TaxPolicy;
        switch (parts[1])
        {
            case "mpr":
                var before = c.CentralBank.BenchmarkInterestRate;
                c.CentralBank.AdjustInterestRate(step * .5);
                c.Accounts.AdjustPolicy(c, "Monetary policy meeting", (c.Accounts.OpeningGdp ?? c.GDP) *
                    .0005 * (before - c.CentralBank.BenchmarkInterestRate));
                LastMeeting = Meeting(c);
                LastDecision = $"{Adviser(c)} advised {Motion(Advice(c))}. {Motion(step)} approved at {c.CentralBank.BenchmarkInterestRate:0.##}%.";
                c.History.Publish(c, time, "Monetary policy", "MPR decision", LastDecision);
                break;
            case "income":
            case "corporate":
            case "tariff":
                c.ApplyTaxPolicy(new() {
                    IncomeTaxRate = tax.IncomeTaxRate + (parts[1] == "income" ? step * .01 : 0),
                    CorporateTaxRate = tax.CorporateTaxRate + (parts[1] == "corporate" ? step * .01 : 0),
                    ImportTariffRate = tax.ImportTariffRate + (parts[1] == "tariff" ? step * .01 : 0)
                }, time);
                break;
            case "education": c.MinistryBudget.EducationAllocation += step * 25000000; break;
            case "science": c.MinistryBudget.ScienceAllocation += step * 25000000; break;
            case "health": c.MinistryBudget.HealthcareAllocation += step * 25000000; break;
            case "infrastructure": c.MinistryBudget.InfrastructureAllocation += step * 25000000; break;
            default: return null;
        }
        c.UpdateEconomicCycle(time);
        return option.Text;
    }

    internal object Report(Country c, IEnumerable<Country>? peers = null, Func<string, bool>? embargo = null)
    {
        var played = c.History.Career.PlayedSeconds;
        var next = Quote(c, played / Hour + 1);
        var last = Statements.FirstOrDefault();
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Next active hour", $"Settlement in {Hour - played % Hour} seconds of play / Treasury R{c.Treasury.Balance:N2}",
            $"Gross revenue R{next.Gross:N2} / Spending R{next.Spending:N2} / Operating balance R{next.Net:N2}",
            $"Unpaid obligations R{Arrears:N2} / Projected treasury R{Math.Max(0, c.Treasury.Balance + next.Net - Arrears):N2}",
            $"Income tax {Revenue.Payroll(c):P1} / R{next.Income:N2}    National corporate rate {c.TaxPolicy.CorporateTaxRate:P1} / R{next.Corporate:N2}",
            $"Registered payroll collected {Market.PayrollCoverage(c):P1} / Effective profit tax {Market.EffectiveTax(c):P2} / Audit recoveries R{Market.AuditReceipts:N2} settled separately",
            $"Customs {c.TaxPolicy.ImportTariffRate:P1} / R{next.Duties:N2}    Global firms R{next.Firms:N2}    Programs and royalties R{next.Programs:N2}",
            $"Additional taxes R{next.AdditionalTaxes!.Total:N2} / Registration support R{Revenue.Cost:N2} per hour",
            $"Population programmes and pensions R{People.HourlyCost(c.Profile.Population):N2} per hour",
            $"Emissions tax R{Ecology.HourlyTax:N2} / Environment spending R{Ecology.HourlyCost:N2} per hour",
            $"Farm programmes R{Farms.HourlyCost:N2} / Loan repayments R{Farms.Repayment:N2} per hour",
            $"Electricity bills R{next.Electricity:N2} / Grid costs R{Grid.HourlyCost:N2} per hour",
            $"Bus fares R{next.Fares:N2} / Transport and promotion contracts R{Transport.HourlyCost:N2} per hour",
            $"Tourism R{next.Tourism:N2} per hour / Police and justice spending R{Safety.HourlyCost(c):N2} per hour",
            $"Education programmes and teachers R{Schools.HourlyCost(c):N2} per hour included in ministry spending",
            $"Healthcare programmes and recruits R{Care.HourlyCost(c):N2} per hour included in ministry spending",
            $"Property tax {Property.TaxRate:P2} / R{next.PropertyTax:N2} per hour",
            $"Works contribute R{next.InfrastructureTax:N2} of the taxes above through annual output. Enterprise and policy output also enter GDP.",
            $"Ministries and programs R{next.Ministries:N2} / Debt service R{next.Debt:N2}. Asset maintenance is billed separately on its own schedule.");
        Group("Cash already settled",
            $"Commodity exchange this cycle / Sales R{Commodities.MarketSales:N2} / Purchases R{Commodities.MarketPurchases:N2}",
            $"Bilateral sales R{ExportSales:N2} / Purchases R{ImportPurchases:N2} since last close. Trade settles on delivery.",
            $"Overseas venture taxes received to date R{c.History.Enterprise.Ventures.Sum(v => v.TaxPaid):N2}",
            $"Operating revenue to date R{Receipts:N2} / Paid R{Paid:N2}",
            last == null ? "No operating hour closed yet." :
                $"Hour {last.Hour} / Gross R{last.Gross:N2} / Spending R{last.Spending:N2} / Treasury change R{LastCashChange:N2}");
        var rate = c.CentralBank.BenchmarkInterestRate;
        var step = Advice(c);
        var target = Math.Clamp(rate + step * .5, .5, 25);
        Group("Monetary policy rate", $"MPR {rate:0.##}% / Inflation {c.InflationRate:0.#}% / Unemployment {Labour.Measure(c).Unemployment:0.##}% / Business confidence {c.BusinessConfidence.Score:0.#}",
            Meeting(c) > LastMeeting ? $"{Adviser(c)} recommends {target:0.##}% / " + (step > 0 ? "Contain inflation" : step < 0 ? "Ease borrowing costs and support hiring" : "Keep credit conditions stable") :
                $"Next meeting in {6 * Hour - played % (6 * Hour)} active seconds.",
            $"Business activity {next.Credit:P2} of baseline. Cheaper credit supports firms and taxable profits but can raise inflation.",
            LastDecision == "" ? "Choose a rate every six active hours. Finance leads when appointed." : LastDecision);
        Group("Population and migration",
            $"Population {c.Profile.Population:N0} / Urban {UrbanShare:P3} / Rural {1 - UrbanShare:P3}",
            $"Last active day / Natural growth {BirthsLessDeaths:N0} / Net migration {NetMigration:N0} / Rural to urban {RuralToUrban:N0}",
            $"Service coverage {next.Capacity:P2} / Updated population every 24 active hours. Shortages reduce productivity and approval.");
        Group("Service demand", Services(c).Select(s =>
            $"{s.Name} / Demand {s.Demand:N0} / Capacity {s.Capacity:N0} / Shortage {Math.Max(0, s.Demand - s.Capacity):N0}").ToArray());
        Group("Operating history", Statements.Select(s =>
            $"Hour {s.Hour} / Operating balance R{s.Net:N2} / Separate trade cash R{s.Sales - s.Purchases:N2}").ToArray());
        return new { groups, procurement = Procurement.Report(c), budget = Plan.Report(c), taxation = Revenue.Report(c, next), people = People.Report(c), eco = Ecology.Report(c), farm = Farms.Report(c), grid = Grid.Report(c, peers, embargo), transport = Transport.Report(c), safety = Safety.Report(c), education = Schools.Report(c), healthcare = Care.Report(c), housing = Property.Report(c), banking = Banking.Report(c), exchange = Exchange.Report(c, peers, embargo), debt = CreditOffice.Report(c, peers), commodities = Commodities.Report(c), labour = Labour.Report(c), market = Market.Report(c), next, last, closedHour = last?.Hour ?? 0, arrears = Arrears, urban = UrbanShare, migration = NetMigration,
            options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }).ToArray() };
    }
}
