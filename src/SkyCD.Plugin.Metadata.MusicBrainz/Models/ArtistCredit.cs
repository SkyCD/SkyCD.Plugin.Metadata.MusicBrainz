using System.Text.Json.Serialization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Models;

internal sealed class ArtistCredit
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("joinphrase")]
    public string? JoinPhrase { get; init; }

    [JsonPropertyName("artist")]
    public Artist? Artist { get; init; }
}
