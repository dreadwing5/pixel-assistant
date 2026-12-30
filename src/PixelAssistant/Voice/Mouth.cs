using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using SherpaOnnx;

namespace PixelAssistant.Voice;

/// <summary>Reads text aloud with Kokoro, which runs on this computer.</summary>
internal sealed partial class Mouth : IDisposable
{
    private const int Threads = 4, SentencesAhead = 2;
    private const float Speed = 1;

    private readonly OfflineTts kokoro;
    private readonly OfflineTtsGenerationConfig manner;
    private readonly Pronouncer pronouncer;

    /// <param name="pronunciation">The user's own file, which need not exist.</param>
    public Mouth(ModelStore models, string voice, string pronunciation)
    {
        var (speaker, dictionary) = Speakers.Get(voice);
        var words = Path.Combine(models.Speaker, dictionary);
        var config = new OfflineTtsConfig();
        config.Model.Kokoro.Model = Path.Combine(models.Speaker, "model.onnx");
        config.Model.Kokoro.Voices = Path.Combine(models.Speaker, "voices.bin");
        config.Model.Kokoro.Tokens = Path.Combine(models.Speaker, "tokens.txt");
        config.Model.Kokoro.Lexicon = words;
        config.Model.NumThreads = Threads;
        kokoro = new OfflineTts(config);
        manner = new OfflineTtsGenerationConfig { Speed = Speed, Sid = speaker };
        pronouncer = new Pronouncer(File.ReadLines(words), dictionary.Contains("gb"), File.Exists(pronunciation) ? File.ReadLines(pronunciation) : null);
    }

    /// <summary>Returns when the last word has been played.</summary>
    public async Task SayAsync(string text, CancellationToken cancel)
    {
        var ready = Channel.CreateBounded<byte[]>(SentencesAhead);
        var making = Task.Run(async () =>
        {
            try
            {
                foreach (var sentence in Sentences(text)) await ready.Writer.WriteAsync(Make(sentence), cancel);
            }
            finally
            {
                ready.Writer.Complete();
            }
        }, cancel);
        using var player = Process.Start(new ProcessStartInfo("pw-cat",
            ["--playback", "--rate", $"{kokoro.SampleRate}", "--channels", "1", "--format", "s16", "--media-role", "Communication", "-"]) { RedirectStandardInput = true })!;
        try
        {
            await foreach (var sound in ready.Reader.ReadAllAsync(cancel)) await player.StandardInput.BaseStream.WriteAsync(sound, cancel);
            player.StandardInput.Close();
            await player.WaitForExitAsync(cancel);
        }
        finally
        {
            if (!player.HasExited) player.Kill();
            await making.ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    private byte[] Make(string sentence)
    {
        manner.PhonemeCodepoints = [[.. pronouncer.Say(sentence).EnumerateRunes().Select(sound => sound.Value)]];
        var sound = kokoro.GenerateWithConfig(sentence, manner, null);
        var samples = Array.ConvertAll(sound.Samples, sample => (short)(Math.Clamp(sample, -1, 1) * short.MaxValue));
        return MemoryMarshal.AsBytes<short>(samples).ToArray();
    }

    /// <summary>One sentence at a time, so that the first can be heard while the rest is being made.</summary>
    public static IEnumerable<string> Sentences(string text) =>
        SentenceEnd().Split(Marks().Replace(Address().Replace(text, "a link"), "")).Select(sentence => sentence.Trim()).Where(sentence => sentence.Any(char.IsLetterOrDigit));

    [GeneratedRegex(@"(?<=[.!?…])\s+|\n+")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex Address();

    [GeneratedRegex(@"[*`#_>]+")]
    private static partial Regex Marks();

    public void Dispose() => kokoro.Dispose();
}
