using DesktopCanvas.App.Services;

namespace DesktopCanvas.App.Tests;

public sealed class DesktopHostSelectorTests
{
    private static readonly DesktopHostBounds PrimaryDesktop = new(0, 0, 1920, 1080);

    [Fact]
    public void SelectBest_RejectsHiddenWorkerWAndUsesVisibleShellView()
    {
        var candidates = new[]
        {
            new DesktopHostCandidate(new IntPtr(1), DesktopHostKind.WorkerW, "WorkerW", false, new DesktopHostBounds(0, 0, 136, 39)),
            new DesktopHostCandidate(new IntPtr(2), DesktopHostKind.ShellView, "SHELLDLL_DefView", true, new DesktopHostBounds(0, 0, 1920, 1080)),
            new DesktopHostCandidate(new IntPtr(3), DesktopHostKind.Progman, "Progman", true, new DesktopHostBounds(0, 0, 1920, 1080))
        };

        var selected = DesktopHostSelector.SelectBest(candidates, PrimaryDesktop);

        Assert.NotNull(selected);
        Assert.Equal(new IntPtr(2), selected.Value.Handle);
    }

    [Fact]
    public void SelectBest_RejectsVisibleHostThatDoesNotCoverDesktop()
    {
        var candidates = new[]
        {
            new DesktopHostCandidate(new IntPtr(1), DesktopHostKind.WorkerW, "WorkerW", true, new DesktopHostBounds(0, 0, 136, 39)),
            new DesktopHostCandidate(new IntPtr(2), DesktopHostKind.Progman, "Progman", true, new DesktopHostBounds(0, 0, 1920, 1080))
        };

        var selected = DesktopHostSelector.SelectBest(candidates, PrimaryDesktop);

        Assert.NotNull(selected);
        Assert.Equal(new IntPtr(2), selected.Value.Handle);
    }

    [Fact]
    public void SelectBest_AcceptsHostCoveringPrimaryDesktopFromVirtualScreen()
    {
        var candidates = new[]
        {
            new DesktopHostCandidate(new IntPtr(1), DesktopHostKind.DesktopAssistant, "360DirectUICls", true, new DesktopHostBounds(-1920, 0, 1920, 1079)),
            new DesktopHostCandidate(new IntPtr(2), DesktopHostKind.Progman, "Progman", true, new DesktopHostBounds(-1920, 0, 1920, 1080))
        };

        var selected = DesktopHostSelector.SelectBest(candidates, PrimaryDesktop);

        Assert.NotNull(selected);
        Assert.Equal(new IntPtr(1), selected.Value.Handle);
    }
}
