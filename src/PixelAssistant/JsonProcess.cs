using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace PixelAssistant;

/// <summary>A command-line program that exchanges one JSON message per line.</summary>
public sealed class JsonProcess : IDisposable
{
    private readonly Process process;
    private readonly SemaphoreSlim turn = new(1, 1);

    public event Action<JsonElement>? Received;
    public event Action? Exited;

    public JsonProcess(string program, string folder, params string[] arguments)
    {
        var utf8 = new UTF8Encoding(false);
        process = new Process
        {
            StartInfo = new ProcessStartInfo(program, arguments)
            {
                WorkingDirectory = folder,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = utf8,
                StandardOutputEncoding = utf8,
            },
        };
    }

    public void Start()
    {
        process.Start();
        // NOTE: The program stops when nobody reads its error output and the pipe fills up.
        _ = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
        _ = Task.Run(ReadAsync);
    }

    public async Task SendAsync(object message)
    {
        await turn.WaitAsync();
        try
        {
            await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(message));
            await process.StandardInput.FlushAsync();
        }
        finally
        {
            turn.Release();
        }
    }

    private async Task ReadAsync()
    {
        try
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (!line.StartsWith('{')) continue;
                using var message = JsonDocument.Parse(line);
                Received?.Invoke(message.RootElement.Clone());
            }
        }
        catch (Exception e) when (e is IOException or JsonException or ObjectDisposedException)
        {
        }
        finally
        {
            Exited?.Invoke();
        }
    }

    public void Dispose()
    {
        try
        {
            if (!process.HasExited) process.Kill(true);
        }
        catch (InvalidOperationException)
        {
        }
        process.Dispose();
    }
}
