using Republic.Core.Cabinet.Models;
using Republic.Core.Time;
using Republic.Core.Client;
using System.Text.Json;
using Republic.Core.World.Models;

namespace Republic.Core.Tests;

public class AgendaTests
{
    [Fact]
    public void RoutedMeetingSurvivesReload()
    {
        var folder = Directory.CreateTempSubdirectory("republic-agenda-");
        try
        {
            var state = Path.Combine(folder.FullName, "presidential_desk_state.json");
            var request = Path.Combine(folder.FullName, "presidential_desk_request.json");
            var save = Path.ChangeExtension(state, ".sav");
            var time = new RepublicTime(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
            var home = new Country { Name = "Neravia" };
            PresidentialDeskBridge.SaveAuthoritativeState(home, time, 0, save);
            bool Submit(string topic)
            {
                File.WriteAllText(request, JsonSerializer.Serialize(new
                {
                    action = "hold_meeting", topic, request_id = Guid.NewGuid().ToString()
                }));
                return PresidentialDeskBridge.ProcessPendingDecisionRequest(state, save, request)?.Success == true;
            }
            Assert.True(Submit("hearing"));
            Assert.False(Submit("hearing"));
            Assert.True(Submit("coordination"));
            using var document = JsonDocument.Parse(File.ReadAllText(state));
            Assert.Equal(2, document.RootElement.GetProperty("meetings_today").GetArrayLength());
            Assert.Equal(2, document.RootElement.GetProperty("national_history").GetArrayLength());
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public void AuditDecisionHasADeadline()
    {
        var c = new Country();
        c.Treasury.Deposit(30000);
        var h = c.History;
        var day = new RepublicTime(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        Assert.NotNull(h.Convene(c, day, "audit", false));
        Assert.Null(h.Convene(c, day, "release_findings", false));
        Assert.Equal(1L, PresidentialDeskSnapshot.Create(c, day).AuditDueDay);
        var late = new RepublicTime(DateTimeOffset.UnixEpoch.AddDays(4), DateTimeOffset.UnixEpoch);
        var before = c.HappinessRating;
        Assert.Contains("delay", h.Convene(c, late, "internal_review", false)!);
        Assert.Equal(before - 2, c.HappinessRating);
    }

    [Fact]
    public void CalendarLimitsAndDelegation()
    {
        var c = new Country();
        var day = RepublicTime.FromDayAndTime(1, new TimeOnly(9, 0), DateTimeOffset.UnixEpoch);
        c.Treasury.Deposit(100000);
        var h = c.History;
        Assert.Null(h.Convene(c, day, "hearing", true));
        Assert.Null(h.Convene(c, day, "unknown", false));
        Assert.NotNull(h.Convene(c, day, "hearing", false));
        Assert.Null(h.Convene(c, day, "hearing", false));
        Assert.NotNull(h.Convene(c, day, "coordination", false));
        Assert.Null(h.Convene(c, day, "audit", false));
        var minister = new Minister { Name = "Rae", IsAppointed = true, Portfolio = CabinetPortfolio.Finance, Competence = 0.5 };
        c.Cabinet[CabinetPortfolio.Finance] = minister;
        var before = c.HappinessRating;
        Assert.NotNull(h.Convene(c, day, "audit", true));
        Assert.Equal(before + 0.5, c.HappinessRating, 5);
        Assert.Equal(3, h.Events.Count);
        Assert.Equal(3, c.MediaReports.Count);
        Assert.Contains("Rae", h.Events.Last().Summary);
        var next = RepublicTime.FromDayAndTime(2, new TimeOnly(9, 0), DateTimeOffset.UnixEpoch);
        Assert.Null(h.Convene(c, next, "audit", false));
        Assert.Null(h.Convene(c, next, "release_findings", true));
        Assert.NotNull(h.Convene(c, next, "release_findings", false));
        Assert.Null(h.Convene(c, next, "internal_review", false));
        Assert.Null(h.AuditDueDay);
        Assert.Single(h.Meetings);
    }
}
