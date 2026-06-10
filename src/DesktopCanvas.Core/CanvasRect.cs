namespace DesktopCanvas.Core;

public readonly record struct CanvasRect(double X, double Y, double Width, double Height)
{
    public double Left => X;
    public double Top => Y;
    public double Right => X + Width;
    public double Bottom => Y + Height;

    public bool Intersects(CanvasRect other)
    {
        return Left < other.Right &&
               Right > other.Left &&
               Top < other.Bottom &&
               Bottom > other.Top;
    }

    public CanvasRect WithPosition(double x, double y) => this with { X = x, Y = y };
    public CanvasRect WithSize(double width, double height) => this with { Width = width, Height = height };
    public CanvasRect WithLeft(double left) => new(left, Y, Right - left, Height);
    public CanvasRect WithTop(double top) => new(X, top, Width, Bottom - top);
}
