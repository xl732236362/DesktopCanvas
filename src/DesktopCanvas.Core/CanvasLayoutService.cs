namespace DesktopCanvas.Core;

public sealed record CanvasLayoutOptions(double SnapThreshold = 10, double MinWidth = 160, double MinHeight = 100);

public readonly record struct CanvasLayoutItem(Guid Id, CanvasRect Rect);

public sealed class CanvasLayoutService
{
    private readonly CanvasLayoutOptions _options;

    public CanvasLayoutService(CanvasLayoutOptions options)
    {
        _options = options;
    }

    public CanvasRect Move(Guid movingId, CanvasRect proposed, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var otherItems = ExistingExceptMoving(movingId, existing);
        var snapped = Snap(proposed, workspace, otherItems);
        var clamped = ClampInside(snapped, workspace);

        return ResolveMoveOverlap(clamped, workspace, otherItems);
    }

    public CanvasRect Resize(Guid movingId, CanvasRect original, CanvasRect proposed, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var resizingFromLeft = !AreEqual(proposed.Left, original.Left);
        var resizingFromTop = !AreEqual(proposed.Top, original.Top);
        var rect = EnforceMinimumSize(original, proposed, resizingFromLeft, resizingFromTop);

        rect = ClampResizeInside(rect, workspace, resizingFromLeft, resizingFromTop);
        rect = ResolveResizeOverlap(rect, original, workspace, ExistingExceptMoving(movingId, existing), resizingFromLeft, resizingFromTop);

        return ClampResizeInside(rect, workspace, resizingFromLeft, resizingFromTop);
    }

    public CanvasRect ScaleProportionally(
        Guid movingId,
        CanvasRect original,
        double requestedScale,
        CanvasRect workspace,
        IReadOnlyList<CanvasLayoutItem> existing)
    {
        if (!double.IsFinite(requestedScale) ||
            requestedScale <= 1 ||
            original.Width <= 0 ||
            original.Height <= 0)
        {
            return original;
        }

        var maxScale = Math.Min(
            requestedScale,
            Math.Min(
                (workspace.Right - original.Left) / original.Width,
                (workspace.Bottom - original.Top) / original.Height));

        foreach (var item in ExistingExceptMoving(movingId, existing))
        {
            var collisionScale = FindScaleWhereIntersectionStarts(original, item.Rect);
            if (collisionScale is not null)
            {
                maxScale = Math.Min(maxScale, collisionScale.Value);
            }
        }

        if (maxScale <= 1)
        {
            return original;
        }

        return original.WithSize(original.Width * maxScale, original.Height * maxScale);
    }

    private CanvasRect EnforceMinimumSize(CanvasRect original, CanvasRect proposed, bool resizingFromLeft, bool resizingFromTop)
    {
        var width = Math.Max(_options.MinWidth, proposed.Width);
        var height = Math.Max(_options.MinHeight, proposed.Height);
        var x = resizingFromLeft ? original.Right - width : proposed.X;
        var y = resizingFromTop ? original.Bottom - height : proposed.Y;

        return new CanvasRect(x, y, width, height);
    }

    private CanvasRect ResolveResizeOverlap(
        CanvasRect rect,
        CanvasRect original,
        CanvasRect workspace,
        IReadOnlyList<CanvasLayoutItem> existing,
        bool resizingFromLeft,
        bool resizingFromTop)
    {
        var left = rect.Left;
        var top = rect.Top;
        var right = rect.Right;
        var bottom = rect.Bottom;

        foreach (var item in existing)
        {
            var other = item.Rect;

            if (!resizingFromLeft && OverlapsVertically(top, bottom, other))
            {
                if (original.Right <= other.Left && right > other.Left)
                {
                    right = Math.Min(right, other.Left);
                }
            }

            if (resizingFromLeft && OverlapsVertically(top, bottom, other))
            {
                if (original.Left >= other.Right && left < other.Right)
                {
                    left = Math.Max(left, other.Right + _options.SnapThreshold);
                }
            }

            if (!resizingFromTop && OverlapsHorizontally(left, right, other))
            {
                if (original.Bottom <= other.Top && bottom > other.Top)
                {
                    bottom = Math.Min(bottom, other.Top);
                }
            }

            if (resizingFromTop && OverlapsHorizontally(left, right, other))
            {
                if (original.Top >= other.Bottom && top < other.Bottom)
                {
                    top = Math.Max(top, other.Bottom + _options.SnapThreshold);
                }
            }

            right = Math.Max(right, left + _options.MinWidth);
            bottom = Math.Max(bottom, top + _options.MinHeight);
            left = Math.Min(left, right - _options.MinWidth);
            top = Math.Min(top, bottom - _options.MinHeight);
        }

        return ClampResizeInside(new CanvasRect(left, top, right - left, bottom - top), workspace, resizingFromLeft, resizingFromTop);
    }

