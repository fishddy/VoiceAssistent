using System.Windows.Threading;
using VoiceAssistent.Chat;
using VoiceAssistent.Overlay;
using VoiceAssistent.Speech;
using VoiceAssistent.Voice;

namespace VoiceAssistent;

public sealed class AssistantController : IDisposable
{
    private readonly WakePhraseListener _wakePhraseListener;
    private readonly WakePhraseVerifier _wakePhraseVerifier;
    private readonly DictationSession _dictation;
    private readonly OverlayWindow _overlay;
    private readonly ClosePhraseDetector _closePhraseDetector;
    private readonly FollowUpPhraseFinder _followUpPhraseFinder;
    private readonly IChatAssistant _chat;
    private readonly IAnswerSpeaker _answerSpeaker;
    private readonly UtteranceBatcher _batcher;
    private readonly Dispatcher _dispatcher;
    private readonly TranscriptBuffer _pendingText = new();
    private Conversation? _conversation;

    public AssistantController(
        WakePhraseListener wakePhraseListener,
        WakePhraseVerifier wakePhraseVerifier,
        DictationSession dictation,
        OverlayWindow overlay,
        ClosePhraseDetector closePhraseDetector,
        FollowUpPhraseFinder followUpPhraseFinder,
        IChatAssistant chat,
        IAnswerSpeaker answerSpeaker,
        UtteranceBatcher batcher,
        Dispatcher dispatcher)
    {
        _wakePhraseListener = wakePhraseListener;
        _wakePhraseVerifier = wakePhraseVerifier;
        _dictation = dictation;
        _overlay = overlay;
        _closePhraseDetector = closePhraseDetector;
        _followUpPhraseFinder = followUpPhraseFinder;
        _chat = chat;
        _answerSpeaker = answerSpeaker;
        _batcher = batcher;
        _dispatcher = dispatcher;

        _wakePhraseListener.WakePhraseDetected += OnWakePhraseDetected;
        _dictation.SpeechStarted += OnSpeechStarted;
        _dictation.SpeechEnded += OnSpeechEnded;
        _dictation.PartialTranscriptReceived += OnPartialTranscriptReceived;
        _dictation.FinalTranscriptReceived += OnFinalTranscriptReceived;
        _dictation.TranscriptionFailed += OnTranscriptionFailed;
        _batcher.BatchReady += OnBatchReady;
    }

    public void ShowError(string message) => _dispatcher.InvokeAsync(() =>
    {
        BeginConversation();
        _overlay.ShowError(message);
    });

    public void Dispose()
    {
        _conversation?.Cancel();
        _wakePhraseListener.WakePhraseDetected -= OnWakePhraseDetected;
        _dictation.SpeechStarted -= OnSpeechStarted;
        _dictation.SpeechEnded -= OnSpeechEnded;
        _dictation.PartialTranscriptReceived -= OnPartialTranscriptReceived;
        _dictation.FinalTranscriptReceived -= OnFinalTranscriptReceived;
        _dictation.TranscriptionFailed -= OnTranscriptionFailed;
        _batcher.BatchReady -= OnBatchReady;
        _overlay.Close();
    }

    private void OnWakePhraseDetected(object? sender, float[] samples) => _ = ConfirmWakePhraseAsync(samples);

    private async Task ConfirmWakePhraseAsync(float[] samples)
    {
        try
        {
            if (await _wakePhraseVerifier.IsWakePhraseAsync(samples))
            {
                await _dispatcher.InvokeAsync(BeginConversation);
            }
        }
        catch (Exception exception)
        {
            ShowError($"Checking the wake phrase failed: {exception.Message}");
        }
    }

    private void OnSpeechStarted(object? sender, EventArgs e) => _batcher.SpeechStarted();

    private void OnSpeechEnded(object? sender, EventArgs e) => _batcher.SpeechEnded();

    private void OnPartialTranscriptReceived(object? sender, string partialText) => _dispatcher.InvokeAsync(() =>
    {
        if (IsCollectingQuestion)
        {
            _overlay.ShowDraft(_pendingText.Text, partialText);
        }
    });

    private void OnFinalTranscriptReceived(object? sender, string finalText) => _dispatcher.InvokeAsync(() =>
    {
        if (_closePhraseDetector.EndsWithClosePhrase(finalText))
        {
            EndConversation();
            return;
        }

        if (_conversation is { IsAnswered: true } && _followUpPhraseFinder.TryFind(finalText, out var textAfterFollowUpPhrase))
        {
            BeginFollowUpQuestion();
            AddToQuestion(textAfterFollowUpPhrase);
            return;
        }

        if (IsCollectingQuestion)
        {
            AddToQuestion(finalText);
        }
    });

    private void AddToQuestion(string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        _pendingText.Append(text);
        _overlay.ShowDraft(_pendingText.Text, string.Empty);
        _batcher.TextAdded();
    }

    private void OnTranscriptionFailed(object? sender, string message) =>
        _dispatcher.InvokeAsync(() => _overlay.ShowError(message));

    private void OnAnswered() => _dispatcher.InvokeAsync(() =>
    {
        if (_conversation is { IsAnswered: true })
        {
            _overlay.ShowFollowUpHint();
        }
    });

