using System.IO;

namespace VoiceAssistent.Updates;

public static class FolderAccess
{
    private const int MinimumBufferSize = 1;

    public static bool CanWrite(string directory)
    {
        try
        {
            using var probe = File.Create(
                Path.Combine(directory, Path.GetRandomFileName()),
                MinimumBufferSize,
                FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
