using System.Globalization;
using System.Windows.Threading;
using VoiceAssistent.Audio;
using VoiceAssistent.Chat;
using VoiceAssistent.Configuration;
using VoiceAssistent.Overlay;
using VoiceAssistent.Speech;
using VoiceAssistent.Voice;

namespace VoiceAssistent;

public sealed class AssistantPipeline : IAsyncDisposable
{
    private const string GermanLanguageCode = "de";

    private WhisperTranscriber? _transcriber;
    private DictationSession? _dictation;
    private WakePhraseVerifier? _wakePhraseVerifier;
    private PiperAnswerSpeaker? _answerSpeaker;
    private MicrophoneCapture? _capture;
    private BlockingAudioStream? _wakePhraseAudio;
    private WakePhraseListener? _wakePhraseListener;
    private UtteranceBatcher? _batcher;
    private AssistantController? _controller;

    private AssistantPipeline()
    {
    }

    public string InputDeviceName => _capture?.DeviceName ?? string.Empty;

    public static bool HasDownloadedModels(SpeechSettings settings) =>
        WhisperModelStore.IsDownloaded(settings.TranscriptionModel)
        && PiperVoiceCatalog.Selected(settings).All(PiperVoiceStore.IsDownloaded);

    public static async Task<AssistantPipeline> StartAsync(
        AssistantSettings settings,
        IChatPageProvider chatPages,
        Dispatcher dispatcher,
        IProgress<int> modelDownloadPercent)
    {
        var pipeline = new AssistantPipeline();
        try
        {
            await pipeline.BuildAsync(settings, chatPages, dispatcher, modelDownloadPercent);
            return pipeline;
        }
        catch
        {
            await pipeline.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_wakePhraseVerifier is not null)
        {
            await _wakePhraseVerifier.DisposeAsync();
        }

        _controller?.Dispose();
        _answerSpeaker?.Dispose();
        _batcher?.Dispose();
        _capture?.Dispose();
        _wakePhraseAudio?.Complete();
        _wakePhraseListener?.Dispose();
        _wakePhraseAudio?.Dispose();

        if (_dictation is not null)
        {
            await _dictation.DisposeAsync();
        }

        if (_transcriber is not null)
        {
            await _transcriber.DisposeAsync();
        }
    }

    private static string ResolveTranscriptionLanguage(SpeechSettings settings) =>
        settings.TranscriptionLanguage ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    private static SpokenLanguage ResolveFallbackAnswerLanguage(SpeechSettings settings) =>
        ResolveTranscriptionLanguage(settings) == GermanLanguageCode ? SpokenLanguage.German : SpokenLanguage.English;

    private static async Task<PiperAnswerSpeaker?> LoadAnswerSpeakerAsync(
        SpeechSettings settings,
        IProgress<int> downloadPercent)
    {
        var voices = PiperVoiceCatalog.Selected(settings);
        if (voices.Count == 0)
        {
            return null;
        }

        var voiceDirectories = new Dictionary<PiperVoice, string>();
        foreach (var voice in voices)
        {
            voiceDirectories[voice] = await PiperVoiceStore.EnsureDownloadedAsync(voice, downloadPercent, CancellationToken.None);
        }

        return await PiperAnswerSpeaker.LoadAsync(
            voiceDirectories,
            ResolveFallbackAnswerLanguage(settings),
            settings.AnswerVolume);
    }

    private async Task BuildAsync(
        AssistantSettings settings,
        IChatPageProvider chatPages,
        Dispatcher dispatcher,
        IProgress<int> modelDownloadPercent)
    {
        var modelPath = await WhisperModelStore.EnsureDownloadedAsync(
            settings.Speech.TranscriptionModel,
            modelDownloadPercent,
            CancellationToken.None);
        _transcriber = await WhisperTranscriber.LoadAsync(
            modelPath,
            ResolveTranscriptionLanguage(settings.Speech),
            MicrophoneCapture.SampleRate);
        _dictation = new DictationSession(_transcriber, MicrophoneCapture.SampleRate);
        _wakePhraseVerifier = new WakePhraseVerifier(_transcriber, settings.Speech.WakePhrases);
        _answerSpeaker = await LoadAnswerSpeakerAsync(settings.Speech, modelDownloadPercent);

        _wakePhraseListener = new WakePhraseListener(settings.Speech);
        _wakePhraseAudio = new BlockingAudioStream();
        _capture = new MicrophoneCapture(AudioDeviceCatalog.OpenInputDevice(settings.Audio.InputDeviceId));
        _batcher = new UtteranceBatcher(settings.Chat.SendAfterPause, TimeProvider.System);
        _controller = new AssistantController(
            _wakePhraseListener,
            _wakePhraseVerifier,
            _dictation,
            new OverlayWindow(settings.Overlay, settings.Speech.FollowUpPhrases[0]),
            new ClosePhraseDetector(settings.Speech.ClosePhrases),
            new FollowUpPhraseFinder(settings.Speech.FollowUpPhrases),
            new ChatGptWebAssistant(chatPages, settings.Chat.Instructions, ChatGptTimings.Default),
            (IAnswerSpeaker?)_answerSpeaker ?? SilentAnswerSpeaker.Instance,
            _batcher,
            dispatcher);

        _capture.SamplesAvailable += OnSamplesAvailable;
        _capture.Failed += OnCaptureFailed;
        _wakePhraseListener.Start(_wakePhraseAudio, MicrophoneCapture.SampleRate);
        _capture.Start();
    }

    private void OnSamplesAvailable(object? sender, float[] samples)
    {
        _wakePhraseAudio!.Append(AudioSamples.ToPcm16(samples));
        _dictation!.AcceptSamples(samples);
    }

    private void OnCaptureFailed(object? sender, Exception exception) =>
        _controller!.ShowError($"The microphone stopped working: {exception.Message}");
}
