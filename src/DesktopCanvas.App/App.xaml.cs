using System.IO;
using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : System.Windows.Application
{
    private MainWindow? _mainWindow;
    private TrayService? _trayService;
    private CanvasWorkspaceViewModel? _workspace;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        _workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        var desktopHost = new DesktopHostService();
        _mainWindow = new MainWindow(_workspace, desktopHost);
        _trayService = new TrayService(_mainWindow, _workspace, desktopHost);
        _mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayService?.Dispose();
        _trayService = null;
        _workspace?.FlushSaveAsync().GetAwaiter().GetResult();
        base.OnExit(e);
    }
}
