namespace PixelAssistant.Voice;

/// <summary>The voices of Kokoro that the menu offers.</summary>
public static class Speakers
{
    public const string Default = "siwis";

    private static readonly Dictionary<string, (int Number, string Lexicon)> All = new()
    {
        [Default] = (30, "lexicon-us-en.txt"),
        ["heart"] = (3, "lexicon-us-en.txt"),
        ["emma"] = (21, "lexicon-gb-en.txt"),
        ["michael"] = (16, "lexicon-us-en.txt"),
    };

    public static (int Number, string Lexicon) Get(string name) => All.GetValueOrDefault(name, All[Default]);
}
