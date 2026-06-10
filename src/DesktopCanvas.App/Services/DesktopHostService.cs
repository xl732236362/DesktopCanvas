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
        NativeMethods.GetParent(_windowHandle) == _desktopHost;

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

        NativeMethods.SetParent(windowHandle, desktopHost);
        if (NativeMethods.GetParent(windowHandle) != desktopHost)
        {
            return false;
        }

        if (!SizeToPrimaryScreen(windowHandle))
        {
            return false;
        }

        _windowHandle = windowHandle;
        _desktopHost = desktopHost;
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

    private static bool SizeToPrimaryScreen(IntPtr windowHandle)
    {
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        const uint flags = NativeMethods.SWP_NOZORDER |
                           NativeMethods.SWP_NOACTIVATE |
                           NativeMethods.SWP_SHOWWINDOW;

        return NativeMethods.SetWindowPos(windowHandle, IntPtr.Zero, 0, 0, width, height, flags);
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

        var workerW = FindWorkerWAfterShellView();
        if (workerW != IntPtr.Zero)
        {
            return workerW;
        }

        return NativeMethods.IsWindow(progman) ? progman : IntPtr.Zero;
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
