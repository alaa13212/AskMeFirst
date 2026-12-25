using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Abstractions;

public interface IBrowserLaunchStrategy
{
    /// <summary>Whether the browser can be told to open a private window.</summary>
    bool SupportsPrivate { get; }

    string[] BuildArguments(Uri url, BrowserProfile? profile, bool isPrivate = false);
}