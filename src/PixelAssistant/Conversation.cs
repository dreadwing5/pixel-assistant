using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant;

public enum Mood { Idle, Waking, Listening, Working, Talking }

/// <summary>Connects the voice to the worker and knows what the cat is doing.</summary>
public sealed class Conversation : IDisposable
{
    private readonly IVoice voice;
    private readonly IWorker worker;
    private CancellationTokenSource jobs = new();
    private int running;
    private bool on, ready, talking;

    public Conversation(IVoice voice, IWorker worker)
    {
        this.voice = voice;
        this.worker = worker;
        voice.Ready += () => Update(() => ready = true);
        voice.Talking += now => Update(() => talking = now);
        voice.Heard += speech => Heard?.Invoke(speech);
        voice.JobRequested += job => _ = WorkAsync(job);
        voice.Ended += problem =>
        {
            jobs.Cancel();
            Update(() => on = ready = talking = false);
            if (problem is not null) Failed?.Invoke(problem);
        };
    }

    public Mood Mood { get; private set; }
    public event Action<Mood>? MoodChanged;
    public event Action<Speech>? Heard;
    public event Action<string>? Failed;

    /// <summary>A job and its answer, once the answer is there.</summary>
    public event Action<string, string?>? JobChanged;

    public async Task StartOrStopAsync()
    {
        if (on)
        {
            await voice.StopAsync();
            return;
        }
        jobs = new CancellationTokenSource();
        Update(() => on = true);
        try
        {
            await voice.StartAsync();
        }
        catch (Exception e)
        {
            await voice.StopAsync();
            Update(() => on = ready = talking = false);
            Failed?.Invoke(e.Message);
        }
    }

    private async Task WorkAsync(string job)
    {
        var cancel = jobs.Token;
        Update(() => running++);
        JobChanged?.Invoke(job, null);
        string answer;
        try
        {
            answer = await worker.AskAsync(job, cancel);
        }
        catch (OperationCanceledException)
        {
            Update(() => running--);
            return;
        }
        catch (Exception e)
        {
            answer = $"That did not work. {e.Message}.";
        }
        Update(() => running--);
        JobChanged?.Invoke(job, answer);
        if (!cancel.IsCancellationRequested) await voice.SayAsync(answer);
    }

    private void Update(Action change)
    {
        change();
        var now = !on ? Mood.Idle : !ready ? Mood.Waking : talking ? Mood.Talking : running > 0 ? Mood.Working : Mood.Listening;
        if (now == Mood) return;
        Mood = now;
        MoodChanged?.Invoke(now);
    }

    public void Dispose()
    {
        voice.Dispose();
        worker.Dispose();
    }
}
