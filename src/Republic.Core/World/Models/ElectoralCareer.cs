namespace Republic.Core.World.Models;

using Republic.Core.Time;

public sealed class ElectoralCareer
{
    public const long Period = 5000L * 3600;
    public long PlayedSeconds { get; set; }
    public long Elections { get; set; }
    public string PlayerParty { get; set; } = "";
    public string PlayerName { get; set; } = "";
    public bool Opposition { get; set; }
    public long NextOutreach { get; set; }
    public string LastAction { get; set; } = "";
    public string LastResult { get; set; } = "";
    public long Remaining => (Elections + 1) * Period - PlayedSeconds;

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
