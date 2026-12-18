namespace Republic.Core.World.Models;

using Republic.Core.Cabinet.Models;

// This record belongs to the country, not to a term or a client session.
public sealed class CabinetFormation
{
    public const int FreeSeats = 5;
    public const int GemPrice = 25;
    public const int HearingSeconds = 600;
    public int FreeRemaining { get; set; } = FreeSeats;
    public int SpeedUps { get; set; }
    public int Revision { get; set; }
    public string Portfolio { get; set; } = "";
    public string CandidateType { get; set; } = "";
    public DateTimeOffset? RatifiedAt { get; set; }

    public static CabinetFormation? For(Country c)
    {
        // Older saves have no award ledger. Credit only vacant founding seats.
        if (c.Formation == null && c.CampaignOffice is { ElectionResolved: true, ElectionWon: true })
        {
            int used = c.Cabinet.Values.Count(m => m != null);
            c.Formation = new CabinetFormation
            {
                FreeRemaining = c.History.Career.Elections == 0 ? Math.Max(0, FreeSeats - used) : 0
            };
        }
        return c.Formation;
    }

    public object Report(Country country) => new
    {
        free = FreeRemaining, speed_ups = SpeedUps, gems = country.SovereignGems, gem_price = GemPrice,
        portfolio = Portfolio, candidate = CandidateType, revision = Revision,
        ready_at = RatifiedAt?.ToUnixTimeSeconds() ?? 0,
        benefits = $"Approval +{Math.Min(1.5, 100 - country.HappinessRating):0.##}  •  Corruption −{Math.Min(6, country.CorruptionIndex):0.##}  •  Party support +{Math.Clamp(95 - (country.RulingParty?.Support ?? 55), 0, 3):0.##} points",
        nominees = Enum.GetValues<CabinetPortfolio>().ToDictionary(p => p.ToString(), p => new
        {
            technocrat = Candidate(p, "technocrat").Name,
            loyalist = Candidate(p, "loyalist").Name
        })
    };

    public (bool Success, string Message) Decide(Country country, CabinetPortfolio portfolio,
        string type, string mode, int? revision, DateTimeOffset now)
    {
        if (country.History.Career.Opposition) return (false, "Only the president may appoint ministers.");
        if (revision.HasValue && revision != Revision) return (false, "Cabinet changed. Review the current terms.");
        if (type is "expert") type = "technocrat";
        if (type is "party_loyalist") type = "loyalist";
        if (type is "vacate") type = "dismiss";
        if (type is not ("technocrat" or "loyalist" or "dismiss")) return (false, "Unknown nominee.");
        if (mode is not ("standard" or "confirm" or "speed_up" or "gems")) return (false, "Unknown appointment option.");
        if (mode != "standard" && !revision.HasValue) return (false, "Review the current cabinet first.");
        if (RatifiedAt is { } deadline)
        {
            if (Portfolio != portfolio.ToString() || CandidateType != type)
                return (false, "Finish the current nomination first.");
            if (mode == "speed_up")
            {
                if (deadline <= now || SpeedUps < 1) return (false, "No speed-up available or hearing already finished.");
                SpeedUps--;
                RatifiedAt = now;
                Revision++;
                return (true, "Legislature ratified the nomination. Presidential confirmation is still required.");
            }
            if (mode == "standard" || (mode == "confirm" && now < deadline))
                return (false, "Wait for legislative ratification, then confirm the appointment.");
        }
        else if (mode is "confirm" or "speed_up") return (false, "There is no pending nomination.");

        var current = country.GetMinister(portfolio);
        if (type == "dismiss")
        {
            if (current == null || mode != "standard") return (false, "No minister to dismiss.");
            country.VacatePortfolio(portfolio);
            Revision++;
            return (true, $"{portfolio} vacated. Free appointments are not refunded.");
        }
        var nominee = Candidate(portfolio, type);
        if (current?.Name == nominee.Name) return (false, "This nominee already holds the portfolio.");
        if (mode == "standard" && FreeRemaining == 0)
        {
            Portfolio = portfolio.ToString();
            CandidateType = type;
            RatifiedAt = now.AddSeconds(HearingSeconds);
            Revision++;
            return (true, $"{nominee.Name} nominated for {portfolio}. Vetting, interview and ratification take 10 minutes. Return to Cabinet to confirm.");
        }

        string outcome;
        if (mode == "gems")
        {
            if (country.SovereignGems < GemPrice) return (false, "Insufficient gems.");
            country.SovereignGems -= GemPrice;
            nominee.Competence = Math.Max(.95, current?.Competence ?? 0);
            nominee.Integrity = Math.Max(.95, current?.Integrity ?? 0);
            nominee.Loyalty = Math.Max(.95, current?.Loyalty ?? 0);
            nominee.Experience = Math.Max(.95, current?.Experience ?? 0);
            nominee.PoliticalConnections = Math.Max(.95, current?.PoliticalConnections ?? 0);
            country.HappinessRating = Math.Min(100, country.HappinessRating + 1.5);
            // AdjustCorruption also triggers scandal and stability penalties at high corruption.
            country.CorruptionIndex = Math.Max(0, country.CorruptionIndex - 6);
            if (country.RulingParty is { } party)
                country.RulingParty = party with { Support = party.Support + Math.Clamp(95 - party.Support, 0, 3) };
            outcome = $"Instant commission for {GemPrice} gems. All five ratings at least 95%.";
        }
        else
        {
            if (FreeRemaining > 0 && --FreeRemaining == 0) SpeedUps++;
            bool expert = type == "technocrat";
            double swing = expert ? -3 : 3;
            if (country.RulingParty is { } ruling)
                country.RulingParty = ruling with { Support = Math.Clamp(ruling.Support + swing, 5, 95) };
            if (country.OppositionParty is { } opposition)
                country.OppositionParty = opposition with { Support = Math.Clamp(opposition.Support - swing, 5, 95) };
            country.HappinessRating = Math.Clamp(country.HappinessRating + (expert ? 1.5 : -1.5), 0, 100);
            country.AdjustCorruption(expert ? -6 : 8, "Cabinet appointment");
            outcome = FreeRemaining > 0 ? $"{FreeRemaining} free appointments left." :
                (mode == "standard" ? "Cabinet formed. One hearing speed-up earned." : "Ratification confirmed.");
        }
        country.AppointMinister(nominee, portfolio);
        RatifiedAt = null;
        Portfolio = CandidateType = "";
        Revision++;
        return (true, $"{nominee.Name} appointed to {portfolio}. {outcome}");
    }

