using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DesktopCanvas.App;

public partial class OperationFeedbackWindow : Window
{
    private readonly DispatcherTimer _closeTimer;

    public OperationFeedbackWindow(string message)
    {
        InitializeComponent();
        MessageText.Text = message;

        _closeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2.6)
        };
        _closeTimer.Tick += OnCloseTimerTick;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Resources["PulseAnimation"] is Storyboard storyboard)
        {
            storyboard.Begin(this, isControllable: false);
        }

        Activate();
        _closeTimer.Start();
    }

    private void OnCloseTimerTick(object? sender, EventArgs e)
    {
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _closeTimer.Stop();
        _closeTimer.Tick -= OnCloseTimerTick;
        Loaded -= OnLoaded;
        Closed -= OnClosed;
    }
}
