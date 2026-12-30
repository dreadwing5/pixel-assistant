using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant;

public enum Mood { Idle, Waking, Listening, Working, Talking, Asking }

/// <param name="Id">The number that the answer must carry.</param>
public sealed record OpenQuestion(int Id, Session Session, Question Question);

/// <summary>Connects the voice to the workers, one for each session, and knows what the cat is doing.</summary>
public sealed class Conversation : IDisposable
{
    private const string NeedsClick = "I need a click from you for this one.";

    private readonly Func<Settings, IVoice> makeVoice;
    private readonly Func<Settings, IWorker> makeWorker;
    private readonly List<Session> sessions = [];
    private readonly Dictionary<int, TaskCompletionSource<bool>> questions = [];
    private readonly Dictionary<int, Session> askedBy = [];
    private Settings settings = new();
    private IVoice? voice;
    private int lastSession, lastQuestion;
    private bool ready, talking;

    public Conversation(Func<Settings, IVoice> makeVoice, Func<Settings, IWorker> makeWorker)
    {
        (this.makeVoice, this.makeWorker) = (makeVoice, makeWorker);
        Current = Open();
    }

    public Session Current { get; private set; }
    public IReadOnlyList<Session> Sessions => sessions;
    public bool IsOn => voice is not null;

    public Mood Mood =>
        questions.Count > 0 ? Mood.Asking
        : talking ? Mood.Talking
        : sessions.Any(session => session.Jobs > 0) ? Mood.Working
        : !IsOn ? Mood.Idle
        : ready ? Mood.Listening
        : Mood.Waking;

    /// <summary>The mood, the microphone or the sessions are different now.</summary>
    public event Action? Changed;
    public event Action<Speech>? Heard;
    public event Action<string>? Preparing;
    public event Action<string>? Failed;
    public event Action<OpenQuestion>? Asked;

    /// <summary>The question with this number needs no answer any more.</summary>
    public event Action<int>? Settled;

    /// <summary>A change of worker counts from the next session, because the old one would not know what was said.</summary>
    public async Task UseAsync(Settings changed)
    {
        var old = settings;
        settings = changed;
        if (!Current.Settings.HasSameWorker(changed))
        {
            if (Current.IsNew) Close(Current);
            else StartSession();
        }
        if (IsOn && old.Voice != changed.Voice)
        {
            await StopAsync();
            await StartAsync();
        }
    }

    public async Task StartAsync()
    {
        if (IsOn) return;
        try
        {
            var started = voice = makeVoice(settings);
            Follow(started);
            Changed?.Invoke();
            await started.StartAsync();
        }
        catch (OperationCanceledException)
        {
            // NOTE: Turned off while it was starting.
        }
        catch (Exception e)
        {
            await StopAsync();
            Failed?.Invoke(e.Message);
        }
    }

    public async Task StopAsync()
    {
        if (voice is { } old) await old.StopAsync();
        Forget();
    }

    public void Hush() => voice?.Hush();

    private void Follow(IVoice started)
    {
        started.Ready += () => Update(() => ready = true);
        started.Talking += now => Update(() => talking = now);
        started.Heard += speech => Heard?.Invoke(speech);
        started.Preparing += what => Preparing?.Invoke(what);
        started.JobRequested += job => _ = WorkAsync(job);
        started.Ended += problem =>
        {
            if (voice == started) Forget();
            if (problem is not null) Failed?.Invoke(problem);
        };
    }

    private void Forget() => Update(() => (voice, ready, talking) = (null, false, false));

    /// <summary>Does what was said or typed, in the current session or in a new one when that is asked for.</summary>
    public async Task WorkAsync(string request)
    {
        // NOTE: A spoken yes never counts, as anybody in the room could say it.
        if (askedBy.ContainsValue(Current))
        {
            await SayAsync(NeedsClick);
            return;
        }
        if (Session.AsksForNew(request, out var job))
        {
            StartSession();
            if (job.Length == 0) return;
        }
        var session = Current;
        session.Begin(job);
        Update(() => session.Jobs++);
        string answer;
        try
        {
            answer = await session.Worker.AskAsync(job, (question, cancel) => AskAsync(session, question, cancel), session.Ending);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception e) when (!session.Ending.IsCancellationRequested)
        {
            answer = $"That did not work. {e.Message.TrimEnd('.')}.";
        }
        finally
        {
            Update(() => session.Jobs--);
        }
        await SayAsync(session == Current ? answer : $"About {session.Name.TrimEnd('…')}: {answer}");
    }

    private Task SayAsync(string text)
    {
        if (voice is { } on) return on.SayAsync(text);
        Heard?.Invoke(new Speech(text, false, true));
        return Task.CompletedTask;
    }

    private async Task<bool> AskAsync(Session session, Question question, CancellationToken cancel)
    {
        var (id, answer) = (++lastQuestion, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
        Update(() => (questions[id], askedBy[id]) = (answer, session));
        Asked?.Invoke(new OpenQuestion(id, session, question));
        _ = SayAsync(NeedsClick);
        try
        {
            return await answer.Task.WaitAsync(CancellationTokenSource.CreateLinkedTokenSource(cancel, session.Ending).Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            Update(() =>
            {
                questions.Remove(id);
                askedBy.Remove(id);
            });
            Settled?.Invoke(id);
        }
    }

    /// <summary>The user clicked an answer.</summary>
    public void Answer(int question, bool isAllowed)
    {
        if (questions.TryGetValue(question, out var answer)) answer.TrySetResult(isAllowed);
    }

    public void StartSession()
    {
        if (Current.IsNew && Current.Settings.HasSameWorker(settings)) return;
        Update(() => Current = Open());
    }

    public void Choose(int id)
    {
        if (sessions.Find(session => session.Id == id) is { } chosen) Update(() => Current = chosen);
    }

    /// <summary>Ends a session and whatever it is doing.</summary>
    public void End(int id)
    {
        if (sessions.Find(session => session.Id == id) is { } ended) Close(ended);
    }

    private void Close(Session session) => Update(() =>
    {
        sessions.Remove(session);
        session.Dispose();
        if (Current == session) Current = sessions.LastOrDefault(other => other.Settings.HasSameWorker(settings)) ?? Open();
    });

    private Session Open()
    {
        var opened = new Session(++lastSession, makeWorker(settings), settings);
        sessions.Add(opened);
        return opened;
    }

    private void Update(Action change)
    {
        change();
        Changed?.Invoke();
    }

    public void Dispose()
    {
        voice?.Dispose();
        foreach (var session in sessions) session.Dispose();
    }
}
