using System.IO;
using SherpaOnnx;
using VoiceAssistent.Audio;
using VoiceAssistent.Speech;

namespace VoiceAssistent.Voice;

public sealed class PiperAnswerSpeaker : IAnswerSpeaker, IDisposable
{
    private const int SynthesisThreads = 2;
    private const string CpuProvider = "cpu";
    private const string ModelFileExtension = ".onnx";
    private const string TokensFileName = "tokens.txt";
    private const string PhonemeDataFolderName = "espeak-ng-data";
    private const float NormalSpeed = 1f;
    private const int SingleSpeakerId = 0;

    private readonly IReadOnlyDictionary<SpokenLanguage, OfflineTts> _voices;
    private readonly SpokenLanguage _fallbackLanguage;
    private readonly float _volume;
    private readonly Lock _synthesisLock = new();
    private bool _disposed;

    private PiperAnswerSpeaker(
        IReadOnlyDictionary<SpokenLanguage, OfflineTts> voices,
        SpokenLanguage fallbackLanguage,
        float volume)
    {
        _voices = voices;
        _fallbackLanguage = fallbackLanguage;
        _volume = volume;
    }

    public static Task<PiperAnswerSpeaker> LoadAsync(
        IReadOnlyDictionary<PiperVoice, string> voiceDirectories,
        SpokenLanguage fallbackLanguage,
        float volume) =>
        Task.Run(() => new PiperAnswerSpeaker(
            voiceDirectories.ToDictionary(entry => entry.Key.Language, entry => Load(entry.Value)),
            fallbackLanguage,
            volume));

    public async Task SpeakAsync(string answer, CancellationToken cancellationToken)
    {
        var text = SpokenText.From(answer);
        if (text.Length == 0)
        {
            return;
        }

        var speech = await Task.Run(() => Synthesize(text), cancellationToken);
        if (speech.Samples.Length > 0)
        {
            await AudioPlayback.PlayAsync(AudioSamples.Scale(speech.Samples, _volume), speech.SampleRate, cancellationToken);
        }
    }

    public void Dispose()
    {
        lock (_synthesisLock)
        {
            _disposed = true;
            foreach (var voice in _voices.Values)
            {
                voice.Dispose();
            }
        }
    }

    private static OfflineTts Load(string voiceDirectory)
    {
        var config = new OfflineTtsConfig();
        config.Model.Vits.Model = FindModelFile(voiceDirectory);
        config.Model.Vits.Tokens = Path.Combine(voiceDirectory, TokensFileName);
        config.Model.Vits.DataDir = Path.Combine(voiceDirectory, PhonemeDataFolderName);
        config.Model.NumThreads = SynthesisThreads;
        config.Model.Provider = CpuProvider;
        return new OfflineTts(config);
    }

    private static string FindModelFile(string voiceDirectory)
    {
        var modelFiles = Directory.GetFiles(voiceDirectory)
            .Where(path => path.EndsWith(ModelFileExtension, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (modelFiles.Count != 1)
        {
            throw new SpeechSetupException($"The voice in {voiceDirectory} has no single model file. Delete the folder to download it again.");
        }

        return modelFiles[0];
    }

    private SynthesizedSpeech Synthesize(string text)
    {
        lock (_synthesisLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var audio = ChooseVoice(text).Generate(text, NormalSpeed, SingleSpeakerId);
            try
            {
                return new SynthesizedSpeech(audio.Samples, audio.SampleRate);
            }
            finally
            {
                audio.Dispose();
            }
        }
    }

    private OfflineTts ChooseVoice(string text)
    {
        if (_voices.Count == 1)
        {
            return _voices.Values.Single();
        }

        var language = SpokenLanguageGuesser.Guess(text, _fallbackLanguage);
        return _voices.TryGetValue(language, out var voice) ? voice : _voices.Values.First();
    }

    private sealed record SynthesizedSpeech(float[] Samples, int SampleRate);
}
