namespace PixelAssistant.Voice;

/// <param name="ByUser">False when the cat said it.</param>
/// <param name="IsFinal">False while more words may follow. The text is always everything so far.</param>
public readonly record struct Speech(string Text, bool ByUser, bool IsFinal);

/// <summary>Listens to the user, talks back, and passes on the jobs it cannot do itself.</summary>
public interface IVoice : IDisposable
{
    event Action? Ready;
    event Action<Speech>? Heard;
    event Action<bool>? Talking;
    event Action<string>? JobRequested;

    /// <summary>What it is busy with before it is ready, such as a download.</summary>
    event Action<string>? Preparing;

    /// <summary>The conversation ended. The text is null when nothing went wrong.</summary>
    event Action<string?>? Ended;

    Task StartAsync();
    Task StopAsync();
    Task SayAsync(string text);

    /// <summary>Stops talking at once, and goes on listening.</summary>
    void Hush();
}
