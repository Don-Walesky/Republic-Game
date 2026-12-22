using Republic.Core.Economy.Treasury;
using Republic.Core.Networking;
using Republic.Core.Time;
using Republic.Core.World.Models;

sealed class OfficeWorld : BackgroundService
{
    private readonly RepublicClock _clock;
    public RepublicHost Host { get; }
    public static string CountryId(string player) => "nation-" + player;

    public OfficeWorld(string data, IEnumerable<Player> players)
    {
        Host = new RepublicHost(saveFilePath: Path.Combine(data, "world.sav"));
        if (Host.HasCorruptSaveDetected) throw new InvalidDataException("Restore the last verified world backup.");
        var launch = Host.CurrentClock.SimulationTime?.LaunchEpochWat ?? DateTimeOffset.UtcNow.ToOffset(RepublicTime.WatOffset);
        _clock = RepublicClock.CreateRealTime(new RepublicClockConfiguration { LaunchDate = DateOnly.FromDateTime(launch.Date) });
        Advance();
        foreach (var player in players)
        {
            var id = CountryId(player.Id);
            if (Host.IsOwner(player.Id, id)) continue;
            var now = _clock.CurrentTime;
            var country = Country.Found(player.Name, now, id, treasury: new RepuTreasury(100_000_000, id),
                profile: new CountryProfile(player.Name, population: 15_000_000, foundingTime: now),
                party: new() { Name = "Founding Coalition", Support = 55 }, happinessRating: 38);
            country.History.Career.Identify(country, player.Id);
            if (!Host.ProvisionOffice(player.Id, country)) throw new InvalidDataException("World ownership mismatch.");
        }
    }

    private void Advance()
    {
        var time = _clock.CurrentTime;
        var tick = (ulong)Math.Max(0, Math.Floor(time.ElapsedDuration.TotalSeconds));
        if (!Host.AdvanceOffices(time, tick)) throw new IOException("Clock regression or save failure.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken)) Advance();
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        Host.Dispose();
    }
}
