using System.IO;
using System.Windows;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : Application
{
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        var workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        _mainWindow = new MainWindow(workspace);
        _mainWindow.Show();
    }
}