    private void OnSpeakingFailed(string message) => _dispatcher.InvokeAsync(() => _overlay.ShowError(message));

    private void OnBatchReady(object? sender, EventArgs e) => _dispatcher.InvokeAsync(SubmitQuestion);

    private bool IsCollectingQuestion => _conversation is { IsCollectingQuestion: true };

    private void BeginConversation()
    {
        if (_conversation is not null)
        {
            return;
        }

        _conversation = new Conversation(_chat, _answerSpeaker, OnAnswered, OnSpeakingFailed);
        _wakePhraseListener.Pause();
        _pendingText.Clear();
        _batcher.Reset();
        _overlay.ShowListening();
        _dictation.Start();
    }

    private void BeginFollowUpQuestion()
    {
        _conversation!.CollectFollowUpQuestion();
        _pendingText.Clear();
        _batcher.Reset();
        _overlay.ShowDraft(string.Empty, string.Empty);
    }

    private void EndConversation()
    {
        _conversation?.Cancel();
        _conversation = null;
        _batcher.Reset();
        _pendingText.Clear();
        _dictation.Stop();
        _overlay.Hide();
        _wakePhraseListener.Resume();
    }

    private void SubmitQuestion()
    {
        var question = _pendingText.Text;
        if (!IsCollectingQuestion || question.Length == 0)
        {
            return;
        }

        _pendingText.Clear();
        _batcher.Reset();
        _conversation!.Ask(_overlay.AddExchange(question));
    }

    private sealed class Conversation
    {
        private readonly CancellationTokenSource _cancellation = new();
        private readonly IAnswerSpeaker _answerSpeaker;
        private readonly Action _reportAnswered;
        private readonly Action<string> _reportSpeakingFailure;
        private readonly Task<ChatStart> _start;
        private Task _answer = Task.CompletedTask;
        private CancellationTokenSource? _speaking;

        public Conversation(
            IChatAssistant chat,
            IAnswerSpeaker answerSpeaker,
            Action reportAnswered,
            Action<string> reportSpeakingFailure)
        {
            _answerSpeaker = answerSpeaker;
            _reportAnswered = reportAnswered;
            _reportSpeakingFailure = reportSpeakingFailure;
            _start = StartAsync(chat, _cancellation.Token);
        }

        public bool IsCollectingQuestion { get; private set; } = true;

        public bool IsAnswered { get; private set; }

        public void Ask(ConversationExchange exchange)
        {
            IsCollectingQuestion = false;
            IsAnswered = false;
            exchange.WaitForAnswer();
            _answer = AnswerAsync(exchange);
        }

        public void CollectFollowUpQuestion()
        {
            _speaking?.Cancel();
            IsAnswered = false;
            IsCollectingQuestion = true;
        }

        public void Cancel()
        {
            _cancellation.Cancel();
            _ = ReleaseChatWhenIdleAsync();
        }

        private static async Task<ChatStart> StartAsync(IChatAssistant chat, CancellationToken cancellationToken)
        {
            try
            {
                return new ChatStart(await chat.StartConversationAsync(cancellationToken), Error: null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return ChatStart.Cancelled;
            }
            catch (ChatUnavailableException exception)
            {
                return new ChatStart(Chat: null, exception.Message);
            }
            catch (Exception exception)
            {
                return new ChatStart(Chat: null, $"ChatGPT could not be opened: {exception.Message}");
            }
        }

        private async Task AnswerAsync(ConversationExchange exchange)
        {
            var answer = await ReceiveAnswerAsync(exchange);
            IsAnswered = true;
            _reportAnswered();
            if (answer is not null)
            {
                await SpeakAsync(answer);
            }
        }

        private async Task<string?> ReceiveAnswerAsync(ConversationExchange exchange)
        {
            var cancellationToken = _cancellation.Token;
            var start = await _start;
            if (start.Chat is null)
            {
                exchange.FailAnswer(start.Error ?? "ChatGPT is not available.");
                return null;
            }

            try
            {
                var answer = await start.Chat.AskAsync(exchange.Question, exchange.UpdateAnswer, cancellationToken);
                exchange.CompleteAnswer(answer);
                return answer;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (ChatUnavailableException exception)
            {
                exchange.FailAnswer(exception.Message);
            }
            catch (Exception exception)
            {
                exchange.FailAnswer($"ChatGPT failed: {exception.Message}");
            }

            return null;
        }

        private async Task SpeakAsync(string answer)
        {
            using var speaking = CancellationTokenSource.CreateLinkedTokenSource(_cancellation.Token);
            _speaking = speaking;
            try
            {
                await _answerSpeaker.SpeakAsync(answer, speaking.Token);
            }
            catch (OperationCanceledException) when (speaking.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                _reportSpeakingFailure($"Reading the answer aloud failed: {exception.Message}");
            }
            finally
            {
                if (_speaking == speaking)
                {
                    _speaking = null;
                }
            }
        }

        private async Task ReleaseChatWhenIdleAsync()
        {
            var start = await _start;
            await _answer;
            start.Chat?.Dispose();
        }

        private sealed record ChatStart(IChatConversation? Chat, string? Error)
        {
            public static ChatStart Cancelled { get; } = new(Chat: null, Error: null);
        }
    }
}
