using System.IO;
using VoiceAssistent.Updates;

namespace VoiceAssistent.Tests;

public sealed class FolderAccessTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("VoiceAssistentTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void CanWrite_WritableFolder_ReturnsTrueAndLeavesNoFile()
    {
        Assert.True(FolderAccess.CanWrite(_directory));
        Assert.Empty(Directory.GetFileSystemEntries(_directory));
    }

    [Fact]
    public void CanWrite_MissingFolder_ReturnsFalse()
    {
        Assert.False(FolderAccess.CanWrite(Path.Combine(_directory, "missing")));
    }
}