    private CanvasRect Snap(CanvasRect rect, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var x = SnapCoordinate(
            rect.Left,
            [
                workspace.Left,
                workspace.Right - rect.Width
            ],
            CreateHorizontalSnapTargets(rect, existing));
        var y = SnapCoordinate(
            rect.Top,
            [
                workspace.Top,
                workspace.Bottom - rect.Height
            ],
            CreateVerticalSnapTargets(rect, existing));

        return rect.WithPosition(x, y);
    }

    private double[] CreateHorizontalSnapTargets(CanvasRect rect, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var targets = new List<double>(existing.Count * 4);

        foreach (var item in existing)
        {
            targets.Add(item.Rect.Left);
            targets.Add(item.Rect.Right - rect.Width);
            targets.Add(item.Rect.Right);
            targets.Add(item.Rect.Left - rect.Width);
        }

        return [.. targets];
    }

    private double[] CreateVerticalSnapTargets(CanvasRect rect, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var targets = new List<double>(existing.Count * 4);

        foreach (var item in existing)
        {
            targets.Add(item.Rect.Top);
            targets.Add(item.Rect.Bottom - rect.Height);
            targets.Add(item.Rect.Bottom);
            targets.Add(item.Rect.Top - rect.Height);
        }

        return [.. targets];
    }

    private double SnapCoordinate(double value, IReadOnlyList<double> workspaceTargets, IReadOnlyList<double> itemTargets)
    {
        var closest = value;
        var closestDistance = _options.SnapThreshold;

        foreach (var target in workspaceTargets.Concat(itemTargets))
        {
            var distance = Math.Abs(value - target);
            if (distance <= closestDistance)
            {
                closest = target;
                closestDistance = distance;
            }
        }

        return closest;
    }

    private CanvasRect ResolveMoveOverlap(CanvasRect rect, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var blockers = existing.Where(item => rect.Intersects(item.Rect)).ToArray();

        if (blockers.Length == 0)
        {
            return rect;
        }

        var adjacentCandidate = FindNearestLegalMoveCandidate(
            blockers.SelectMany(item => CreateMoveCandidates(rect, item.Rect)),
            rect,
            workspace,
            existing);

        if (adjacentCandidate is not null)
        {
            return adjacentCandidate.Value;
        }

        var fallbackCandidate = FindNearestLegalMoveCandidate(
            CreateEdgeDerivedMoveCandidates(rect, workspace, existing),
            rect,
            workspace,
            existing);

        if (fallbackCandidate is not null)
        {
            return fallbackCandidate.Value;
        }

        throw new InvalidOperationException("No non-overlapping canvas position is available inside the workspace.");
    }

    private static CanvasRect[] CreateMoveCandidates(CanvasRect rect, CanvasRect blocker)
    {
        return
        [
            rect.WithPosition(blocker.Left - rect.Width, rect.Y),
            rect.WithPosition(blocker.Right, rect.Y),
            rect.WithPosition(rect.X, blocker.Top - rect.Height),
            rect.WithPosition(rect.X, blocker.Bottom)
        ];
    }

    private static IEnumerable<CanvasRect> CreateEdgeDerivedMoveCandidates(
        CanvasRect rect,
        CanvasRect workspace,
        IReadOnlyList<CanvasLayoutItem> existing)
    {
        var xTargets = new List<double> { workspace.Left, workspace.Right - rect.Width, rect.X };
        var yTargets = new List<double> { workspace.Top, workspace.Bottom - rect.Height, rect.Y };

        foreach (var item in existing)
        {
            xTargets.Add(item.Rect.Left - rect.Width);
            xTargets.Add(item.Rect.Left);
            xTargets.Add(item.Rect.Right - rect.Width);
            xTargets.Add(item.Rect.Right);

            yTargets.Add(item.Rect.Top - rect.Height);
            yTargets.Add(item.Rect.Top);
            yTargets.Add(item.Rect.Bottom - rect.Height);
            yTargets.Add(item.Rect.Bottom);
        }

        foreach (var x in xTargets)
        {
            foreach (var y in yTargets)
            {
                yield return rect.WithPosition(x, y);
            }
        }
    }

