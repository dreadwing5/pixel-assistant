using System.Diagnostics;
using System.Text.Json;

namespace PixelAssistant.Workers;

/// <summary>Claude Code with its own login. It asks before anything its settings do not allow already.</summary>
/// <param name="command">Makes the command from the arguments, on this computer or another.</param>
public sealed class ClaudeWorker(Func<string[], ProcessStartInfo> command, string model) : IWorker
{
    private readonly SemaphoreSlim turn = new(1, 1);
    private readonly Dictionary<string, CancellationTokenSource> questions = [];
    private JsonProcess? claude;
    private TaskCompletionSource<string>? answer;
    private AskUser? asking;

    public async Task<string> AskAsync(string request, AskUser ask, CancellationToken cancel)
    {
        await turn.WaitAsync(cancel);
        try
        {
            asking = ask;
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
        // NOTE: The mode is given, so that a default of letting everything through does not count here.
        string[] arguments =
        [
            "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--permission-prompt-tool", "stdio",
            "--permission-mode", "manual", "--disallowedTools", "AskUserQuestion", "--append-system-prompt", Manner.Text,
        ];
        var process = new JsonProcess(command(model.Length == 0 ? arguments : [.. arguments, "--model", model]));
        process.Received += Receive;
        process.Exited += complaint =>
        {
            process.Dispose();
            claude = null;
            answer?.TrySetException(new IOException(complaint.Length == 0 ? "Claude stopped" : $"Claude stopped. {complaint}"));
        };
        process.Start();
        return process;
    }

    private void Receive(JsonElement message)
    {
        switch (message.GetProperty("type").GetString())
        {
            case "result":
                answer?.TrySetResult(Answer(message));
                break;
            case "control_request" when message.GetProperty("request").GetProperty("subtype").GetString() == "can_use_tool":
                _ = DecideAsync(message.GetProperty("request_id").GetString()!, message.GetProperty("request"));
                break;
            case "control_cancel_request" when questions.TryGetValue(message.GetProperty("request_id").GetString()!, out var question):
                question.Cancel();
                break;
        }
    }

    private async Task DecideAsync(string id, JsonElement request)
    {
        using var needed = questions[id] = new CancellationTokenSource();
        var isAllowed = asking is not null && await asking(Read(request), needed.Token);
        questions.Remove(id);
        object decision = isAllowed
            ? new { behavior = "allow", updatedInput = request.GetProperty("input") }
            : new { behavior = "deny", message = "The user did not allow this." };
        await (claude?.SendAsync(new { type = "control_response", response = new { subtype = "success", request_id = id, response = decision } }) ?? Task.CompletedTask);
    }

    public static Question Read(JsonElement request)
    {
        var (tool, input) = (request.GetProperty("tool_name").GetString()!, request.GetProperty("input"));
        var isCommand = tool == "Bash" && input.TryGetProperty("command", out _);
        return new Question(isCommand ? "Run this command?" : tool switch { "Write" => "Write this file?", "Edit" => "Change this file?", _ => $"Use {tool}?" },
            isCommand ? input.GetProperty("command").GetString()! : string.Join("\n", input.EnumerateObject().Select(part => $"{part.Name}: {part.Value}")));
    }

    public static string Answer(JsonElement result) =>
        result.TryGetProperty("result", out var text) && text.GetString() is { Length: > 0 } said
            ? said
            : "Something went wrong, and there is no answer.";

    public void Dispose() => claude?.Dispose();
}
