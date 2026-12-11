namespace SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;

public sealed class MissingMusicMetadataException()
    : MetadataLookupException("Missing music metadata.", null);
