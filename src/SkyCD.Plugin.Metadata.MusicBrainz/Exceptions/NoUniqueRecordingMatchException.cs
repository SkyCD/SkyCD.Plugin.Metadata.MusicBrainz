namespace SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;

public sealed class NoUniqueRecordingMatchException(string? sourceUrl)
    : MetadataLookupException("No unique recording match.", sourceUrl);
