namespace VoiceAssistent.Configuration;

public sealed record UpdateSettings
{
    public bool InstallAutomatically { get; init; } = true;
}
