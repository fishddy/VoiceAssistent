using System.Text.RegularExpressions;

namespace VoiceAssistent.Speech;

public sealed class FollowUpPhraseFinder
{
    private const string WordSeparator = @"[^\p{L}\p{N}]+";
    private const string NoWordCharacterBefore = @"(?<![\p{L}\p{N}])";
    private const string NoWordCharacterAfter = @"(?![\p{L}\p{N}])";

    private readonly IReadOnlyList<Regex> _phrasePatterns;

    public FollowUpPhraseFinder(IEnumerable<string> phrases)
    {
        _phrasePatterns = PhraseWords.SplitAll(phrases)
            .Select(words => new Regex(
                NoWordCharacterBefore + string.Join(WordSeparator, words) + NoWordCharacterAfter,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            .ToList();
    }

    public bool TryFind(string utterance, out string textAfterPhrase)
    {
        var firstMatch = _phrasePatterns
            .Select(pattern => pattern.Match(utterance))
            .Where(match => match.Success)
            .MinBy(match => match.Index);

        textAfterPhrase = firstMatch is null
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
