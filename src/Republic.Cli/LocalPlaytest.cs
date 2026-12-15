namespace Republic.Cli;

using Republic.Core.Client;
using Republic.Core.Economy.Projects;
using Republic.Core.Cabinet.Models;
using Republic.Core.World.Models;
using static Republic.Core.Client.PresidentialDeskBridge;

// Local CLI only. No test credentials or resource grants in the multiplayer request router.
internal static class LocalPlaytest
{
    public static void Create(string stage, string directory)
    {
        var level = Array.IndexOf(new[] { "campaign", "beginner", "intermediate", "advanced" }, stage);
        if (level < 0 || Directory.Exists(directory)) throw new ArgumentException("Choose a new playtest slot.");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "presidential_desk_state.json");
        var save = Path.ChangeExtension(path, ".sav");
        static void Check(PresidentialActionResult result)
        {
            if (!result.Success) throw new InvalidOperationException(result.Message);
        }
        var user = RegisterAccountDecision("Alex", "Morgan", "tester@republic.test", "1990-01-01", path, save, username: "tester");
        Check(user);
        Check(VerifyEmailDecision(user.VerificationToken!, path, save));
        Check(CreateOrLoadCountry("Republic of Neravia", path, save,
            flag: new NationalFlag("vertical_tricolor", "146049", "fff6df", "164174", "star")));
        Check(SelectLeadershipDecision(new[] { "technocrat", "statist_builder" }, path, save));
        Check(SelectDevelopmentPlansDecision(new[] { "agricultural_transformation", "sustainable_development",
            "human_capital_development", "industrialisation_first" }, path, save));
        Check(IntroduceAdvisersDecision(path, save));
        Check(EnterCampaignHeadquartersDecision(path, save));
        if (level == 0) return;

        var setup = LoadAuthoritativeState(save)!;
        var candidate = setup.State!.World!.Countries.Single(c => c.Id == setup.State.Account!.OwnedCountryId);
        candidate.CampaignOffice.Polling = 55m;
        File.WriteAllText(save, new Republic.Core.Persistence.JsonStateSerializer().Serialize(setup));
        Check(ResolveElectionDecisionAction(path, save));
        Check(AssumeOfficeDecisionAction(path, save, preferredTitle: "President Morgan"));
        var envelope = LoadAuthoritativeState(save)!;
        var state = envelope.State!;
        var world = state.World!;
        var country = world.Countries.Single(c => c.Id == state.Account!.OwnedCountryId);
        var start = country.FoundingTime;
        var now = start.Add(TimeSpan.FromDays(level == 3 ? 180 : level == 2 ? 45 : 0));
        var advanced = level == 3;
        var stock = advanced ? 120 : level == 2 ? 20 : 1;
        country.AddResource("Iron", 500 * stock);
        country.AddResource("Timber", 800 * stock);
        country.AddResource("Copper", 200 * stock);
        country.AddResource("Oil", 100 * stock);
        if (level > 1)
        {
            for (var day = 30; day <= now.DayNumber; day += 30)
                country.HoldElection(start.Add(TimeSpan.FromDays(day)));

            var cabinet = new (CabinetPortfolio Portfolio, string Name, double Skill, double Loyalty)[]
            {
                (CabinetPortfolio.Finance, "Ada Okafor", .94, .66),
                (CabinetPortfolio.Interior, "Samir Malik", .71, .91),
                (CabinetPortfolio.Infrastructure, "Amara Mensah", .86, .77),
                (CabinetPortfolio.Health, "Leila Hassan", .89, .60),
                (CabinetPortfolio.ForeignAffairs, "Rafael Costa", .87, .74),
                (CabinetPortfolio.Education, "Maya Chen", .84, .82),
                (CabinetPortfolio.Resources, "Iris Bello", .77, .69),
                (CabinetPortfolio.OilAndGas, "Kofi Asare", .83, .52),
                (CabinetPortfolio.Defense, "Evan Cole", .72, .93)
            };
            foreach (var seat in cabinet.Take(advanced ? cabinet.Length : 3))
                country.AppointMinister(new Minister { Name = seat.Name, Portfolio = seat.Portfolio,
                    Competence = seat.Skill, Loyalty = seat.Loyalty, Integrity = .76, Experience = .81 });
            country.Debt.DomesticDebt = advanced ? 15_000_000_000 : 600_000_000;
            country.Debt.ExternalDebt = advanced ? 8_000_000_000 : 250_000_000;
            country.Treasury.Deposit(advanced ? 75_000_000_000 : 950_000_000);
            country.CentralBank.ForeignReserves = advanced ? 55_000_000_000 : 350_000_000;
            country.CentralBank.ForexUnlocked = advanced;
            country.HappinessRating = advanced ? 54 : 66;
            country.BaselineStability = advanced ? 81 : 74;
            country.TaxPolicy.IncomeTaxRate = advanced ? 0.31 : 0.22;
            void Finish(DevelopmentProject project)
            {
                country.Projects.Add(project);
                project.Complete(country);
            }
            Finish(new NationalRoadProject(country.Id, start));
            Finish(new NationalPowerPlantProject(country.Id, start));
            if (advanced)
            {
                Finish(new NationalUniversityProject(country.Id, start));
                Finish(new NationalHospitalProject(country.Id, start));
                Finish(new NationalEconomicZoneProject(country.Id, start));
                country.Projects.Add(new NationalHighSpeedRailProject(country.Id, now));
            }
            else country.Projects.Add(new NationalHospitalProject(country.Id, now));
        }
        ExportState(world, country, now, 0, path, save);
    }
}
