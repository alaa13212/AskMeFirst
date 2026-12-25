using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.ConfigUi.Services;

/// <summary>Keeps the first logged error.</summary>
internal sealed class ErrorCollector : ILogger
{
    public string? FirstError { get; private set; }

    public void LogInfo(string message)
    {
    }

    public void LogWarn(string message)
    {
    }

    public void LogError(string message) => FirstError ??= message;
}
