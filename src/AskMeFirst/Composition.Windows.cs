using System.Runtime.Versioning;
using AskMeFirst.Core.Abstractions;
#if WINDOWS
using AskMeFirst.Core.Inventory;
using AskMeFirst.Platforms.Windows;
#endif
using AskMeFirst.Core.Config;
using Microsoft.Extensions.DependencyInjection;

namespace AskMeFirst;

internal static partial class Composition
{
#if WINDOWS
    [SupportedOSPlatform("windows")]
    private static void AddWindows(IServiceCollection services)
    {
        services.AddSingleton<WindowsBrowserInventory>();
        services.AddSingleton(sp => new CachingBrowserInventory(
            sp.GetRequiredService<WindowsBrowserInventory>(),
            sp.GetRequiredService<IDiscoveryCache>()));
        services.AddSingleton<IUrlLauncher, WindowsUrlLauncher>();
        services.AddSingleton<IBrowserProfileDetector, WindowsBrowserProfileDetector>();
        services.AddSingleton<IConfigPathResolver, WindowsConfigPathResolver>();
        services.AddSingleton<IIconProvider, WindowsIconProvider>();
        services.AddSingleton<ICursorLocator, WindowsCursorLocator>();
        services.AddSingleton<ISourceApps, WindowsSourceApps>();
        services.AddSingleton<INotifier, WindowsNotifier>();
        services.AddSingleton<IDefaultBrowserRegistrar>(_ => new WindowsDefaultBrowserRegistrar());
        services.AddSingleton<IOsSettingsOpener, WindowsOsSettingsOpener>();
    }
#endif
}
