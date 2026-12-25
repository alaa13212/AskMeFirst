using AskMeFirst.Core.Abstractions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>Whether links reach AskMeFirst, and the way to change that.</summary>
public sealed partial class DefaultBrowserViewModel(ConfigWindowViewModel window) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive), nameof(IsInactive), nameof(StatusText), nameof(SetupText))]
    public partial DefaultBrowserStatus Status { get; set; } = new(IsDefault: null);

    public bool IsActive => Status.IsDefault == true;

    public bool IsInactive => Status.IsDefault == false;

    public string StatusText => Status switch
    {
        { IsDefault: true } => "AskMeFirst is handling your links",
        { IsDefault: false } => $"{Status.CurrentApp ?? "Another app"} is handling your links",
        _ => "Not known on this system",
    };

    public string SetupText => OperatingSystem.IsWindows()
        ? $"Windows is sending them to {Status.CurrentApp ?? "another app"}. Choose AskMeFirst in Default apps."
        : $"They open in {Status.CurrentApp ?? "another app"}.";

    public string SetupLabel { get; } = OperatingSystem.IsWindows() ? "Open Default apps" : "Use AskMeFirst";

    public void Refresh() => Status = window.Services.Registrar.GetStatus();

    [RelayCommand]
    private async Task Use() => Finish(await window.Services.Registrar.RegisterAsync());

    [RelayCommand]
    private async Task Stop() => Finish(await window.Services.Registrar.UnregisterAsync());

    private void Finish(RegistrationResult result)
    {
        bool opened = result.Success && window.Services.OsSettings.TryOpen();
        if (!opened)
        {
            window.Notice = new NoticeViewModel(result.Message);
        }
        Refresh();
    }
}
