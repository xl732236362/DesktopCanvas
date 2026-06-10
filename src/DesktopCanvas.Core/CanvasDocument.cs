namespace DesktopCanvas.Core;

public sealed class CanvasDocument
{
    public int Version { get; set; } = 1;
    public List<CanvasItem> Canvases { get; set; } = [];
}
