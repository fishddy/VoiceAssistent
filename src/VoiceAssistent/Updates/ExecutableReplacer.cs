using System.IO;

namespace VoiceAssistent.Updates;

public static class ExecutableReplacer
{
    private const string BackupExtension = ".old";

    public static void Replace(string executablePath, string newExecutablePath)
    {
        if (!File.Exists(executablePath))
        {
            File.Move(newExecutablePath, executablePath);
            return;
        }

        var backupPath = GetBackupPath(executablePath);
        File.Move(executablePath, backupPath, overwrite: true);
        try
        {
            File.Move(newExecutablePath, executablePath);
        }
        catch (IOException)
        {
            File.Move(backupPath, executablePath);
            throw;
        }
    }

    public static void DeleteBackupUnlessInUse(string executablePath)
    {
        try
        {
            File.Delete(GetBackupPath(executablePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string GetBackupPath(string executablePath) => executablePath + BackupExtension;
}
