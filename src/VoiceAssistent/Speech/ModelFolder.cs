using System.IO;

namespace VoiceAssistent.Speech;

public static class ModelFolder
{
    private const string ApplicationFolderName = "VoiceAssistent";
    private const string ModelFolderName = "Models";

    public static string Path { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        ApplicationFolderName,
        ModelFolderName);
}
