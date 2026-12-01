namespace VoiceAssistent.Voice;

public sealed record PiperVoice(SpokenLanguage Language, string Id, string Label)
{
    private const string ArchivePrefix = "vits-piper-";

    public string Name => ArchivePrefix + Id;
}
