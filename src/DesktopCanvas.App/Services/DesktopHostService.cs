using System.Windows;
using System.Windows.Interop;
using DesktopCanvas.App.Interop;

namespace DesktopCanvas.App.Services;

public sealed class DesktopHostService
{
    private IntPtr _desktopHost;
    private IntPtr _windowHandle;

    public bool IsEmbedded =>
        _desktopHost != IntPtr.Zero &&
        _windowHandle != IntPtr.Zero &&
        NativeMethods.IsWindow(_desktopHost) &&
        NativeMethods.IsWindow(_windowHandle) &&
        NativeMethods.GetParent(_windowHandle) == _desktopHost &&
        HasChildStyle(_windowHandle);

    public bool Embed(Window window)
    {
        var windowHandle = new WindowInteropHelper(window).Handle;
        if (windowHandle == IntPtr.Zero)
        {
            return false;
        }

        var desktopHost = FindDesktopHost();
        if (desktopHost == IntPtr.Zero)
        {
            return false;
        }

        var originalParent = NativeMethods.GetParent(windowHandle);
        var originalStyle = NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE);
        var childStyle = WithChildStyle(originalStyle);
        if (NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE, childStyle) == IntPtr.Zero &&
            NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE) != childStyle)
        {
            return false;
        }

        RefreshWindowStyle(windowHandle);

        NativeMethods.SetParent(windowHandle, desktopHost);
        if (NativeMethods.GetParent(windowHandle) != desktopHost)
        {
            RestoreWindowState(windowHandle, originalParent, originalStyle);
            return false;
        }

        _windowHandle = windowHandle;
        _desktopHost = desktopHost;
        SizeToPrimaryScreen(windowHandle, desktopHost);
        return true;
    }

    public bool ValidateOrReembed(Window window)
    {
        if (IsEmbedded)
        {
            return true;
        }

        _desktopHost = IntPtr.Zero;
        _windowHandle = IntPtr.Zero;
        return Embed(window);
    }

    private static IntPtr WithChildStyle(IntPtr style)
    {
        var styleValue = (uint)style.ToInt64();
        styleValue &= ~NativeMethods.WS_POPUP;
        styleValue |= NativeMethods.WS_CHILD;
        return new IntPtr(unchecked((int)styleValue));
    }

    private static bool HasChildStyle(IntPtr windowHandle)
    {
        var styleValue = (uint)NativeMethods.GetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE).ToInt64();
        return (styleValue & NativeMethods.WS_CHILD) == NativeMethods.WS_CHILD &&
               (styleValue & NativeMethods.WS_POPUP) == 0;
    }

    private static void RestoreWindowState(IntPtr windowHandle, IntPtr originalParent, IntPtr originalStyle)
    {
        NativeMethods.SetParent(windowHandle, originalParent);
        NativeMethods.SetWindowLongPtr(windowHandle, NativeMethods.GWL_STYLE, originalStyle);
        RefreshWindowStyle(windowHandle);
    }

    private static void RefreshWindowStyle(IntPtr windowHandle)
    {
        const uint flags = NativeMethods.SWP_NOMOVE |
                           NativeMethods.SWP_NOSIZE |
                           NativeMethods.SWP_NOZORDER |
                           NativeMethods.SWP_NOACTIVATE |
                           NativeMethods.SWP_FRAMECHANGED;

        NativeMethods.SetWindowPos(windowHandle, IntPtr.Zero, 0, 0, 0, 0, flags);
    }

    private static bool SizeToPrimaryScreen(IntPtr windowHandle, IntPtr desktopHost)
    {
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        var x = 0;
        var y = 0;
        if (NativeMethods.GetWindowRect(desktopHost, out var hostRect))
        {
            x = -hostRect.Left;
            y = -hostRect.Top;
        }

        const uint flags = NativeMethods.SWP_NOACTIVATE |
                           NativeMethods.SWP_SHOWWINDOW;

        return NativeMethods.SetWindowPos(windowHandle, IntPtr.Zero, x, y, width, height, flags);
    }

    private static IntPtr FindDesktopHost()
    {
        var progman = NativeMethods.FindWindow("Progman", null);
        if (progman != IntPtr.Zero)
        {
            NativeMethods.SendMessageTimeout(
                progman,
                NativeMethods.WM_SPAWN_WORKERW,
                IntPtr.Zero,
                IntPtr.Zero,
                NativeMethods.SMTO_NORMAL,
                1000,
                out _);
        }

        var desktopAssistantHost = FindDesktopAssistantHost();
        if (desktopAssistantHost != IntPtr.Zero)
        {
            return desktopAssistantHost;
        }

        var workerW = FindWorkerWAfterShellView();
        if (workerW != IntPtr.Zero)
        {
            return workerW;
        }

        return NativeMethods.IsWindow(progman) ? progman : IntPtr.Zero;
    }

    private static IntPtr FindDesktopAssistantHost()
    {
        var assistantHost = IntPtr.Zero;
        var callback = new NativeMethods.EnumWindowsProc((topLevelWindow, _) =>
        {
            var shellView = NativeMethods.FindWindowEx(topLevelWindow, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView == IntPtr.Zero)
            {
                return true;
            }

            assistantHost = FindVisibleShellChild(shellView, "360DirectUICls");
            return assistantHost == IntPtr.Zero;
        });

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        return NativeMethods.IsWindow(assistantHost) ? assistantHost : IntPtr.Zero;
    }

    private static IntPtr FindVisibleShellChild(IntPtr parent, string className)
    {
        var child = IntPtr.Zero;
        do
        {
            child = NativeMethods.FindWindowEx(parent, child, className, null);
            if (IsVisiblePrimaryDesktopSurface(child))
            {
                return child;
            }
        }
        while (child != IntPtr.Zero);

        return IntPtr.Zero;
    }

    private static bool IsVisiblePrimaryDesktopSurface(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero ||
            !NativeMethods.IsWindow(windowHandle) ||
            !NativeMethods.IsWindowVisible(windowHandle) ||
            !NativeMethods.GetWindowRect(windowHandle, out var rect))
        {
            return false;
        }

        var primaryWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var primaryHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        return rect.Left <= 0 &&
               rect.Top <= 0 &&
               rect.Right >= primaryWidth &&
               rect.Bottom >= primaryHeight - 2;
    }

    private static IntPtr FindWorkerWAfterShellView()
    {
        var workerW = IntPtr.Zero;
        var callback = new NativeMethods.EnumWindowsProc((topLevelWindow, _) =>
        {
            var shellView = NativeMethods.FindWindowEx(topLevelWindow, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView == IntPtr.Zero)
            {
                return true;
            }

            workerW = NativeMethods.FindWindowEx(IntPtr.Zero, topLevelWindow, "WorkerW", null);
            return false;
        });

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        return NativeMethods.IsWindow(workerW) ? workerW : IntPtr.Zero;
    }
}
