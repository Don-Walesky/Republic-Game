namespace Republic.Core.World.Models;

public sealed partial class LabourMarket
{
    internal IEnumerable<NationalAccounts.ManagementOption> Options(Country c)
    {
        if (c.History.Career.Opposition) yield break;
        var now = c.History.Career.PlayedSeconds;
        var h = Measure(c);
        if (Deadline > now || StrikeUntil > now)
        {
            var round = Math.Max(Deadline, StrikeUntil);
            foreach (var full in new[] { true, false })
            {
                var salary = full ? .05 : .025;
                var floor = full ? RequestedWage : Math.Ceiling((RequestedWage + MinimumWage) / 2);
                var cost = c.MinistryBudget.CivilServiceSalariesAllocation * salary / 2160;
                yield return new($"labour/{(full ? "accept" : "compromise")}/{round}",
                    $"{(full ? "Accept" : "Negotiate a settlement")} / Minimum R{floor:N0} / Public salaries +{salary:P1} of base / Extra R{cost:N2} hourly / End dispute", 0);
            }
        }
        else if (now >= NextWageReview)
        {
            foreach (var change in new[] { -50, 50 })
            {
                var wage = MinimumWage + change;
                if (wage is < 800 or > 3000) continue;
                yield return new($"labour/wage/{wage:0}/{NextWageReview}",
                    $"Set monthly minimum to R{wage:N0} / Next review in six active hours", 0);
            }
        }
        NationalAccounts.ManagementOption Toggle(string key, string label, bool active, double cost) =>
            new($"labour/{key}/{(active ? "off" : "on")}",
                $"{(active ? "Stop" : "Fund")} {label} / {(active ? "Save" : "Pay")} R{cost:N2} per active hour", 0);
        var homes = c.Profile.Population / 4d;
        yield return Toggle("food", "15% food subsidy", FoodSupport, FoodSupport ? h.FoodBudget : homes * h.Food * .15 / 720);
        yield return Toggle("power", "25% electricity subsidy", PowerSupport, PowerSupport ? h.PowerBudget : homes * h.Electricity * .25 / 720);
        yield return Toggle("welfare", "R180 monthly support for jobless households", Welfare,
            Welfare ? h.WelfareBudget : homes * 180 * h.Unemployment / 72000);
        yield return Toggle("training", "apprenticeships", Apprenticeships, 18000);
    }

    internal string? Decide(Country c, string key)
    {
        var option = Options(c).FirstOrDefault(o => o.Key == key);
        if (option == null) return null;
        var fields = key.Split('/');
        var now = c.History.Career.PlayedSeconds;
        switch (fields[1])
        {
            case "food": FoodSupport = fields[2] == "on"; break;
            case "power": PowerSupport = fields[2] == "on"; break;
            case "training": Apprenticeships = fields[2] == "on"; break;
            case "welfare": Welfare = fields[2] == "on"; break;
            case "wage":
                MinimumWage = int.Parse(fields[2]);
                NextWageReview = now + 6 * Hour;
                break;
            case "accept":
            case "compromise":
                var full = fields[1] == "accept";
                MinimumWage = full ? RequestedWage : Math.Ceiling((RequestedWage + MinimumWage) / 2);
                PublicRaise += full ? .05 : .025;
                Deadline = StrikeUntil = 0;
                NextWageReview = now + 6 * Hour;
                NextUnionReview = now + 12 * Hour;
                LastEvent = full ? "The union accepted the full pay award." : "Workers ratified the compromise.";
                c.HappinessRating = Math.Min(100, c.HappinessRating + (full ? 1 : .25));
                break;
            default: return null;
        }
        return option.Text;
    }

    internal object Report(Country c)
    {
        var h = Measure(c);
        var now = c.History.Career.PlayedSeconds;
        var alert = StrikeUntil > now ? $"Strike / Output down 25% / {Math.Ceiling((StrikeUntil - now) / 60d)} active minutes left" :
            Deadline > now ? $"Union demands R{RequestedWage:N0} minimum and 5% public raise / {Math.Ceiling((Deadline - now) / 60d)} active minutes until strike" : "";
        var groups = new List<object>();
        void Group(string title, params string[] lines) => groups.Add(new { title, lines });
        Group("Household costs per month",
            $"Minimum wage R{MinimumWage:N0} / Take-home R{h.TakeHome:N2} / Essentials R{h.Basket:N2}",
            $"Food R{h.Food:N2} / Housing R{h.Rent:N2} / Electricity R{h.Electricity:N2} / Transport R{h.Transport:N2}",
            $"Wage covers {h.PurchasingPower:P1} of essentials / Estimated poverty {h.Poverty:0.0}% / Last approval change {LastApprovalChange:+0.00;-0.00;0}");
        Group("Jobs and skills",
            $"Workforce {h.LabourForce:N0} / Unemployment {h.Unemployment:0.00}% including construction",
            $"Temporary construction jobs {h.TemporaryJobs:N0} / Permanent jobs created at delivery {PermanentJobs:N0}",
            $"Skilled workers {h.SkilledSupply:N0} / Required {h.SkilledDemand:N0} / Shortfall {h.Shortage:N0}",
            $"Graduates {Graduates:N0} / Last daily skilled migration {LastMigration:+#,0;-#,0;0}");
        Group("Collective bargaining", alert == "" ? "No active dispute" : alert,
            LastEvent == "" ? "The union reviews household costs every six active hours." : LastEvent,
            $"Strikes {Strikes} / Public salary premium {PublicRaise:P1}. Higher pay increases taxable wages and employer costs.");
        Group("Hourly commitments",
            $"Food R{h.FoodBudget:N2} / Power R{h.PowerBudget:N2} / Welfare R{h.WelfareBudget:N2}",
            $"Training R{h.TrainingBudget:N2} / Public raises R{h.SalaryBudget:N2} / Total R{h.HourlyCost:N2}",
            c.Accounts.Economy.Arrears > 0 ? "Unpaid bills have suspended household relief and training." : "Support and training pause while government bills remain unpaid.");
        return new { groups, alert, options = Options(c).Select(o => new { key = o.Key, text = o.Text, cost = o.Cost }).ToArray() };
    }
}
