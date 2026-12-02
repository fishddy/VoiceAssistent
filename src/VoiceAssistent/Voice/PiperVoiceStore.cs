using System.Formats.Tar;
using System.IO;
using System.Net.Http;
using ICSharpCode.SharpZipLib.BZip2;
using VoiceAssistent.Speech;

namespace VoiceAssistent.Voice;

public static class PiperVoiceStore
{
    private const string VoiceFolderName = "Voices";
    private const string ExtractionFolderName = ".extracting";
    private const string ArchiveExtension = ".tar.bz2";
    private const string PartialDownloadExtension = ".part";
    private const int MoveAttempts = 20;
    private const string ReleaseUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/";

    private static readonly TimeSpan MoveRetryDelay = TimeSpan.FromMilliseconds(500);
    private static readonly string VoiceDirectory = Path.Combine(ModelFolder.Path, VoiceFolderName);

    public static bool IsDownloaded(PiperVoice voice) => Directory.Exists(GetVoicePath(voice));

    public static async Task<string> EnsureDownloadedAsync(
        PiperVoice voice,
        IProgress<int> downloadPercent,
        CancellationToken cancellationToken)
    {
        var voicePath = GetVoicePath(voice);
        if (Directory.Exists(voicePath))
        {
            return voicePath;
        }

        Directory.CreateDirectory(VoiceDirectory);
        var archivePath = Path.Combine(VoiceDirectory, voice.Name + ArchiveExtension + PartialDownloadExtension);
        try
        {
            await DownloadArchiveAsync(voice, archivePath, downloadPercent, cancellationToken);
            await ExtractAsync(voice, archivePath, voicePath, cancellationToken);
            return voicePath;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or BZip2Exception)
        {
            throw new SpeechSetupException($"Downloading the voice for spoken answers failed: {exception.Message}", exception);
        }
        finally
        {
            File.Delete(archivePath);
        }
    }

    private static string GetVoicePath(PiperVoice voice) => Path.Combine(VoiceDirectory, voice.Name);

    private static async Task DownloadArchiveAsync(
        PiperVoice voice,
        string archivePath,
        IProgress<int> downloadPercent,
        CancellationToken cancellationToken)
    {
        using var downloadClient = new ProgressDownloadClient();
        await using var source = await downloadClient.HttpClient.GetStreamAsync(
            ReleaseUrl + voice.Name + ArchiveExtension,
            cancellationToken);
        await using var target = File.Create(archivePath);
        await downloadClient.CopyAsync(source, target, downloadPercent, cancellationToken);
    }

    private static async Task ExtractAsync(
        PiperVoice voice,
        string archivePath,
        string voicePath,
        CancellationToken cancellationToken)
    {
        var extractionPath = Path.Combine(VoiceDirectory, ExtractionFolderName);
        if (Directory.Exists(extractionPath))
        {
            Directory.Delete(extractionPath, recursive: true);
        }

        Directory.CreateDirectory(extractionPath);
        await using (var archive = File.OpenRead(archivePath))
        await using (var decompressed = new BZip2InputStream(archive))
        {
            await TarFile.ExtractToDirectoryAsync(decompressed, extractionPath, overwriteFiles: true, cancellationToken);
        }

        await DirectoryMover.MoveAsync(
            Path.Combine(extractionPath, voice.Name),
            voicePath,
            MoveAttempts,
            MoveRetryDelay,
            cancellationToken);
        Directory.Delete(extractionPath, recursive: true);
    }
}
