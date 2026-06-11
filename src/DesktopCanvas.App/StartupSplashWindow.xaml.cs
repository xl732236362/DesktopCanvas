using System.Windows;
using System.Windows.Media.Animation;

namespace DesktopCanvas.App;

public partial class StartupSplashWindow : Window
{
    public StartupSplashWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Resources["SpinnerAnimation"] is Storyboard storyboard)
        {
            storyboard.Begin(this, isControllable: false);
        }
    }
}
