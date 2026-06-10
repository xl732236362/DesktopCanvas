using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;

namespace DesktopCanvas.App;

public partial class MainWindow : Window
{
    private readonly CanvasWorkspaceViewModel _workspace;
    private readonly DesktopHostService _desktopHostService;

    public MainWindow(CanvasWorkspaceViewModel workspace, DesktopHostService desktopHostService)
    {
        InitializeComponent();
        _workspace = workspace;
        _desktopHostService = desktopHostService;
        DataContext = workspace;
        SourceInitialized += OnSourceInitialized;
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

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _desktopHostService.Embed(this);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _workspace.SetWorkspaceSize(e.NewSize.Width, e.NewSize.Height);
    }
}
