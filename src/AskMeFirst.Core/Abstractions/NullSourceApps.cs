using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Abstractions;

public sealed class NullSourceApps : ISourceApps
{
    public bool IsSupported => false;

    public SourceApp? FindOpener() => null;

    public IReadOnlyList<SourceApp> Running() => [];
}
