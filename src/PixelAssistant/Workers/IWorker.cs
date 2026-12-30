namespace PixelAssistant.Workers;

/// <summary>An assistant that does the jobs the voice passes on.</summary>
public interface IWorker : IDisposable
{
    /// <returns>The answer, short enough to be read aloud.</returns>
    Task<string> AskAsync(string request, CancellationToken cancel);
}
