using AskMeFirst.Core.Config;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class ConfigStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"askmefirst-store-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        File.Delete(_path);
    }

    [Fact]
    public void Update_KeepsChangesMadeByAnotherProcess()
    {
        ConfigStore store = new(_path);
        new JsonConfigWriter(_path, new FakeLogger()).AppendRule(new Rule { Name = "picked" });

        Assert.Null(store.Update(c => c with { DismissedSuggestions = ["a.com"] }));

        AppConfig saved = ConfigLoader.LoadFromFile(_path);
        Assert.Equal("picked", Assert.Single(saved.Rules).Name);
        Assert.Equal(["a.com"], saved.DismissedSuggestions);
        Assert.False(store.Reload());
    }

    [Fact]
    public void Update_WithABrokenFile_FailsAndLeavesItAlone()
    {
        File.WriteAllText(_path, "{ broken");
        ConfigStore store = new(_path);

        Assert.NotNull(store.Update(c => c));

        Assert.Equal("{ broken", File.ReadAllText(_path));
    }
}
