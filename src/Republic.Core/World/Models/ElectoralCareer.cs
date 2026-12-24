namespace Republic.Core.World.Models;

using Republic.Core.Time;

public sealed class ElectoralCareer
{
    public const long Period = 12L * 3600;
    private const long LegacyPeriod = 5000L * 3600;
    public long? TermStartedAt { get; set; }
    public ulong ReturnedToOfficeAt { get; set; }
    public int ReviewedProjects { get; set; }
    public bool RoadVerdictRecorded { get; set; }
    public string LastAccountability { get; set; } = "";
    public long PlayedSeconds { get; set; }
    public long Elections { get; set; }
    public string PlayerParty { get; set; } = "";
    public string PlayerName { get; set; } = "";
    public bool Opposition { get; set; }
    public long NextOutreach { get; set; }
    public string LastAction { get; set; } = "";
    public string LastResult { get; set; } = "";
    // Legacy saves only stored cumulative seconds and completed elections.
    public long Remaining => Math.Max(0, Period - (PlayedSeconds - (TermStartedAt ??
        Elections * (PlayedSeconds >= Elections * LegacyPeriod ? LegacyPeriod : Period))));

    public (double Points, string Reason) Accountability(Country country)
    {
        var districts = country.History.Districts;
        var trust = districts.Count == 0 ? 50 : districts.Average(d => d.Trust);
        var districtVote = Math.Clamp((trust - 50) / 5, -4, 4);
        var status = country.RuralRoadCommitment?.Status;
        var roadVote = RoadVerdictRecorded || Opposition ? 0 : status switch
        {
            "Delivered" => 3,
            "Missed" => -3,
            _ => 0
        };
        var pledge = RoadVerdictRecorded ? "already counted" : status ?? "no pledge";
        var works = NationalAccounts.InfrastructureVote(country);
        var housing = country.Accounts.Economy.Property.Vote(country);
        var care = country.Accounts.Economy.Care.Vote;
        var schools = country.Accounts.Economy.Schools.Vote;
        var safety = country.Accounts.Economy.Safety.Vote;
        var food = country.Accounts.Economy.Farms.Vote;
        var environment = country.Accounts.Economy.Ecology.Vote;
        return (districtVote + roadVote + works + housing + care + schools + safety + food + environment,
            $"District trust {trust:0.#}% ({districtVote:+0.##;-0.##;0} points). Rural roads {pledge} ({roadVote:+0;-0;0} points). Infrastructure {works} points. Housing {housing:+0.##;-0.##;0} points. Healthcare {care:+0.##;-0.##;0} points. Education {schools:+0.##;-0.##;0} points. Environment {environment:+0.##;-0.##;0} points. Food security {food:+0.##;-0.##;0} points. Safety {safety:+0.##;-0.##;0} points.");
    }

    public void BeginNextTerm(Country country, string winner)
    {
        Elections++;
        TermStartedAt = PlayedSeconds;
        Opposition = winner != PlayerParty;
        NextOutreach = PlayedSeconds;
        LastAction = "";
        LastResult = Opposition
            ? $"{PlayerParty} is in opposition. Organize to regain office in the next election."
            : $"{PlayerParty} holds the presidency.";
        if (country.RulingParty != null) country.RulingParty = country.RulingParty with { Support = 55 };
        if (country.OppositionParty != null) country.OppositionParty = country.OppositionParty with { Support = 45 };
    }

    public void Identify(Country country, string? identity)
    {
        if (PlayerParty.Length == 0)
            PlayerParty = country.History.Terms.FirstOrDefault()?.Party ?? country.RulingParty?.Name ?? "";
        if (PlayerName.Length == 0)
            PlayerName = identity ?? country.History.Terms.FirstOrDefault()?.President ?? $"{PlayerParty} leader";
        if (country.RulingParty != null && PlayerParty.Length > 0)
            Opposition = country.RulingParty.Name != PlayerParty;
    }

    public object Report(Country c) => new
    {
        accountability = Accountability(c).Reason, last_accountability = LastAccountability,
        played_seconds = PlayedSeconds, seconds_remaining = Remaining, cycle = Elections + 1,
        opposition = Opposition, player_party = PlayerParty.Length > 0 ? PlayerParty : c.RulingParty?.Name,
        player_name = PlayerName, player_support = (Opposition ? c.OppositionParty : c.RulingParty)?.Support,
        opponent_support = (Opposition ? c.RulingParty : c.OppositionParty)?.Support,
        outreach_wait = Math.Max(0, NextOutreach - PlayedSeconds), last_action = LastAction, last_result = LastResult
    };

    public string? Organize(Country c, RepublicTime time, string action)
    {
        if (!Opposition || c.OppositionParty == null || c.RulingParty == null || PlayedSeconds < NextOutreach) return null;
        var (message, gain, minutes) = action switch
        {
            "listen" => ("District listening tour", 0.6, 5),
            "coalition" => ("Coalition agreement", c.HappinessRating >= 60 ? 1.8 : 1.0, 15),
            "scrutiny" => ("Public spending inquiry", c.HappinessRating < 50 ? 2.0 : 0.8, 10),
            _ => ("", 0.0, 0)
        };
        if (minutes == 0) return null;
        if (LastAction == action) gain *= 0.5;
        var previous = c.OppositionParty.Support;
        var support = Math.Min(95, previous + gain);
        c.OppositionParty = c.OppositionParty with { Support = support };
        c.RulingParty = c.RulingParty with { Support = 100 - support };
        NextOutreach = PlayedSeconds + minutes * 60L;
        LastAction = action;
        var summary = $"{PlayerParty} gained {support - previous:0.##} points of support. Next action in {minutes} playing minutes.";
        c.History.Publish(c,time,"Opposition",message,summary);
        return summary;
    }
}
