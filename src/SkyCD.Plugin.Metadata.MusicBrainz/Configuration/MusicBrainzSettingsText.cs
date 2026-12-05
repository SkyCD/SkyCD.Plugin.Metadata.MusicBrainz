using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Configuration;

internal static class MusicBrainzSettingsText
{
    private const string Prefix = "plugins.skycd.metadata-musicbrainz.ui.";

    public const string Heading = Prefix + "Heading";
    public const string ApplicableMedia = Prefix + "ApplicableMedia";
    public const string RequiredMetadata = Prefix + "RequiredMetadata";
    public const string NetworkUse = Prefix + "NetworkUse";
    public const string Dependency = Prefix + "Dependency";

    private const string ResourcePrefix = "SkyCD.Plugin.Metadata.MusicBrainz.Configuration.";

    public static IReadOnlySet<string> GetSupportedCultures() =>
        new SortedSet<string>(AvailableCultures().Keys, StringComparer.OrdinalIgnoreCase);

    public static string? GetCatalog(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);
        var wanted = CultureInfo.GetCultureInfo(cultureName.Trim()).Name;
        return AvailableCultures().TryGetValue(wanted, out var resourceName)
            ? ReadCatalog(wanted, resourceName)
            : null;
    }

    public static IReadOnlyDictionary<string, string> Catalogs
    {
        get
        {
            var catalogs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var culture in AvailableCultures().Keys)
            {
                catalogs[culture] = GetCatalog(culture)
                    ?? throw new MusicBrainzLocalizationException($"embedded catalog '{culture}' is missing");
            }

            return catalogs;
        }
    }

    private static SortedDictionary<string, string> AvailableCultures()
    {
        var cultures = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in typeof(MusicBrainzSettingsText).Assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                || !name.EndsWith(".yaml", StringComparison.Ordinal))
            {
                continue;
            }

            // The final dash separates the culture (including an optional region) from the catalog group.
            var fileName = name[ResourcePrefix.Length..^".yaml".Length];
            var separator = fileName.LastIndexOf('-');
            var candidate = separator < 0 ? fileName : fileName[..separator];
            try
            {
                cultures[CultureInfo.GetCultureInfo(candidate).Name] = name;
            }
            catch (CultureNotFoundException)
            {
                // Not a culture catalog; leave it for its own owner.
            }
        }

        return cultures;
    }

    private static string ReadCatalog(string cultureName, string resourceName)
    {
        using var stream = typeof(MusicBrainzSettingsText).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new MusicBrainzLocalizationException($"embedded catalog '{cultureName}' is missing");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
