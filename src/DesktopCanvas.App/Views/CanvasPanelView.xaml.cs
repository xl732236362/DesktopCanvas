using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App.Views;

public partial class CanvasPanelView : System.Windows.Controls.UserControl
{
    private System.Windows.Point _startMouse;
    private CanvasRect _startRect;
    private IInputElement? _pointerRoot;
    private string _resizeMode = "";
    private bool _isDragging;
    private bool _isResizing;
    private bool _isScaling;

    public CanvasPanelView()
    {
        InitializeComponent();
    }

    private CanvasPanelViewModel? Panel => DataContext as CanvasPanelViewModel;

    private CanvasWorkspaceViewModel? Workspace => Window.GetWindow(this)?.DataContext as CanvasWorkspaceViewModel;

    private void Panel_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        SelectPanel();
    }

    private void TextBox_OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        SelectPanel();
    }

    private void Header_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Panel is null || IsHeaderControl(e.OriginalSource as DependencyObject, sender as DependencyObject))
        {
            return;
        }

        var pointerRoot = Window.GetWindow(this);
        if (pointerRoot is null)
        {
            return;
        }

        SelectPanel();
        _isDragging = true;
        _pointerRoot = pointerRoot;
        _startMouse = e.GetPosition(pointerRoot);
        _startRect = Panel.ToRect();
        Mouse.Capture((IInputElement)sender);
        e.Handled = true;
    }

    private void Header_OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isDragging && e.LeftButton != MouseButtonState.Pressed)
        {
            Mouse.Capture(null);
            EndInteraction(commit: true);
            return;
        }

        if (!_isDragging || Panel is null || Workspace is null || _pointerRoot is null)
        {
            return;
        }

        var current = e.GetPosition(_pointerRoot);
        var dx = current.X - _startMouse.X;
        var dy = current.Y - _startMouse.Y;
        Workspace.MoveCanvas(Panel, _startRect.WithPosition(_startRect.X + dx, _startRect.Y + dy));
    }

    private void Header_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        Mouse.Capture(null);
        EndInteraction(commit: true);
        e.Handled = true;
    }

    private void ResizeHandle_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Panel is null)
        {
            return;
        }

        var pointerRoot = Window.GetWindow(this);
        if (pointerRoot is null)
        {
            return;
        }

        SelectPanel();
        _isResizing = true;
        _pointerRoot = pointerRoot;
        _resizeMode = (sender as FrameworkElement)?.Tag as string ?? "BottomRight";
        _startMouse = e.GetPosition(pointerRoot);
        _startRect = Panel.ToRect();
        Mouse.Capture((IInputElement)sender);
        e.Handled = true;
    }

    private void ResizeHandle_OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isResizing && e.LeftButton != MouseButtonState.Pressed)
        {
            Mouse.Capture(null);
            EndInteraction(commit: true);
            return;
        }

        if (!_isResizing || Panel is null || Workspace is null || _pointerRoot is null)
        {
            return;
        }

        var current = e.GetPosition(_pointerRoot);
        var dx = current.X - _startMouse.X;
        var dy = current.Y - _startMouse.Y;
        Workspace.ResizeCanvas(Panel, BuildResizedRect(dx, dy));
    }

    private void ResizeHandle_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isResizing)
        {
            return;
        }

        Mouse.Capture(null);
        EndInteraction(commit: true);
        e.Handled = true;
    }

    private void ScaleHandle_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Panel is null)
        {
            return;
        }

        var pointerRoot = Window.GetWindow(this);
        if (pointerRoot is null)
        {
            return;
        }

        SelectPanel();
        _isScaling = true;
        _pointerRoot = pointerRoot;
        _startMouse = e.GetPosition(pointerRoot);
        _startRect = Panel.ToRect();
        Mouse.Capture((IInputElement)sender);
        e.Handled = true;
    }

    private void ScaleHandle_OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isScaling && e.LeftButton != MouseButtonState.Pressed)
        {
            Mouse.Capture(null);
            EndInteraction(commit: true);
            return;
        }

        if (!_isScaling || Panel is null || Workspace is null || _pointerRoot is null)
        {
            return;
        }

        var current = e.GetPosition(_pointerRoot);
        var dx = current.X - _startMouse.X;
        var dy = current.Y - _startMouse.Y;
        Workspace.ScaleCanvas(Panel, BuildRequestedScale(dx, dy));
    }

    private void ScaleHandle_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isScaling)
        {
            return;
        }

        Mouse.Capture(null);
        EndInteraction(commit: true);
        e.Handled = true;
    }

    private CanvasRect BuildResizedRect(double dx, double dy)
    {
        var x = _startRect.X;
        var y = _startRect.Y;
        var width = _startRect.Width;
        var height = _startRect.Height;

        if (_resizeMode.Contains("Left", StringComparison.Ordinal))
        {
            x = _startRect.X + dx;
            width = _startRect.Width - dx;
        }
        else if (_resizeMode.Contains("Right", StringComparison.Ordinal))
        {
            width = _startRect.Width + dx;
        }

        if (_resizeMode.Contains("Top", StringComparison.Ordinal))
        {
            y = _startRect.Y + dy;
            height = _startRect.Height - dy;
        }
        else if (_resizeMode.Contains("Bottom", StringComparison.Ordinal))
        {
            height = _startRect.Height + dy;
        }

        return new CanvasRect(x, y, width, height);
    }

    private double BuildRequestedScale(double dx, double dy)
    {
        var diagonalLength = Math.Sqrt((_startRect.Width * _startRect.Width) + (_startRect.Height * _startRect.Height));
        if (diagonalLength <= 0)
        {
            return 1;
        }

        var projectedDelta = ((dx * _startRect.Width) + (dy * _startRect.Height)) / diagonalLength;
        return Math.Max(1, (diagonalLength + projectedDelta) / diagonalLength);
    }

    private void Interaction_OnLostMouseCapture(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isDragging || _isResizing || _isScaling)
        {
            EndInteraction(commit: true);
        }
    }

    private void EndInteraction(bool commit)
    {
        var wasInteracting = _isDragging || _isResizing || _isScaling;
        _isDragging = false;
        _isResizing = false;
        _isScaling = false;
        _pointerRoot = null;
        _resizeMode = "";

        if (commit && wasInteracting)
        {
            Workspace?.CommitInteraction();
        }
    }

    private void SelectPanel()
    {
        if (Panel is not null && Workspace is not null)
        {
            Workspace.SelectedCanvas = Panel;
        }
    }

    private static bool IsHeaderControl(DependencyObject? source, DependencyObject? header)
    {
        while (source is not null && source != header)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase or Selector)
            {
                return true;
            }

            source = GetParent(source);
        }

        return false;
    }

    private static DependencyObject? GetParent(DependencyObject source)
    {
        return source switch
        {
            Visual or Visual3D => VisualTreeHelper.GetParent(source),
            FrameworkContentElement contentElement => contentElement.Parent,
            _ => null
        };
    }
}
