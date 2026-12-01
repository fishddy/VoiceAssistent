using NAudio.Wave;
using VoiceAssistent.Audio;

namespace VoiceAssistent.Voice;

public static class AudioPlayback
{
    private const int BitsPerSample = 16;
    private const int MonoChannels = 1;

    public static async Task PlayAsync(float[] samples, int sampleRate, CancellationToken cancellationToken)
    {
        var pcm = AudioSamples.ToPcm16(samples);
        using var source = new RawSourceWaveStream(pcm, 0, pcm.Length, new WaveFormat(sampleRate, BitsPerSample, MonoChannels));
        using var output = new WaveOut();
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        output.PlaybackStopped += (_, e) =>
        {
            if (e.Exception is null)
            {
                stopped.TrySetResult();
            }
            else
            {
                stopped.TrySetException(e.Exception);
            }
        };

        output.Init(source);
        output.Play();
        using (cancellationToken.Register(output.Stop))
        {
            await stopped.Task;
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
