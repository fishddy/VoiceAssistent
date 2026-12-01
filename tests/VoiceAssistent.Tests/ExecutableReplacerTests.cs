using System.IO;
using VoiceAssistent.Updates;

namespace VoiceAssistent.Tests;

public sealed class ExecutableReplacerTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("VoiceAssistentTests").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void Replace_MovesNewFileInPlaceAndKeepsBackup()
    {
        var executable = WriteFile("App.exe", "old");
        var download = WriteFile("App.exe.download", "new");

        ExecutableReplacer.Replace(executable, download);

        Assert.Equal("new", File.ReadAllText(executable));
        Assert.Equal("old", File.ReadAllText(executable + ".old"));
        Assert.False(File.Exists(download));
    }

    [Fact]
    public void Replace_NoExistingExecutable_MovesNewFileInPlace()
    {
        var executable = Path.Combine(_directory, "App.exe");
        var download = WriteFile("App.exe.download", "new");

        ExecutableReplacer.Replace(executable, download);

        Assert.Equal("new", File.ReadAllText(executable));
        Assert.False(File.Exists(executable + ".old"));
    }

    [Fact]
    public void Replace_MissingDownload_RestoresOriginal()
    {
        var executable = WriteFile("App.exe", "old");

        Assert.ThrowsAny<IOException>(() => ExecutableReplacer.Replace(executable, Path.Combine(_directory, "missing")));

        Assert.Equal("old", File.ReadAllText(executable));
        Assert.False(File.Exists(executable + ".old"));
    }

    [Fact]
    public void DeleteBackupUnlessInUse_RemovesBackup()
    {
        var executable = WriteFile("App.exe", "new");
        WriteFile("App.exe.old", "old");

        ExecutableReplacer.DeleteBackupUnlessInUse(executable);

        Assert.False(File.Exists(executable + ".old"));
    }

    [Fact]
    public void DeleteBackupUnlessInUse_LockedBackup_LeavesItForLater()
    {
        var executable = WriteFile("App.exe", "new");
        var backup = WriteFile("App.exe.old", "old");

        using (File.Open(backup, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            ExecutableReplacer.DeleteBackupUnlessInUse(executable);
        }

        Assert.True(File.Exists(backup));
    }

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }
}
