namespace SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;

public sealed class MusicBrainzLocalizationException(string detail)
    : System.InvalidOperationException($"MusicBrainz localization error: {detail}.");
