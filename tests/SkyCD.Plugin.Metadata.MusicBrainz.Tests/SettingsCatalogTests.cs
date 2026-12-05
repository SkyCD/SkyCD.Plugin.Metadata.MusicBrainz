using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SkyCD.Plugin.Metadata.MusicBrainz.Configuration;
using Xunit;
using YamlDotNet.Serialization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Tests;

public sealed class SettingsCatalogTests
{
    [Fact]
    public void SupportedCulturesAreEnglishAndLithuanian()
    {
        Assert.Equivalent(new[] { "en", "lt" }, new MusicBrainzMetadataPlugin().GetSupportedCultures());
    }

    [Fact]
    public void CatalogServesOnlyTheRequestedLanguage()
    {
        var plugin = new MusicBrainzMetadataPlugin();

        Assert.Contains("MusicBrainz music lookups", plugin.GetCatalog("en"));
        Assert.DoesNotContain("muzikos paieška", plugin.GetCatalog("en"));
        Assert.Contains("muzikos paieška", plugin.GetCatalog("lt"));
    }

    [Fact]
    public void UnknownCultureReturnsNullSoTheHostFallsBackToEnglish()
    {
        Assert.Null(new MusicBrainzMetadataPlugin().GetCatalog("fr"));
    }

    [Fact]
    public void BlankCultureIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new MusicBrainzMetadataPlugin().GetCatalog(" "));
    }

    [Fact]
    public void CatalogsMatchTheEmbeddedDocuments()
    {
        var plugin = new MusicBrainzMetadataPlugin();
        var catalogs = plugin.GetTranslations();

        Assert.Equivalent(new[] { "en", "lt" }, catalogs.Keys);
        Assert.Equal(plugin.GetCatalog("en"), catalogs["en"]);
        Assert.Equal(plugin.GetCatalog("lt"), catalogs["lt"]);
    }

    [Fact]
    public void CatalogsParseToIdenticalFlatKeySets()
    {
        var plugin = new MusicBrainzMetadataPlugin();
        var english = Parse(plugin.GetCatalog("en")!);
        var lithuanian = Parse(plugin.GetCatalog("lt")!);

        Assert.Equivalent(english.Keys, lithuanian.Keys);
        Assert.All(english.Values, value => Assert.NotNull(value));
    }

    [Fact]
    public void EnglishCatalogCoversEverySettingsKey()
    {
        var english = Parse(new MusicBrainzMetadataPlugin().GetCatalog("en")!);
        const string scope = "plugins.skycd.metadata-musicbrainz.";
        var fields = typeof(MusicBrainzSettingsText).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!);

        Assert.NotEmpty(fields);
        foreach (var key in fields)
        {
            Assert.StartsWith(scope, key);
            Assert.True(english.ContainsKey(key[scope.Length..]), $"Missing key: {key}");
        }
    }

    private static Dictionary<string, string?> Parse(string yaml) =>
        new DeserializerBuilder().WithDuplicateKeyChecking().Build()
            .Deserialize<Dictionary<string, string?>>(yaml);
}
