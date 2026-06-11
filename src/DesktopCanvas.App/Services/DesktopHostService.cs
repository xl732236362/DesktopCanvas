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
        HasChildStyle(_windowHandle) &&
        IsUsableDesktopHost(_desktopHost);

    public bool Embed(Window window)
    {
        var windowHandle = new WindowInteropHelper(window).Handle;
        if (windowHandle == IntPtr.Zero)
        {
            return false;
        }

        var desktopHost = FindDesktopHost();
        if (desktopHost is null)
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

        NativeMethods.SetParent(windowHandle, desktopHost.Value.Handle);
        if (NativeMethods.GetParent(windowHandle) != desktopHost.Value.Handle)
        {
            RestoreWindowState(windowHandle, originalParent, originalStyle);
            return false;
        }

        _windowHandle = windowHandle;
        _desktopHost = desktopHost.Value.Handle;
        SizeToDesktopHost(windowHandle, desktopHost.Value.Bounds);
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

    private static bool SizeToDesktopHost(IntPtr windowHandle, DesktopHostBounds hostBounds)
    {
        var primaryDesktop = GetPrimaryDesktopBounds();
        var width = primaryDesktop.Width;
        var height = primaryDesktop.Height;
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        var x = primaryDesktop.Left - hostBounds.Left;
        var y = primaryDesktop.Top - hostBounds.Top;

        const uint flags = NativeMethods.SWP_NOACTIVATE |
                           NativeMethods.SWP_SHOWWINDOW;

        return NativeMethods.SetWindowPos(windowHandle, IntPtr.Zero, x, y, width, height, flags);
    }

    private static DesktopHostCandidate? FindDesktopHost()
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

        return DesktopHostSelector.SelectBest(EnumerateDesktopHostCandidates(progman), GetPrimaryDesktopBounds());
    }

    private static IReadOnlyList<DesktopHostCandidate> EnumerateDesktopHostCandidates(IntPtr progman)
    {
        var candidates = new List<DesktopHostCandidate>();
        var seenHandles = new HashSet<IntPtr>();

        AddCandidate(candidates, seenHandles, progman, DesktopHostKind.Progman, "Progman");

        var callback = new NativeMethods.EnumWindowsProc((topLevelWindow, _) =>
        {
            var shellView = NativeMethods.FindWindowEx(topLevelWindow, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView == IntPtr.Zero)
            {
                return true;
            }

            AddCandidate(candidates, seenHandles, shellView, DesktopHostKind.ShellView, "SHELLDLL_DefView");
            AddShellChildCandidates(candidates, seenHandles, shellView, "360DirectUICls", DesktopHostKind.DesktopAssistant);

            var workerW = NativeMethods.FindWindowEx(IntPtr.Zero, topLevelWindow, "WorkerW", null);
            AddCandidate(candidates, seenHandles, workerW, DesktopHostKind.WorkerW, "WorkerW");
            return true;
        });

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        return candidates;
    }

    private static void AddShellChildCandidates(
        ICollection<DesktopHostCandidate> candidates,
        ISet<IntPtr> seenHandles,
        IntPtr parent,
        string className,
        DesktopHostKind kind)
    {
        var child = IntPtr.Zero;
        do
        {
            child = NativeMethods.FindWindowEx(parent, child, className, null);
            AddCandidate(candidates, seenHandles, child, kind, className);
        }
        while (child != IntPtr.Zero);
    }

    private static void AddCandidate(
        ICollection<DesktopHostCandidate> candidates,
        ISet<IntPtr> seenHandles,
        IntPtr windowHandle,
        DesktopHostKind kind,
        string className)
    {
        if (windowHandle == IntPtr.Zero ||
            !NativeMethods.IsWindow(windowHandle) ||
            !seenHandles.Add(windowHandle) ||
            !NativeMethods.GetWindowRect(windowHandle, out var rect))
        {
            return;
        }

        candidates.Add(new DesktopHostCandidate(
            windowHandle,
            kind,
            className,
            NativeMethods.IsWindowVisible(windowHandle),
            ToBounds(rect)));
    }

    private static bool IsUsableDesktopHost(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero ||
            !NativeMethods.IsWindow(windowHandle) ||
            !NativeMethods.GetWindowRect(windowHandle, out var rect))
        {
            return false;
        }

        var candidate = new DesktopHostCandidate(
            windowHandle,
            DesktopHostKind.Progman,
            string.Empty,
            NativeMethods.IsWindowVisible(windowHandle),
            ToBounds(rect));

        return DesktopHostSelector.SelectBest([candidate], GetPrimaryDesktopBounds()) is not null;
    }

    private static DesktopHostBounds GetPrimaryDesktopBounds()
    {
        return new DesktopHostBounds(
            0,
            0,
            NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN),
            NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN));
    }

    private static DesktopHostBounds ToBounds(NativeMethods.RECT rect)
    {
        return new DesktopHostBounds(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }
}
