using CommunityToolkit.Mvvm.ComponentModel;

namespace AskMeFirst.ConfigUi.ViewModels;

public abstract partial class ReorderableRow : ObservableObject
{
    [ObservableProperty]
    public partial bool IsDragging { get; set; }
}
