using Avalonia.Controls;
using Avalonia.Input;

namespace AskMeFirst.ConfigUi.Controls;

/// <summary>A combo box that keeps its selection when the page is scrolled over it.</summary>
public sealed class StillComboBox : ComboBox
{
    protected override Type StyleKeyOverride => typeof(ComboBox);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        if (IsDropDownOpen)
        {
            base.OnPointerWheelChanged(e);
        }
    }
}
