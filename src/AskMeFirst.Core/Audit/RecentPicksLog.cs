namespace AskMeFirst.Core.Audit;

public sealed record RecentPickEntry(
    DateTimeOffset Timestamp,
    Uri Url,
    string BrowserId,
    string? ProfileId,
    bool RuleWritten,
    string? FromApp = null);

public interface IRecentPicksLog
{
    void Append(RecentPickEntry entry);

    /// <summary>Returns the recorded picks, newest first.</summary>
    IReadOnlyList<RecentPickEntry> Read() => [];

    void Clear()
    {
    }
}

public sealed class NoOpRecentPicksLog : IRecentPicksLog
{
    public void Append(RecentPickEntry entry)
    {
    }
}