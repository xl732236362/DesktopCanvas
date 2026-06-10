using System.Windows;
using DesktopCanvas.App.ViewModels;

namespace DesktopCanvas.App;

public partial class MainWindow : Window
{
    private readonly CanvasWorkspaceViewModel _workspace;

    public MainWindow(CanvasWorkspaceViewModel workspace)
    {
        InitializeComponent();
        _workspace = workspace;
        DataContext = workspace;
        Loaded += OnLoaded;
        SizeChanged += OnSizeChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        _workspace.SetWorkspaceSize(Width, Height);
        await _workspace.LoadAsync();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _workspace.SetWorkspaceSize(e.NewSize.Width, e.NewSize.Height);
    }
}
