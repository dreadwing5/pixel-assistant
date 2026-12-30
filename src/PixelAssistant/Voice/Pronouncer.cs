using System.Text;
using System.Text.RegularExpressions;

namespace PixelAssistant.Voice;

/// <summary>
/// Turns English into the sounds that Kokoro was trained on. Its dictionary leaves out what follows by rule, such as "created",
/// and the library skips every word that is not in it. The rules for -s, -ed and -ing are those of Misaki, which Kokoro comes with.
/// </summary>
public sealed partial class Pronouncer
{
    private const int ShortestPart = 3;
    private const string Pauses = ";:,.!?—…\"()“”", TapsAfter = "AIOWYiuæɑəɛɪɹʊʌ";

    private static readonly Dictionary<string, string> Extra = new()
    {
        ["the"] = "ðə", ["a"] = "ɐ", ["an"] = "ɐn", ["to"] = "tʊ", ["txt"] = "tˈɛkst", ["wifi"] = "wˈIfˌI", ["o'clock"] = "əklˈɑk", ["app"] = "ˈæp", ["apps"] = "ˈæps",
    };

    private static readonly Dictionary<string, string> Signs = new()
    {
        ["&"] = "and", ["@"] = "at", ["+"] = "plus", ["="] = "equals", ["/"] = "slash", ["%"] = "percent", ["#"] = "number",
    };

    /// <summary>The usual sound of letters, for names and other words that no dictionary has.</summary>
    private static readonly (string Letters, string Sound)[] Usual =
    [
        ("tch", "ʧ"), ("sch", "sk"), ("igh", "I"), ("ch", "ʧ"), ("sh", "ʃ"), ("th", "θ"), ("ph", "f"), ("ck", "k"), ("qu", "kw"), ("ng", "ŋ"), ("ee", "i"), ("ea", "i"), ("oo", "u"),
        ("ou", "W"), ("ow", "O"), ("ai", "A"), ("ay", "A"), ("oy", "Y"), ("oi", "Y"), ("au", "ɔ"), ("a", "æ"), ("b", "b"), ("c", "k"), ("d", "d"), ("e", "ɛ"), ("f", "f"), ("g", "ɡ"),
        ("h", "h"), ("i", "ɪ"), ("j", "ʤ"), ("k", "k"), ("l", "l"), ("m", "m"), ("n", "n"), ("o", "O"), ("p", "p"), ("q", "k"), ("r", "ɹ"), ("s", "s"), ("t", "t"), ("u", "u"),
        ("v", "v"), ("w", "w"), ("x", "ks"), ("y", "i"), ("z", "z"),
    ];

    private readonly Dictionary<string, string> words = new(StringComparer.OrdinalIgnoreCase);
    private readonly string shortI;

