using System.Text.Json;
using Republic.Core.Client;
using Republic.Core.Time;
using Republic.Core.World.Models;
using Republic.Core.Cabinet.Models;

namespace Republic.Core.Tests;

public class PresidentialLifeTests
{
    private static RepublicTime Day(int day) => new(DateTimeOffset.UnixEpoch.AddDays(day), DateTimeOffset.UnixEpoch);

    [Fact]
    public void PetitionHasTwoStagesAndCannotBePaidTwice()
    {
        var country = new Country();
        var h = country.History;
        Assert.Null(h.Convene(country, Day(0), "fund:0", false));
        country.Treasury.Deposit(100000);
        var before = country.Treasury.Balance;
        Assert.Null(h.Convene(country, Day(0), "fund:6", false));
        Assert.NotNull(h.Convene(country, Day(0), "fund:0", false));
        Assert.Null(h.Convene(country, Day(0), "partner:0", false));
        Assert.Null(h.Convene(country, Day(1), "fund:0", false));
        Assert.NotNull(h.Convene(country, Day(1), "partner:0", false));
        Assert.Null(h.Convene(country, Day(2), "decline:0", false));
        Assert.Equal(before - 90000, country.Treasury.Balance);
        Assert.Equal(3, h.Districts[0].Development);
        Assert.Equal(64, h.Districts[0].Trust);
    }

    [Fact]
    public void MinisterRemembersRepeatedDisagreementAndResigns()
    {
        var c = new Country();
        var m = new Minister { Name = "Eve", Portfolio = CabinetPortfolio.Interior, Integrity = .96, Loyalty = .29 };
        c.AppointMinister(m);
        foreach (var id in new[] { 0, 1 })
        {
            Assert.NotNull(c.History.Convene(c, Day(0), $"redirect:{id}", false));
            Assert.NotNull(c.History.Convene(c, Day(1), $"decline:{id}", false));
        }
        Assert.Equal(2, c.History.Recollections[m.Id].Count);
        Assert.False(c.GetMinister(m.Portfolio)?.IsAppointed ?? false);
        Assert.Contains(c.History.Events, e => e.Headline.Contains("resigns"));
    }

    [Fact]
    public void FiveThousandHourCyclesPersistAcrossLossOppositionAndReturn()
    {
        var folder = Directory.CreateTempSubdirectory("republic-career-");
        try
        {
            var state = Path.Combine(folder.FullName, "presidential_desk_state.json");
            var request = Path.Combine(folder.FullName, "presidential_desk_request.json");
            var save = Path.ChangeExtension(state, ".sav");
            var home = new Country { Name = "Aster", HappinessRating = 40 };
            home.FoundParty("River",Day(0),40);
            home.FoundParty("Mountain",Day(0));
            home.OppositionParty = home.OppositionParty! with { Support = 60 };
            home.History.Inaugurate(home,Day(0),"Ada","River",55);
            PresidentialDeskBridge.SaveAuthoritativeState(home,Day(1),0,save);
            bool Submit(string action, long played_seconds = 0, string activity = "", string topic = "")
            {
                File.WriteAllText(request, JsonSerializer.Serialize(new { action, played_seconds, activity, topic,
                    confirmed = true, request_id = Guid.NewGuid().ToString() }));
                return PresidentialDeskBridge.ProcessPendingDecisionRequest(state, save, request)?.Success == true;
            }
            JsonElement Report() => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(state)).GetProperty("presidential_life");
            const long period = 18_000_000;
            Assert.True(Submit("hold_meeting",topic:"redirect:1"));
            Assert.False(Submit("hold_meeting",topic:"nominate:any"));
            Assert.False(Submit("contest_election"));
            Assert.True(Submit("play_clock",period - 1));
            Assert.Equal(1,Report().GetProperty("career").GetProperty("seconds_remaining").GetInt64());
            Assert.False(Submit("contest_election"));
            Assert.True(Submit("play_clock",period));
            Assert.True(Report().GetProperty("career").GetProperty("opposition").GetBoolean());
            Assert.False(Submit("hold_meeting",topic:"hearing"));
            Assert.False(Submit("campaign_rally"));
            Assert.True(Submit("opposition_action",activity:"scrutiny"));
            Assert.False(Submit("opposition_action",activity:"listen"));
            Assert.False(Submit("play_clock",period-1));
            Assert.True(Submit("play_clock",period+360000));
            Assert.True(Submit("opposition_action",activity:"coalition"));
            Assert.True(Submit("play_clock",period+900000));
            Assert.True(Submit("opposition_action",activity:"scrutiny"));
            Assert.True(Submit("play_clock",2*period));
            Assert.False(Report().GetProperty("career").GetProperty("opposition").GetBoolean());
            Assert.Equal("Ada",Report().GetProperty("result").GetProperty("incoming").GetString());
            Assert.Equal("redirect",Report().GetProperty("regions")[1].GetProperty("decision").GetString());
            Assert.True(Submit("hold_meeting",topic:"hearing"));
            Assert.True(Submit("play_clock",2*period));
            Assert.Equal(3,Report().GetProperty("career").GetProperty("cycle").GetInt64());
        }
        finally { folder.Delete(true); }
    }
}
