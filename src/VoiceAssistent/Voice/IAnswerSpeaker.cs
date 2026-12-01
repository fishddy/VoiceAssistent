namespace VoiceAssistent.Voice;

public interface IAnswerSpeaker
{
    Task SpeakAsync(string answer, CancellationToken cancellationToken);
}
