namespace VoiceAssistent.Voice;

public sealed class SilentAnswerSpeaker : IAnswerSpeaker
{
    public static SilentAnswerSpeaker Instance { get; } = new();

    private SilentAnswerSpeaker()
    {
    }

    public Task SpeakAsync(string answer, CancellationToken cancellationToken) => Task.CompletedTask;
}
