namespace AskMeFirst.Core.Config;

public sealed record BrowserSpec
{
    public string Id { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string Executable { get; set; } = "auto";
}