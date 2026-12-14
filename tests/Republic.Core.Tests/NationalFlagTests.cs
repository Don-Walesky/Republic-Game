using System.Text.Json;
using Republic.Core.Client;
using Republic.Core.World.Models;

namespace Republic.Core.Tests;

public class NationalFlagTests
{
    [Theory]
    [InlineData("horizontal_tricolor", "star")]
    [InlineData("vertical_tricolor", "shield")]
    [InlineData("bicolor_horizontal", "none")]
    [InlineData("sovereign_cross", "sun")]
    [InlineData("canton_star", "wreath")]
    [InlineData("solid_emblem", "temple")]
    public void FoundingDesignSurvivesReload(string pattern, string emblem)
    {
        var folder = Directory.CreateTempSubdirectory("republic-flag-");
        try
        {
            var state = Path.Combine(folder.FullName, "presidential_desk_state.json");
            var request = Path.Combine(folder.FullName, "presidential_desk_request.json");
            var save = Path.ChangeExtension(state, ".sav");
            var flag = new NationalFlag(pattern, "9a172a", "18a873", "ffca72", emblem);
            File.WriteAllText(request, JsonSerializer.Serialize(new
            {
                action = "create_country", country_name = "Republic of Neravia", request_id = "found", flag_data = flag
            }));
            var result = PresidentialDeskBridge.ProcessPendingDecisionRequest(state, save, request);
            Assert.True(result?.Success, result?.Message);
            Assert.Equal(flag, result!.FlagData);
            Assert.Equal(flag, PresidentialDeskBridge.Deserialize(File.ReadAllText(state))!.FlagData);
            var restored = PresidentialDeskBridge.LoadAuthoritativeState(save)!.State!.World!.Countries.Single();
            Assert.Equal(flag, restored.FlagData);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Fact]
    public void InvalidColorsAndUnknownSymbolsAreRejected()
    {
        var flag = new NationalFlag("solid_emblem", "112233", "aabbcc", "445566", "eagle");
        Assert.False((flag with { AccentColor = "invalid" }).IsValid());
        Assert.False((flag with { Pattern = "unrecognized" }).IsValid());
        Assert.False((flag with { Emblem = "unrecognized" }).IsValid());
    }
}
