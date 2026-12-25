namespace AskMeFirst.Core.Config;

public interface IConfigWriter
{
    /// <summary>Saves a rule, targeting <paramref name="profile"/> when given and declaring it if needed.</summary>
    void AppendRule(Rule rule, ProfileSpec? profile = null);
}