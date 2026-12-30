using System.Globalization;
using System.Text.RegularExpressions;

namespace PixelAssistant.Voice;

/// <summary>Writes figures the way they are said.</summary>
public static partial class Numbers
{
    private static readonly string[] Small =
    [
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen",
        "sixteen", "seventeen", "eighteen", "nineteen",
    ];
    private static readonly string[] Tens = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];
    private static readonly (long Size, string Name)[] Large = [(1_000_000_000_000, "trillion"), (1_000_000_000, "billion"), (1_000_000, "million"), (1000, "thousand"), (100, "hundred")];
    private static readonly Dictionary<string, string> Ordinals = new()
    {
        ["one"] = "first", ["two"] = "second", ["three"] = "third", ["five"] = "fifth", ["eight"] = "eighth", ["nine"] = "ninth", ["twelve"] = "twelfth",
    };
    private static readonly Dictionary<string, string> Units = new()
    {
        ["%"] = "percent", ["B"] = "bytes", ["KB"] = "kilobytes", ["kB"] = "kilobytes", ["MB"] = "megabytes", ["GB"] = "gigabytes", ["TB"] = "terabytes",
        ["ms"] = "milliseconds", ["km"] = "kilometers", ["cm"] = "centimeters", ["mm"] = "millimeters", ["kg"] = "kilograms", ["°C"] = "degrees", ["°F"] = "degrees", ["°"] = "degrees",
    };
    private static readonly Dictionary<string, string> Money = new() { ["$"] = "dollars", ["€"] = "euros", ["£"] = "pounds", ["₹"] = "rupees" };
    private const int DigitsAtMost = 15;

    public static string Spell(string text)
    {
        text = ClockTime().Replace(text, time => $" {Say(long.Parse(time.Groups[1].Value))} {Minutes(time.Groups[2].Value)} ");
        text = Amount().Replace(text, amount => $" {Say(amount.Groups[2].Value)} {Money[amount.Groups[1].Value]} ");
        text = Ordinal().Replace(text, number => $" {Nth(long.Parse(number.Groups[1].Value))} ");
        text = Measure().Replace(text, amount => $" {Say(amount.Groups[1].Value)} {Units[amount.Groups[2].Value]} ");
        text = Year().Replace(text, year => $" {Say(long.Parse(year.Groups[1].Value))} {(year.Groups[2].Value == "00" ? "hundred" : Pair(year.Groups[2].Value))} ");
        return Number().Replace(text, number => $" {Say(number.Value)} ");
    }

    private static string Minutes(string two) => two == "00" ? "o'clock" : Pair(two);

    private static string Pair(string two) => two[0] == '0' ? $"oh {Say(two[1] - '0')}" : Say(long.Parse(two));

    private static string Say(string figures)
    {
        var parts = figures.Replace(",", "").Split('.');
        // NOTE: Long numbers and those that begin with a zero, such as phone numbers, are read one figure at a time.
        var whole = parts[0].Length > DigitsAtMost || parts[0].Length > 1 && parts[0][0] == '0' ? Digits(parts[0]) : Say(long.Parse(parts[0], CultureInfo.InvariantCulture));
        return parts.Length == 1 ? whole : $"{whole} point {Digits(parts[1])}";
    }

    private static string Digits(string figures) => string.Join(' ', figures.Select(figure => Small[figure - '0']));

    public static string Say(long number)
    {
        if (number < 20) return Small[number];
        if (number < 100) return Tens[number / 10] + (number % 10 == 0 ? "" : $" {Small[number % 10]}");
        var (size, name) = Large.First(large => number >= large.Size);
        var rest = number % size;
        return $"{Say(number / size)} {name}" + (rest == 0 ? "" : rest < 100 ? $" and {Say(rest)}" : $" {Say(rest)}");
    }

    private static string Nth(long number)
    {
        var words = Say(number).Split(' ');
        var last = words[^1];
        words[^1] = Ordinals.GetValueOrDefault(last, last.EndsWith('y') ? $"{last[..^1]}ieth" : $"{last}th");
        return string.Join(' ', words);
    }

    [GeneratedRegex(@"\b([01]?\d|2[0-3]):([0-5]\d)\b")]
    private static partial Regex ClockTime();

    [GeneratedRegex(@"([$€£₹])\s?(\d[\d,]*(?:\.\d+)?)")]
    private static partial Regex Amount();

    [GeneratedRegex(@"\b(\d{1,9})(?:st|nd|rd|th)\b")]
    private static partial Regex Ordinal();

    [GeneratedRegex(@"\b(\d[\d,]*(?:\.\d+)?)\s?(%|°C|°F|°|(?:[KkMGT]?B|ms|km|cm|mm|kg)\b)")]
    private static partial Regex Measure();

    [GeneratedRegex(@"(?<![\d.,])(1[1-9]|20(?=[1-9]))(\d\d)(?![\d]|[.,]\d)")]
    private static partial Regex Year();

    [GeneratedRegex(@"\d+(?:,\d{3})*(?:\.\d+)?")]
    private static partial Regex Number();
}
