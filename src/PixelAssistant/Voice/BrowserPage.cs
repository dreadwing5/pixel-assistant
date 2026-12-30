using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace PixelAssistant.Voice;

/// <summary>A page in a hidden Chrome that holds the microphone and speakers. Chrome removes the cat's own voice from the microphone.</summary>
internal sealed class BrowserPage(string folder) : IDisposable
{
    private static readonly string[] Browsers = ["google-chrome", "chromium", "chromium-browser", "brave-browser", "microsoft-edge"];

    // NOTE: Chrome takes its orders on the channels 3 and 4. A port would be open to every program on the computer.
    private const string Launch = "exec \"$0\" \"$@\" 3<&0 4>&1 </dev/null >/dev/null 2>&1";

    private readonly Dictionary<int, TaskCompletionSource<JsonElement>> calls = [];
    private Process? browser;
    private string? session;
    private int lastId;

    public event Action<string, JsonElement>? Received;

    public async Task OpenAsync()
    {
        var program = Browsers.Select(name =>
        {
            try
            {
                return Command.Find(name);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }).FirstOrDefault(found => found is not null) ?? throw new FileNotFoundException("Codex's voice needs Chrome or Chromium");
        var page = Path.Combine(Directory.CreateDirectory(folder).FullName, "voice.html");
        await using (var from = typeof(BrowserPage).Assembly.GetManifestResourceStream("voice.html")!)
        await using (var to = File.Create(page))
            await from.CopyToAsync(to);
        var started = browser = Process.Start(new ProcessStartInfo("sh",
        [
            "-c", Launch, program, "--headless=new", "--remote-debugging-pipe", $"--user-data-dir={Path.Combine(folder, "browser")}", "--no-first-run",
            "--no-default-browser-check", "--autoplay-policy=no-user-gesture-required", "--use-fake-ui-for-media-stream", "about:blank",
        ]) { RedirectStandardInput = true, RedirectStandardOutput = true })!;
        _ = ReadAsync(started);
        var targets = await CallAsync("Target.getTargets", new { });
        var target = targets.GetProperty("targetInfos").EnumerateArray().First(info => info.GetProperty("type").GetString() == "page").GetProperty("targetId").GetString();
        session = (await CallAsync("Target.attachToTarget", new { targetId = target, flatten = true })).GetProperty("sessionId").GetString();
        await CallAsync("Runtime.enable", new { });
        await CallAsync("Runtime.addBinding", new { name = "tell" });
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Received += (type, _) =>
        {
            if (type == "loaded") loaded.TrySetResult();
        };
        await CallAsync("Page.navigate", new { url = new Uri(page).AbsoluteUri });
        await loaded.Task;
    }

    public void Send(string type, string? value = null) =>
        _ = CallAsync("Runtime.evaluate", new { expression = $"receive({JsonSerializer.Serialize(new { type, value })})" });

    private async Task<JsonElement> CallAsync(string method, object parameters)
    {
        if (browser is null) return default;
        var id = ++lastId;
        var waiting = calls[id] = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        object message = session is null ? new { id, method, @params = parameters } : new { id, method, @params = parameters, sessionId = session };
        var pipe = browser.StandardInput.BaseStream;
        pipe.Write([.. JsonSerializer.SerializeToUtf8Bytes(message), 0]);
        pipe.Flush();
        return await waiting.Task;
    }

    private async Task ReadAsync(Process from)
    {
        var (pipe, block, text) = (from.StandardOutput.BaseStream, new byte[1 << 16], new MemoryStream());
        try
        {
            for (int read; (read = await pipe.ReadAsync(block)) > 0;)
                foreach (var one in block.AsMemory(0, read).ToArray())
                {
                    if (one != 0)
                    {
                        text.WriteByte(one);
                        continue;
                    }
                    using var message = JsonDocument.Parse(Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length));
                    text.SetLength(0);
                    if (browser == from) Receive(message.RootElement);
                }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            // NOTE: The browser is closing.
        }
        foreach (var call in calls.Values) call.TrySetException(new IOException("The hidden browser closed"));
        calls.Clear();
    }

    private void Receive(JsonElement message)
    {
        if (message.TryGetProperty("id", out var id))
        {
            if (calls.Remove(id.GetInt32(), out var call)) call.TrySetResult(message.TryGetProperty("result", out var result) ? result.Clone() : default);
            return;
        }
        if (message.GetProperty("method").GetString() != "Runtime.bindingCalled") return;
        using var told = JsonDocument.Parse(message.GetProperty("params").GetProperty("payload").GetString()!);
        Received?.Invoke(told.RootElement.GetProperty("type").GetString()!, told.RootElement.TryGetProperty("value", out var value) ? value.Clone() : default);
    }

    public void Dispose()
    {
        if (browser is not { } old) return;
        browser = null;
        if (!old.HasExited) old.Kill(true);
        old.Dispose();
    }
}
