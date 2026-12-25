using AskMeFirst.Core;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class RuleRouterPickerTests
{
    [Fact]
    public void ShowPicker_IsValidRoutingOutcome()
    {
        PickerRequest req = new(
            OriginalUrl: new Uri("https://example.com"),
            UnshortenTask: null,
            AvailableBrowsers: []);
        RoutingOutcome outcome = new ShowPicker(req);

        ShowPicker sp = Assert.IsType<ShowPicker>(outcome);
        Assert.Same(req, sp.Request);
    }

    [Fact]
    public void Success_IsStillValidRoutingOutcome()
    {
        Browser browser = TestBrowser.Make("test", "Test", "/test");
        RoutingOutcome outcome = new Success(browser, new Uri("https://example.com"), new Uri("https://example.com"));
        Assert.IsType<Success>(outcome);
    }

    [Fact]
    public void Failure_IsStillValidRoutingOutcome()
    {
        RoutingOutcome outcome = new Failure(RoutingExitCode.BrowserNotFound, "missing");
        Failure f = Assert.IsType<Failure>(outcome);
        Assert.Equal(RoutingExitCode.BrowserNotFound, f.Code);
    }

    [Fact]
    public void UsePickerAsCatchAll_False_ReturnsNoRouteFound()
    {
        FakeInventory inv = new();
        FakeLauncher launcher = new();
        FakeProfileDetector profiles = new();
        FakeLogger logger = new();
        RecordingPickerLauncher picker = new();
        RuleRouter router = BuildRouter(inv, launcher, profiles, picker, logger, usePickerAsCatchAll: false);

        int code = router.Route(new Uri("https://example.com"), null, null).ExitCode;

        Assert.Equal((int)RoutingExitCode.NoRouteFound, code);
        Assert.Empty(picker.Requests);
    }

    [Fact]
    public void UsePickerAsCatchAll_True_InvokesPicker()
    {
        FakeInventory inv = new()
        {
            Browsers = { TestBrowser.Make("chrome-personal", "Chrome", "/chrome") },
        };
        FakeLauncher launcher = new();
        FakeProfileDetector profiles = new();
        FakeLogger logger = new();
        RecordingPickerLauncher picker = new();
        RuleRouter router = BuildRouter(inv, launcher, profiles, picker, logger, usePickerAsCatchAll: true);

        int code = router.Route(new Uri("https://example.com"), null, null).ExitCode;

        Assert.Equal((int)RoutingExitCode.Success, code);
        Assert.Single(picker.Requests);
        Assert.Equal("example.com", picker.Requests[0].OriginalUrl.Host);
        Assert.Single(picker.Requests[0].AvailableBrowsers);
    }

    [Fact]
    public void UsePickerAsCatchAll_True_PickerReturnsLaunched_LaunchesBrowser()
    {
        Browser browser = TestBrowser.Make("chrome-personal", "Chrome", "/chrome");
        FakeInventory inv = new() { Browsers = { browser } };
        FakeLauncher launcher = new();
        FakeProfileDetector profiles = new();
        FakeLogger logger = new();
        BrowserLaunchingPickerLauncher picker = new(browser);
        RuleRouter router = BuildRouter(inv, launcher, profiles, picker, logger, usePickerAsCatchAll: true);

        int code = router.Route(new Uri("https://example.com"), null, null).ExitCode;

        Assert.Equal((int)RoutingExitCode.Success, code);
        Assert.Single(launcher.Launches);
        Assert.Equal("chrome-personal", launcher.Launches[0].Browser.Id);
    }

    [Fact]
    public void UsePickerAsCatchAll_True_PickerCancelled_ReturnsSuccess()
    {
        FakeInventory inv = new()
        {
            Browsers = { TestBrowser.Make("chrome-personal", "Chrome", "/chrome") },
        };
        FakeLauncher launcher = new();
        FakeProfileDetector profiles = new();
        FakeLogger logger = new();
        RecordingPickerLauncher picker = new();
        RuleRouter router = BuildRouter(inv, launcher, profiles, picker, logger, usePickerAsCatchAll: true);

        int code = router.Route(new Uri("https://example.com"), null, null).ExitCode;

        Assert.Equal((int)RoutingExitCode.Success, code);
        Assert.Empty(launcher.Launches);
        Assert.Contains(logger.Infos, m => m.Contains("cancelled"));
    }

    [Fact]
    public void RuleBrowserMissing_AsksInsteadOfDroppingTheLink()
    {
        FakeInventory inv = new() { Browsers = { TestBrowser.Make("chrome", "Chrome", "/chrome") } };
        RecordingPickerLauncher picker = new();
        AppConfig config = TestConfig.WithRules(new Rule { Then = new RuleThen { Browser = "uninstalled" } });
        RuleRouter router = BuildRouter(
            inv, new FakeLauncher(), new FakeProfileDetector(), picker, new FakeLogger(), usePickerAsCatchAll: true, config);

        router.Route(new Uri("https://example.com"), null, null);

        Assert.Single(picker.Requests);
    }

    private static RuleRouter BuildRouter(
        FakeInventory inv,
        FakeLauncher launcher,
        FakeProfileDetector profiles,
        IPickerLauncher picker,
        FakeLogger logger,
        bool usePickerAsCatchAll,
        AppConfig? config = null)
    {
        AppConfig empty = config ?? new() { Rules = [] };
        PredicateEvaluator evaluator = TestEvaluator.Default();
        IReadOnlyList<ITargetResolver> resolvers = TestResolvers.For(empty, evaluator);
        ProfileResolver profileResolver = new(profiles, empty.Profiles, logger);
        TrackingStripper stripper = new(empty);
        IRoutingExecutor executor = new RoutingExecutor(inv, profileResolver, stripper, empty);
        return new RuleRouter(
            resolvers,
            executor,
            picker,
            usePickerAsCatchAll,
            new PickerRequestBuilder(inv, profiles, empty.Picker, stripper, new FakeUnshortenTaskBuilder()),
            launcher,
            logger,
            new NullNotifier(),
            new FixedTimeProvider(new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero)),
            new NullSourceApps());
    }

    private sealed class BrowserLaunchingPickerLauncher(Browser browser) : IPickerLauncher
    {
        public PickerResult Show(PickerRequest request) => new Launched(browser, request.OriginalUrl);
    }
}
