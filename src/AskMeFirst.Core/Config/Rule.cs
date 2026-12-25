namespace AskMeFirst.Core.Config;

public sealed record Rule
{
    public string Name { get; set; } = "";

    public int Priority { get; set; }

    public RuleWhen When { get; set; } = new();

    public RuleThen Then { get; set; } = new();

    public string Origin { get; set; } = RuleOrigin.User;
}