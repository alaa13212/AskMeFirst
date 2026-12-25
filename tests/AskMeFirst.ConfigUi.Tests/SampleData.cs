using AskMeFirst.Core.Config;

namespace AskMeFirst.ConfigUi.Tests;

internal static class SampleData
{
    public static AppConfig Config { get; } = new()
    {
        Profiles =
        [
            Profile("work", "firefox", "ff-work"),
            Profile("personal", "firefox", "ff-personal"),
            Profile("client", "chrome", "Profile 1"),
        ],
        Picker = [new PickerItem { Browser = "chrome", Profile = "Profile 2", Hidden = true }],
        Rules =
        [
            Rule(new(RulePatternKind.PartOfSite, "github.com/client"), "chrome", "client"),
            Rule(new(RulePatternKind.Site, "github.com", IncludeSubdomains: true), "firefox", "work"),
            Rule(new(RulePatternKind.Site, "youtube.com"), "firefox", "personal") with { Origin = RuleOrigin.Remember },
        ],
        TrackingParamsExtra = ["si", "igshid"],
    };

    public static FakeSystem System()
    {
        FakeSystem system = new(Config);
        system.AddPicks("https://github.com/client/app/pull/12", "chrome", "Profile 1", 2);
        system.AddPicks("https://figma.com/file/77/icons", "firefox", "ff-work", 6);
        system.AddPicks("https://news.example.org/item?id=4242", "firefox", "ff-personal");
        return system;
    }

    private static ProfileSpec Profile(string id, string browser, string directory) =>
        new() { Id = id, BrowserId = browser, Directory = directory };

    private static Rule Rule(RulePattern pattern, string browser, string profile) => new()
    {
        Name = pattern.Text,
        When = pattern.ToWhen(),
        Then = new RuleThen { Browser = browser, ProfileId = profile },
    };
}
