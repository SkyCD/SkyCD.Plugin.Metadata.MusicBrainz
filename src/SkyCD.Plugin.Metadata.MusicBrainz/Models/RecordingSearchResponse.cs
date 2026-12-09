using System.Text.Json.Serialization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Models;

internal sealed class RecordingSearchResponse
{
    [JsonPropertyName("count")]
    public int? Count { get; init; }

    [JsonPropertyName("recordings")]
    public Recording?[]? Recordings { get; init; }
}
