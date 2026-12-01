namespace VoiceAssistent.Updates;

public sealed record ReleaseInfo(Version Version, Uri DownloadUrl, string Sha256);
