namespace Republic.Core.World.Models;

using System.Text.Json.Serialization;

/// <summary>The founding design uses six-digit RGB strings from Godot's FlagRenderer.</summary>
public sealed record NationalFlag(
    [property: JsonPropertyName("pattern")] string Pattern,
    [property: JsonPropertyName("primary_color")] string PrimaryColor,
    [property: JsonPropertyName("secondary_color")] string SecondaryColor,
    [property: JsonPropertyName("accent_color")] string AccentColor,
    [property: JsonPropertyName("emblem")] string Emblem)
{
    private static bool IsRgb(string? color) => color is { Length: 6 } && color.All(Uri.IsHexDigit);

    public bool IsValid() =>
        Pattern is "horizontal_tricolor" or "vertical_tricolor" or "bicolor_horizontal" or
            "sovereign_cross" or "canton_star" or "solid_emblem" &&
        Emblem is "star" or "eagle" or "sun" or "temple" or "shield" or "sabres" or "wreath" or "none" &&
        IsRgb(PrimaryColor) && IsRgb(SecondaryColor) && IsRgb(AccentColor);
}
