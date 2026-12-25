using AskMeFirst.Core.Audit;

namespace AskMeFirst.Picker.Tests;

public sealed class RecordingPicksLog : IRecentPicksLog
{
    public List<RecentPickEntry> Entries { get; } = [];

    public void Append(RecentPickEntry entry) => Entries.Add(entry);
}
