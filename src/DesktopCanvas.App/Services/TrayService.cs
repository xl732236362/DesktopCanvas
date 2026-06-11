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
    private OperationFeedbackWindow? _feedbackWindow;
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
        _feedbackWindow?.Close();
        _feedbackWindow = null;
        _notifyIcon.Dispose();
        _menu.Dispose();
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("新增画布", null, (_, _) => Dispatch(AddCanvasFromTray));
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

    private void AddCanvasFromTray()
    {
        var desktopLayerReady = EnsureWindowVisible();

        if (!_workspace.TryAddCanvas())
        {
            ShowFeedback("没有足够的桌面空间可以新建画布。");
            return;
        }

        ShowFeedback(desktopLayerReady
            ? "已新建画布。"
            : "已新建画布；桌面层重载失败，已用兼容方式显示。");
    }

    private bool EnsureWindowVisible()
    {
        if (!_window.IsVisible)
        {
            _window.Show();
        }

        var desktopLayerReady = _desktopHostService.ValidateOrReembed(_window);
        if (!desktopLayerReady)
        {
            _window.Left = 0;
            _window.Top = 0;
            _window.Width = SystemParameters.PrimaryScreenWidth;
            _window.Height = SystemParameters.PrimaryScreenHeight;
        }

        _window.Activate();
        return desktopLayerReady;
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
            _window.Dispatcher.BeginInvoke(() => ShowSaveFailedFeedback(message));
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void ShowSaveFailedFeedback(string message)
    {
        if (_disposed)
        {
            return;
        }

        ShowFeedback($"保存失败：{message}");
        ShowBalloon("Desktop Canvas 保存失败", message, Forms.ToolTipIcon.Warning);
    }

    private void ShowFeedback(string message)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _feedbackWindow?.Close();
            var feedbackWindow = new OperationFeedbackWindow(message);
            _feedbackWindow = feedbackWindow;
            feedbackWindow.Closed += (_, _) =>
            {
                if (ReferenceEquals(_feedbackWindow, feedbackWindow))
                {
                    _feedbackWindow = null;
                }
            };
            feedbackWindow.Show();
        }
        catch (InvalidOperationException)
        {
            ShowBalloon("Desktop Canvas", message, Forms.ToolTipIcon.Info);
        }
    }

    private void ShowBalloon(string title, string message, Forms.ToolTipIcon icon)
    {
        try
        {
            _notifyIcon.ShowBalloonTip(5000, title, message, icon);
        }
        catch (InvalidOperationException)
        {
        }
    }
}
