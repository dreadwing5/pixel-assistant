using System.Text.Json;
using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant.Tests;

public sealed class ConversationTests
{
    private readonly FakeVoice voice = new();
    private readonly FakeWorker worker = new();
    private readonly Conversation conversation;
    private readonly List<Mood> moods = [];

    public ConversationTests()
    {
        conversation = new Conversation(voice, worker);
        conversation.MoodChanged += moods.Add;
    }

    [Fact]
    public async Task AJobGoesToTheWorkerAndItsAnswerIsSpoken()
    {
        await conversation.StartOrStopAsync();
        voice.Connect();
        voice.Request("list the files");
        Assert.Equal(Mood.Working, conversation.Mood);
        worker.Answer.SetResult("There is one file.");
        Assert.Equal("There is one file.", await voice.Said.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("list the files", worker.Request);
        Assert.Equal([Mood.Waking, Mood.Listening, Mood.Working, Mood.Listening], moods);
    }

    [Fact]
    public async Task AProblemWithTheWorkerIsSpoken()
    {
        await conversation.StartOrStopAsync();
        voice.Connect();
        voice.Request("list the files");
        worker.Answer.SetException(new IOException("Claude stopped"));
        Assert.Contains("Claude stopped", await voice.Said.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task StoppingDropsTheJobAndReturnsToIdle()
    {
        await conversation.StartOrStopAsync();
        voice.Connect();
        voice.Request("list the files");
        await conversation.StartOrStopAsync();
        await worker.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(Mood.Idle, conversation.Mood);
        Assert.False(voice.Said.Task.IsCompleted);
    }

    [Fact]
    public async Task AVoiceThatCannotStartIsReported()
    {
        voice.Problem = new FileNotFoundException("codex is not installed");
        string? shown = null;
        conversation.Failed += problem => shown = problem;
        await conversation.StartOrStopAsync();
        Assert.Equal("codex is not installed", shown);
        Assert.Equal(Mood.Idle, conversation.Mood);
    }

    [Theory]
    [InlineData("""{"type":"handoff_request","input_transcript":"list the files"}""", "list the files")]
    [InlineData("""{"type":"message"}""", null)]
    public void OnlyHandoffsAreJobs(string item, string? job)
    {
        using var json = JsonDocument.Parse(item);
        Assert.Equal(job, CodexVoice.Job(json.RootElement));
    }

    private sealed class FakeVoice : IVoice
    {
        public event Action? Ready;
        public event Action<Speech>? Heard { add { } remove { } }
        public event Action<bool>? Talking { add { } remove { } }
        public event Action<string>? JobRequested;
        public event Action<string?>? Ended;
        public readonly TaskCompletionSource<string> Said = new();
        public Exception? Problem;

        public void Connect() => Ready!();
        public void Request(string job) => JobRequested!(job);
        public Task StartAsync() => Problem is null ? Task.CompletedTask : Task.FromException(Problem);

        public Task StopAsync()
        {
            Ended!(null);
            return Task.CompletedTask;
        }

        public Task SayAsync(string text)
        {
            Said.SetResult(text);
            return Task.CompletedTask;
        }

        public void Dispose() { }
    }

    private sealed class FakeWorker : IWorker
    {
        public readonly TaskCompletionSource<string> Answer = new();
        public readonly TaskCompletionSource Cancelled = new();
        public string? Request;

        public Task<string> AskAsync(string request, CancellationToken cancel)
        {
            Request = request;
            cancel.Register(() => Cancelled.TrySetResult());
            return Answer.Task.WaitAsync(cancel);
        }

        public void Dispose() { }
    }
}
