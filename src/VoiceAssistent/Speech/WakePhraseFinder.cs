using System.Text.RegularExpressions;

namespace VoiceAssistent.Speech;

public sealed class WakePhraseFinder
{
    private const string WordSeparator = @"[^\p{L}\p{N}]+";
    private const string NoWordCharacterBefore = @"(?<![\p{L}\p{N}])";
    private const string NoWordCharacterAfter = @"(?![\p{L}\p{N}])";

    private readonly IReadOnlyList<Regex> _wakePhrasePatterns;

    public WakePhraseFinder(IEnumerable<string> wakePhrases)
    {
        _wakePhrasePatterns = PhraseWords.SplitAll(wakePhrases)
            .Select(words => new Regex(
                NoWordCharacterBefore + string.Join(WordSeparator, words) + NoWordCharacterAfter,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            .ToList();
    }

    public bool TryFind(string utterance, out string textAfterWakePhrase)
    {
        var firstMatch = _wakePhrasePatterns
            .Select(pattern => pattern.Match(utterance))
            .Where(match => match.Success)
            .MinBy(match => match.Index);

        textAfterWakePhrase = firstMatch is null
            ? string.Empty
            : SkipLeadingPunctuation(utterance[(firstMatch.Index + firstMatch.Length)..]).TrimEnd();
        return firstMatch is not null;
    }

    private static string SkipLeadingPunctuation(string text)
    {
        var start = 0;
        while (start < text.Length && !char.IsLetterOrDigit(text[start]))
        {
            start++;
        }

        return text[start..];
    }
}
