using Microsoft.Extensions.DependencyInjection;
using Shoko.Abstractions.Plugin;
using Shoko.Plugin.InterimRelease.Configuration;
using Shoko.Plugin.InterimRelease.Services;

namespace Shoko.Plugin.InterimRelease;

/// <summary>
/// Plugin that creates temporary local AniDB release links for unrecognized
/// files using already-linked sibling files in the same folder, allowing Shoko
/// to replace them automatically once AniDB returns a hash match.
/// </summary>
public partial class Plugin : IPlugin<InterimReleaseConfiguration>, IPluginServiceRegistration
{
    /// <inheritdoc/>
    public static void RegisterServices(IServiceCollection serviceCollection, IApplicationPaths applicationPaths)
    {
        serviceCollection.AddSingleton<EpisodeParser>();
        serviceCollection.AddSingleton<SiblingSeriesResolver>();
    }
}
