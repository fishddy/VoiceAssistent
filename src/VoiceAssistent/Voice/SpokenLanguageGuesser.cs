using VoiceAssistent.Speech;

namespace VoiceAssistent.Voice;

public static class SpokenLanguageGuesser
{
    private const string GermanLetters = "äöüß";

    private static readonly HashSet<string> GermanWords =
    [
        "der", "die", "das", "und", "ist", "nicht", "ich", "du", "sie", "es", "ein", "eine", "einen", "einem",
        "zu", "mit", "auf", "für", "von", "den", "dem", "im", "wir", "ihr", "sind", "wird", "auch", "oder",
        "aber", "wie", "wenn", "noch", "nur", "bei", "aus", "nach", "sehr", "kann", "hat", "haben", "gibt",
        "dass", "ja", "nein", "heute", "etwa"
    ];

    private static readonly HashSet<string> EnglishWords =
    [
        "the", "and", "is", "are", "it", "of", "to", "you", "that", "this", "with", "for", "not", "be",
        "have", "has", "was", "were", "can", "will", "what", "how", "there", "they", "your", "about",
        "from", "or", "but", "yes", "today", "which", "would", "do", "does", "i"
    ];

    public static SpokenLanguage Guess(string text, SpokenLanguage fallback)
    {
        var words = PhraseWords.Split(text);
        var germanScore = words.Count(GermanWords.Contains) + text.ToLowerInvariant().Count(GermanLetters.Contains);
        var englishScore = words.Count(EnglishWords.Contains);

        if (germanScore == englishScore)
        {
            return fallback;
        }

        return germanScore > englishScore ? SpokenLanguage.German : SpokenLanguage.English;
    }
}
