[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# MusicBrainz Music Lookup

When SkyCD scans a folder of music files, this plugin asks MusicBrainz, the open, community-maintained music database, which recording each track actually is. When a track matches uniquely, your catalog entry gets the confirmed title, the artist credit, and a MusicBrainz recording ID you can click through to musicbrainz.org. Tracks whose tags are too thin to identify (no recording ID, or no title and artist) are simply skipped, and SkyCD never sends more than one request per second.

## Requirements

- The **Audio metadata plugin** (`SkyCD.Plugin.Metadata.Audio`) must be installed and enabled. It captures the audio tags during the scan; SkyCD keeps this plugin disabled while the Audio plugin is missing or disabled, so lookups always run after audio metadata exists.
- Audio files whose captured metadata includes a MusicBrainz recording ID, or both a track title and an artist.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "MusicBrainz Music Lookup" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required. Enable it together with the Audio metadata plugin if SkyCD shows it disabled.

### Manual installation

1. Download `SkyCD.Plugin.Metadata.MusicBrainz.0.1.9.nupkg` (or the latest version) from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/releases).
2. A `.nupkg` is a ZIP archive: extract it and copy the plugin files (the `lib/net10.0` contents) into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The plugin also ships through the [marketplace manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.MusicBrainz/plugins.json) and the [NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.MusicBrainz/index.json) regenerated from published releases.

## Usage

1. Make sure the Audio metadata plugin is installed and enabled, then scan a folder of music files, for example a directory of MP3/FLAC rips.
2. Run a description pass (SkyCD's online metadata gathering) so plugins are asked to enrich the scanned entries.
3. For every audio file with a MusicBrainz recording ID, or with both title and artist, the plugin queries musicbrainz.org. Example: a file tagged `Title = Bohemian Rhapsody`, `Artist = Queen` produces a recording search; a file already carrying a recording ID is looked up directly.
4. When exactly one recording matches, the catalog entry is updated with the canonical `Title`, the `Artist` credit, and the `MusicBrainzRecordingId`, and the gather result links to `https://musicbrainz.org/recording/<id>`.
5. Entries that match zero or several recordings are left untouched and reported as "No unique recording match."; entries without the required metadata are skipped without sending any request.

**Offline or unreachable:** nothing is queued or cached locally. If musicbrainz.org cannot be reached, the lookup for that pass fails with "The source could not complete the metadata lookup." and your scan results stay as they were; run the description pass again later to retry. Only the recording ID, or the title and artist, ever leaves your computer, and only to musicbrainz.org.

## Configuration

The plugin adds an **Options → Plugins → MusicBrainz Music Lookup** page. It has no adjustable settings. It explains which media the plugin applies to, which metadata a lookup needs, what data is sent over the network, the one-request-per-second limit, and the Audio plugin dependency.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.MusicBrainz/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout); restore requires access to the SkyCD GitHub Packages feed.
- Build and test (this repository has no solution file): `dotnet build src/SkyCD.Plugin.Metadata.MusicBrainz -c Release` and `dotnet test tests/SkyCD.Plugin.Metadata.MusicBrainz.Tests -c Release --no-build`.
- Releases: after a version bump merges, tag the commit with the package version prefixed by `v`; GitHub Actions builds the package, publishes it to GitHub Packages, attaches it to the GitHub Release, and regenerates the marketplace manifest and NuGet registration feed from the published releases.

## License

[ISC](LICENSE).