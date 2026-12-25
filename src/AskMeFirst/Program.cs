using AskMeFirst.Commands;
using AskMeFirst.Core.Commands;

namespace AskMeFirst;

internal static class Program
{
    private static async Task<int> Main()
    {
#if WINDOWS
        Platforms.Windows.WindowsConsole.CloseIfUnshared();
#endif
        string[] cli = Environment.GetCommandLineArgs();
        string[] userArgs = cli.Length > 1 ? cli[1..] : [ConfigCommand.CommandName];
#if OSX
        if (Platforms.MacOs.MacOsLinks.Listen(canWait: cli.Length == 1) is { } link)
        {
            userArgs = [link];
        }
#endif

        try
        {
            CommandRegistry registry = BuildRegistry();
            CommandContext ctx = Composition.Bootstrap(IsVerboseRequested(userArgs), registry);

            ICommand command = registry.Resolve(userArgs[0]);
            return await command.Execute(userArgs, ctx);
        }
        catch (CliArgsException ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            Console.Error.WriteLine($"Run '{ProgramInfo.ExecutableName} --help' for usage.");
            return 1;
        }
        catch (CommandNotFoundException)
        {
            Console.Error.WriteLine($"error: unknown command '{userArgs[0]}'.");
            Console.Error.WriteLine($"Run '{ProgramInfo.ExecutableName} --help' for usage.");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"fatal: {ex.Message}");
            return 99;
        }
#if OSX
        finally
        {
            Platforms.MacOs.MacOsLinks.OpenWaiting();
        }
#endif
    }

    private static CommandRegistry BuildRegistry()
    {
        return new CommandRegistry()
            .RegisterDefault(new RouteCommand())
            .Register(new ConfigCommand())
            .Register(new VersionCommand())
            .Register(new HelpCommand())
            .Register(new BenchCommand())
            .Register(new ListCommand())
            .Register(new PickCommand())
            .Register(new InitCommand())
            .Register(new RefreshCommand())
            .Register(new InstallCommand())
            .Register(new UninstallCommand());
    }

    private static bool IsVerboseRequested(string[] args)
    {
        return args.ContainsAny("--verbose", "-v");
    }
}
