using System.Diagnostics;
using System.Text;

namespace PixelAssistant;

/// <summary>A command-line program, on this computer or on another one over SSH.</summary>
public static class Command
{
    private const int ConnectTimeoutSeconds = 10;

    public static ProcessStartInfo Create(string host, string folder, string program, params string[] arguments)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (host.Length == 0) return Piped(new ProcessStartInfo(Find(program), arguments) { WorkingDirectory = folder.Length == 0 ? home : Expand(folder, home) });
        if (host.StartsWith('-')) throw new ArgumentException("That is not the name of a computer");
        return Piped(new ProcessStartInfo("ssh",
            ["-T", "-o", "BatchMode=yes", "-o", $"ConnectTimeout={ConnectTimeoutSeconds}", host, OnHost(folder, program, arguments)]));
    }

    /// <summary>The line for the other computer. Its login shell knows where programs are installed there.</summary>
    public static string OnHost(string folder, string program, params string[] arguments)
    {
        var go = folder is "" or "~" ? "cd" : folder.StartsWith("~/") ? $"cd ~/{Quote(folder[2..])}" : $"cd {Quote(folder)}";
        return $"bash -lc {Quote($"{go} && exec {string.Join(' ', arguments.Prepend(program).Select(Quote))}")}";
    }

    public static string Quote(string text) => $"'{text.Replace("'", @"'\''")}'";

    public static string Find(string program)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        // NOTE: The desktop starts before the terminal's settings are read, so its PATH can lack the user's own folder.
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Prepend(Path.Combine(home, ".local/bin")).Select(folder => Path.Combine(folder, program)).FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException($"{program} is not installed");
    }

    private static string Expand(string folder, string home) => folder == "~" ? home : folder.StartsWith("~/") ? Path.Combine(home, folder[2..]) : folder;

    private static ProcessStartInfo Piped(ProcessStartInfo start)
    {
        (start.RedirectStandardInput, start.RedirectStandardOutput, start.RedirectStandardError) = (true, true, true);
        var utf8 = new UTF8Encoding(false);
        (start.StandardInputEncoding, start.StandardOutputEncoding, start.StandardErrorEncoding) = (utf8, utf8, utf8);
        return start;
    }
}
