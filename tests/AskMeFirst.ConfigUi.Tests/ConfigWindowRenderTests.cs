using AskMeFirst.ConfigUi.Controls;
using AskMeFirst.ConfigUi.ViewModels;
using AskMeFirst.ConfigUi.Views;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace AskMeFirst.ConfigUi.Tests;

public sealed class ConfigWindowRenderTests : IDisposable
{
    private static readonly string OutputFolder = Path.Combine(Path.GetTempPath(), "askmefirst-config-ui");

    private readonly FakeSystem _system = SampleData.System();

    public void Dispose() => _system.Dispose();

    [AvaloniaTheory]
    [InlineData("rules", false)]
    [InlineData("rules", true)]
    [InlineData("test", false)]
    [InlineData("editor", false)]
    [InlineData("editor", true)]
    [InlineData("app-editor", false)]
    [InlineData("app-rule", false)]
    [InlineData("browsers", false)]
    [InlineData("history", false)]
    [InlineData("settings", false)]
    [InlineData("settings", true)]
    [InlineData("problem", false)]
    [InlineData("first-run", false)]
    public void Screen_Renders(string screen, bool dark)
    {
        if (screen == "first-run")
        {
            File.Delete(_system.ConfigPath);
            _system.Picks.Clear();
            _system.Status = new DefaultBrowserStatus(IsDefault: false, "Firefox");
        }
        if (screen == "problem")
        {
            File.WriteAllText(_system.ConfigPath, "{ broken");
        }
        ConfigWindow window = Show(out ConfigWindowViewModel viewModel);
        window.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        switch (screen)
        {
            case "test":
                viewModel.Rules.LinkText = "https://github.com/client/app/pull/12?utm_source=mail";
                break;
            case "editor":
                viewModel.Rules.Rows[0].EditCommand.Execute(null);
                break;
            case "app-editor":
                viewModel.Rules.AddRuleCommand.Execute(null);
                viewModel.Editor!.IsAnySite = true;
                viewModel.Editor.App = viewModel.Editor.Apps[^1];
                break;
            case "app-rule":
                _system.AddPicks("https://github.com/client/app/pull/12", "chrome", "Profile 1", 1, "slack");
                viewModel.Reload();
                viewModel.Apply(c => ConfigEdits.AddRule(c, new Rule
                {
                    When = new RuleWhen { FromApp = "slack" },
                    Then = new RuleThen { Browser = "chrome", ProfileId = "client" },
                }));
                viewModel.Rules.LinkText = "https://github.com/dotnet/runtime";
                break;
            case "browsers":
                viewModel.PageIndex = 1;
                break;
            case "history":
                viewModel.PageIndex = 2;
                break;
            case "settings":
                viewModel.PageIndex = 3;
                viewModel.Settings.ShortenerExtras.StartAddingCommand.Execute(null);
                break;
        }
        Dispatcher.UIThread.RunJobs();

        using WriteableBitmap? frame = window.CaptureRenderedFrame();

        Assert.NotNull(frame);
        Directory.CreateDirectory(OutputFolder);
        frame.Save(Path.Combine(OutputFolder, $"{screen}-{(dark ? "dark" : "light")}.png"), new PngBitmapEncoderOptions());
        window.Close();
    }

    [AvaloniaFact]
    public void DraggingAGrip_ReordersRules()
    {
        ConfigWindow window = Show(out ConfigWindowViewModel viewModel);
        List<ReorderGrip> grips = [.. window.GetVisualDescendants().OfType<ReorderGrip>().Where(g => g.IsEffectivelyVisible)];
        Point start = Center(grips[0], window);
        Point end = Center(grips[2], window);

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end + new Point(0, -2));
        window.MouseMove(end);
        window.MouseUp(end, MouseButton.Left);

        Assert.Equal(["github.com", "youtube.com", "github.com/client"], viewModel.Rules.Rows.Select(r => r.Pattern));
        Assert.Equal(["github.com", "youtube.com", "github.com/client"], _system.Saved.Rules.Select(r => r.Name));
        Assert.All(viewModel.Rules.Rows, r => Assert.False(r.IsDragging));
        window.Close();
    }

    [AvaloniaFact]
    public void ChoosingInARow_SavesOnlyThatRule()
    {
        ConfigWindow window = Show(out ConfigWindowViewModel viewModel);
        string before = File.ReadAllText(_system.ConfigPath);
        List<StillComboBox> boxes = [.. window.GetVisualDescendants().OfType<StillComboBox>().Where(b => b.IsEffectivelyVisible)];
        Assert.Equal("Client", ((Destination)boxes[0].SelectedItem!).Title);
        Assert.Equal(before, File.ReadAllText(_system.ConfigPath));

        boxes[0].SelectedItem = viewModel.Catalog.Find("firefox", "ff-work");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Work", ((Destination)boxes[0].SelectedItem!).Title);
        Assert.Equal(["work", "work", "personal"], _system.Saved.Rules.Select(r => r.Then.ProfileId));
        window.Close();
    }

    [AvaloniaFact]
    public void Editor_TakesFocus_AndEscapeClosesIt()
    {
        ConfigWindow window = Show(out ConfigWindowViewModel viewModel);
        viewModel.Rules.AddRuleCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        window.KeyTextInput("example.com");
        Assert.Equal("example.com", viewModel.Editor!.Text);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Null(viewModel.Editor);
        window.Close();
    }

    [AvaloniaFact]
    public void Rename_TakesFocus_AndEnterSaves()
    {
        ConfigWindow window = Show(out ConfigWindowViewModel viewModel);
        viewModel.PageIndex = 1;
        Dispatcher.UIThread.RunJobs();
        viewModel.Browsers.Rows[1].RenameCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        window.KeyTextInput("Home");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

        Assert.Equal("Home", viewModel.Browsers.Rows[1].Destination.Title);
        window.Close();
    }

    private ConfigWindow Show(out ConfigWindowViewModel viewModel)
    {
        viewModel = _system.Open();
        ConfigWindow window = new() { DataContext = viewModel };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Point Center(Control control, Visual relativeTo) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), relativeTo)!.Value;
}
