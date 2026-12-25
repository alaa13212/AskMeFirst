using AskMeFirst.ConfigUi.Services;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Commands;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Inventory;

namespace AskMeFirst.Commands;

public sealed class ConfigCommand : ICommand
{
    public const string CommandName = "config";

    public string Name => CommandName;
    public string Usage => CommandName;
    public string Description => "Open the window for rules, browsers and settings. Also opens without arguments.";

    public Task<int> Execute(string[] args, CommandContext ctx)
    {
        ConfigWindowLauncher.Show(new ConfigUiServices(
            new ConfigStore(ctx.Resolve<IConfigPathResolver>().DefaultConfigPath),
            ctx.Resolve<CachingBrowserInventory>(),
            ctx.Resolve<IBrowserProfileDetector>(),
            ctx.Resolve<IIconProvider>(),
            ctx.Resolve<IRecentPicksLog>(),
            ctx.Resolve<IDefaultBrowserRegistrar>(),
            ctx.Resolve<IOsSettingsOpener>(),
            new SystemOpener(),
            ctx.Resolve<ILogger>(),
            ctx.Resolve<ISourceApps>(),
            ctx.Resolve<TimeProvider>()));
        return Task.FromResult(0);
    }
}
