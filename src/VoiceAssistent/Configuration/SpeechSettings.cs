using VoiceAssistent.Voice;

namespace VoiceAssistent.Configuration;

public sealed record SpeechSettings
{
    public const string DetectLanguageAutomatically = "auto";

    public string? WakePhraseCulture { get; init; }

    public IReadOnlyList<string> WakePhrases { get; init; } = ["hey james"];

    public float WakePhraseMinimumConfidence { get; init; } = 0.6f;

    public IReadOnlyList<string> FollowUpPhrases { get; init; } = ["hey james"];

    public IReadOnlyList<string> ClosePhrases { get; init; } = ["thanks james", "danke james"];

    public string? TranscriptionLanguage { get; init; }

    public TranscriptionModel TranscriptionModel { get; init; } = TranscriptionModel.LargeV3Turbo;

    public bool ReadAnswersAloud { get; init; } = true;

    public AnswerVoice AnswerVoice { get; init; } = AnswerVoice.Automatic;

    public string GermanVoice { get; init; } = PiperVoiceCatalog.DefaultGermanVoiceId;

    public string EnglishVoice { get; init; } = PiperVoiceCatalog.DefaultEnglishVoiceId;

    public float AnswerVolume { get; init; } = 0.1f;

    internal void Validate()
    {
        ValidatePhrases(WakePhrases, nameof(WakePhrases));
        ValidatePhrases(FollowUpPhrases, nameof(FollowUpPhrases));
        ValidatePhrases(ClosePhrases, nameof(ClosePhrases));
        InvalidSettingsException.ThrowUnless(
            WakePhraseMinimumConfidence is >= 0f and <= 1f,
            "Speech.WakePhraseMinimumConfidence must be between 0 and 1.");
        InvalidSettingsException.ThrowUnless(
            TranscriptionLanguage is null || !string.IsNullOrWhiteSpace(TranscriptionLanguage),
            "Speech.TranscriptionLanguage must be null, \"auto\" or a language code such as \"de\".");
        InvalidSettingsException.ThrowUnless(
            Enum.IsDefined(TranscriptionModel),
            "Speech.TranscriptionModel is not a known model.");
        InvalidSettingsException.ThrowUnless(
            Enum.IsDefined(AnswerVoice),
            "Speech.AnswerVoice must be Automatic, German or English.");
        InvalidSettingsException.ThrowUnless(
            PiperVoiceCatalog.Contains(SpokenLanguage.German, GermanVoice),
            "Speech.GermanVoice is not a known German voice.");
        InvalidSettingsException.ThrowUnless(
            PiperVoiceCatalog.Contains(SpokenLanguage.English, EnglishVoice),
            "Speech.EnglishVoice is not a known English voice.");
        InvalidSettingsException.ThrowUnless(
            AnswerVolume is >= 0f and <= 1f,
            "Speech.AnswerVolume must be between 0 and 1.");
    }

    private static void ValidatePhrases(IReadOnlyList<string>? phrases, string settingName)
    {
        InvalidSettingsException.ThrowUnless(
            phrases is { Count: > 0 },
            $"Speech.{settingName} must contain at least one phrase.");
        InvalidSettingsException.ThrowUnless(
            phrases!.All(phrase => !string.IsNullOrWhiteSpace(phrase)),
            $"Speech.{settingName} must not contain empty phrases.");
    }
}
