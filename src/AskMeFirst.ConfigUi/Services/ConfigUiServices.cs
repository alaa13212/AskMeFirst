using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;

namespace AskMeFirst.ConfigUi.Services;

/// <summary>Everything the config window reads from and acts on.</summary>
public sealed record ConfigUiServices(
    ConfigStore Store,
    IBrowserInventory DetectedBrowsers,
    IBrowserProfileDetector Profiles,
    IIconProvider Icons,
    IRecentPicksLog Picks,
    IDefaultBrowserRegistrar Registrar,
    IOsSettingsOpener OsSettings,
    ISystemOpener Opener,
    ILogger Logger,
    ISourceApps SourceApps,
    TimeProvider Time);
