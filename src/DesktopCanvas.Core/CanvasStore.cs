using System.Text.Json;

namespace DesktopCanvas.Core;

public sealed class CanvasStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _path;

    public CanvasStore(string path)
    {
        _path = path;
    }

    public async Task<CanvasDocument> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return new CanvasDocument();
        }

        try
        {
            await using var stream = File.OpenRead(_path);
            var document = await JsonSerializer.DeserializeAsync<CanvasDocument>(stream, JsonOptions, cancellationToken);
            return document ?? new CanvasDocument();
        }
        catch (JsonException)
        {
            PreserveCorruptFile();
            return new CanvasDocument();
        }
    }

    public async Task SaveAsync(CanvasDocument document, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = _path + ".tmp";
        await using (var stream = File.Create(tempPath))
        {
            await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken);
        }

        if (File.Exists(_path))
        {
            File.Replace(tempPath, _path, destinationBackupFileName: null);
            return;
        }

        File.Move(tempPath, _path);
    }

    private void PreserveCorruptFile()
    {
        var corruptPath = _path + ".corrupt-" + DateTimeOffset.Now.ToString("yyyyMMddHHmmssfff") + "-" + Guid.NewGuid().ToString("N");
        File.Move(_path, corruptPath);
    }
}
