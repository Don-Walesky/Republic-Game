namespace Republic.Core.Tests.Narrative;

using Republic.Core.Economy.Treasury;
using Republic.Core.Networking;
using Republic.Core.Time;
using Republic.Core.World.Models;

public sealed class HostStoryTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
    private readonly RepublicHost _host;
    private const string Gas = "story-oil-discovery";
    private const string Debate = "story-assembly-debate";

    public HostStoryTests()
    {
        _host = new RepublicHost(saveFilePath: _path);
        foreach (var id in new[] { "north", "south" })
        {
            var country = new Country
            {
                Id = id, Name = id, FoundingTime = RepublicClock.CreateControlled().CurrentTime,
                RulingParty = new() { Name = "Union" }, HappinessRating = 96,
                Treasury = new RepuTreasury(100, id)
            };
            country.History.Career.Identify(country, id);
            Assert.True(_host.TryClaimCountry(id, id));
            _host.RegisterCountry(country);
        }
    }

    public void Dispose()
    {
        _host.Dispose();
        File.Delete(_path);
        File.Delete(_path + ".tmp");
    }

    [Fact]
    public void RequiresActiveStoryOwnerAndOffice()
    {
        Assert.Null(_host.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 10 });
        Assert.Empty(_host.GetPendingStories("south", "north"));
        Assert.Null(_host.SubmitStoryChoice("south", "north", Gas, "auction", "1"));
        Assert.Null(_host.SubmitStoryChoice("north", "north", Debate, "regulate", "1"));
        Assert.Null(_host.SubmitStoryChoice("north", "north", Gas, "invalid", "1"));
        var north = _host.World.Countries.First();
        north.History.Career.Opposition = true;
        Assert.Null(_host.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
        north.History.Career.Opposition = false;
        north.History.Career.PlayerParty = "Other";
        Assert.Null(_host.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
        Assert.Empty(north.StoryReceipts);
        Assert.Equal(100, north.Treasury.Balance);
    }

    [Fact]
    public void ReceiptEffectsAndFollowUpSurviveRestartInOneCountryOnly()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 10 });
        var result = _host.SubmitStoryChoice("north", "north", Gas, "nationalize", "1");
        Assert.NotNull(result);
        Assert.Equal(4, result.ApprovalChange);
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.Equal(result, restored.SubmitStoryChoice("north", "north", Gas, "nationalize", "1"));
        Assert.Null(restored.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
        Assert.Null(restored.SubmitStoryChoice("north", "north", Gas, "auction", "2"));
        Assert.Equal(Debate, Assert.Single(restored.GetPendingStories("north", "north")).Id);
        Assert.Equal(Gas, Assert.Single(restored.GetPendingStories("south", "south")).Id);
        var north = restored.World.Countries.First();
        Assert.Equal(500_000_100, north.Treasury.Balance);
        Assert.Equal(100, north.ApprovalRating);
        Assert.Equal(500_000_000, Assert.Single(north.Accounts.Recent).Cash);
        Assert.Equal(100, restored.World.Countries.Last().Treasury.Balance);
        Assert.NotNull(restored.SubmitStoryChoice("south", "south", Gas, "auction", "1"));
        Assert.Equal(91, restored.World.Countries.Last().ApprovalRating);
    }

    [Fact]
    public void FailedWriteRollsBackAndAllowsRetry()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 10 });
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
        var north = _host.World.Countries.First();
        Assert.Empty(north.StoryReceipts);
        Assert.Empty(north.Accounts.Recent);
        Assert.Null(north.Accounts.OpeningGdp);
        Assert.Equal(96, north.ApprovalRating);
        Assert.Equal(100, north.Treasury.Balance);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", Gas, "auction", "1"));
    }

    [Fact]
    public async Task OnlyOneCompetingDeploymentCanSpend()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 25 });
        const string border = "story-border-skirmish";
        Assert.Null(_host.SubmitStoryChoice("north", "north", border, "deploy", "1"));
        var north = _host.World.Countries.First();
        north.Treasury.Deposit(100_000_000);
        var attempts = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(() =>
            _host.SubmitStoryChoice("north", "north", border, "deploy", i.ToString()))));
        Assert.Single(attempts, r => r != null);
        Assert.Equal(50_000_100, north.Treasury.Balance);
        Assert.Single(north.StoryReceipts);
    }
}
