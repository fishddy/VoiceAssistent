using System.Text.RegularExpressions;

namespace VoiceAssistent.Voice;

public static partial class SpokenText
{
    public static string From(string answer)
    {
        var text = MarkdownLink().Replace(answer, "$1");
        text = WebAddress().Replace(text, string.Empty);
        text = MarkdownSymbols().Replace(text, string.Empty);
        return Whitespace().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex WebAddress();

    [GeneratedRegex(@"[*_#`>~|]")]
    private static partial Regex MarkdownSymbols();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
