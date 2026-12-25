using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class JsonConfigWriterTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _configPath;
    private readonly FakeLogger _logger = new();

    public JsonConfigWriterTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"askmefirst-cfg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "config.json");
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    [Fact]
    public void AppendRule_ToMissingFile_CreatesFileWithRule()
    {
        JsonConfigWriter writer = new(_configPath, _logger);

        writer.AppendRule(SampleRule("Slack → firefox-work", priority: 50));

        Assert.True(File.Exists(_configPath));
        AppConfig loaded = ConfigLoader.LoadFromFile(_configPath);
        Assert.Single(loaded.Rules);
        Assert.Equal("Slack → firefox-work", loaded.Rules[0].Name);
        Assert.Equal("remember", loaded.Rules[0].Origin);
    }

    [Fact]
    public void AppendRule_ToExistingFile_AddsToRulesList_KeepsOtherFields()
    {
        AppConfig seed = new()
        {
            Settings = new Settings { StripTracking = false },
            Rules = [UserRule("Existing user rule")],
        };
        ConfigLoaderLoadAndWrite(seed);

        JsonConfigWriter writer = new(_configPath, _logger);
        writer.AppendRule(SampleRule("Picked Slack", priority: 50));

        AppConfig loaded = ConfigLoader.LoadFromFile(_configPath);
        Assert.Equal(2, loaded.Rules.Count);
        Assert.Equal("Picked Slack", loaded.Rules[0].Name);
        Assert.Equal("remember", loaded.Rules[0].Origin);
        Assert.Equal("Existing user rule", loaded.Rules[1].Name);
        Assert.Equal("user", loaded.Rules[1].Origin);
        Assert.False(loaded.Settings.StripTracking);
    }

    [Fact]
    public void AppendRule_AtomicReplace_LeavesNoTempFileOnSuccess()
    {
        JsonConfigWriter writer = new(_configPath, _logger);

        writer.AppendRule(SampleRule("first"));
        writer.AppendRule(SampleRule("second"));

        Assert.True(File.Exists(_configPath));
        Assert.False(File.Exists(_configPath + ".tmp"));
    }

    [Fact]
    public void AppendRule_JsoncInput_CommentsStrippedOnRewrite()
    {
        File.WriteAllText(_configPath, """
            {
              // top-level comment
              "settings": { "StripTracking": true },
              "rules": []
            }
            """);

        JsonConfigWriter writer = new(_configPath, _logger);
        writer.AppendRule(SampleRule("first"));

        string content = File.ReadAllText(_configPath);
        Assert.DoesNotContain("//", content);
        Assert.DoesNotContain(".tmp", _configPath);
    }

    [Fact]
    public void AppendRule_WithProfile_DeclaresItOnce_AndConfigStaysValid()
    {
        JsonConfigWriter writer = new(_configPath, _logger);
        ProfileSpec work = new() { Id = "chrome-work", BrowserId = "chrome", Directory = "Profile 6", Name = "Work" };
        ProfileSpec otherWork = work with { Directory = "Profile 8" };

        writer.AppendRule(RememberRule("a.com"), work);
        writer.AppendRule(RememberRule("b.com"), work);
        writer.AppendRule(RememberRule("c.com"), otherWork);

        AppConfig loaded = ConfigLoader.LoadFromFile(_configPath);
        Assert.Equal(["chrome-work", "chrome-work-2"], loaded.Profiles.Select(p => p.Id));
        Assert.Equal(["chrome-work", "chrome-work", "chrome-work-2"], loaded.Rules.Select(r => r.Then.ProfileId));
        Assert.True(ConfigValidator.Validate(loaded, _logger));
    }

    [Fact]
    public void AppendRule_RememberedAgain_ReplacesEarlierChoice()
    {
        JsonConfigWriter writer = new(_configPath, _logger);

        writer.AppendRule(RememberRule("a.com", "firefox"));
        writer.AppendRule(RememberRule("a.com", "chrome"));

        AppConfig loaded = ConfigLoader.LoadFromFile(_configPath);
        Assert.Equal("chrome", Assert.Single(loaded.Rules).Then.Browser);
    }

    private static Rule RememberRule(string site, string browser = "chrome") => new()
    {
        Name = site,
        Priority = 50,
        When = new RuleWhen { UrlMatchesAny = [site] },
        Then = new RuleThen { Browser = browser },
        Origin = "remember",
    };

    private void ConfigLoaderLoadAndWrite(AppConfig seed)
    {
        using FileStream fs = File.Create(_configPath);
        System.Text.Json.JsonSerializer.Serialize(fs, seed, ConfigJsonContext.Default.AppConfig);
    }

    private static Rule UserRule(string name)
    {
        return SampleRule(name, priority: 100, origin: "user");
    }

    private static Rule SampleRule(string name, int priority = 50, string origin = "remember")
    {
        Browser browser = TestBrowser.Make("firefox-work", "Firefox Work", "/ff");
        return new Rule
        {
            Name = name,
            Priority = priority,
            When = new RuleWhen { UrlMatchesAny = ["example.com"] },
            Then = new RuleThen { Browser = browser.Id },
            Origin = origin,
        };
    }
}