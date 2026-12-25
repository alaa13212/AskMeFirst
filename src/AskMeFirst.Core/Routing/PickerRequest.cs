using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Routing;

public sealed record PickerRequest(
    Uri OriginalUrl,
    Task<string?>? UnshortenTask,
    IReadOnlyList<PickerBrowserOption> AvailableBrowsers,
    SourceApp? FromApp = null);

public sealed record PickerBrowserOption(Browser Browser, BrowserProfile? Profile, string? Name = null);