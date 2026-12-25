using AskMeFirst.ConfigUi.ViewModels;
using AskMeFirst.ConfigUi.Views;
using AskMeFirst.Picker;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace AskMeFirst.ConfigUi.Services;

public static class ConfigWindowLauncher
{
    /// <summary>Shows the config window and returns when it is closed.</summary>
    public static void Show(ConfigUiServices services)
    {
        if (!OperatingSystem.IsWindows())
        {
            Run(services);
            return;
        }

        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                Run(services);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException($"The window could not be shown: {failure.Message}", failure);
        }
    }

    private static void Run(ConfigUiServices services) =>
        AppBuilder.Configure<AvaloniaApp>()
            .UsePlatformDetect()
            .LogToTrace()
            .AfterSetup(_ =>
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    desktop.MainWindow = new ConfigWindow { DataContext = new ConfigWindowViewModel(services) };
                }
            })
            .StartWithClassicDesktopLifetime([], ShutdownMode.OnMainWindowClose);
}
