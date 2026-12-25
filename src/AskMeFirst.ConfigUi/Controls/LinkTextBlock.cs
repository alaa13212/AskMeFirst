using AskMeFirst.ConfigUi.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace AskMeFirst.ConfigUi.Controls;

/// <summary>Shows a link with its removed pieces struck through.</summary>
public sealed class LinkTextBlock : TextBlock
{
    public static readonly StyledProperty<IReadOnlyList<LinkSegment>?> LinkProperty =
        AvaloniaProperty.Register<LinkTextBlock, IReadOnlyList<LinkSegment>?>(nameof(Link));

    public static readonly StyledProperty<IBrush?> RemovedBrushProperty =
        AvaloniaProperty.Register<LinkTextBlock, IBrush?>(nameof(RemovedBrush));

    public IReadOnlyList<LinkSegment>? Link
    {
        get => GetValue(LinkProperty);
        set => SetValue(LinkProperty, value);
    }

    public IBrush? RemovedBrush
    {
        get => GetValue(RemovedBrushProperty);
        set => SetValue(RemovedBrushProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == LinkProperty || change.Property == RemovedBrushProperty)
        {
            ShowLink();
        }
    }

    private void ShowLink()
    {
        InlineCollection inlines = [];
        foreach (LinkSegment segment in Link ?? [])
        {
            Run run = new(segment.Text);
            if (segment.IsRemoved)
            {
                run.TextDecorations = Avalonia.Media.TextDecorations.Strikethrough;
                run.Foreground = RemovedBrush;
            }
            inlines.Add(run);
        }
        Inlines = inlines;
    }
}
