using System.IO;
using VoiceAssistent.Voice;

namespace VoiceAssistent.Tests;

public sealed class DirectoryMoverTests : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(50);

    private readonly string _directory = Directory.CreateTempSubdirectory("VoiceAssistentTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task MoveAsync_FileBrieflyInUse_RetriesUntilItSucceeds()
    {
        var source = CreateSourceWithFile(out var lockedFile);
        var target = Path.Combine(_directory, "target");
        var fileLock = File.Open(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None);
        _ = Task.Delay(TimeSpan.FromMilliseconds(200)).ContinueWith(_ => fileLock.Dispose());

        await DirectoryMover.MoveAsync(source, target, attempts: 40, RetryDelay, CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(target, "model.onnx")));
        Assert.False(Directory.Exists(source));
    }

    [Fact]
    public async Task MoveAsync_FileStaysInUse_ThrowsAfterLastAttempt()
    {
        var source = CreateSourceWithFile(out var lockedFile);
        using var fileLock = File.Open(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None);

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            DirectoryMover.MoveAsync(source, Path.Combine(_directory, "target"), attempts: 3, RetryDelay, CancellationToken.None));

        Assert.True(exception is IOException or UnauthorizedAccessException);
        Assert.True(Directory.Exists(source));
    }

    private string CreateSourceWithFile(out string filePath)
    {
        var source = Directory.CreateDirectory(Path.Combine(_directory, "source")).FullName;
        filePath = Path.Combine(source, "model.onnx");
        File.WriteAllText(filePath, "model");
        return source;
    }
}
