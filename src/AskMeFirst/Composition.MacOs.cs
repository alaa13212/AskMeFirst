using System.Runtime.Versioning;
using AskMeFirst.Core.Abstractions;
#if OSX
using AskMeFirst.Core.Inventory;
using AskMeFirst.Platforms.MacOs;
#endif
using AskMeFirst.Core.Config;
using Microsoft.Extensions.DependencyInjection;

namespace AskMeFirst;

internal static partial class Composition
{
#if OSX
    [SupportedOSPlatform("osx")]
    private static void AddMacOs(IServiceCollection services)
    {
        services.AddSingleton<MacOsBrowserInventory>();
        services.AddSingleton(sp => new CachingBrowserInventory(
            sp.GetRequiredService<MacOsBrowserInventory>(),
            sp.GetRequiredService<IDiscoveryCache>()));
        services.AddSingleton<IUrlLauncher, MacOsUrlLauncher>();
        services.AddSingleton<IBrowserProfileDetector, MacOsBrowserProfileDetector>();
        services.AddSingleton<IConfigPathResolver, MacOsConfigPathResolver>();
        services.AddSingleton<IIconProvider, MacIconProvider>();
        services.AddSingleton<ICursorLocator, MacOsCursorLocator>();
        services.AddSingleton<ISourceApps, MacOsSourceApps>();
        services.AddSingleton<INotifier, MacNotifier>();
        services.AddSingleton<IDefaultBrowserRegistrar, MacOsDefaultBrowserRegistrar>();
        services.AddSingleton<IOsSettingsOpener, MacOsSettingsOpener>();
    }
#endif
}
