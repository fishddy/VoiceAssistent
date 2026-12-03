using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using VoiceAssistent.Chat;
using VoiceAssistent.Configuration;

namespace VoiceAssistent.Overlay;

public partial class OverlayWindow : Window
{
    private const string ListeningStatus = "Listening…";
    private const string WaitingStatus = "Waiting for ChatGPT…";
    private const string ErrorStatus = "Something went wrong";
    private const double IdleDotOpacity = 0.4;
    private const double DimmedPulseOpacity = 0.25;

    private static readonly Duration PulseDuration = new(TimeSpan.FromMilliseconds(700));

    private readonly OverlaySettings _settings;
    private readonly string _followUpStatus;
    private readonly ObservableCollection<ConversationExchange> _exchanges = [];

    public OverlayWindow(OverlaySettings settings, string followUpPhrase)
    {
        _settings = settings;
        _followUpStatus = $"Say \"{followUpPhrase}\" to ask more";
        InitializeComponent();
        ApplyAppearance();
        ExchangeList.ItemsSource = _exchanges;

        SourceInitialized += (_, _) => NativeWindowStyles.MakeNonActivatingToolWindow(this);
        SizeChanged += (_, _) => PositionOnPrimaryScreen();
        ConversationPanel.SizeChanged += (_, _) => ConversationScroller.ScrollToEnd();
    }

    public void ShowListening()
    {
        _exchanges.Clear();
        ShowDraft(string.Empty, string.Empty);

        if (!IsVisible)
        {
            Show();
        }

        PositionOnPrimaryScreen();
    }

    public void ShowDraft(string finalText, string partialText)
    {
        ShowStatus(ListeningStatus, isListening: true);
        FinalRun.Text = finalText;
        PartialRun.Text = finalText.Length > 0 && partialText.Length > 0 ? " " + partialText : partialText;
        DraftText.Visibility = finalText.Length > 0 || partialText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public ConversationExchange AddExchange(string question)
    {
        var exchange = new ConversationExchange(question);
        _exchanges.Add(exchange);
        ShowDraft(string.Empty, string.Empty);
        ShowStatus(WaitingStatus, isListening: false);
        return exchange;
    }

    public void ShowFollowUpHint() => ShowStatus(_followUpStatus, isListening: false);

    public void ShowError(string message)
    {
        ShowStatus(ErrorStatus, isListening: false);
        FinalRun.Text = message;
        PartialRun.Text = string.Empty;
        DraftText.Visibility = Visibility.Visible;
    }

    private void ShowStatus(string status, bool isListening)
    {
        StatusText.Text = status;
        if (isListening)
        {
            StartPulsingDot();
        }
        else
        {
            StopPulsingDot();
        }
    }

    private void StartPulsingDot()
    {
        if (StatusDot.HasAnimatedProperties)
        {
            return;
        }

        var pulse = new DoubleAnimation(1, DimmedPulseOpacity, PulseDuration)
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        StatusDot.BeginAnimation(OpacityProperty, pulse);
    }

    private void StopPulsingDot()
    {
        StatusDot.BeginAnimation(OpacityProperty, null);
        StatusDot.Opacity = IdleDotOpacity;
    }

    private void ApplyAppearance()
    {
        Width = _settings.Width;
        ConversationScroller.MaxHeight = _settings.MaxHeight;
        ConversationScroller.FontSize = _settings.FontSize;
        Container.CornerRadius = new CornerRadius(_settings.CornerRadius);
        Container.Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x1F, 0x1E))
        {
            Opacity = _settings.BackgroundOpacity
        };
    }

    private void PositionOnPrimaryScreen()
    {
        var topLeft = OverlayPlacement.CalculateTopLeft(
            SystemParameters.WorkArea,
            new Size(ActualWidth, ActualHeight),
            _settings.Corner,
            _settings.Margin);

        Left = topLeft.X;
        Top = topLeft.Y;
    }
}
