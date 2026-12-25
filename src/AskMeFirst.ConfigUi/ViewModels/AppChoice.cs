using AskMeFirst.Core.Models;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>An app a rule can be limited to, or any app when there is no name.</summary>
public sealed record AppChoice(string? Name, string Title)
{
    public static AppChoice Any { get; } = new(null, "Any app");

    /// <summary>The program name, when it is not obvious from the title.</summary>
    public string? Subtitle => SourceApp.SameName(Name, Title) ? null : Name;

    public override string ToString() => Title;
}
