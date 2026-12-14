using System.Text.Json;
using Republic.Core.Client;
using Republic.Core.Economy.Projects;
using Republic.Core.Time;
using Republic.Core.World;
using Republic.Core.World.Models;

namespace Republic.Core.Tests;

public class OfficeNewsTests
{
    [Fact]
    public void HostAnnouncementsReachTheDesk()
    {
        using var host = new Republic.Core.Networking.RepublicHost();
        var country = new Country { Name = "Arcadia" };
        host.RegisterCountry(country);
        host.PublishDeveloperNews("New summit options");
        var time = new RepublicTime(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        var story = Assert.Single(PresidentialDeskSnapshot.Create(host.World, country, time).InternationalNews);
        Assert.Equal("New summit options", story.Summary);
        Assert.Throws<ArgumentException>(() => host.PublishDeveloperNews("  "));
    }

    [Fact]
    public void WorldPressOnlyReportsVerifiedPublicMilestones()
    {
        var folder = Directory.CreateTempSubdirectory("republic-news-");
        try
        {
            var state = Path.Combine(folder.FullName, "presidential_desk_state.json");
            var request = Path.Combine(folder.FullName, "presidential_desk_request.json");
            var save = Path.ChangeExtension(state, ".sav");
            var time = new RepublicTime(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
            var home = new Country { Name = "Neravia" };
            var observer = new Country { Name = "Arcadia" };
            var project = new NationalRoadProject(home.Id, time);
            home.Projects.Add(project);
            home.CentralBank.ForexUnlocked = true;
            var world = new WorldState { Countries = { home, observer } };
            world.Bulletins.Add(new(1, 0, "Trade", home.Id, observer.Id, "Deal signed"));
            PresidentialDeskBridge.SaveAuthoritativeState(world, time, 0, save);
            bool Publish()
            {
                File.WriteAllText(request, JsonSerializer.Serialize(new
                {
                    action = "publish_project", project_id = project.Id, request_id = Guid.NewGuid().ToString()
                }));
                return PresidentialDeskBridge.ProcessPendingDecisionRequest(state, save, request)?.Success == true;
            }

            Assert.False(Publish());
            project.IsCompleted = true;
            PresidentialDeskBridge.SaveAuthoritativeState(world, time, 0, save);
            var news = PresidentialDeskSnapshot.Create(world, observer, time).InternationalNews;
            Assert.Contains(news, n => n.Category == "FX markets");
            Assert.Contains(news, n => n.Category == "Trade");
            Assert.DoesNotContain(news, n => n.Category == "National development");
            Assert.True(Publish());
            Assert.False(Publish());
            var restored = PresidentialDeskBridge.LoadAuthoritativeState(save)!.State!.World!;
            Assert.Single(PresidentialDeskSnapshot.Create(restored, observer, time).InternationalNews,
                n => n.Category == "National development");
        }
        finally
        {
            folder.Delete(true);
        }
    }
}
