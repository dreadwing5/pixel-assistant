using System.Collections.Concurrent;

namespace PixelAssistant;

/// <summary>Runs the whole conversation on one thread, so that nothing in it needs a lock.</summary>
public sealed class Loop : SynchronizationContext
{
    private readonly BlockingCollection<(SendOrPostCallback Work, object? State)> waiting = [];

    public override void Post(SendOrPostCallback work, object? state)
    {
        try
        {
            waiting.Add((work, state));
        }
        catch (InvalidOperationException)
        {
            // NOTE: The loop has ended, and what still arrives has nobody left to go to.
        }
    }

    public void Run(Func<Task> main)
    {
        SetSynchronizationContext(this);
        var task = main();
        task.ContinueWith(_ => waiting.CompleteAdding(), TaskScheduler.Default);
        foreach (var (work, state) in waiting.GetConsumingEnumerable()) work(state);
        task.GetAwaiter().GetResult();
    }
}
