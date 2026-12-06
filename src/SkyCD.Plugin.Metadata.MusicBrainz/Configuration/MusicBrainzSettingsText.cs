using SkyCD.SDK.Localization;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Configuration;

internal static class MusicBrainzSettingsText
{
    /// <summary>Translation namespace for this plugin, derived like the host registry derives it.</summary>
    internal static readonly string Namespace = TranslationNamespace.FromAssemblyName(
        typeof(MusicBrainzSettingsText).Assembly.GetName().Name, PluginId);

    /// <summary>Short-key lookups in <see cref="Namespace"/>.</summary>
    internal static readonly ILocalizationScope Text = LocalizationService.Current.ForNamespace(Namespace);

    // Plugin id from AssemblyInfo.cs; used only when the assembly falls outside the SkyCD.Plugin.* convention.
    private const string PluginId = "skycd.metadata-musicbrainz";

    public const string Heading = "window.general.heading";
    public const string ApplicableMedia = "window.general.applicableMedia";
    public const string RequiredMetadata = "window.general.requiredMetadata";
    public const string NetworkUse = "window.general.networkUse";
    public const string Dependency = "window.general.dependency";
}
