using System.IO;
using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : Application
{
    private MainWindow? _mainWindow;
    private CanvasWorkspaceViewModel? _workspace;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        _workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        var desktopHost = new DesktopHostService();
        _mainWindow = new MainWindow(_workspace, desktopHost);
        _mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _workspace?.FlushSaveAsync().GetAwaiter().GetResult();
        base.OnExit(e);
    }
}
