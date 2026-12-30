using System.Text.Json;

namespace PixelAssistant.Workers;

/// <summary>Claude Code on this computer, with its own login. One conversation lasts as long as the app.</summary>
public sealed class ClaudeWorker(string folder) : IWorker
{
    private const string Manner =
        "You are the brain of a desktop cat. The user speaks to you, and your final answer is read aloud. " +
        "Answer in one to three short, plain sentences with no Markdown, lists, links or code. " +
        "The user mixes Hindi and English: answer in the language or mix of the request, in everyday spoken words. " +
        "The request was written down by speech recognition, so a word that makes no sense may be a misheard one.";

    private readonly SemaphoreSlim turn = new(1, 1);
    private JsonProcess? claude;
    private TaskCompletionSource<string>? answer;

    public async Task<string> AskAsync(string request, CancellationToken cancel)
    {
        await turn.WaitAsync(cancel);
        try
        {
            claude ??= Start();
            var waiting = answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            await claude.SendAsync(new { type = "user", message = new { role = "user", content = request } });
            return await waiting.Task.WaitAsync(cancel);
        }
        finally
        {
            turn.Release();
        }
    }

    private JsonProcess Start()
    {
        // TODO: Send permission prompts to the question panel. Until it exists, anything that needs one is refused.
        var process = new JsonProcess(Programs.Claude(), folder,
            "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose",
            "--permission-prompts", "none", "--append-system-prompt", Manner);
        process.Received += message =>
        {
            if (message.GetProperty("type").GetString() == "result") answer?.TrySetResult(Answer(message));
        };
        process.Exited += () =>
        {
            claude = null;
            answer?.TrySetException(new IOException("Claude stopped"));
        };
        process.Start();
        return process;
    }

    public static string Answer(JsonElement result) =>
        result.TryGetProperty("result", out var text) && text.GetString() is { Length: > 0 } said
            ? said
            : "Something went wrong, and there is no answer.";

    public void Dispose() => claude?.Dispose();
}
