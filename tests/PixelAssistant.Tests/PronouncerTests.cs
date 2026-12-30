using PixelAssistant.Voice;

namespace PixelAssistant.Tests;

public sealed class PronouncerTests
{
    private static readonly string[] Words =
    [
        "create k ɹ i ˈ A t", "open ˈ O p ᵊ n", "finish f ˈ ɪ n ə ʃ", "need n ˈ i d", "stop s t ˈ ɑ p", "copy k ˈ ɑ p i", "git ɡ ˈ ɪ t", "hub h ˈ ʌ b", "dot d ˈ ɑ t",
        "file f ˈ I l", "is ɪ z", "p p ˈ i", "d d ˈ i", "f ˈ ɛ f", "holiday h ˈ ɑ l ə d ˌ A", "and æ n d",
    ];

    [Theory]
    [InlineData("created", "kɹiˈAɾᵻd")]
    [InlineData("creates", "kɹiˈAts")]
    [InlineData("creating", "kɹiˈAɾɪŋ")]
    [InlineData("opened", "ˈOpᵊnd")]
    [InlineData("finishes", "fˈɪnəʃᵻz")]
    [InlineData("finished", "fˈɪnəʃt")]
    [InlineData("needed", "nˈidᵻd")]
    [InlineData("stopped", "stˈɑpt")]
    [InlineData("stopping", "stˈɑpɪŋ")]
    [InlineData("copies", "kˈɑpiz")]
    [InlineData("copied", "kˈɑpid")]
    [InlineData("GitHub", "ɡˈɪthˈʌb")]
    [InlineData("PDF", "pˈi dˈi ˈɛf")]
    [InlineData("Machin", "ˈmæʧɪn")]
    [InlineData("The file is holiday.txt.", "ðə fˈIl ɪz hˈɑlədˌA dˈɑt tˈɛkst.")]
    public void WordsThatAreNotInTheDictionaryAreStillSaid(string text, string sounds) => Assert.Equal(sounds, new Pronouncer(Words, false).Say(text));

    [Theory]
    [InlineData("Machin", "mˈAʧɪn")]
    [InlineData("machin's", "mˈAʧɪnz")]
    [InlineData("hub", "hˈʌb")]
    public void TheUsersOwnWordsComeFirst(string text, string sounds) =>
        Assert.Equal(sounds, new Pronouncer([.. Words, "may m ˈ A", "chin ʧ ɪ n"], false, ["Machin = may chin", "", "hub =", "no sign"]).Say(text));

    [Theory]
    [InlineData("40 KB", "forty kilobytes")]
    [InlineData("1,204 files", "one thousand two hundred and four files")]
    [InlineData("3.5%", "three point five percent")]
    [InlineData("at 10:05 or 18:00", "at ten oh five or eighteen o'clock")]
    [InlineData("the 21st and 2nd", "the twenty first and second")]
    [InlineData("in 2026 and 1999", "in twenty twenty six and nineteen ninety nine")]
    [InlineData("in 2000 or 1900", "in two thousand or nineteen hundred")]
    [InlineData("$12.50", "twelve point five zero dollars")]
    [InlineData("call 0123", "call zero one two three")]
    [InlineData("2,000,017", "two million and seventeen")]
    public void FiguresAreSaid(string text, string words) =>
        Assert.Equal(words, string.Join(' ', Numbers.Spell(text).Split(' ', StringSplitOptions.RemoveEmptyEntries)));
}
