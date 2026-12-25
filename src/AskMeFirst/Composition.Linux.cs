using System.Runtime.Versioning;
using AskMeFirst.Core.Abstractions;
#if LINUX
using AskMeFirst.Core.Inventory;
using AskMeFirst.Platforms.Linux;
#endif
using AskMeFirst.Core.Config;
using Microsoft.Extensions.DependencyInjection;

namespace AskMeFirst;

internal static partial class Composition
{
#if LINUX
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("freebsd")]
    private static void AddLinux(IServiceCollection services)
    {
        services.AddSingleton<LinuxBrowserInventory>();
        services.AddSingleton(sp => new CachingBrowserInventory(
            sp.GetRequiredService<LinuxBrowserInventory>(),
            sp.GetRequiredService<IDiscoveryCache>()));
        services.AddSingleton<IUrlLauncher, LinuxUrlLauncher>();
        services.AddSingleton<IBrowserProfileDetector, LinuxBrowserProfileDetector>();
        services.AddSingleton<IConfigPathResolver, LinuxConfigPathResolver>();
        services.AddSingleton<IIconProvider, LinuxIconProvider>();
        services.AddSingleton<ICursorLocator, LinuxCursorLocator>();
        services.AddSingleton<ISourceApps, NullSourceApps>();
        services.AddSingleton<INotifier, LinuxNotifier>();
        services.AddSingleton<IDefaultBrowserRegistrar, LinuxDefaultBrowserRegistrar>();
        services.AddSingleton<IOsSettingsOpener, NullOsSettingsOpener>();
    }
#endif
}
