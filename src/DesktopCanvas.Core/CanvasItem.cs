namespace DesktopCanvas.Core;

public sealed class CanvasItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 320;
    public double Height { get; set; } = 200;
    public string Text { get; set; } = "";
    public double FontSize { get; set; } = 16;
    public string TextColor { get; set; } = "#FF1F2937";
}
