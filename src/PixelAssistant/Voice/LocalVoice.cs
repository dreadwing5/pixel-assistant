using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PixelAssistant.Voice;

/// <summary>Listens and speaks on this computer. Nothing it hears leaves the computer, and everything it hears is a job.</summary>
public sealed class LocalVoice(ModelStore models, string speaker, string pronunciation) : IVoice
{
    private const int EchoMilliseconds = 300;

    private readonly SynchronizationContext context = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly SemaphoreSlim turn = new(1, 1);
    private CancellationTokenSource? on;
    private CancellationTokenSource? speaking;
    private Mouth? mouth;
    private Task listening = Task.CompletedTask;
    private int saying;
    private volatile bool isDeaf;

    public event Action? Ready;
    public event Action<Speech>? Heard;
    public event Action<bool>? Talking;
    public event Action<string>? JobRequested;
    public event Action<string>? Preparing;
    public event Action<string?>? Ended;

    public async Task StartAsync()
    {
        var started = on = new CancellationTokenSource();
        var last = -1;
        await models.FetchAsync(percent =>
        {
            if (percent == last) return;
            last = percent;
            Tell(started, () => Preparing?.Invoke($"Getting the voice, {percent}%"));
        }, started.Token);
        var (ear, voice) = await Task.Run(() => (new Ear(models), new Mouth(models, speaker, pronunciation)));
        if (started.IsCancellationRequested)
        {
            ear.Dispose();
            voice.Dispose();
            return;
        }
        (mouth, isDeaf) = (voice, false);
        listening = Task.Run(() => ListenAsync(ear, started));
        Ready?.Invoke();
    }

    private async Task ListenAsync(Ear ear, CancellationTokenSource started)
    {
        using var _ = ear;
        ear.Heard += (words, isFinal) => Tell(started, () =>
        {
            if (isDeaf) return;
            Heard?.Invoke(new Speech(words, true, isFinal));
            if (isFinal && words.Length > 0) JobRequested?.Invoke(words);
        });
        try
        {
            using var recorder = Process.Start(new ProcessStartInfo("pw-record",
                ["--rate", $"{Ear.SampleRate}", "--channels", "1", "--format", "s16", "--latency", $"{Ear.BlockSamples}", "-"]) { RedirectStandardOutput = true })!;
            try
            {
                var (bytes, wasDeaf) = (new byte[Ear.BlockSamples * sizeof(short)], false);
                while (true)
                {
                    await recorder.StandardOutput.BaseStream.ReadExactlyAsync(bytes, started.Token);
                    // NOTE: While the cat talks it would hear itself, so it does not listen then.
                    if (isDeaf)
                    {
                        wasDeaf = true;
                        continue;
                    }
                    if (wasDeaf) ear.Reset();
                    wasDeaf = false;
                    ear.Listen(Array.ConvertAll(MemoryMarshal.Cast<byte, short>(bytes).ToArray(), sample => sample / 32768f));
                }
            }
            finally
            {
                if (!recorder.HasExited) recorder.Kill();
            }
        }
        catch (OperationCanceledException)
        {
            // NOTE: Turned off.
        }
        catch (Exception e) when (e is IOException or Win32Exception)
        {
            Tell(started, () => End("The microphone is not available"));
        }
    }

    /// <summary>Goes back to the conversation's own thread, unless the voice was turned off in the meantime.</summary>
    private void Tell(CancellationTokenSource started, Action news) => context.Post(_ =>
    {
        if (on == started) news();
    }, null);

    public async Task SayAsync(string text)
    {
        if (on is not { } started) return;
        saying++;
        await turn.WaitAsync();
        try
        {
            if (on != started || mouth is null) return;
            using var now = speaking = CancellationTokenSource.CreateLinkedTokenSource(started.Token);
            isDeaf = true;
            Heard?.Invoke(new Speech(text, false, true));
            Talking?.Invoke(true);
            await mouth.SayAsync(text, now.Token);
            await Task.Delay(EchoMilliseconds, now.Token);
        }
        catch (OperationCanceledException)
        {
            // NOTE: Told to be quiet, or turned off.
        }
        finally
        {
            speaking = null;
            turn.Release();
            if (--saying == 0) isDeaf = false;
            if (on == started) Talking?.Invoke(false);
        }
    }

    public void Hush() => speaking?.Cancel();

    public async Task StopAsync()
    {
        End(null);
        await listening;
        await turn.WaitAsync();
        mouth?.Dispose();
        mouth = null;
        turn.Release();
    }

    private void End(string? problem)
    {
        if (on is not { } old) return;
        on = null;
        old.Cancel();
        Ended?.Invoke(problem);
    }

    public void Dispose() => _ = StopAsync();
}