    /// <param name="lines">The dictionary: a word and its sounds on each line, with spaces between.</param>
    /// <param name="own">What the user wrote about names and other words, such as "Siobhan = shiv on".</param>
    public Pronouncer(IEnumerable<string> lines, bool isBritish, IEnumerable<string>? own = null)
    {
        shortI = isBritish ? "ɪ" : "ᵻ";
        foreach (var line in lines)
            if (line.IndexOf(' ') is > 0 and var end) words.TryAdd(line[..end], line[end..].Replace(" ", ""));
        foreach (var (word, sound) in Extra) words[word] = sound;
        foreach (var line in own ?? [])
            if (line.Split('=', StringSplitOptions.TrimEntries) is [{ Length: > 0 } word, { Length: > 0 } like])
                words[word] = string.Concat(like.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Word));
    }

    public string Say(string sentence)
    {
        var sounds = new StringBuilder();
        foreach (Match part in Part().Matches(InnerDot().Replace(Numbers.Spell(sentence), " dot ")))
        {
            var text = part.Value;
            if (Pauses.Contains(text[0])) sounds.Append(text[0]);
            else sounds.Append(sounds.Length == 0 ? "" : " ").Append(Word(Signs.GetValueOrDefault(text, text.Replace('’', '\''))));
        }
        return sounds.ToString().Trim();
    }

    private string Word(string word)
    {
        var isInitials = word.Length is > 1 and <= 4 && word.All(char.IsUpper) && word != "OK";
        if (isInitials) return Letters(word);
        if (Known(word) is { } sound) return sound;
        for (var at = word.Length - ShortestPart; at >= ShortestPart; at--)
            if (Known(word[..at]) is { } first && Known(word[at..]) is { } second) return first + second;
        return word.Any(letter => "aeiouyAEIOUY".Contains(letter)) ? SoundOut(word.ToLowerInvariant()) : Letters(word);
    }

    private string Letters(string word) =>
        string.Join(' ', word.Where(char.IsAsciiLetter).Select(letter => letter is 'a' or 'A' ? "ˈA" : words.GetValueOrDefault(letter.ToString(), "")));

    private string? Known(string word) => words.GetValueOrDefault(word) ?? WithS(word) ?? WithEd(word) ?? WithIng(word);

    private string? Stem(params string[] stems) => stems.Select(stem => stem.Length > 1 ? words.GetValueOrDefault(stem) : null).FirstOrDefault(sound => sound is not null);

    private string? WithS(string word)
    {
        if (word.Length < 3 || !word.EndsWith('s') || word.EndsWith("ss")) return null;
        var stem = Stem(word[..^1], word.EndsWith("'s") || word.EndsWith("es") ? word[..^2] : "", word.EndsWith("ies") ? $"{word[..^3]}y" : "");
        return stem is null ? null : stem + ("ptkfθ".Contains(stem[^1]) ? "s" : "szʃʒʧʤ".Contains(stem[^1]) ? $"{shortI}z" : "z");
    }

    private string? WithEd(string word)
    {
        if (word.Length < 4 || !word.EndsWith("ed")) return null;
        var stem = Stem(word[..^1], word[..^2], word.EndsWith("ied") ? $"{word[..^3]}y" : "", IsDoubled(word, 2) ? word[..^3] : "");
        return stem is null ? null
            : "pkfθʃsʧ".Contains(stem[^1]) ? stem + "t"
            : stem[^1] == 'd' ? $"{stem}{shortI}d"
            : stem[^1] == 't' ? $"{Tapped(stem)}{shortI}d"
            : stem + "d";
    }

    private string? WithIng(string word)
    {
        if (word.Length < 5 || !word.EndsWith("ing")) return null;
        var stem = Stem(word[..^3], $"{word[..^3]}e", IsDoubled(word, 3) ? word[..^4] : "");
        return stem is null ? null : $"{Tapped(stem)}ɪŋ";
    }

    private static bool IsDoubled(string word, int ending) => word.Length > ending + 3 && word[^(ending + 1)] == word[^(ending + 2)];

    /// <summary>Americans say the t in "waiting" almost like a d.</summary>
    private string Tapped(string stem) => shortI == "ᵻ" && stem.Length > 1 && stem[^1] == 't' && TapsAfter.Contains(stem[^2]) ? $"{stem[..^1]}ɾ" : stem;

    private static string SoundOut(string word)
    {
        var sounds = new StringBuilder("ˈ");
        for (var at = 0; at < word.Length;)
        {
            var (letters, sound) = Usual.FirstOrDefault(usual => string.CompareOrdinal(word, at, usual.Letters, 0, usual.Letters.Length) == 0, (Letters: word[at].ToString(), Sound: ""));
            sounds.Append(sound);
            at += letters.Length;
        }
        return sounds.ToString();
    }

    /// <summary>The dot in "notes.txt", which is not the end of a sentence.</summary>
    [GeneratedRegex(@"(?<=\w)\.(?=[A-Za-z]\w)")]
    private static partial Regex InnerDot();

    [GeneratedRegex(@"\p{L}+(?:['’]\p{L}+)*|[;:,.!?—…""()“”&@+=/%#]")]
    private static partial Regex Part();
}
