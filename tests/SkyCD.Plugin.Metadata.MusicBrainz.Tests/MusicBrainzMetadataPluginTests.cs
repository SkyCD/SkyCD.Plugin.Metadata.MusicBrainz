using SkyCD.SDK.Services;
using SkyCD.Plugin.Metadata.MusicBrainz.Exceptions;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Capabilities.Networking;
using SkyCD.SDK.Attributes;
using SkyCD.SDK.Localization;
using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Tests;

public sealed class MusicBrainzMetadataPluginTests
{
    [Fact]
    public async Task UsesTheRecordingIdWhenTheAudioScanCapturedIt()
    {
        var fetcher = new StubHttpClient("""
            {"id":"0ce981c5-d332-43d9-91d5-9e3d6d1c9411","title":"Song","artist-credit":[{"name":"Artist"}]}
            """);
        var provider = new MusicBrainzMetadataPlugin(fetcher);

        var properties = new Dictionary<string, object>();
        var result = await provider.GatherAsync(MetadataTarget.Text("""{"Identifier":"0ce981c5-d332-43d9-91d5-9e3d6d1c9411"}"""), properties, CancellationToken.None);

        Assert.False(result.Skipped);
        Assert.Contains("/ws/2/recording/0ce981c5-d332-43d9-91d5-9e3d6d1c9411?inc=artist-credits",
            Assert.Single(fetcher.Requested));
        Assert.Equal(TimeSpan.FromSeconds(1), fetcher.MinimumRequestInterval);
        Assert.Equal("Song", properties["Title"]);
        Assert.Equal("0ce981c5-d332-43d9-91d5-9e3d6d1c9411", properties["MusicBrainzRecordingId"]);
    }

    [Fact]
    public async Task MusicBrainzUsesTheNestedArtistNameWhenTheCreditHasNoName()
    {
        var provider = new MusicBrainzMetadataPlugin(new StubHttpClient("""
            {"count":1,"recordings":[
              {"id":"0ce981c5-d332-43d9-91d5-9e3d6d1c9411","title":"Song","artist-credit":[{"artist":{"name":"Artist"}}]}
            ]}
            """));

        var properties = new Dictionary<string, object>();
        var result = await provider.GatherAsync(MetadataTarget.Text("""{"Title":"Song","Creator":"Artist"}"""), properties, CancellationToken.None);

        Assert.False(result.Skipped);
        Assert.Equal("Artist", properties["Artist"]);
    }

    [Fact]
    public async Task MusicBrainzRejectsTwoExactRecordings()
    {
        var provider = new MusicBrainzMetadataPlugin(new StubHttpClient("""
            {"count":2,"recordings":[
              {"id":"0ce981c5-d332-43d9-91d5-9e3d6d1c9411","title":"Song","artist-credit":[{"name":"Artist"}]},
              {"id":"0ce981c5-d332-43d9-91d5-9e3d6d1c9422","title":"Song","artist-credit":[{"name":"Artist"}]}
            ]}
            """));

        var result = await Assert.ThrowsAsync<NoUniqueRecordingMatchException>(() =>
            provider.GatherAsync(MetadataTarget.Text("""{"Title":"Song","Creator":"Artist"}"""), new Dictionary<string, object>(), CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"count\":2,")]
    public async Task MusicBrainzRejectsSearchWithoutACompleteCount(string countProperty)
    {
        var provider = new MusicBrainzMetadataPlugin(new StubHttpClient($$"""
            { {{countProperty}} "recordings":[
              {"id":"0ce981c5-d332-43d9-91d5-9e3d6d1c9411","title":"Song","artist-credit":[{"name":"Artist"}]}
            ]}
            """));

        var result = await Assert.ThrowsAsync<NoUniqueRecordingMatchException>(() =>
            provider.GatherAsync(MetadataTarget.Text("""{"Title":"Song","Creator":"Artist"}"""),
            new Dictionary<string, object>(), CancellationToken.None));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"Title":"Song"}""")]
    [InlineData("""{"Creator":"Artist"}""")]
    public async Task SkipsWithoutScannerMetadataAndMakesNoRequest(string query)
    {
        var fetcher = new StubHttpClient("""{"count":0,"recordings":[]}""");

        var result = await Assert.ThrowsAnyAsync<MetadataLookupException>(() =>
            new MusicBrainzMetadataPlugin(fetcher).GatherAsync(
            MetadataTarget.Text(query), new Dictionary<string, object>(), CancellationToken.None));
        Assert.Empty(fetcher.Requested);
    }

    [Fact]
    public void IsDiscoveredAsAnAudioDependentReplacement()
    {
        var assembly = typeof(MusicBrainzMetadataPlugin).Assembly;
        var pluginId = assembly.GetCustomAttribute<PluginIdAttribute>();

        Assert.Equal("skycd.metadata-musicbrainz", pluginId?.Id);
        Assert.Equal(["SkyCD.Plugin.Metadata.Audio"],
            assembly.GetCustomAttributes<RequiredPluginAttribute>().Select(attribute => attribute.PluginId));
        Assert.Equal(["skycd.metadata-media-lookup"], ReplacedPluginIds(assembly));
        Assert.Equal("50", Metadata(assembly, "SkyCD.Metadata.Priority"));
        var constructor = Assert.Single(typeof(MusicBrainzMetadataPlugin).GetConstructors());
        Assert.Equal([typeof(IHttpClient), typeof(ITranslationService)],
            constructor.GetParameters().Select(parameter => parameter.ParameterType));
        var capability = new MusicBrainzMetadataPlugin(new StubHttpClient());
        Assert.Equal("musicbrainz", capability.SourceId);
        Assert.Contains("musicbrainz.org", capability.KnownHosts);
    }

    [Fact]
    public void ExplainsItsMediaMetadataAndNetworkUseInBothLanguages()
    {
        var plugin = new MusicBrainzMetadataPlugin(new StubHttpClient());

        Assert.Equal(["musicbrainz"], plugin.Configurations.Select(static page => page.ConfigurationId));
        var catalog = SettingsCatalogTests.RegisteredCatalog();
        Assert.Contains("network_use:", catalog.GetCatalog("en"));
        Assert.Contains("network_use:", catalog.GetCatalog("lt"));

    }

    private static string? Metadata(Assembly assembly, string key) =>
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(attribute => attribute.Key == key).Value;

    private static string[] ReplacedPluginIds(Assembly assembly) =>
        Metadata(assembly, "SkyCD.Plugin.Replaces")?.Split([',', ';'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
}
