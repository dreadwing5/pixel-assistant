using System.Text.RegularExpressions;
using PixelAssistant.Workers;

namespace PixelAssistant;

/// <summary>One line of work with its own worker, which remembers what was said in it.</summary>
public sealed partial class Session(int id, IWorker worker, Settings settings) : IDisposable
{
    private const int NameWords = 5;

    private readonly CancellationTokenSource ending = new();

    public int Id => id;
    public IWorker Worker => worker;
    public Settings Settings => settings;
    public string Name { get; private set; } = "New session";
    public bool IsNew { get; private set; } = true;
    public int Jobs { get; set; }
    public CancellationToken Ending => ending.Token;

    /// <summary>Named after the first thing that was asked in it.</summary>
    public void Begin(string request)
    {
        if (!IsNew) return;
        IsNew = false;
        var words = request.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Name = string.Join(' ', words.Take(NameWords)).TrimEnd('.', ',', '?', '!') + (words.Length > NameWords ? "…" : "");
    }

    /// <summary>Whether the user asks for a new session, and what to do in it.</summary>
    public static bool AsksForNew(string request, out string rest)
    {
        var match = NewSession().Match(request);
        rest = match.Success ? match.Groups[1].Value.Trim() : request;
        if (match.Success && rest.Length > 0) rest = char.ToUpperInvariant(rest[0]) + rest[1..];
        return match.Success;
    }

    [GeneratedRegex(@"^\W*(?:please )?(?:in |start |open |make |begin )?(?:a )?new session\b[\s,.:;!]*(?:(?:and|to|that)\s+)?(.*)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex NewSession();

    public void Dispose()
    {
        ending.Cancel();
        worker.Dispose();
    }
}
