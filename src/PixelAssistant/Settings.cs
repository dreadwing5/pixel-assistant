namespace PixelAssistant;

/// <summary>What the add-on's menu holds. Empty means the usual one.</summary>
/// <param name="Voice">A name from <see cref="Voice.Speakers"/>, or "codex".</param>
/// <param name="Worker">"claude", "codex" or "local".</param>
/// <param name="Model">The worker's model.</param>
/// <param name="Url">Where the local model answers.</param>
/// <param name="Host">The computer to work on, by its name in the SSH settings.</param>
/// <param name="Folder">Where the worker works on that computer.</param>
public sealed record Settings(string Voice = "siwis", string Worker = "claude", string Model = "", string Url = "", string Host = "", string Folder = "")
{
    /// <summary>Whether a conversation begun with the other settings can go on with these.</summary>
    public bool HasSameWorker(Settings other) => this with { Voice = other.Voice } == other;
}
