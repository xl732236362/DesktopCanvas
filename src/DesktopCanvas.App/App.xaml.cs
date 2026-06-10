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
    private TrayService? _trayService;
    private CanvasWorkspaceViewModel? _workspace;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceGuard = SingleInstanceGuard.TryAcquire(InstanceMutexName);
        if (!_instanceGuard.HasHandle)
        {
            Shutdown();
            return;
        }

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        _workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        _desktopHostService = new DesktopHostService();
        _mainWindow = new MainWindow(_workspace, _desktopHostService);
        _trayService = new TrayService(_mainWindow, _workspace, _desktopHostService);
        _mainWindow.Show();
        StartReembedTimer();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        StopReembedTimer();
        _workspace?.FlushSaveAsync().GetAwaiter().GetResult();
        _trayService?.Dispose();
        _trayService = null;
        _instanceGuard?.Dispose();
        _instanceGuard = null;
        base.OnExit(e);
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