    private static CanvasRect? FindNearestLegalMoveCandidate(
        IEnumerable<CanvasRect> candidates,
        CanvasRect target,
        CanvasRect workspace,
        IReadOnlyList<CanvasLayoutItem> existing)
    {
        CanvasRect? best = null;
        var bestDistance = double.PositiveInfinity;

        foreach (var candidate in candidates)
        {
            if (!IsInsideWorkspace(candidate, workspace) ||
                existing.Any(item => candidate.Intersects(item.Rect)))
            {
                continue;
            }

            var distance = DistanceSquared(candidate.X, candidate.Y, target.X, target.Y);
            if (best is null ||
                distance < bestDistance ||
                (AreEqual(distance, bestDistance) && candidate.X < best.Value.X) ||
                (AreEqual(distance, bestDistance) && AreEqual(candidate.X, best.Value.X) && candidate.Y < best.Value.Y))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    private CanvasRect ClampInside(CanvasRect rect, CanvasRect workspace)
    {
        var x = ClampCoordinate(rect.X, workspace.Left, workspace.Right - rect.Width);
        var y = ClampCoordinate(rect.Y, workspace.Top, workspace.Bottom - rect.Height);

        return rect.WithPosition(x, y);
    }

    private CanvasRect ClampResizeInside(CanvasRect rect, CanvasRect workspace, bool resizingFromLeft, bool resizingFromTop)
    {
        var width = Math.Min(rect.Width, workspace.Width);
        var height = Math.Min(rect.Height, workspace.Height);
        width = Math.Max(Math.Min(_options.MinWidth, workspace.Width), width);
        height = Math.Max(Math.Min(_options.MinHeight, workspace.Height), height);

        var right = resizingFromLeft ? rect.Right : rect.X + width;
        var bottom = resizingFromTop ? rect.Bottom : rect.Y + height;
        var x = resizingFromLeft ? right - width : rect.X;
        var y = resizingFromTop ? bottom - height : rect.Y;

        if (x < workspace.Left)
        {
            if (resizingFromLeft)
            {
                width = Math.Min(width, right - workspace.Left);
            }

            x = workspace.Left;
        }

        if (y < workspace.Top)
        {
            if (resizingFromTop)
            {
                height = Math.Min(height, bottom - workspace.Top);
            }

            y = workspace.Top;
        }

        if (x + width > workspace.Right)
        {
            if (resizingFromLeft)
            {
                x = Math.Max(workspace.Left, workspace.Right - width);
            }
            else
            {
                width = Math.Max(Math.Min(_options.MinWidth, workspace.Width), workspace.Right - x);
            }
        }

        if (y + height > workspace.Bottom)
        {
            if (resizingFromTop)
            {
                y = Math.Max(workspace.Top, workspace.Bottom - height);
            }
            else
            {
                height = Math.Max(Math.Min(_options.MinHeight, workspace.Height), workspace.Bottom - y);
            }
        }

        return new CanvasRect(x, y, width, height);
    }

    private static CanvasLayoutItem[] ExistingExceptMoving(Guid movingId, IReadOnlyList<CanvasLayoutItem> existing)
    {
        return existing.Where(item => item.Id != movingId).ToArray();
    }

    private static bool IsInsideWorkspace(CanvasRect rect, CanvasRect workspace)
    {
        return rect.Left >= workspace.Left &&
               rect.Right <= workspace.Right &&
               rect.Top >= workspace.Top &&
               rect.Bottom <= workspace.Bottom;
    }

    private static bool OverlapsHorizontally(double left, double right, CanvasRect rect)
    {
        return left < rect.Right && right > rect.Left;
    }

    private static bool OverlapsVertically(double top, double bottom, CanvasRect rect)
    {
        return top < rect.Bottom && bottom > rect.Top;
    }

    private static double? FindScaleWhereIntersectionStarts(CanvasRect original, CanvasRect other)
    {
        var horizontalScale = FindAxisOverlapStartScale(original.Left, original.Right, original.Width, other.Left, other.Right);
        var verticalScale = FindAxisOverlapStartScale(original.Top, original.Bottom, original.Height, other.Top, other.Bottom);

        if (horizontalScale is null || verticalScale is null)
        {
            return null;
        }

        return Math.Max(horizontalScale.Value, verticalScale.Value);
    }

    private static double? FindAxisOverlapStartScale(double fixedStart, double currentEnd, double size, double otherStart, double otherEnd)
    {
        if (otherEnd <= fixedStart)
        {
            return null;
        }

        if (currentEnd > otherStart && fixedStart < otherEnd)
        {
            return 1;
        }

        if (otherStart >= currentEnd)
        {
            return (otherStart - fixedStart) / size;
        }

        return null;
    }

    private static double ClampCoordinate(double value, double min, double max)
    {
        return max < min ? min : Math.Clamp(value, min, max);
    }

    private static bool AreEqual(double left, double right)
    {
        return Math.Abs(left - right) < double.Epsilon;
    }

    private static double DistanceSquared(double x1, double y1, double x2, double y2)
    {
        var dx = x1 - x2;
        var dy = y1 - y2;

        return dx * dx + dy * dy;
    }
}
