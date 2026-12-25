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
    public void Build_FollowsPickerOrderNamesAndVisibility()
    {
        FakeProfileDetector detector = new();
        detector.Profiles["chrome"] = [new("Work", "Profile 1", false), new("Home", "Profile 2", true)];
        AppConfig config = new()
        {
            Picker =
            [
                new PickerItem { Browser = "chrome", Profile = "Profile 2", Name = "Personal" },
                new PickerItem { Browser = "chrome", Profile = "Profile 1", Hidden = true },
            ],
        };

        PickerRequest request = Builder(config, detector).Build(Tracked);

        Assert.Equal("Personal", Assert.Single(request.AvailableBrowsers).Name);
    }

    private static PickerRequestBuilder Builder(AppConfig config, FakeProfileDetector detector)
    {
        FakeInventory inventory = new() { Browsers = { TestBrowser.Make("chrome", "Chrome", "/chrome") } };
        return new PickerRequestBuilder(
            inventory, detector, config.Picker, new TrackingStripper(config), new FakeUnshortenTaskBuilder());
    }
}
