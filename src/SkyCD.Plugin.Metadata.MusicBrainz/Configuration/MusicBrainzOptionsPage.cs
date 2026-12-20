using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.MusicBrainz.Views;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Metadata.MusicBrainz.Configuration;

internal sealed class MusicBrainzOptionsPage(IUserInterfaceService? userInterface) : IPluginConfigurationPage
{
    public string Title => "MusicBrainz";
    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        userInterface?.AvailableConfigurationPages.TryGetValue("plugin:skycd.metadata-musicbrainz/musicbrainz", out var page) == true
            ? page.OpenAsync(cancellationToken) : Task.CompletedTask;

    public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IPluginConfigurationPageInstance>(new Instance());
    }

    private sealed class Instance : IPluginConfigurationPageInstance
    {
        private MusicBrainzSettingsView? view;
        public object Content => view ??= new MusicBrainzSettingsView();
        public bool IsChanged => false;
        public Task<bool> ValidateAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
