namespace Republic.Core.World.Models;

public sealed record BorderContest(string Id, string Challenger, string Defender, ulong Deadline,
    bool Reinforced = false, bool Mediation = false);

public sealed class Frontier
{
    public BorderContest? Contest { get; set; }
    public ulong TruceUntil { get; set; }
    public ulong ScreenUntil { get; set; }
    public ulong ReconUntil { get; set; }
    public string? ReconTarget { get; set; }
    public string LastOutcome { get; set; } = "";
}
