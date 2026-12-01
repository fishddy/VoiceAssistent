using System.Text.Json;

namespace VoiceAssistent.Updates;

public static class ReleaseParser
{
    private const string TagPrefix = "v";
    private const string Sha256DigestPrefix = "sha256:";

    public static ReleaseInfo? Parse(string releaseJson, string executableName)
    {
        using var document = JsonDocument.Parse(releaseJson);
        var release = document.RootElement;

        if (!TryReadVersion(release, out var version) || !release.TryGetProperty("assets", out var assets))
        {
            return null;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            if (ReadString(asset, "name") == executableName
                && ReadString(asset, "browser_download_url") is { } downloadUrl
                && ReadString(asset, "digest") is { } digest
                && digest.StartsWith(Sha256DigestPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return new ReleaseInfo(version, new Uri(downloadUrl), digest[Sha256DigestPrefix.Length..]);
            }
        }

        return null;
    }

    public static bool IsNewer(Version candidate, Version current) =>
        WithoutRevision(candidate) > WithoutRevision(current);

    private static bool TryReadVersion(JsonElement release, out Version version)
    {
        var tag = ReadString(release, "tag_name") ?? string.Empty;
        var versionText = tag.StartsWith(TagPrefix, StringComparison.OrdinalIgnoreCase) ? tag[TagPrefix.Length..] : tag;
        if (!Version.TryParse(versionText, out var parsedVersion))
        {
            version = null!;
            return false;
        }

        version = WithoutRevision(parsedVersion);
        return true;
    }

    private static string? ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static Version WithoutRevision(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
