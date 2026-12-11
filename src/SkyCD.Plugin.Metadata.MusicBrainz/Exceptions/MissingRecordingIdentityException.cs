namespace SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;

public sealed class MissingRecordingIdentityException()
    : MetadataLookupException("Missing recording ID or title and artist.", null);
