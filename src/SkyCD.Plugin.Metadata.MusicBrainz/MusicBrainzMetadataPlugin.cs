using SkyCD.SDK.Properties;
using SkyCD.SDK.Services;
using SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.MusicBrainz.Configuration;
using SkyCD.Plugin.Metadata.MusicBrainz.Models;
using SkyCD.Plugin.Metadata.MusicBrainz.Parsing;
using SkyCD.Plugin.Metadata.MusicBrainz.Views;
using SkyCD.Plugin.OnlineMetadata.Models;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Networking;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Metadata.MusicBrainz;

public sealed class MusicBrainzMetadataPlugin : IMetadataGatherer, IPluginConfigurationCapability
{
    private const string Id = "musicbrainz";
    private static readonly TimeSpan MinimumRequestInterval = TimeSpan.FromSeconds(1);
    private readonly IHttpClient http;

    public MusicBrainzMetadataPlugin(IHttpClient http, ITranslationService? registry = null)
    {
        this.http = http ?? throw new ArgumentNullException(nameof(http));
        registry?.RegisterCatalog(Catalogs);
    }

    public string SourceId => Id;
    public string DisplayName => "MusicBrainz";
    public IReadOnlyList<string> KnownHosts => ["musicbrainz.org"];
    public IReadOnlyList<PluginConfigurationDescriptor> Configurations => [new(Id, DisplayName)];

    private static readonly EmbeddedTranslationCatalog Catalogs =
        new(typeof(MusicBrainzMetadataPlugin).Assembly, "SkyCD.Plugin.Metadata.MusicBrainz.Translations.");

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(request.ConfigurationId, Id, StringComparison.Ordinal))
        {
            throw new ArgumentException("Unknown MusicBrainz configuration page.", nameof(request));
        }

        return Task.FromResult(new PluginConfigurationPage(
            () => new MusicBrainzSettingsView(),
            token =>
            {
                token.ThrowIfCancellationRequested();
                return Task.FromResult(new PluginConfigurationResult
                {
                    Success = true,
                    Settings = request.CurrentSettings
                });
            }));
    }

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, object> properties,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string? ReadProperty(string key) =>
            properties.TryGetValue(key, out var value) && value is string text && !string.IsNullOrWhiteSpace(text)
                ? text.Trim()
                : null;

        string? sourceUrl = null;
        try
        {
            var mimeType = ReadProperty(KnownPropertyKeys.MimeType);
            var structured = mimeType?.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) == true;
            if (!structured) return MetadataGatheringResult.Skip(SourceId);
            var query = new TaggedMediaQuery(ReadProperty("MusicBrainzRecordingId"), ReadProperty(KnownPropertyKeys.Title),
                ReadProperty(KnownPropertyKeys.Artist));
            var hasId = Guid.TryParseExact(query.Identifier, "D", out var id) && id != Guid.Empty;
            if (!hasId && (query.Title is not { Length: > 0 and <= 512 } || query.Creator is not { Length: > 0 and <= 512 }))
                return MetadataGatheringResult.Skip(SourceId);

            var url = hasId
                ? $"https://musicbrainz.org/ws/2/recording/{id:D}?inc=artist-credits&fmt=json"
                : $"https://musicbrainz.org/ws/2/recording?query={Uri.EscapeDataString(
                    $"recording:{Quoted(query.Title!)} AND artist:{Quoted(query.Creator!)}")}&limit=25&fmt=json";
            sourceUrl = url;
            var json = await http.GetStringAsync(new Uri(url), cancellationToken,
                MinimumRequestInterval).ConfigureAwait(false);
            IEnumerable<Recording> candidates;
            if (hasId)
            {
                var recordingById = JsonSerializer.Deserialize<Recording>(json);
                candidates = recordingById is not null && Guid.TryParse(recordingById.Id, out var found) &&
                    found == id ? [recordingById] : [];
            }
            else
            {
                var response = JsonSerializer.Deserialize<RecordingSearchResponse>(json);
                candidates = response?.Recordings is { } rows && response.Count == rows.Length
                    ? rows.OfType<Recording>().Where(row => LookupText.Same(row.Title, query.Title) &&
                        LookupText.Same(GetArtist(row), query.Creator))
                    : [];
            }

            var recordings = candidates.Where(row => Guid.TryParse(row.Id, out _))
                .DistinctBy(row => row.Id).Take(2).ToArray();
            if (recordings.Length != 1 || recordings[0].Title is not { Length: > 0 } title)
                throw new NoUniqueRecordingMatchException(sourceUrl);

            var recording = recordings[0];
            var recordingId = recording.Id!;
            var artist = GetArtist(recording);
            properties["Title"] = title;
            properties["MusicBrainzRecordingId"] = recordingId;
            if (!string.IsNullOrWhiteSpace(artist)) properties["Artist"] = artist;
            return MetadataGatheringResult.Success(SourceId, $"https://musicbrainz.org/recording/{recordingId}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is not MetadataLookupException)
        {
            throw new LookupRequestFailedException(sourceUrl, exception);
        }
    }

    private static string Quoted(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static string? GetArtist(Recording recording) => recording.ArtistCredits is { } credits
        ? string.Concat(credits.OfType<ArtistCredit>().Select(credit =>
            (credit.Name ?? credit.Artist?.Name) + credit.JoinPhrase)).Trim()
        : null;
}
