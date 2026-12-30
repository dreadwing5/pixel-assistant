namespace PixelAssistant.Workers;

/// <summary>Something the worker may only do after a click.</summary>
/// <param name="Title">What kind of thing, in a few words.</param>
/// <param name="Detail">Exactly what would happen, such as the whole command.</param>
public sealed record Question(string Title, string Detail);

/// <summary>Asks the user, and answers false when they refuse or the question is no longer needed.</summary>
public delegate Task<bool> AskUser(Question question, CancellationToken cancel);

/// <summary>An assistant that does the jobs of one session, and remembers them.</summary>
public interface IWorker : IDisposable
{
    /// <returns>The answer, short enough to be read aloud.</returns>
    Task<string> AskAsync(string request, AskUser ask, CancellationToken cancel);
}
