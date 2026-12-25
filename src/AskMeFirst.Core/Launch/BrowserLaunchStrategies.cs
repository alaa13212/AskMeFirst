using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Core.Launch;

public static class BrowserLaunchStrategies
{
    private static readonly HashSet<string> ChromiumIds =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "chromium", "brave", "vivaldi", "arc",
        };

    public static IBrowserLaunchStrategy For(string browserId)
    {
        if (string.Equals(browserId, "firefox", StringComparison.OrdinalIgnoreCase))
        {
            return FirefoxLaunchStrategy.Instance;
        }
        if (string.Equals(browserId, "edge", StringComparison.OrdinalIgnoreCase))
        {
            return ChromiumLaunchStrategy.Edge;
        }
        if (string.Equals(browserId, "opera", StringComparison.OrdinalIgnoreCase)
            || string.Equals(browserId, "opera-gx", StringComparison.OrdinalIgnoreCase))
        {
            return ChromiumLaunchStrategy.Opera;
        }
        if (ChromiumIds.Contains(browserId))
        {
            return ChromiumLaunchStrategy.Instance;
        }
        return DefaultLaunchStrategy.Instance;
    }
}