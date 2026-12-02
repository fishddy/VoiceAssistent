using System.IO;

namespace VoiceAssistent.Voice;

public static class DirectoryMover
{
    public static async Task MoveAsync(
        string sourcePath,
        string targetPath,
        int attempts,
        TimeSpan delayBetweenAttempts,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(sourcePath, targetPath);
                return;
            }
            catch (Exception exception) when ((exception is IOException or UnauthorizedAccessException) && attempt < attempts)
            {
                await Task.Delay(delayBetweenAttempts, cancellationToken);
            }
        }
    }
}
