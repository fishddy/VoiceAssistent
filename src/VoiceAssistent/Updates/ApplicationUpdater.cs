using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using VoiceAssistent.Speech;

namespace VoiceAssistent.Updates;

public static class ApplicationUpdater
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/fishddy/VoiceAssistent/releases/latest";
    private const string ClientName = "VoiceAssistent-Updater";
    private const string GitHubJsonMediaType = "application/vnd.github+json";
    private const string SelfUpdatingMetadataKey = "SelfUpdating";
    private const string DownloadExtension = ".download";
    private const string ExecutableFileName = "VoiceAssistent.exe";
    private const string ApplicationFolderName = "VoiceAssistent";
    private const string PerUserAppFolderName = "App";
    private static readonly TimeSpan ReleaseCheckTimeout = TimeSpan.FromSeconds(10);

    public static Version CurrentVersion { get; } =
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);

    public static bool IsSupported =>
        Environment.ProcessPath is not null
        && Assembly.GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(attribute => attribute.Key == SelfUpdatingMetadataKey && bool.TryParse(attribute.Value, out var enabled) && enabled);

    private static readonly string PerUserExecutablePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        ApplicationFolderName,
        PerUserAppFolderName,
        ExecutableFileName);

    private static string ExecutablePath => Environment.ProcessPath!;

    public static void Start(string executablePath) =>
        Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = false });

    public static void RemoveReplacedExecutables()
    {
        ExecutableReplacer.DeleteBackupUnlessInUse(ExecutablePath);
        ExecutableReplacer.DeleteBackupUnlessInUse(PerUserExecutablePath);
    }

    public static string? FindNewerPerUserCopy()
    {
        if (IsSamePath(ExecutablePath, PerUserExecutablePath) || !File.Exists(PerUserExecutablePath))
        {
            return null;
        }

        var fileVersion = FileVersionInfo.GetVersionInfo(PerUserExecutablePath).FileVersion;
        return Version.TryParse(fileVersion, out var perUserVersion) && ReleaseParser.IsNewer(perUserVersion, CurrentVersion)
            ? PerUserExecutablePath
            : null;
    }

    public static async Task<ReleaseInfo?> FindNewerReleaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var httpClient = new HttpClient { Timeout = ReleaseCheckTimeout };
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUrl);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue(ClientName, CurrentVersion.ToString()));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(GitHubJsonMediaType));

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var release = ReleaseParser.Parse(
                await response.Content.ReadAsStringAsync(cancellationToken),
                ExecutableFileName);

            return release is not null && ReleaseParser.IsNewer(release.Version, CurrentVersion) ? release : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            throw new UpdateException($"Checking for updates failed: {exception.Message}", exception);
        }
    }

    public static async Task<string> InstallAsync(
        ReleaseInfo release,
        IProgress<int> downloadPercent,
        CancellationToken cancellationToken)
    {
        var targetPath = ChooseInstallPath();
        var downloadPath = targetPath + DownloadExtension;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            await DownloadAsync(release.DownloadUrl, downloadPath, downloadPercent, cancellationToken);
            await VerifyAsync(downloadPath, release.Sha256, cancellationToken);
            ExecutableReplacer.Replace(targetPath, downloadPath);
            return targetPath;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            throw new UpdateException($"Installing version {release.Version} failed: {exception.Message}", exception);
        }
        finally
        {
            File.Delete(downloadPath);
        }
    }

    private static string ChooseInstallPath() =>
        FolderAccess.CanWrite(Path.GetDirectoryName(ExecutablePath)!) ? ExecutablePath : PerUserExecutablePath;

    private static bool IsSamePath(string first, string second) =>
        string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);

    private static async Task DownloadAsync(
        Uri downloadUrl,
        string downloadPath,
        IProgress<int> downloadPercent,
        CancellationToken cancellationToken)
    {
        using var downloadClient = new ProgressDownloadClient();
        await using var source = await downloadClient.HttpClient.GetStreamAsync(downloadUrl, cancellationToken);
        await using var target = File.Create(downloadPath);
        await downloadClient.CopyAsync(source, target, downloadPercent, cancellationToken);
    }

    private static async Task VerifyAsync(string downloadPath, string expectedSha256, CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(downloadPath);
        var actualSha256 = Convert.ToHexString(await SHA256.HashDataAsync(file, cancellationToken));
        if (!actualSha256.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new UpdateException("The downloaded update is damaged or was changed, so it was not installed.");
        }
    }
}
