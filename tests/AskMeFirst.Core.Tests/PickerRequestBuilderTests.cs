using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class PickerRequestBuilderTests
{
    private static readonly Uri Tracked = new("https://example.com/a?utm_source=x&id=1");

    [Theory]
    [InlineData(true, "https://example.com/a?id=1")]
    [InlineData(false, "https://example.com/a?utm_source=x&id=1")]
    public void Build_CleansUrl_AccordingToSetting(bool strip, string expected)
    {
        AppConfig config = new() { Settings = new Settings { StripTracking = strip } };

        PickerRequest request = Builder(config, new FakeProfileDetector()).Build(Tracked);

        Assert.Equal(expected, request.OriginalUrl.ToString());
    }

    [Fact]
    public void Build_ShowsOnlyPinnedProfiles()
    {
        FakeProfileDetector detector = new();
        detector.Profiles["chrome"] = [new("Work", "Profile 1", false), new("Home", "Profile 2", true)];
        AppConfig config = new()
        {
            Profiles = [new ProfileSpec { Id = "w", BrowserId = "chrome", Directory = "Profile 1", Pinned = true }],
        };

        PickerRequest request = Builder(config, detector).Build(Tracked);

        Assert.Equal("Work", Assert.Single(request.AvailableBrowsers).Profile?.Name);
    }

    private static PickerRequestBuilder Builder(AppConfig config, FakeProfileDetector detector)
    {
        FakeInventory inventory = new() { Browsers = { TestBrowser.Make("chrome", "Chrome", "/chrome") } };
        return new PickerRequestBuilder(
            inventory, detector, config.Profiles, new TrackingStripper(config), new FakeUnshortenTaskBuilder());
    }
}
