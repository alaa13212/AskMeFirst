using System.Text.Json;

namespace AskMeFirst.Core.Config;

/// <summary>Reads and edits the config file, picking up changes made by other processes.</summary>
public sealed class ConfigStore
{
    private string? _lastText;

    public ConfigStore(string path)
    {
        Path = path;
        Current = ConfigLoader.LoadDefault();
        Reload();
    }

    public string Path { get; }

    public AppConfig Current { get; private set; }

    /// <summary>Why the file could not be read, or null when it was.</summary>
    public string? LoadError { get; private set; }

    /// <summary>Re-reads the file. Returns whether anything changed.</summary>
    public bool Reload()
    {
        try
        {
            string? text = File.Exists(Path) ? File.ReadAllText(Path) : null;
            if (text == _lastText && LoadError is null)
            {
                return false;
            }
            Current = text is null ? ConfigLoader.LoadDefault() : ConfigLoader.LoadFromText(text);
            _lastText = text;
            LoadError = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            bool changed = LoadError != ex.Message;
            LoadError = ex.Message;
            return changed;
        }
    }

    /// <summary>Applies an edit to the latest file content and saves it. Returns an error message on failure.</summary>
    public string? Update(Func<AppConfig, AppConfig> edit)
    {
        Reload();
        if (LoadError is not null)
        {
            return LoadError;
        }
        try
        {
            AppConfig next = edit(Current);
            ConfigLoader.WriteAtomic(next, Path);
            Current = next;
            _lastText = File.ReadAllText(Path);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }
}
