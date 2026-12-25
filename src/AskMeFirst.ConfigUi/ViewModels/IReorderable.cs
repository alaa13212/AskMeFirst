namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>A list whose rows can be dragged into another order.</summary>
public interface IReorderable
{
    void MoveRow(int oldIndex, int newIndex);

    void SaveOrder();
}
