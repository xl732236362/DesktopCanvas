using DesktopCanvas.Core;

namespace DesktopCanvas.App.ViewModels;

public sealed class CanvasPanelViewModel : ObservableObject
{
    private double _fontSize;
    private double _height;
    private bool _isSelected;
    private string _text;
    private string _textColor;
    private double _width;
    private double _x;
    private double _y;

    public CanvasPanelViewModel(CanvasItem item)
    {
        Id = item.Id;
        _x = item.X;
        _y = item.Y;
        _width = item.Width;
        _height = item.Height;
        _text = item.Text;
        _fontSize = item.FontSize;
        _textColor = item.TextColor;
    }

    public Guid Id { get; }

    public double X
    {
        get => _x;
        set => SetProperty(ref _x, value);
    }

    public double Y
    {
        get => _y;
        set => SetProperty(ref _y, value);
    }

    public double Width
    {
        get => _width;
        set => SetProperty(ref _width, value);
    }

    public double Height
    {
        get => _height;
        set => SetProperty(ref _height, value);
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public double FontSize
    {
        get => _fontSize;
        set => SetProperty(ref _fontSize, value);
    }

    public string TextColor
    {
        get => _textColor;
        set => SetProperty(ref _textColor, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public CanvasItem ToModel()
    {
        return new CanvasItem
        {
            Id = Id,
            X = X,
            Y = Y,
            Width = Width,
            Height = Height,
            Text = Text,
            FontSize = FontSize,
            TextColor = TextColor
        };
    }

    public CanvasRect ToRect() => new(X, Y, Width, Height);

    public void ApplyRect(CanvasRect rect)
    {
        X = rect.X;
        Y = rect.Y;
        Width = rect.Width;
        Height = rect.Height;
    }
}
