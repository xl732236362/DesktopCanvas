using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;

namespace DesktopCanvas.App;

public partial class MainWindow : Window
{
    private readonly CanvasWorkspaceViewModel _workspace;
    private readonly DesktopHostService _desktopHostService;
    private bool _initialLoadCompleted;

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

    public event EventHandler? InitialLoadCompleted;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        _workspace.SetWorkspaceSize(Width, Height);
        await _workspace.LoadAsync();
        RaiseInitialLoadCompleted();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _desktopHostService.Embed(this);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _workspace.SetWorkspaceSize(e.NewSize.Width, e.NewSize.Height);
    }

    private void RaiseInitialLoadCompleted()
    {
        if (_initialLoadCompleted)
        {
            return;
        }

        _initialLoadCompleted = true;
        InitialLoadCompleted?.Invoke(this, EventArgs.Empty);
    }
}
