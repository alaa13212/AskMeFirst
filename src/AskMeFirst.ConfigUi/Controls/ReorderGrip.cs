using AskMeFirst.ConfigUi.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace AskMeFirst.ConfigUi.Controls;

/// <summary>A handle that drags its row to another place in the surrounding list.</summary>
public sealed class ReorderGrip : Control
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<ReorderGrip, IBrush?>(nameof(Foreground));

    private const double DotSize = 2;
    private const double DotGap = 4;

    private ItemsControl? _list;
    private ReorderableRow? _row;
    private bool _moved;

    static ReorderGrip() => AffectsRender<ReorderGrip>(ForegroundProperty);

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        double left = (Bounds.Width - DotSize - DotGap) / 2;
        double top = (Bounds.Height - DotSize - (2 * DotGap)) / 2;
        for (int column = 0; column < 2; column++)
        {
            for (int line = 0; line < 3; line++)
            {
                Rect dot = new(left + (column * DotGap), top + (line * DotGap), DotSize, DotSize);
                context.DrawEllipse(Foreground, null, dot.Center, DotSize / 2, DotSize / 2);
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        ItemsControl? list = this.FindAncestorOfType<ItemsControl>();
        if (list is null
            || DataContext is not ReorderableRow row
            || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }
        _list = list;
        _row = row;
        _moved = false;
        row.IsDragging = true;
        list.PointerMoved += OnListPointerMoved;
        list.PointerReleased += OnListPointerReleased;
        list.PointerCaptureLost += OnListPointerCaptureLost;
        e.Pointer.Capture(list);
        e.Handled = true;
    }

    private void OnListPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_list?.DataContext is not IReorderable page || _row is null)
        {
            return;
        }
        int from = _list.Items.IndexOf(_row);
        int to = RowAt(_list, e.GetPosition(_list).Y);
        if (from >= 0 && to >= 0 && to != from)
        {
            page.MoveRow(from, to);
            _moved = true;
        }
    }

    private void OnListPointerReleased(object? sender, PointerReleasedEventArgs e) => e.Pointer.Capture(null);

    private void OnListPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_list is null || _row is null)
        {
            return;
        }
        ItemsControl list = _list;
        list.PointerMoved -= OnListPointerMoved;
        list.PointerReleased -= OnListPointerReleased;
        list.PointerCaptureLost -= OnListPointerCaptureLost;
        _row.IsDragging = false;
        _list = null;
        _row = null;
        if (_moved && list.DataContext is IReorderable page)
        {
            page.SaveOrder();
        }
    }

    private static int RowAt(ItemsControl list, double y)
    {
        double bottom = 0;
        for (int i = 0; i < list.ItemCount; i++)
        {
            bottom += list.ContainerFromIndex(i)?.Bounds.Height ?? 0;
            if (y < bottom)
            {
                return i;
            }
        }
        return list.ItemCount - 1;
    }
}
