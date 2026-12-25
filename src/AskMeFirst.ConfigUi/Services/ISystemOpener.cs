namespace AskMeFirst.ConfigUi.Services;

/// <summary>Opens links and files outside the window. Returns whether that worked.</summary>
public interface ISystemOpener
{
    /// <summary>Sends a link through AskMeFirst, as if it had been clicked.</summary>
    bool OpenLink(Uri url);

    /// <summary>Opens a file in the app registered for its type.</summary>
    bool OpenFile(string path);
}
