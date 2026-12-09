using System.Text.Json.Serialization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Models;

internal sealed class Artist
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
