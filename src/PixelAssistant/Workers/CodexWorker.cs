using System.Diagnostics;
using System.Text.Json;

namespace PixelAssistant.Workers;

/// <summary>Codex with its own login. It can only read until the user allows more.</summary>
/// <param name="command">Makes the command from the arguments, on this computer or another.</param>
public sealed class CodexWorker(Func<string[], ProcessStartInfo> command, string model) : IWorker
{
    private const int NotSupported = -32601;

    private readonly SemaphoreSlim turn = new(1, 1);
    private readonly Dictionary<int, TaskCompletionSource<JsonElement>> calls = [];
    private readonly Dictionary<string, string> changes = [];
    private JsonProcess? codex;
    private TaskCompletionSource<string>? answer;
    private AskUser? asking;
    private CancellationToken stop;
    private string? thread;
    private string said = "";
    private int lastId;

    public async Task<string> AskAsync(string request, AskUser ask, CancellationToken cancel)
    {
        await turn.WaitAsync(cancel);
        try
        {
            (asking, stop, said) = (ask, cancel, "");
            var waiting = answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (codex is null) await StartAsync().WaitAsync(cancel);
            await CallAsync("turn/start", new { threadId = thread, input = new[] { new { type = "text", text = request, text_elements = Array.Empty<object>() } } }).WaitAsync(cancel);
            return await waiting.Task.WaitAsync(cancel);
        }
        finally
        {
            turn.Release();
        }
    }

    private async Task StartAsync()
    {
        var process = codex = new JsonProcess(command(["app-server"]));
        process.Received += Receive;
        process.Exited += complaint =>
        {
            process.Dispose();
            codex = null;
            var problem = new IOException(complaint.Length == 0 ? "Codex stopped" : $"Codex stopped. {complaint}");
            foreach (var call in calls.Values) call.TrySetException(problem);
            calls.Clear();
            answer?.TrySetException(problem);
        };
        process.Start();
        await CallAsync("initialize", new { clientInfo = new { name = "pixel-assistant", version = "0.2.0" } });
        var started = await CallAsync("thread/start", new
        {
            approvalPolicy = "on-request",
            sandbox = "read-only",
            developerInstructions = Manner.Text,
            model = model.Length == 0 ? null : model,
        });
        thread = started.GetProperty("thread").GetProperty("id").GetString();
    }

    private async Task<JsonElement> CallAsync(string method, object parameters)
    {
        var id = ++lastId;
        var waiting = calls[id] = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        await (codex?.SendAsync(new { id, method, @params = parameters }) ?? Task.CompletedTask);
        return await waiting.Task;
    }

    private void Receive(JsonElement message)
    {
        var hasId = message.TryGetProperty("id", out var id);
        if (!message.TryGetProperty("method", out var method))
        {
            if (!hasId || !id.TryGetInt32(out var number) || !calls.Remove(number, out var call)) return;
            if (message.TryGetProperty("error", out var error)) call.TrySetException(new IOException(error.GetProperty("message").GetString()));
            else call.TrySetResult(message.GetProperty("result"));
            return;
        }
        var details = message.GetProperty("params");
        if (hasId) _ = DecideAsync(id, method.GetString()!, details);
        else Follow(method.GetString()!, details);
    }

    private void Follow(string method, JsonElement details)
    {
        switch (method)
        {
            case "item/started" when details.GetProperty("item") is var item && item.GetProperty("type").GetString() == "fileChange":
                changes[item.GetProperty("id").GetString()!] = Changes(item.GetProperty("changes"));
                break;
            case "item/completed" when details.GetProperty("item") is var item && item.GetProperty("type").GetString() == "agentMessage":
                said = item.GetProperty("text").GetString()!;
                break;
            case "turn/completed":
                var problem = details.GetProperty("turn").TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
                    ? error.GetProperty("message").GetString() : null;
                if (problem is not null) answer?.TrySetException(new IOException(problem));
                else answer?.TrySetResult(said.Length == 0 ? "It is done, but there is no answer." : said);
                break;
        }
    }

    private async Task DecideAsync(JsonElement id, string method, JsonElement details)
    {
        var question = Read(method, details, changes);
        if (question is null)
        {
            await SendAsync(new { id, error = new { code = NotSupported, message = "Pixel Assistant cannot do this" } });
            return;
        }
        var isAllowed = asking is not null && await asking(question, stop);
        await SendAsync(new { id, result = new { decision = isAllowed ? "accept" : "decline" } });
    }

    private Task SendAsync(object message) => codex?.SendAsync(message) ?? Task.CompletedTask;

    /// <param name="changes">What each announced change does to the files, by its id.</param>
    /// <returns>Null when it is something the app cannot show.</returns>
    public static Question? Read(string method, JsonElement details, IReadOnlyDictionary<string, string> changes) => method switch
    {
        "item/commandExecution/requestApproval" when Text(details, "command") is { } command => new Question("Run this command?", WithReason(command, details)),
        "item/fileChange/requestApproval" when changes.TryGetValue(Text(details, "itemId") ?? "", out var change) => new Question("Change these files?", WithReason(change, details)),
        _ => null,
    };

    private static string Changes(JsonElement changes) =>
        string.Join("\n\n", changes.EnumerateArray().Select(change => $"{Text(change, "path")}\n{Text(change, "diff")}".Trim()));

    private static string WithReason(string text, JsonElement details) => Text(details, "reason") is { Length: > 0 } reason ? $"{text}\n\n{reason}" : text;

    private static string? Text(JsonElement from, string name) =>
        from.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public void Dispose() => codex?.Dispose();
}
