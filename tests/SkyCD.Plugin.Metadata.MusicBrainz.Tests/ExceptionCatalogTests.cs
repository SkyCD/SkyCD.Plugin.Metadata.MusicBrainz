using System.Linq;
using SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Tests;

public sealed class ExceptionCatalogTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("lt")]
    public void RegistersAllTypedLookupFailures(string culture)
    {
        Assert.Single(typeof(MusicBrainzMetadataPlugin).GetConstructors());
        var registry = new RecordingTranslationRegistry();
        _ = new MusicBrainzMetadataPlugin(new StubHttpClient(), registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        var yaml = Assert.IsType<string>(catalog.GetCatalog(culture));
        var exceptionTypes = typeof(MusicBrainzMetadataPlugin).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(MetadataLookupException))).ToArray();
        Assert.NotEmpty(exceptionTypes);
        Assert.All(exceptionTypes, type =>
        {
            var key = ExceptionTranslationKey.FromType(type);
            Assert.StartsWith("exceptions.sky_cd.plugin.metadata.music_brainz.exceptions.", key);
            Assert.Contains($"            {key[(key.LastIndexOf('.') + 1)..]}: \"", yaml);
        });
    }
}
