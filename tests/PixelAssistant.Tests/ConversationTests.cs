using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant.Tests;

public sealed class ConversationTests
{
    private readonly FakeVoice voice = new();
    private readonly List<FakeWorker> workers = [];
    private readonly Conversation conversation;
    private readonly List<Mood> moods = [];
    private readonly List<OpenQuestion> questions = [];

    public ConversationTests()
    {
        conversation = new Conversation(_ => voice, settings =>
        {
            workers.Add(new FakeWorker(settings));
            return workers[^1];
        });
        conversation.Changed += () =>
        {
            if (moods.LastOrDefault() != conversation.Mood) moods.Add(conversation.Mood);
        };
        conversation.Asked += questions.Add;
    }

    [Fact]
    public async Task AJobGoesToTheWorkerAndItsAnswerIsSpoken()
    {
        await StartAsync();
        voice.Request("List the files");
        Assert.Equal(Mood.Working, conversation.Mood);
        await workers[0].FinishAsync("There is one file.");
        Assert.Equal(["There is one file."], voice.Said);
        Assert.Equal(["List the files"], workers[0].Requests);
        Assert.Equal([Mood.Waking, Mood.Listening, Mood.Working, Mood.Listening], moods);
    }

    [Fact]
    public async Task AProblemWithTheWorkerIsSpoken()
    {
        await StartAsync();
        voice.Request("List the files");
        workers[0].Answer.SetException(new IOException("Claude stopped"));
        await SettleAsync();
        Assert.Equal(["That did not work. Claude stopped."], voice.Said);
    }

    [Fact]
    public async Task TurningTheMicrophoneOffLetsTheJobGoOn()
    {
        await StartAsync();
        voice.Request("List the files");
        await conversation.StopAsync();
        Assert.False(conversation.IsOn);
        var shown = new List<Speech>();
        conversation.Heard += shown.Add;
        await workers[0].FinishAsync("There is one file.");
        Assert.Equal([new Speech("There is one file.", false, true)], shown);
        Assert.Empty(voice.Said);
        Assert.Equal(Mood.Idle, conversation.Mood);
    }

    [Fact]
    public async Task AVoiceThatCannotStartIsReported()
    {
        voice.Problem = new FileNotFoundException("codex is not installed");
        string? shown = null;
        conversation.Failed += problem => shown = problem;
        await conversation.StartAsync();
        Assert.Equal("codex is not installed", shown);
        Assert.False(conversation.IsOn);
        Assert.Equal(Mood.Idle, conversation.Mood);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyAClickAnswersAQuestion(bool isAllowed)
    {
        await StartAsync();
        voice.Request("Delete the file");
        var answer = workers[0].Ask!(new Question("Run this command?", "rm a.txt"), default);
        Assert.Equal(Mood.Asking, conversation.Mood);
        voice.Request("Yes");
        await SettleAsync();
        Assert.False(answer.IsCompleted);
        Assert.Equal(["Delete the file"], workers[0].Requests);
        conversation.Answer(questions.Single().Id, isAllowed);
        Assert.Equal(isAllowed, await answer);
        Assert.Equal(Mood.Working, conversation.Mood);
    }

    [Fact]
    public async Task EndingASessionRefusesItsQuestion()
    {
        await StartAsync();
        voice.Request("Delete the file");
        var answer = workers[0].Ask!(new Question("Run this command?", "rm a.txt"), default);
        conversation.End(conversation.Current.Id);
        Assert.False(await answer);
        Assert.True(workers[0].IsDisposed);
        Assert.Equal(Mood.Listening, conversation.Mood);
    }

    [Fact]
    public async Task ASecondSessionRunsBesideTheFirst()
    {
        await StartAsync();
        voice.Request("Read the long report");
        voice.Request("New session. Count the files.");
        Assert.Equal(["Count the files."], workers[1].Requests);
        Assert.Equal(["Read the long report", "Count the files"], conversation.Sessions.Select(session => session.Name));
        await workers[1].FinishAsync("Three.");
        await workers[0].FinishAsync("It is about cats.");
        Assert.Equal(["Three.", "About Read the long report: It is about cats."], voice.Said);
    }

    [Fact]
    public async Task AnotherWorkerBeginsANewSessionAndKeepsTheOld()
    {
        await conversation.UseAsync(new Settings(Worker: "codex"));
        Assert.Equal("codex", workers[^1].Settings.Worker);
        Assert.Single(conversation.Sessions);
        _ = conversation.WorkAsync("Hello");
        await conversation.UseAsync(new Settings(Worker: "local"));
        Assert.Equal(["codex", "local"], conversation.Sessions.Select(session => session.Settings.Worker));
        await conversation.UseAsync(new Settings(Worker: "local", Voice: "emma"));
        Assert.Equal(2, conversation.Sessions.Count);
    }

    [Theory]
    [InlineData("New session.", true, "")]
    [InlineData("In a new session, count the files", true, "Count the files")]
    [InlineData("Please start a new session and read my notes", true, "Read my notes")]
    [InlineData("What is a new session?", false, "What is a new session?")]
    public void ANewSessionCanBeAskedFor(string request, bool isNew, string rest)
    {
        Assert.Equal(isNew, Session.AsksForNew(request, out var job));
        Assert.Equal(rest, job);
    }

    private async Task StartAsync()
    {
        await conversation.StartAsync();
        voice.Connect();
    }

    private static Task SettleAsync() => Task.Delay(50);

    private sealed class FakeVoice : IVoice
    {
        public event Action? Ready;
        public event Action<Speech>? Heard { add { } remove { } }
        public event Action<bool>? Talking { add { } remove { } }
        public event Action<string>? Preparing { add { } remove { } }
        public event Action<string>? JobRequested;
        public event Action<string?>? Ended;
        public readonly List<string> Said = [];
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
            Said.Add(text);
            return Task.CompletedTask;
        }

        public void Hush() { }
        public void Dispose() { }
    }

    private sealed class FakeWorker(Settings settings) : IWorker
    {
        public readonly TaskCompletionSource<string> Answer = new();
        public readonly List<string> Requests = [];
        public Settings Settings => settings;
        public AskUser? Ask;
        public bool IsDisposed;

        public Task<string> AskAsync(string request, AskUser ask, CancellationToken cancel)
        {
            Requests.Add(request);
            Ask = ask;
            return Answer.Task.WaitAsync(cancel);
        }

        public Task FinishAsync(string answer)
        {
            Answer.SetResult(answer);
            return SettleAsync();
        }

        public void Dispose() => IsDisposed = true;
    }
}
