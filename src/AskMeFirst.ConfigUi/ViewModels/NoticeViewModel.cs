using System.Windows.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>A short message about the last action, with an optional way back.</summary>
public sealed record NoticeViewModel(string Text, ICommand? Undo = null)
{
    public bool CanUndo => Undo is not null;
}
