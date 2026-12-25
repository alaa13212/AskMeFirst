using Avalonia;
using Avalonia.Markup.Xaml;

namespace AskMeFirst.Picker;

public sealed partial class AvaloniaApp : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
}
