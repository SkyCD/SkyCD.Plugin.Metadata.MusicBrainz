using System.Text.Json.Serialization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Models;

internal sealed class Recording
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("artist-credit")]
    public ArtistCredit?[]? ArtistCredits { get; init; }
}
