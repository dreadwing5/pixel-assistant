namespace PixelAssistant.Voice;

/// <param name="ByUser">False when the cat said it.</param>
/// <param name="IsFinal">False while more words may follow.</param>
public readonly record struct Speech(string Text, bool ByUser, bool IsFinal);

/// <summary>Listens to the user, talks back, and passes on the jobs it cannot do itself.</summary>
public interface IVoice : IDisposable
{
    event Action? Ready;
    event Action<Speech>? Heard;
    event Action<bool>? Talking;
    event Action<string>? JobRequested;

    /// <summary>The conversation ended. The text is null when nothing went wrong.</summary>
    event Action<string?>? Ended;

    Task StartAsync();
    Task StopAsync();
    Task SayAsync(string text);
}
