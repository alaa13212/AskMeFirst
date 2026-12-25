using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Tests;

public sealed class FakeSourceApps(string opener) : ISourceApps
{
    public bool IsSupported => true;

    public SourceApp? FindOpener() => new(opener, opener);

    public IReadOnlyList<SourceApp> Running() => [];
}
