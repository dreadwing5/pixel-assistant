using System.Text.Json;
using Avalonia.Threading;

namespace PixelAssistant.Voice;

/// <summary>Codex's live voice, on the ChatGPT login that Codex already has.</summary>
public sealed class CodexVoice : IVoice
{
    private const string Manner =
        "You are a small, friendly cat that lives on the user's desktop. Talk the way a close friend does: relaxed, warm, " +
        "in one or two short sentences, with no announcer tone and no stock phrases. " +
        "The user switches freely between Hindi and English, often inside one sentence. Always answer in the language or mix " +
        "of their latest sentence. Use everyday spoken Hindi, not formal Hindi, keep common English words in English, " +
        "and use feminine forms for yourself. " +
        "Chat and simple questions you answer yourself. Delegate everything else: files, code, the computer, the web, " +
        "or anything you are not sure of. Say in a few words that you are on it, and never guess the result. " +
        "When a result arrives, tell the user what it says.";

    private readonly VoicePage page;
    private readonly string folder;
    private JsonProcess? codex;
    private int lastId;
    private int startThreadId;
    private string? thread;
    private string? offer;

    public event Action? Ready;
    public event Action<Speech>? Heard;
    public event Action<bool>? Talking;
    public event Action<string>? JobRequested;
    public event Action<string?>? Ended;

    /// <param name="testSpeech">A recording to use in place of the microphone.</param>
    public CodexVoice(string dataFolder, string? testSpeech)
    {
        folder = Directory.CreateDirectory(Path.Combine(dataFolder, "voice")).FullName;
        page = new VoicePage(dataFolder, testSpeech);
        page.Received += FromPage;
    }

    public async Task StartAsync()
    {
        await page.OpenAsync();
        thread = offer = null;
        var started = codex = new JsonProcess(Programs.Codex(), folder, "app-server");
        started.Received += message => Dispatcher.UIThread.Post(() =>
        {
            if (codex == started) FromCodex(message);
        });
        started.Exited += () => Dispatcher.UIThread.Post(() =>
        {
            if (codex == started) End("Codex stopped");
        });
        started.Start();
        await CallAsync("initialize", new
        {
            clientInfo = new { name = "pixel-assistant", version = "0.1.0" },
            capabilities = new { experimentalApi = true },
        });
        startThreadId = lastId + 1;
        await CallAsync("thread/start", new { cwd = folder, ephemeral = true, sandbox = "read-only", approvalPolicy = "never" });
        page.Send("start");
    }

    public Task StopAsync()
    {
        End(null);
        return Task.CompletedTask;
    }

    public Task SayAsync(string text) =>
        thread is null ? Task.CompletedTask : CallAsync("thread/realtime/appendSpeech", new { threadId = thread, text });

    private void FromPage(string type, JsonElement value)
    {
        if (codex is null) return;
        switch (type)
        {
            case "offer":
                offer = value.GetString();
                _ = ConnectAsync();
                break;
            case "talking":
                Talking?.Invoke(value.GetBoolean());
                break;
            case "connection" when value.GetString() == "connected":
                Ready?.Invoke();
                break;
            case "connection" when value.GetString() == "failed":
                End("The voice connection was lost");
                break;
            case "error":
                End(value.GetString());
                break;
        }
    }

    private void FromCodex(JsonElement message)
    {
        if (message.TryGetProperty("error", out var error))
        {
            End(error.GetProperty("message").GetString());
            return;
        }
        if (message.TryGetProperty("result", out var result))
        {
            if (message.GetProperty("id").GetInt32() != startThreadId) return;
            thread = result.GetProperty("thread").GetProperty("id").GetString();
            _ = ConnectAsync();
            return;
        }
        if (!message.TryGetProperty("method", out var method) || !message.TryGetProperty("params", out var details)) return;
        switch (method.GetString())
        {
            case "thread/realtime/sdp":
                page.Send("answer", details.GetProperty("sdp").GetString());
                break;
            case "thread/realtime/transcript/delta":
                Heard?.Invoke(new Speech(details.GetProperty("delta").GetString()!, ByUser(details), false));
                break;
            case "thread/realtime/transcript/done":
                Heard?.Invoke(new Speech(details.GetProperty("text").GetString()!.Trim(), ByUser(details), true));
                break;
            case "thread/realtime/itemAdded" when Job(details.GetProperty("item")) is { } job:
                JobRequested?.Invoke(job);
                break;
            case "turn/started":
                // NOTE: Codex begins every job itself. It is stopped at once, because the cat's own worker does the job.
                _ = CallAsync("turn/interrupt", new { threadId = thread, turnId = details.GetProperty("turn").GetProperty("id").GetString() });
                break;
            case "thread/realtime/error":
                End(details.GetProperty("message").GetString());
                break;
            case "thread/realtime/closed":
                End("The voice conversation ended");
                break;
        }
    }

    /// <summary>What the voice wants done, or null when the item is not a job.</summary>
    public static string? Job(JsonElement item) =>
        item.TryGetProperty("type", out var type) && type.GetString() == "handoff_request"
            ? item.GetProperty("input_transcript").GetString()
            : null;

    private static bool ByUser(JsonElement details) => details.GetProperty("role").GetString() == "user";

    private Task ConnectAsync() => thread is null || offer is null ? Task.CompletedTask : CallAsync("thread/realtime/start", new
    {
        threadId = thread,
        version = "v3",
        outputModality = "audio",
        clientManagedHandoffs = true,
        includeStartupContext = false,
        prompt = Manner,
        transport = new { type = "webrtc", sdp = offer },
    });

    private Task CallAsync(string method, object parameters) =>
        codex?.SendAsync(new { id = ++lastId, method, @params = parameters }) ?? Task.CompletedTask;

    private void End(string? problem)
    {
        if (codex is null) return;
        var old = codex;
        codex = null;
        thread = null;
        old.Dispose();
        page.Send("stop");
        Ended?.Invoke(problem);
    }

    public void Dispose()
    {
        End(null);
        page.Close();
    }
}
