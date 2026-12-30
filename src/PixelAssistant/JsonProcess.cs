using System.Diagnostics;
using System.Text.Json;

namespace PixelAssistant;

/// <summary>A command-line program that exchanges one JSON message per line.</summary>
public sealed class JsonProcess(ProcessStartInfo command) : IDisposable
{
    private static readonly TimeSpan LastWords = TimeSpan.FromSeconds(1);

    private readonly Process process = new() { StartInfo = command };
    private readonly SemaphoreSlim turn = new(1, 1);
    private string complaint = "";
    private bool gone;

    public event Action<JsonElement>? Received;

    /// <summary>The program ended by itself. The text is the last thing it complained about.</summary>
    public event Action<string>? Exited;

    public void Start()
    {
        process.Start();
        _ = ReadAsync(ReadComplaintsAsync());
    }

    public async Task SendAsync(object message)
    {
        await turn.WaitAsync();
        try
        {
            await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(message));
            await process.StandardInput.FlushAsync();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException)
        {
            // NOTE: The program has ended, which Exited tells.
        }
        finally
        {
            turn.Release();
        }
    }

    private async Task ReadAsync(Task complaints)
    {
        // NOTE: A program can end before whoever started it is ready to hear of it.
        await Task.Yield();
        try
        {
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (gone) return;
                if (!line.StartsWith('{')) continue;
                using var message = JsonDocument.Parse(line);
                Received?.Invoke(message.RootElement.Clone());
            }
        }
        catch (Exception e) when (e is IOException or JsonException or ObjectDisposedException)
        {
            complaint = e.Message;
        }
        await Task.WhenAny(complaints, Task.Delay(LastWords));
        if (!gone) Exited?.Invoke(complaint);
    }

    private async Task ReadComplaintsAsync()
    {
        try
        {
            while (await process.StandardError.ReadLineAsync() is { } line)
                if (!string.IsNullOrWhiteSpace(line)) complaint = line.Trim();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            // NOTE: Nothing more to read.
        }
    }

    public void Dispose()
    {
        if (gone) return;
        gone = true;
        try
        {
            if (!process.HasExited) process.Kill(true);
        }
        catch (InvalidOperationException)
        {
            // NOTE: It never started.
        }
        process.Dispose();
    }
}
