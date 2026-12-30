namespace PixelAssistant;

/// <summary>Finds the command-line programs the cat uses.</summary>
public static class Programs
{
    private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    public static string Claude() => Find("claude.exe", @"@anthropic-ai\claude-code\bin\claude.exe");

    public static string Codex() => Find("codex.exe",
        @"@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe");

    // NOTE: npm's own "claude" and "codex" are scripts, and fnm's folder is only on the PATH inside a terminal.
    private static string Find(string file, string package) =>
        Folders().Select(folder => Path.Combine(folder, "node_modules", package))
            .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(folder => Path.Combine(folder.Trim('"'), file)))
            .FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException($"{Path.GetFileNameWithoutExtension(file)} is not installed");

    private static IEnumerable<string> Folders()
    {
        var versions = new DirectoryInfo(Path.Combine(AppData, "fnm", "node-versions"));
        var installed = versions.Exists
            ? versions.GetDirectories().OrderByDescending(v => Version.TryParse(v.Name.TrimStart('v'), out var n) ? n : new Version())
            : Enumerable.Empty<DirectoryInfo>();
        return installed.Select(v => Path.Combine(v.FullName, "installation")).Prepend(Path.Combine(AppData, "npm"));
    }
}
