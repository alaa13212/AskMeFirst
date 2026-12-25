using AskMeFirst.Core.Config;

namespace AskMeFirst.Picker.Tests;

public sealed class RecordingConfigWriter : IConfigWriter
{
    public List<Rule> Rules { get; } = [];

    public void AppendRule(Rule rule, ProfileSpec? profile = null) => Rules.Add(rule);
}
