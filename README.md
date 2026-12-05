# MusicBrainz Music Lookup for SkyCD

Matches audio metadata captured by the Audio plugin against MusicBrainz recordings.
The Audio metadata plugin must be installed and enabled. SkyCD keeps this plugin disabled while
the Audio plugin is missing or disabled, so MusicBrainz always runs after audio metadata has been
scanned. Only the recording ID, or the track title and artist, leaves this computer, and only to
musicbrainz.org. Requests are limited to one per second.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **MusicBrainz Music Lookup**, and install the plugin. Restart SkyCD, then run a description pass or open Options to review the plugin page.

## Requirements

- Audio files with metadata captured by the Audio metadata plugin: a MusicBrainz recording ID, or a track title and artist.

## Build and test

The plugin uses the host-supplied `SkyCD.UI` assembly, so a SkyCD checkout must be available at
`.host/SkyCD` or through the `SkyCDHostRoot` MSBuild property. Install the .NET 10 SDK and configure
the SkyCD GitHub Packages source with a credential that has `read:packages` access.

```sh
git clone https://github.com/SkyCD/SkyCD.git .host/SkyCD
git -C .host/SkyCD checkout b8e92122404564e48815665b9cdfed6bea298d2d
dotnet restore src/SkyCD.Plugin.Metadata.MusicBrainz/SkyCD.Plugin.Metadata.MusicBrainz.csproj --locked-mode
dotnet test tests/SkyCD.Plugin.Metadata.MusicBrainz.Tests/SkyCD.Plugin.Metadata.MusicBrainz.Tests.csproj --configuration Release
dotnet pack src/SkyCD.Plugin.Metadata.MusicBrainz/SkyCD.Plugin.Metadata.MusicBrainz.csproj -c Release --no-restore
```

## Host integration tests

The **SkyCD host integration** workflow runs on pull requests and can also be started from the Actions tab. To run locally, check out SkyCD beside this repository at the revision pinned in `.github/workflows/host-integration.yml` and run:

```sh
pwsh -File ../SkyCD/tools/scripts/ci/test-standalone-plugin.ps1 -PluginProject src/SkyCD.Plugin.Metadata.MusicBrainz/SkyCD.Plugin.Metadata.MusicBrainz.csproj
```

## Releases

After a version bump merges, tag the commit with the package version prefixed by `v`. GitHub Actions builds the package, publishes it to GitHub Packages, and attaches it to the GitHub Release. The Pages workflow regenerates the marketplace manifest and the NuGet registration feed from published releases.

[Marketplace manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.MusicBrainz/plugins.json) · [NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.MusicBrainz/index.json)

## License

[ISC](LICENSE).
