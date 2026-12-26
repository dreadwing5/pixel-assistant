using Avalonia;
using PixelCat.UI;
using PixelCat.Voice;
using PixelCat.Workers;

namespace PixelCat;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var data = Option(args, "--data") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PixelCat");
        var folder = Option(args, "--folder") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var testSpeech = Option(args, "--test-speech");
        using var single = new Mutex(true, "dreadwing5.PixelCat", out var first);
        if (!first && testSpeech is null) return 1;

        // NOTE: The hidden browser needs the window's thread, so the conversation is made after Avalonia starts.
        return AppBuilder.Configure(() => new App(
                () => new Conversation(new CodexVoice(data, testSpeech), new ClaudeWorker(folder)),
                Option(args, "--log"), testSpeech is not null))
            .UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }

    private static string? Option(string[] args, string name)
    {
        var at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }
}
