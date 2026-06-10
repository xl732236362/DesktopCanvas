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

    [Fact]
    public async Task LoadAsync_WhenJsonIsInvalidTwice_PreservesBothCorruptFiles()
    {
        var store = new CanvasStore(_path);
        var firstCorruptJson = "{ invalid json first";
        var secondCorruptJson = "{ invalid json second";

        await WaitForFreshTimestampSecondAsync();
        await File.WriteAllTextAsync(_path, firstCorruptJson, CancellationToken.None);
        await store.LoadAsync(CancellationToken.None);
        await File.WriteAllTextAsync(_path, secondCorruptJson, CancellationToken.None);
        await store.LoadAsync(CancellationToken.None);

        var corruptFiles = Directory.GetFiles(_directory, "canvases.json.corrupt-*");
        Assert.Equal(2, corruptFiles.Length);

        var corruptContents = new HashSet<string>();
        foreach (var corruptFile in corruptFiles)
        {
            corruptContents.Add(await File.ReadAllTextAsync(corruptFile, CancellationToken.None));
        }

        Assert.Contains(firstCorruptJson, corruptContents);
        Assert.Contains(secondCorruptJson, corruptContents);
    }

    [Fact]
    public async Task SaveAsync_WhenTargetExists_ReplacesFileAndRemovesTemporaryFile()
    {
        var store = new CanvasStore(_path);
        var firstDocument = new CanvasDocument
        {
            Canvases =
            [
                new CanvasItem
                {
                    Text = "first"
                }
            ]
        };
        var secondDocument = new CanvasDocument
        {
            Canvases =
            [
                new CanvasItem
                {
                    Text = "second"
                }
            ]
        };

        await store.SaveAsync(firstDocument, CancellationToken.None);
        await store.SaveAsync(secondDocument, CancellationToken.None);

        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Single(loaded.Canvases);
        Assert.Equal("second", loaded.Canvases[0].Text);
        Assert.False(File.Exists(_path + ".tmp"));
    }

    private static async Task WaitForFreshTimestampSecondAsync()
    {
        var currentTimestamp = DateTimeOffset.Now.ToString("yyyyMMddHHmmss");
        while (DateTimeOffset.Now.ToString("yyyyMMddHHmmss") == currentTimestamp)
        {
            await Task.Delay(10, CancellationToken.None);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
