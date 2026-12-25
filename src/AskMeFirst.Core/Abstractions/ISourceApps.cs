using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Abstractions;

public interface ISourceApps
{
    /// <summary>Whether this system can tell which app a link was clicked in.</summary>
    bool IsSupported { get; }

    /// <summary>Returns the app that opened this process with a link, or null when it is unknown.</summary>
    SourceApp? FindOpener();

    /// <summary>Returns the apps that have a window open, by name.</summary>
    IReadOnlyList<SourceApp> Running();
}
