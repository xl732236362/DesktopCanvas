using System.IO;
using System.Windows;
using System.Windows.Threading;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : System.Windows.Application
{
    private const string InstanceMutexName = "Global\\DesktopCanvas.App.SingleInstance";

    private DesktopHostService? _desktopHostService;
    private SingleInstanceGuard? _instanceGuard;
    private MainWindow? _mainWindow;
    private DispatcherTimer? _reembedTimer;
    private StartupSplashWindow? _splashWindow;
    private TrayService? _trayService;
    private CanvasWorkspaceViewModel? _workspace;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceGuard = SingleInstanceGuard.TryAcquire(InstanceMutexName);
        if (!_instanceGuard.HasHandle)
        {
            _instanceGuard.Dispose();
            _instanceGuard = null;
            ShowAlreadyRunningFeedback();
            return;
        }

        _splashWindow = new StartupSplashWindow();
        _splashWindow.Show();
        Dispatcher.BeginInvoke(InitializeMainWindow, DispatcherPriority.Background);
    }

    private void InitializeMainWindow()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        _workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        _desktopHostService = new DesktopHostService();
        _mainWindow = new MainWindow(_workspace, _desktopHostService);
        _mainWindow.InitialLoadCompleted += OnMainWindowInitialLoadCompleted;
        _trayService = new TrayService(_mainWindow, _workspace, _desktopHostService);
        _mainWindow.Show();
        StartReembedTimer();
    }

    private void ShowAlreadyRunningFeedback()
    {
        var feedbackWindow = new OperationFeedbackWindow("Desktop Canvas 已在运行，请从系统托盘图标继续使用。");
        feedbackWindow.Closed += (_, _) => Shutdown();
        feedbackWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        StopReembedTimer();
        _workspace?.FlushSaveAsync().GetAwaiter().GetResult();
        _trayService?.Dispose();
        _trayService = null;
        CloseSplashWindow();
        _instanceGuard?.Dispose();
        _instanceGuard = null;
        base.OnExit(e);
    }

    private void OnMainWindowInitialLoadCompleted(object? sender, EventArgs e)
    {
        if (_mainWindow is not null)
        {
            _mainWindow.InitialLoadCompleted -= OnMainWindowInitialLoadCompleted;
        }

        CloseSplashWindow();
    }

    private void CloseSplashWindow()
    {
        if (_splashWindow is null)
        {
            return;
        }

        _splashWindow.Close();
        _splashWindow = null;
    }

    private void StartReembedTimer()
    {
        _reembedTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _reembedTimer.Tick += OnReembedTimerTick;
        _reembedTimer.Start();
    }

    private void StopReembedTimer()
    {
        if (_reembedTimer is null)
        {
            return;
        }

        _reembedTimer.Stop();
        _reembedTimer.Tick -= OnReembedTimerTick;
        _reembedTimer = null;
    }

    private void OnReembedTimerTick(object? sender, EventArgs e)
    {
        if (_mainWindow?.IsVisible == true && _desktopHostService is not null)
        {
            _desktopHostService.ValidateOrReembed(_mainWindow);
        }
    }
}
