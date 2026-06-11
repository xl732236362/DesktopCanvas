namespace DesktopCanvas.App.Services;

public enum DesktopHostKind
{
    DesktopAssistant,
    WorkerW,
    ShellView,
    Progman
}

public readonly record struct DesktopHostBounds(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public bool Covers(DesktopHostBounds target)
    {
        const int bottomTolerance = 2;

        return Width > 0 &&
               Height > 0 &&
               Left <= target.Left &&
               Top <= target.Top &&
               Right >= target.Right &&
               Bottom >= target.Bottom - bottomTolerance;
    }
}

public readonly record struct DesktopHostCandidate(
    IntPtr Handle,
    DesktopHostKind Kind,
    string ClassName,
    bool IsVisible,
    DesktopHostBounds Bounds);

public static class DesktopHostSelector
{
    public static DesktopHostCandidate? SelectBest(
        IEnumerable<DesktopHostCandidate> candidates,
        DesktopHostBounds primaryDesktop)
    {
        return candidates
            .Where(candidate => candidate.Handle != IntPtr.Zero &&
                                candidate.IsVisible &&
                                candidate.Bounds.Covers(primaryDesktop))
            .OrderBy(candidate => GetPriority(candidate.Kind))
            .ThenByDescending(candidate => GetArea(candidate.Bounds))
            .FirstOrDefault();
    }

    private static int GetPriority(DesktopHostKind kind)
    {
        return kind switch
        {
            DesktopHostKind.DesktopAssistant => 0,
            DesktopHostKind.WorkerW => 1,
            DesktopHostKind.ShellView => 2,
            DesktopHostKind.Progman => 3,
            _ => 4
        };
    }

    private static long GetArea(DesktopHostBounds bounds)
    {
        return (long)bounds.Width * bounds.Height;
    }
}
