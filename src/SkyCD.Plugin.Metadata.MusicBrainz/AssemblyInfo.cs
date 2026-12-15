using System.Reflection;
using SkyCD.SDK.Attributes;

[assembly: PluginId("skycd.metadata-musicbrainz")]
[assembly: RequiredPlugin("SkyCD.Plugin.Metadata.Audio")]
[assembly: AssemblyMetadata("SkyCD.Metadata.Priority", "50")]
[assembly: AssemblyMetadata("SkyCD.Plugin.Replaces", "skycd.metadata-media-lookup")]
[assembly: MinHostVersion("3.0.3")]
