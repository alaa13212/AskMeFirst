using AskMeFirst.ConfigUi.Services;
using AskMeFirst.ConfigUi.ViewModels;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Launch;
using AskMeFirst.Core.Models;
using SkiaSharp;

namespace AskMeFirst.ConfigUi.Tests;

/// <summary>An in-memory computer with two browsers, and a config file in a temporary folder.</summary>
internal sealed class FakeSystem :
    IBrowserInventory, IBrowserProfileDetector, IIconProvider, IRecentPicksLog, IDefaultBrowserRegistrar,
    IOsSettingsOpener, ISystemOpener, ISourceApps, ILogger, IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 3, 11, 15, 0, 0, TimeSpan.Zero);

    private readonly string _folder = Directory.CreateTempSubdirectory("askmefirst-ui-").FullName;

    public FakeSystem(AppConfig? config = null)
    {
        if (config is not null)
        {
            ConfigLoader.WriteAtomic(config, ConfigPath);
        }
    }

    public string ConfigPath => Path.Combine(_folder, "config.json");

    public List<Browser> Installed { get; } =
    [
        new() { Id = "firefox", DisplayName = "Firefox", ExecutablePath = "/firefox", LaunchStrategy = FirefoxLaunchStrategy.Instance },
        new() { Id = "chrome", DisplayName = "Chrome", ExecutablePath = "/chrome", LaunchStrategy = ChromiumLaunchStrategy.Instance },
    ];

    public List<RecentPickEntry> Picks { get; } = [];

    public DefaultBrowserStatus Status { get; set; } = new(IsDefault: true);

    public List<SourceApp> Apps { get; } = [new("slack", "Slack"), new("Code", "Visual Studio Code")];

    public List<string> Opened { get; } = [];

    public AppConfig Saved => ConfigLoader.LoadFromFile(ConfigPath);

    public ConfigWindowViewModel Open() => new(new ConfigUiServices(
        new ConfigStore(ConfigPath), this, this, this, this, this, this, this, this, this, new FixedTime()));

    public void AddPicks(string url, string browser, string? profile, int count = 1, string? fromApp = null)
    {
        for (int i = 0; i < count; i++)
        {
            Picks.Insert(0, new RecentPickEntry(Now.AddHours(-Picks.Count), new Uri(url), browser, profile, RuleWritten: false, fromApp));
        }
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    IReadOnlyList<Browser> IBrowserInventory.Discover() => Installed;

    Browser? IBrowserInventory.FindById(string id) => Installed.Find(b => b.Id == id);

    IReadOnlyList<BrowserProfile> IBrowserProfileDetector.Detect(Browser browser) => browser.Id switch
    {
        "firefox" =>
        [
            new BrowserProfile("Personal", "ff-personal", IsDefault: true),
            new BrowserProfile("Work", "ff-work", IsDefault: false),
        ],
        "chrome" =>
        [
            new BrowserProfile("Client", "Profile 1", IsDefault: true),
            new BrowserProfile("Testing", "Profile 2", IsDefault: false),
        ],
        _ => [],
    };

    byte[]? IIconProvider.GetBrowserIconPng(string browserId, string executablePath, string? iconName)
    {
        using SKBitmap bitmap = new(32, 32);
        using SKCanvas canvas = new(bitmap);
        using SKPaint paint = new() { Color = browserId == "firefox" ? SKColors.OrangeRed : SKColors.SeaGreen, IsAntialias = true };
        canvas.DrawCircle(16, 16, 15, paint);
        canvas.Flush();
        using SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    byte[]? IIconProvider.GetProfileIconPng(string browserId, BrowserProfile profile) => null;

    void IRecentPicksLog.Append(RecentPickEntry entry) => Picks.Insert(0, entry);

    IReadOnlyList<RecentPickEntry> IRecentPicksLog.Read() => [.. Picks];

    void IRecentPicksLog.Clear() => Picks.Clear();

    DefaultBrowserStatus IDefaultBrowserRegistrar.GetStatus() => Status;

    Task<RegistrationResult> IDefaultBrowserRegistrar.RegisterAsync(CancellationToken ct) => Register(isDefault: true);

    Task<RegistrationResult> IDefaultBrowserRegistrar.UnregisterAsync(CancellationToken ct) => Register(isDefault: false);

    bool IOsSettingsOpener.TryOpen()
    {
        Opened.Add("settings");
        return true;
    }

    bool ISystemOpener.OpenLink(Uri url)
    {
        Opened.Add(url.AbsoluteUri);
        return true;
    }

    bool ISystemOpener.OpenFile(string path)
    {
        Opened.Add(path);
        return true;
    }

    bool ISourceApps.IsSupported => true;

    SourceApp? ISourceApps.FindOpener() => null;

    IReadOnlyList<SourceApp> ISourceApps.Running() => Apps;

    void ILogger.LogInfo(string message)
    {
    }

    void ILogger.LogWarn(string message)
    {
    }

    void ILogger.LogError(string message)
    {
    }

    private Task<RegistrationResult> Register(bool isDefault)
    {
        Status = new DefaultBrowserStatus(isDefault, isDefault ? null : "Firefox");
        return Task.FromResult(new RegistrationResult(Success: true, "Done."));
    }

    private sealed class FixedTime : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
