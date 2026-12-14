using Republic.Core.Cabinet.Models;
using Republic.Core.Client;
using Republic.Core.Economy.Treasury;
using Republic.Core.Networking;
using Republic.Core.Time;
using Republic.Core.World;
using Republic.Core.World.Models;

namespace Republic.Core.Tests;

public sealed class PresidencyAndWorldTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sav");
    private readonly RepublicTime _now = RepublicClock.CreateControlled().CurrentTime;

    public void Dispose() => File.Delete(_path);

    private Country Nation(string id) => new()
    {
        Id = id, Name = id, FoundingTime = _now, Treasury = new RepuTreasury(100, id),
        RulingParty = new() { Name = "Union", Support = 40 },
        OppositionParty = new() { Name = "Reform", Support = 60 }
    };

    [Fact]
    public void LosingThenReturningPreservesIdentityAndClosedTerms()
    {
        var nation = Nation("nera");
        nation.History.Inaugurate(nation, _now, "Ada Vale", "Union", 54);
        var next = _now.Add(TimeSpan.FromDays(30));
        nation.HoldElection(next);
        nation.HoldElection(next);
        PresidentialDeskBridge.SaveAuthoritativeState(nation, next, 1, _path);
        var restored = Assert.Single(PresidentialDeskBridge.LoadAuthoritativeState(_path)!.State!.World!.Countries);
        Assert.Equal(2, restored.History.Terms.Count);
        Assert.Equal(next.UtcTimestamp, restored.History.Terms[0].EndedAt);
        Assert.Equal("Reform", restored.History.Terms[1].Party);
        restored.OppositionParty = restored.OppositionParty! with { Support = 80 };
        var later = next.Add(TimeSpan.FromDays(30));
        restored.HoldElection(later);
        var desk = PresidentialDeskSnapshot.Create(restored, later, 2, _path);
        Assert.Equal("Ada Vale", desk.CurrentPresident);
        Assert.Equal(3, desk.PresidentialTerms.Count);
        Assert.Single(desk.PresidentialTerms, t => t.EndedAt == null);
        Assert.Equal(3, desk.NationalHistory.Count);
    }

    [Fact]
    public void SanctionsSuspendNegotiatedExchangeAndBothInventoriesSurviveRestart()
    {
        var a = Nation("nera");
        var b = Nation("tala");
        a.Inventory.Add("grain", 10);
        b.Inventory.Add("fuel", 4);
        var offer = new FlexibleTradeTerms(a.Id, b.Id, "grain", 6, "fuel", 2, 7);
        using (var host = new RepublicHost(saveFilePath: _path))
        {
            Assert.True(host.TryClaimCountry("ada", a.Id));
            Assert.True(host.TryClaimCountry("ivo", b.Id));
            host.RegisterCountry(a);
            host.RegisterCountry(b);
            Assert.True(host.SubmitFlexibleTradeProposal("ada", offer));
            Assert.False(host.SubmitDiplomacy("ada", new(b.Id, a.Id, "Sanctioned")));
            Assert.True(host.SubmitDiplomacy("ivo", new(b.Id, a.Id, "Sanctioned")));
            Assert.False(host.AcceptFlexibleTrade("ivo", offer.Id));
            Assert.Equal(100, a.Treasury.Balance);
        }
        using (var host = new RepublicHost(saveFilePath: _path))
        {
            Assert.False(host.HasCorruptSaveDetected, host.LastLoadError);
            Assert.False(host.AcceptFlexibleTrade("ivo", offer.Id));
            Assert.True(host.SubmitDiplomacy("ivo", new(b.Id, a.Id, "AllianceOffered")));
            Assert.False(host.AreAllied(a.Id, b.Id));
            Assert.True(host.SubmitDiplomacy("ada", new(a.Id, b.Id, "AllianceOffered")));
            Assert.True(host.AcceptFlexibleTrade("ivo", offer.Id));
        }
        using var loaded = new RepublicHost(saveFilePath: _path);
        Assert.True(loaded.AreAllied(a.Id, b.Id));
        var nera = loaded.World.Countries.Single(c => c.Id == a.Id);
        var tala = loaded.World.Countries.Single(c => c.Id == b.Id);
        Assert.Equal(4, nera.Inventory.GetQuantity("grain"));
        Assert.Equal(6, tala.Inventory.GetQuantity("grain"));
        Assert.Equal(2, nera.Inventory.GetQuantity("fuel"));
        Assert.Equal(2, tala.Inventory.GetQuantity("fuel"));
        Assert.Equal(93, nera.Treasury.Balance);
        Assert.Equal(107, tala.Treasury.Balance);
        Assert.Equal("Trade", loaded.Bulletins.Last().Category);
        Assert.Equal("rgnn", nera.MediaReports.First().OutletId);
        Assert.Equal(4, tala.History.Events.Count);
        Assert.False(loaded.AcceptFlexibleTrade("ivo", offer.Id));
    }

    [Fact]
    public void MissingSecondCommodityLeavesFirstCommodityAndCashUntouched()
    {
        using var host = new RepublicHost();
        var a = Nation("nera");
        var b = Nation("tala");
        a.Inventory.Add("grain", 10);
        host.RegisterCountry(a);
        host.RegisterCountry(b);
        var offer = new FlexibleTradeTerms(a.Id, b.Id, "grain", 6, "fuel", 2, -7);
        Assert.True(host.SubmitFlexibleTradeProposal("host", offer));
        Assert.False(host.AcceptFlexibleTrade("host", offer.Id));
        Assert.Equal(10, a.Inventory.GetQuantity("grain"));
        Assert.Equal(100, b.Treasury.Balance);
        Assert.Empty(host.Bulletins);
    }

    [Fact]
    public async Task TwoClientsTradeAndReceiveTheSameBulletin()
    {
        using var host = new RepublicHost(0);
        using var alice = new RepublicNetworkClient("ada");
        using var bob = new RepublicNetworkClient("ivo");
        var a = Nation("nera");
        var b = Nation("tala");
        a.Inventory.Add("grain", 5);
        Assert.True(host.TryClaimCountry(alice.ClientId, a.Id));
        Assert.True(host.TryClaimCountry(bob.ClientId, b.Id));
        host.RegisterCountry(a);
        host.RegisterCountry(b);
        host.Start();
        host.UpdateClock(_now, 27);
        var pending = new TaskCompletionSource<FlexibleTradeTerms>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new TaskCompletionSource<WorldBulletin>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<WorldBulletin>(TaskCreationOptions.RunContinuationsAsynchronously);
        alice.OnBulletinReceived += b => first.TrySetResult(b);
        bob.OnBulletinReceived += b => second.TrySetResult(b);
        bob.OnFlexibleTradeReceived += t => pending.TrySetResult(t);
        await alice.ConnectAsync(port: host.Port);
        await bob.ConnectAsync(port: host.Port);
        var limit = TimeSpan.FromSeconds(6);
        await alice.SendFlexibleTradeAsync(new(a.Id, b.Id, "grain", 3, currencyPayment: -5));
        var received = await pending.Task.WaitAsync(limit);
        await bob.SendFlexibleTradeAsync(received, "accept_flexible_trade");
        var story = await first.Task.WaitAsync(limit);
        Assert.Equal(story, await second.Task.WaitAsync(limit));
        Assert.Equal(27UL, story.Tick);
        Assert.Equal(3, b.Inventory.GetQuantity("grain"));
        Assert.Equal(105, a.Treasury.Balance);
    }
}
