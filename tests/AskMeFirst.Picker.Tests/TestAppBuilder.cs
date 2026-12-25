using Avalonia;
using Avalonia.Headless;
using Avalonia.Styling;

[assembly: AvaloniaTestApplication(typeof(AskMeFirst.Picker.Tests.TestAppBuilder))]

namespace AskMeFirst.Picker.Tests;

public sealed class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<AvaloniaApp>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions
            {
                UseHeadlessDrawing = false,
            })
            .AfterSetup(_ =>
            {
                Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
            });
}