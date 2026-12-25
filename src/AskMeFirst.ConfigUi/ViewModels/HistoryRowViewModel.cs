using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class HistoryRowViewModel(
    HistoryPageViewModel page,
    Uri url,
    string origin,
    Destination destination,
    bool hasRule)
{
    public Uri Url => url;

    public string Link { get; } = LinkSegment.Display(url);

    /// <summary>When the link was opened, and from which app.</summary>
    public string Origin => origin;

    public Destination Destination => destination;

    public bool HasRule => hasRule;

    public bool CanMakeRule => !hasRule;

    [RelayCommand]
    private void MakeRule() => page.MakeRule(this);
}
