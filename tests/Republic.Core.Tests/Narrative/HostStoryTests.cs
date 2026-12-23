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

    [Theory]
    [InlineData("fund", "public", "contractor records", "completed work")]
    [InlineData("defer", "written", "delay", "outstanding repairs")]
    public void DistrictAgendaFollowsLocalDecisionsAcrossRestart(string action, string hearing, string demand, string report)
    {
        var north = _host.World.Countries.First(c => c.Id == "north");
        north.Treasury.Deposit(20_000_000);
        void Advance(RepublicHost host, ulong tick) => host.UpdateClock(new NetworkClockSnapshot { Tick = tick });
        static string? Motion(RepublicHost host, string player = "north") =>
            host.GetPendingStories(player, player).SingleOrDefault(s => s.Category == "Constituency")?.NarrativeText;

        Advance(_host, 59);
        Assert.Null(Motion(_host));
        Advance(_host, 60);
        Assert.Contains("petition", Motion(_host));
        Assert.Null(_host.SubmitStoryChoice("south", "south", "district-0-petition", "fund", "poor"));
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", "district-0-petition", action, "first"));
        Advance(_host, 359);
        Assert.Null(Motion(_host));
        using var restored = new RepublicHost(saveFilePath: _path);
        Advance(restored, 360);
        Assert.Contains(demand, Motion(restored));
        Assert.Contains("petition", Motion(restored, "south"));
        Assert.NotNull(restored.SubmitStoryChoice("north", "north", "district-0-hearing", hearing, "second"));
        var due = action == "fund" ? 21660UL : 660UL;
        Advance(restored, due - 1);
        Assert.Null(Motion(restored));
        Assert.True(restored.AdvanceOffices(RepublicClock.CreateControlled().CurrentTime, due));
        Assert.Contains(report, Motion(restored));
        Assert.NotNull(restored.SubmitStoryChoice("north", "north", "district-0-report", "file", "third"));
        Advance(restored, due + 86399);
        Assert.Null(Motion(restored));
        Advance(restored, due + 86400);
        Assert.Contains("clinics", Motion(restored));
    }
    [Fact]
    public void UnansweredPetitionDrawsScrutinyAndCommitteeOffer()
    {
        _host.World.Countries.First(c => c.Id == "north").Treasury.Deposit(3_000_000);
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 959 });
        Assert.Null(_host.SubmitStoryChoice("north", "north", "district-0-petition", "temporary", "early"));
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 960 });
        var petition = _host.GetPendingStories("north", "north").Single(s => s.Category == "Constituency");
        Assert.Contains("budget committee", petition.NarrativeText);
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", petition.Id, "temporary", "late"));
    }
    [Fact]
    public void AuctionWithReliefTradesApprovalForCashAgainstExpeditedStateProduction()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 25 });
        var a = _host.World.Countries.First(c => c.Id == "north");
        var b = _host.World.Countries.First(c => c.Id == "south");
        a.ApprovalRating = b.ApprovalRating = 38;
        Assert.NotNull(_host.SubmitStoryChoice(a.Id, a.Id, Gas, "auction", "a"));
        Assert.NotNull(_host.SubmitStoryChoice(a.Id, a.Id, Assert.Single(a.NationalCrises).Id, "relief", "b"));
        Assert.NotNull(_host.SubmitStoryChoice(b.Id, b.Id, Gas, "nationalize", "a"));
        Assert.NotNull(_host.SubmitStoryChoice(b.Id, b.Id, Debate, "expedite", "b"));
        Assert.Equal(10_000_000, a.Treasury.Balance - b.Treasury.Balance);
        Assert.Equal(5, b.ApprovalRating - a.ApprovalRating);
    }

    [Fact]
    public void UnrestAndReliefTrackApprovalBetweenClockUpdates()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 25 });
        var c = _host.World.Countries.First(x => x.Id == "north");
        c.ApprovalRating = 38;
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", Gas, "auction", "auction"));
        var episode = Assert.Single(c.NationalCrises);
        Assert.Contains(_host.GetPendingStories("north", "north"), s => s.Id == episode.Id);
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", "story-whistleblower-leak", "disclose", "leak"));
        Assert.Null(_host.SubmitStoryChoice("north", "north", episode.Id, "relief", "late"));
        Assert.Equal(40, c.ApprovalRating);
    }

    [Fact]
    public void PermanentWorksPauseDuringUnrestAndOnlyDeliverOnceAcrossRestart()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        var c = _host.World.Countries.First(x => x.Id == "north");
        c.Treasury.Deposit(20_000_000);
        c.StateCapacity.InfrastructureCondition = 0.4;
        Assert.True(_host.AdvanceOffices(time, 60));
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", "district-0-petition", "fund", "contract"));
        Assert.True(_host.AdvanceOffices(time, 21659));
        Assert.Null(Assert.Single(c.DistrictProjects).Completed);
        c.ApprovalRating = 30;
        Assert.True(_host.AdvanceOffices(time, 21660));
        Assert.Null(Assert.Single(c.DistrictProjects).Completed);
        c.ApprovalRating = 40;
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.False(_host.AdvanceOffices(time, 21661));
        Assert.Null(Assert.Single(c.DistrictProjects).Completed);
        Assert.Equal(0.4, c.StateCapacity.InfrastructureCondition);
        _host.SaveFilePath = _path;
        Assert.True(_host.AdvanceOffices(time, 21661));
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.True(restored.AdvanceOffices(time, 21700));
        var saved = restored.World.Countries.First(x => x.Id == "north");
        Assert.Equal(21661UL, Assert.Single(saved.DistrictProjects).Completed);
        Assert.Equal(0.42, saved.StateCapacity.InfrastructureCondition!.Value, 6);
    }

    [Fact]
    public void InactionEscalatesOncePerDeadlineWithNoUnauthorizedSpending()
    {
        var time = RepublicClock.CreateControlled().CurrentTime;
        var c = _host.World.Countries.First(x => x.Id == "north");
        c.ApprovalRating = 37;
        Assert.True(_host.AdvanceOffices(time, 3659));
        Assert.Empty(c.StoryReceipts);
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.False(_host.AdvanceOffices(time, 3660));
        Assert.Empty(c.StoryReceipts);
        Assert.Empty(c.NationalCrises);
        Assert.Equal(37, c.ApprovalRating);
        _host.SaveFilePath = _path;
        Assert.True(_host.AdvanceOffices(time, 3660));
        Assert.True(_host.AdvanceOffices(time, 3660));
        Assert.Equal("Residents", Assert.Single(c.StoryReceipts).Initiator);
        Assert.Single(c.NationalCrises);
        Assert.Null(_host.SubmitStoryChoice("north", "north", "district-0-petition", "defer", "late"));
        Assert.True(_host.AdvanceOffices(time, 3960));
        var hearing = _host.GetPendingStories("north", "north").Single(s => s.Id == "district-0-hearing");
        Assert.Contains("60 min left", hearing.NarrativeText);
        Assert.Contains(hearing.Choices, choice => choice.Id == "joint");
        Assert.True(_host.AdvanceOffices(time, 7560));
        Assert.Equal("Opposition caucus", c.StoryReceipts.Last().Initiator);
        using var restored = new RepublicHost(saveFilePath: _path);
        Assert.True(restored.AdvanceOffices(time, 11460));
        var saved = restored.World.Countries.First(x => x.Id == "north");
        Assert.Equal("Local press", saved.StoryReceipts.Last().Initiator);
        Assert.Equal(28, saved.ApprovalRating);
        Assert.Equal(100, saved.Treasury.Balance);
        Assert.True(restored.AdvanceOffices(time, 97860));
        Assert.Contains(restored.GetPendingStories("north", "north"), s => s.Id == "district-1-petition");
    }

    [Fact]
    public void AppointeesInfluenceContractsAndInitiateRevenueReviewAfterRestart()
    {
        _host.UpdateClock(new NetworkClockSnapshot { Tick = 120 });
        var nation = _host.World.Countries.First(x => x.Id == "north");
        var oldCapacity = nation.StateCapacity.CivilServiceQuality;
        _host.SaveFilePath = Path.Combine(_path, "invalid.sav");
        Assert.Null(_host.SubmitStoryChoice("north", "north", "nominate-Finance", "adeyemi", "finance"));
        Assert.Empty(nation.Cabinet);
        Assert.Equal(oldCapacity, nation.StateCapacity.CivilServiceQuality);
        _host.SaveFilePath = _path;
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", "nominate-Finance", "adeyemi", "finance"));
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", "nominate-Infrastructure", "okoro", "works"));
        Assert.NotNull(_host.SubmitStoryChoice("north", "north", Gas, "nationalize", "field"));
        Assert.Equal(-9_000_000, _host.SubmitStoryChoice("north", "north", "district-0-petition", "fund", "road")!.Cash);
        using var restored = new RepublicHost(saveFilePath: _path);
        restored.UpdateClock(new NetworkClockSnapshot { Tick = 1019 });
        Assert.DoesNotContain(restored.GetPendingStories("north", "north"), s => s.Id == "gas-review");
        restored.UpdateClock(new NetworkClockSnapshot { Tick = 1020 });
        Assert.Contains(restored.GetPendingStories("north", "north"), s => s.NarrativeText.Contains("Bisi Adeyemi"));
        Assert.Equal(22_000_000, restored.SubmitStoryChoice("north", "north", "gas-review", "reserve", "review")!.Cash);
        Assert.Null(restored.SubmitStoryChoice("north", "north", "gas-review", "share", "again"));
        Assert.DoesNotContain(restored.GetPendingStories("south", "south"), s => s.Id == "gas-review");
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
        Assert.Equal(30_000_100, north.Treasury.Balance);
        Assert.Equal(100, north.ApprovalRating);
        Assert.Equal(30_000_000, Assert.Single(north.Accounts.Recent).Cash);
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
