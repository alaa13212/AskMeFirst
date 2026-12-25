using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Launch;

public sealed class ChromiumLaunchStrategy(string privateFlag) : IBrowserLaunchStrategy
{
    public static readonly ChromiumLaunchStrategy Instance = new("--incognito");

    public static readonly ChromiumLaunchStrategy Edge = new("--inprivate");

    public static readonly ChromiumLaunchStrategy Opera = new("--private");

    public bool SupportsPrivate => true;

    public string[] BuildArguments(Uri url, BrowserProfile? profile, bool isPrivate = false)
    {
        List<string> args = [];
        if (profile is not null)
        {
            args.Add($"--profile-directory={profile.DirectoryName}");
        }
        if (isPrivate)
        {
            args.Add(privateFlag);
        }
        args.Add(url.ToString());
        return [.. args];
    }
}