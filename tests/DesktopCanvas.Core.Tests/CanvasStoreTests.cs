using DesktopCanvas.Core;

namespace DesktopCanvas.Core.Tests;

public sealed class CanvasStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "DesktopCanvasTests", Guid.NewGuid().ToString("N"));
    private readonly string _path;

    public CanvasStoreTests()
    {
        Directory.CreateDirectory(_directory);
        _path = Path.Combine(_directory, "canvases.json");
    }

    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RestoresCanvasDocument()
    {
        var store = new CanvasStore(_path);
        var document = new CanvasDocument
        {
            Canvases =
            [
                new CanvasItem
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    X = 20,
                    Y = 30,
                    Width = 320,
                    Height = 200,
                    Text = "hello desktop",
                    FontSize = 18,
                    TextColor = "#FF336699"
                }
            ]
        };

        await store.SaveAsync(document, CancellationToken.None);
        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Single(loaded.Canvases);
        Assert.Equal(document.Canvases[0].Id, loaded.Canvases[0].Id);
        Assert.Equal("hello desktop", loaded.Canvases[0].Text);
        Assert.Equal("#FF336699", loaded.Canvases[0].TextColor);
    }

    [Fact]
    public async Task LoadAsync_WhenFileIsMissing_ReturnsEmptyDocument()
    {
        var store = new CanvasStore(_path);

        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Empty(loaded.Canvases);
    }

    [Fact]
    public async Task LoadAsync_WhenJsonIsInvalid_RenamesCorruptFileAndReturnsEmptyDocument()
    {
        await File.WriteAllTextAsync(_path, "{ invalid json", CancellationToken.None);
        var store = new CanvasStore(_path);

        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Empty(loaded.Canvases);
        Assert.False(File.Exists(_path));
        Assert.Single(Directory.GetFiles(_directory, "canvases.json.corrupt-*"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