    public static Minister Candidate(CabinetPortfolio portfolio, string normalizedType)
    {
        if (normalizedType is "technocrat" or "expert")
        {
            var ministerName = portfolio switch
            {
                CabinetPortfolio.Finance => "Dr. Elena Rostova",
                CabinetPortfolio.Defense => "General Sean Vance",
                CabinetPortfolio.ForeignAffairs => "Ambassador Nadia Al-Mansoor",
                CabinetPortfolio.Interior => "Dr. Alistair Finch",
                CabinetPortfolio.Health => "Dr. Miriam Osei",
                CabinetPortfolio.Infrastructure => "Eng. Marcus Bennett",
                CabinetPortfolio.Education => "Prof. Kenneth Meyer",
                CabinetPortfolio.OilAndGas => "Eng. Tariq Al-Hassan",
                CabinetPortfolio.Resources => "Geologist Elena Chen",
                _ => "Eng. Marcus Bennett"
            };

            return new Minister
            {
                Name = ministerName,
                Portfolio = portfolio,
                Competence = 0.90,
                Integrity = 0.90,
                Loyalty = 0.50,
                Experience = 0.85,
                PoliticalConnections = 0.40
            };

        }
        else if (normalizedType is "loyalist" or "party_loyalist")
        {
            var ministerName = portfolio switch
            {
                CabinetPortfolio.Finance => "Senator Donald Vance",
                CabinetPortfolio.Defense => "Colonel Donald Briggs",
                CabinetPortfolio.ForeignAffairs => "Consul Perry Vance",
                CabinetPortfolio.Interior => "Party Whip Thomas Sterling",
                CabinetPortfolio.Health => "Director Kyle Henderson",
                CabinetPortfolio.Infrastructure => "Alderman Gregory Cross",
                CabinetPortfolio.Education => "Trustee Gary Wright",
                CabinetPortfolio.OilAndGas => "Director Reginald Cole",
                CabinetPortfolio.Resources => "Commissioner Frank Miller",
                _ => "Alderman Gregory Cross"
            };

            return new Minister
            {
                Name = ministerName,
                Portfolio = portfolio,
                Competence = 0.45,
                Integrity = 0.45,
                Loyalty = 0.95,
                Experience = 0.50,
                PoliticalConnections = 0.90
            };

        }
        throw new ArgumentException("Unknown candidate.", nameof(normalizedType));
    }
}
