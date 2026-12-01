using VoiceAssistent.Updates;

namespace VoiceAssistent.Tests;

public class ReleaseParserTests
{
    private const string ExecutableName = "VoiceAssistent.exe";
    private const string Hash = "a319060f75ec36e913b4cb6545dc9df8370c214f12177fb5056e3fcf3c55b735";
    private const string DownloadUrl = "https://github.com/fishddy/VoiceAssistent/releases/download/v1.4.0/VoiceAssistent.exe";

    [Fact]
    public void Parse_ReleaseWithExecutable_ReturnsVersionUrlAndHash()
    {
        var release = ReleaseParser.Parse(Release("v1.4.0", Asset(ExecutableName, $"sha256:{Hash}")), ExecutableName);

        Assert.NotNull(release);
        Assert.Equal(new Version(1, 4, 0), release.Version);
        Assert.Equal(new Uri(DownloadUrl), release.DownloadUrl);
        Assert.Equal(Hash, release.Sha256);
    }

    [Fact]
    public void Parse_TagWithoutPatch_IsCompletedToThreeParts()
    {
        var release = ReleaseParser.Parse(Release("v2.0", Asset(ExecutableName, $"sha256:{Hash}")), ExecutableName);

        Assert.Equal(new Version(2, 0, 0), release!.Version);
    }

    [Theory]
    [InlineData("v1.4.0", "Other.exe", "sha256:" + Hash)]
    [InlineData("v1.4.0", ExecutableName, null)]
    [InlineData("v1.4.0", ExecutableName, "md5:abc")]
    [InlineData("latest", ExecutableName, "sha256:" + Hash)]
    public void Parse_ReleaseWithoutUsableExecutable_ReturnsNull(string tag, string assetName, string? digest)
    {
        Assert.Null(ReleaseParser.Parse(Release(tag, Asset(assetName, digest)), ExecutableName));
    }

    [Fact]
    public void Parse_ReleaseWithoutAssets_ReturnsNull()
    {
        Assert.Null(ReleaseParser.Parse("""{ "tag_name": "v1.4.0" }""", ExecutableName));
    }

    [Theory]
    [InlineData("1.4.0", "1.3.0.0", true)]
    [InlineData("1.3.1", "1.3.0.0", true)]
    [InlineData("1.3.0", "1.3.0.0", false)]
    [InlineData("1.2.0", "1.3.0.0", false)]
    [InlineData("1.3.0.5", "1.3.0.0", false)]
    public void IsNewer_ComparesMajorMinorAndPatch(string candidate, string current, bool expected)
    {
        Assert.Equal(expected, ReleaseParser.IsNewer(Version.Parse(candidate), Version.Parse(current)));
    }

    private static string Release(string tag, string asset) => $$"""{ "tag_name": "{{tag}}", "assets": [ {{asset}} ] }""";

    private static string Asset(string name, string? digest) =>
        $$"""{ "name": "{{name}}", "browser_download_url": "{{DownloadUrl}}", "digest": {{(digest is null ? "null" : $"\"{digest}\"")}} }""";
}
