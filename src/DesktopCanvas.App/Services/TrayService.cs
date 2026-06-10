using System.Drawing;
using System.IO;
using System.Windows;
using DesktopCanvas.App.ViewModels;
using Forms = System.Windows.Forms;

namespace DesktopCanvas.App.Services;

public sealed class TrayService : IDisposable
{
    private readonly DesktopHostService _desktopHostService;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly MainWindow _window;
    private readonly CanvasWorkspaceViewModel _workspace;
    private bool _disposed;

    public TrayService(MainWindow window, CanvasWorkspaceViewModel workspace, DesktopHostService desktopHostService)
    {
        _window = window;
        _workspace = workspace;
        _desktopHostService = desktopHostService;
        _menu = BuildMenu();
        _notifyIcon = new Forms.NotifyIcon
        {
            ContextMenuStrip = _menu,
            Icon = LoadTrayIcon(),
            Text = "Desktop Canvas",
            Visible = true
        };
        _notifyIcon.MouseUp += OnNotifyIconMouseUp;
        _workspace.SaveFailed += OnSaveFailed;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _workspace.SaveFailed -= OnSaveFailed;
        _notifyIcon.MouseUp -= OnNotifyIconMouseUp;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("新增画布", null, (_, _) => Dispatch(_workspace.AddCanvas));
        menu.Items.Add("显示/隐藏", null, (_, _) => Dispatch(ToggleWindow));
        menu.Items.Add("重载桌面层", null, (_, _) => Dispatch(() => _desktopHostService.Embed(_window)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => Dispatch(ExitApplication));
        return menu;
    }

    private static Icon LoadTrayIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "tray-icon.ico");
        return File.Exists(iconPath) ? new Icon(iconPath) : SystemIcons.Application;
    }

    private void OnNotifyIconMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button is Forms.MouseButtons.Left or Forms.MouseButtons.Middle or Forms.MouseButtons.Right)
        {
            ShowTrayMenu();
        }
    }

    private void ShowTrayMenu()
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.ContextMenuStrip = null;
        _menu.Show(Forms.Cursor.Position);
        _notifyIcon.ContextMenuStrip = _menu;
    }

    private void Dispatch(Action action)
    {
        if (_disposed)
        {
            return;
        }

        _window.Dispatcher.Invoke(action);
    }

    private void ToggleWindow()
    {
        if (_window.IsVisible)
        {
            _window.Hide();
            return;
        }

        _window.Show();
        _desktopHostService.Embed(_window);
    }

    private void ExitApplication()
    {
        System.Windows.Application.Current.Shutdown();
    }

    private void OnSaveFailed(object? sender, string message)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _window.Dispatcher.BeginInvoke(() => ShowSaveFailedBalloon(message));
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void ShowSaveFailedBalloon(string message)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _notifyIcon.ShowBalloonTip(5000, "Desktop Canvas 保存失败", message, Forms.ToolTipIcon.Warning);
        }
        catch (InvalidOperationException)
        {
        }
    }
}
