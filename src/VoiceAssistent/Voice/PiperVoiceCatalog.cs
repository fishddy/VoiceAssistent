using VoiceAssistent.Configuration;

namespace VoiceAssistent.Voice;

public static class PiperVoiceCatalog
{
    public const string DefaultGermanVoiceId = "de_DE-thorsten-medium";
    public const string DefaultEnglishVoiceId = "en_US-lessac-medium";

    public static IReadOnlyList<PiperVoice> GermanVoices { get; } =
    [
        German(DefaultGermanVoiceId, "Thorsten – male"),
        German("de_DE-thorsten-high", "Thorsten – male, higher quality (~110 MB)"),
        German("de_DE-karlsson-low", "Karlsson – male"),
        German("de_DE-pavoque-low", "Pavoque – male"),
        German("de_DE-kerstin-low", "Kerstin – female"),
        German("de_DE-ramona-low", "Ramona – female"),
        German("de_DE-eva_k-x_low", "Eva – female, lower quality (~25 MB)")
    ];

    public static IReadOnlyList<PiperVoice> EnglishVoices { get; } =
    [
        English(DefaultEnglishVoiceId, "Lessac – American, female"),
        English("en_US-lessac-high", "Lessac – American, female, higher quality (~110 MB)"),
        English("en_US-amy-medium", "Amy – American, female"),
        English("en_US-kristin-medium", "Kristin – American, female"),
        English("en_US-ljspeech-medium", "LJ – American, female"),
        English("en_US-hfc_female-medium", "HFC – American, female"),
        English("en_US-ryan-medium", "Ryan – American, male"),
        English("en_US-joe-medium", "Joe – American, male"),
        English("en_US-john-medium", "John – American, male"),
        English("en_US-norman-medium", "Norman – American, male"),
        English("en_US-bryce-medium", "Bryce – American, male"),
        English("en_US-hfc_male-medium", "HFC – American, male"),
        English("en_GB-alba-medium", "Alba – British, female"),
        English("en_GB-cori-medium", "Cori – British, female"),
        English("en_GB-jenny_dioco-medium", "Jenny – British, female"),
        English("en_GB-alan-medium", "Alan – British, male"),
        English("en_GB-northern_english_male-medium", "Northern English – British, male")
    ];

    public static IReadOnlyList<PiperVoice> VoicesFor(SpokenLanguage language) => language switch
    {
        SpokenLanguage.German => GermanVoices,
        SpokenLanguage.English => EnglishVoices,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language.")
    };

    public static bool Contains(SpokenLanguage language, string? voiceId) =>
        VoicesFor(language).Any(voice => voice.Id == voiceId);

    public static IReadOnlyList<PiperVoice> Selected(SpeechSettings settings) => settings.ReadAnswersAloud
        ? SelectedForLanguages(settings)
        : [];

    private static IReadOnlyList<PiperVoice> SelectedForLanguages(SpeechSettings settings) => settings.AnswerVoice switch
    {
        AnswerVoice.Automatic => [Find(SpokenLanguage.German, settings.GermanVoice), Find(SpokenLanguage.English, settings.EnglishVoice)],
        AnswerVoice.German => [Find(SpokenLanguage.German, settings.GermanVoice)],
        AnswerVoice.English => [Find(SpokenLanguage.English, settings.EnglishVoice)],
        _ => throw new ArgumentOutOfRangeException(nameof(settings), settings.AnswerVoice, "Unknown answer voice.")
    };

    private static PiperVoice Find(SpokenLanguage language, string voiceId) =>
        VoicesFor(language).Single(voice => voice.Id == voiceId);

    private static PiperVoice German(string id, string label) => new(SpokenLanguage.German, id, label);

    private static PiperVoice English(string id, string label) => new(SpokenLanguage.English, id, label);
}
