using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Core.Config;

public sealed class JsonConfigWriter(string configPath, ILogger logger) : IConfigWriter
{
    private readonly object _gate = new();

    public void AppendRule(Rule rule, ProfileSpec? profile = null)
    {
        lock (_gate)
        {
            AppConfig config = ConfigLoader.LoadOrDefault(configPath);
            AppConfig next = ConfigEdits.Remember(config, rule, profile);

            ConfigLoader.WriteAtomic(next, configPath);
            logger.LogInfo($"Appended rule '{rule.Name}' (origin {rule.Origin}).");
        }
    }
}
