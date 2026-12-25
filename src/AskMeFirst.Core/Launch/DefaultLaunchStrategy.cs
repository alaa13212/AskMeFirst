using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Launch;

public sealed class DefaultLaunchStrategy : IBrowserLaunchStrategy
{
    public static readonly DefaultLaunchStrategy Instance = new();

    public bool SupportsPrivate => false;

    public string[] BuildArguments(Uri url, BrowserProfile? profile, bool isPrivate = false)
    {
        return [url.ToString()];
    }
}