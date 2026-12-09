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

public sealed class MusicBrainzMetadataPlugin : IMetadataGatherer, IPluginConfigurationCapability,
    ILocalizationPluginCapability, ITranslationRegistryConsumer
{
    private const string Id = "musicbrainz";
    private static readonly TimeSpan MinimumRequestInterval = TimeSpan.FromSeconds(1);
    private readonly IHttpClient http;

    public MusicBrainzMetadataPlugin(IHttpClient http) =>
        this.http = http ?? throw new ArgumentNullException(nameof(http));

    public string SourceId => Id;
    public string DisplayName => "MusicBrainz";
    public IReadOnlyList<string> KnownHosts => ["musicbrainz.org"];
    public IReadOnlyList<PluginConfigurationDescriptor> Configurations => [new(Id, DisplayName)];

    private static readonly EmbeddedTranslationCatalog Catalogs =
        new(typeof(MusicBrainzMetadataPlugin).Assembly, "SkyCD.Plugin.Metadata.MusicBrainz.Translations.");

    /// <inheritdoc />
    public void InitializeTranslationRegistry(ITranslationRegistry registry) =>
        registry.RegisterCatalog(Catalogs);

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> GetTranslations() => Catalogs.GetTranslations();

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

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, string> properties,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = TaggedMediaQuery.Parse(target.Kind == MetadataTargetKind.Text ? target.Value : null);
            if (query is null) return MetadataGatheringResult.Failure(SourceId, null, "Missing music metadata.");
            var hasId = Guid.TryParseExact(query.Identifier, "D", out var id) && id != Guid.Empty;
            if (!hasId && (string.IsNullOrWhiteSpace(query.Title) || string.IsNullOrWhiteSpace(query.Creator)))
                return MetadataGatheringResult.Failure(SourceId, null, "Missing recording ID or title and artist.");

            var url = hasId
                ? $"https://musicbrainz.org/ws/2/recording/{id:D}?inc=artist-credits&fmt=json"
                : $"https://musicbrainz.org/ws/2/recording?query={Uri.EscapeDataString(
                    $"recording:{Quoted(query.Title!)} AND artist:{Quoted(query.Creator!)}")}&limit=25&fmt=json";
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
                return MetadataGatheringResult.Failure(SourceId, null, "No unique recording match.");

            var recording = recordings[0];
            var recordingId = recording.Id!;
            var artist = GetArtist(recording);
            var facts = new Dictionary<string, string> { ["Title"] = title, ["MusicBrainzRecordingId"] = recordingId };
            if (!string.IsNullOrWhiteSpace(artist)) facts["Artist"] = artist;
            return MetadataGatheringResult.Success(SourceId, $"https://musicbrainz.org/recording/{recordingId}", facts);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return MetadataGatheringResult.Failure(SourceId, null, exception.GetType().Name);
        }
    }

    private static string Quoted(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static string? GetArtist(Recording recording) => recording.ArtistCredits is { } credits
        ? string.Concat(credits.OfType<ArtistCredit>().Select(credit =>
            (credit.Name ?? credit.Artist?.Name) + credit.JoinPhrase)).Trim()
        : null;
}
