# Desktop Canvas Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows 11 WPF desktop canvas app that embeds editable canvas panels into the desktop WorkerW/Progman layer on the primary monitor.

**Architecture:** The solution uses a WPF app for the desktop host window and UI, plus a small core library for models, persistence, and rectangle layout rules. Win32 interop is isolated behind `DesktopHostService`, while canvas movement, resizing, snapping, collision prevention, and JSON storage stay testable outside WPF.

**Tech Stack:** C# WPF, .NET 9 Windows target, Win32 P/Invoke, System.Text.Json, xUnit.

---

## File Structure

- `DesktopCanvas.sln`: solution file.
- `src/DesktopCanvas.App/DesktopCanvas.App.csproj`: WPF application project targeting `net9.0-windows`.
- `src/DesktopCanvas.App/App.xaml`: WPF application resource entry.
- `src/DesktopCanvas.App/App.xaml.cs`: startup, service wiring, tray lifecycle.
- `src/DesktopCanvas.App/MainWindow.xaml`: transparent primary-screen host surface.
- `src/DesktopCanvas.App/MainWindow.xaml.cs`: window handle setup, workspace view model binding, closing behavior.
- `src/DesktopCanvas.App/Interop/NativeMethods.cs`: P/Invoke declarations and constants.
- `src/DesktopCanvas.App/Services/DesktopHostService.cs`: WorkerW/Progman discovery, embed, validation, fallback state.
- `src/DesktopCanvas.App/Services/TrayService.cs`: system tray icon and commands.
- `src/DesktopCanvas.App/ViewModels/CanvasWorkspaceViewModel.cs`: canvas collection, commands, save debounce.
- `src/DesktopCanvas.App/ViewModels/CanvasPanelViewModel.cs`: per-canvas editable state.
- `src/DesktopCanvas.App/Views/CanvasPanelView.xaml`: canvas panel visual tree.
- `src/DesktopCanvas.App/Views/CanvasPanelView.xaml.cs`: drag, edge resize, corner resize, proportional scale, and focus interaction.
- `src/DesktopCanvas.Core/DesktopCanvas.Core.csproj`: class library for testable logic.
- `src/DesktopCanvas.Core/CanvasDocument.cs`: persisted document model.
- `src/DesktopCanvas.Core/CanvasItem.cs`: single canvas model.
- `src/DesktopCanvas.Core/CanvasRect.cs`: rectangle value type.
- `src/DesktopCanvas.Core/CanvasLayoutService.cs`: snap, clamp, collision rules.
- `src/DesktopCanvas.Core/CanvasStore.cs`: JSON persistence.
- `tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj`: xUnit tests.
- `tests/DesktopCanvas.Core.Tests/CanvasLayoutServiceTests.cs`: layout behavior tests.
- `tests/DesktopCanvas.Core.Tests/CanvasStoreTests.cs`: persistence behavior tests.

## Prerequisites

- The current machine has .NET runtimes but no .NET SDK. Build commands require a .NET SDK visible to `dotnet --info`.
- Use .NET 9 SDK when available because the machine already has `.NETCore.App 9.0.4` and `Microsoft.WindowsDesktop.App 9.0.4` runtimes.
- If `dotnet --info` still reports `No SDKs were found`, install the .NET 9 SDK before running build and test commands.

---

### Task 1: Scaffold Solution And Projects

**Files:**
- Create: `DesktopCanvas.sln`
- Create: `src/DesktopCanvas.App/DesktopCanvas.App.csproj`
- Create: `src/DesktopCanvas.Core/DesktopCanvas.Core.csproj`
- Create: `tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj`

- [ ] **Step 1: Verify SDK availability**

Run:

```powershell
dotnet --info
```

Expected if SDK is available:

```text
.NET SDKs installed:
  9.x.x
```

If the command says `No SDKs were found`, install the .NET 9 SDK and rerun the command before continuing.

- [ ] **Step 2: Create the solution and projects**

Run:

```powershell
dotnet new sln -n DesktopCanvas
dotnet new wpf -n DesktopCanvas.App -o src/DesktopCanvas.App -f net9.0-windows
dotnet new classlib -n DesktopCanvas.Core -o src/DesktopCanvas.Core -f net9.0
dotnet new xunit -n DesktopCanvas.Core.Tests -o tests/DesktopCanvas.Core.Tests -f net9.0
dotnet sln DesktopCanvas.sln add src/DesktopCanvas.App/DesktopCanvas.App.csproj
dotnet sln DesktopCanvas.sln add src/DesktopCanvas.Core/DesktopCanvas.Core.csproj
dotnet sln DesktopCanvas.sln add tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj
dotnet add src/DesktopCanvas.App/DesktopCanvas.App.csproj reference src/DesktopCanvas.Core/DesktopCanvas.Core.csproj
dotnet add tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj reference src/DesktopCanvas.Core/DesktopCanvas.Core.csproj
```

Expected: solution and project files are created and all `dotnet sln add` / `dotnet add reference` commands succeed.

- [ ] **Step 3: Replace app project file with explicit Windows settings**

Edit `src/DesktopCanvas.App/DesktopCanvas.App.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net9.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\DesktopCanvas.Core\DesktopCanvas.Core.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: Add app manifest for DPI awareness**

Create `src/DesktopCanvas.App/app.manifest`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="1.0.0.0" name="DesktopCanvas.App"/>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
```

- [ ] **Step 5: Run the empty solution build**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build succeeds.

- [ ] **Step 6: Commit scaffold**

Run:

```powershell
git add DesktopCanvas.sln src tests
git commit -m "chore: scaffold desktop canvas solution"
```

---

### Task 2: Add Core Models And Persistence Tests

**Files:**
- Create: `src/DesktopCanvas.Core/CanvasDocument.cs`
- Create: `src/DesktopCanvas.Core/CanvasItem.cs`
- Create: `src/DesktopCanvas.Core/CanvasRect.cs`
- Create: `src/DesktopCanvas.Core/CanvasStore.cs`
- Create: `tests/DesktopCanvas.Core.Tests/CanvasStoreTests.cs`

- [ ] **Step 1: Write failing persistence tests**

Create `tests/DesktopCanvas.Core.Tests/CanvasStoreTests.cs`:

```csharp
using System.Text.Json;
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
```

- [ ] **Step 2: Run tests and verify failure**

Run:

```powershell
dotnet test tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj --filter CanvasStoreTests
```

Expected: compile fails because `CanvasStore`, `CanvasDocument`, and `CanvasItem` do not exist.

- [ ] **Step 3: Implement core model files**

Create `src/DesktopCanvas.Core/CanvasDocument.cs`:

```csharp
namespace DesktopCanvas.Core;

public sealed class CanvasDocument
{
    public int Version { get; set; } = 1;
    public List<CanvasItem> Canvases { get; set; } = [];
}
```

Create `src/DesktopCanvas.Core/CanvasItem.cs`:

```csharp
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
```

Create `src/DesktopCanvas.Core/CanvasRect.cs`:

```csharp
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
```

- [ ] **Step 4: Implement JSON store**

Create `src/DesktopCanvas.Core/CanvasStore.cs`:

```csharp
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
            File.Delete(_path);
        }

        File.Move(tempPath, _path);
    }

    private void PreserveCorruptFile()
    {
        var corruptPath = _path + ".corrupt-" + DateTimeOffset.Now.ToString("yyyyMMddHHmmss");
        File.Move(_path, corruptPath, overwrite: true);
    }
}
```

- [ ] **Step 5: Run persistence tests**

Run:

```powershell
dotnet test tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj --filter CanvasStoreTests
```

Expected: all `CanvasStoreTests` pass.

- [ ] **Step 6: Commit core models and persistence**

Run:

```powershell
git add src/DesktopCanvas.Core tests/DesktopCanvas.Core.Tests
git commit -m "feat: add canvas persistence model"
```

---

### Task 3: Add Layout Service With Snap And Collision Tests

**Files:**
- Create: `src/DesktopCanvas.Core/CanvasLayoutService.cs`
- Create: `tests/DesktopCanvas.Core.Tests/CanvasLayoutServiceTests.cs`

- [ ] **Step 1: Write failing layout tests**

Create `tests/DesktopCanvas.Core.Tests/CanvasLayoutServiceTests.cs`:

```csharp
using DesktopCanvas.Core;

namespace DesktopCanvas.Core.Tests;

public sealed class CanvasLayoutServiceTests
{
    [Fact]
    public void Move_SnapsToScreenLeft_WhenWithinThreshold()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());
        var result = service.Move(
            movingId: Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            proposed: new CanvasRect(7, 40, 100, 100),
            workspace: new CanvasRect(0, 0, 800, 600),
            existing: []);

        Assert.Equal(0, result.X);
        Assert.Equal(40, result.Y);
    }

    [Fact]
    public void Move_SnapsToOtherCanvasRightEdge_WhenWithinThreshold()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            movingId,
            new CanvasRect(208, 20, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(10, 20, 200, 120))]);

        Assert.Equal(210, result.X);
    }

    [Fact]
    public void Move_ClampsInsideWorkspace()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            Guid.NewGuid(),
            new CanvasRect(760, 560, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(700, result.X);
        Assert.Equal(500, result.Y);
    }

    [Fact]
    public void Move_PreventsOverlapByStoppingAtNearestLegalLeftPosition()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            movingId,
            new CanvasRect(160, 100, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(200, 100, 100, 100))]);

        Assert.Equal(100, result.X);
        Assert.Equal(100, result.Y);
    }

    [Fact]
    public void Resize_EnforcesMinimumSize()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            Guid.NewGuid(),
            new CanvasRect(50, 50, 320, 200),
            new CanvasRect(50, 50, 80, 40),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(160, result.Width);
        Assert.Equal(100, result.Height);
    }

    [Fact]
    public void Resize_StopsBeforeOverlappingOtherCanvas()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            movingId,
            new CanvasRect(10, 10, 160, 100),
            new CanvasRect(10, 10, 260, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(220, 10, 100, 100))]);

        Assert.Equal(210, result.Width);
    }

    [Fact]
    public void Resize_FromLeft_StopsBeforeOverlappingOtherCanvas()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            movingId,
            new CanvasRect(300, 10, 180, 100),
            new CanvasRect(180, 10, 300, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(80, 10, 120, 100))]);

        Assert.Equal(210, result.X);
        Assert.Equal(270, result.Width);
    }
}
```

- [ ] **Step 2: Run tests and verify failure**

Run:

```powershell
dotnet test tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj --filter CanvasLayoutServiceTests
```

Expected: compile fails because `CanvasLayoutService`, `CanvasLayoutOptions`, and `CanvasLayoutItem` do not exist.

- [ ] **Step 3: Implement layout service**

Create `src/DesktopCanvas.Core/CanvasLayoutService.cs`:

```csharp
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
        var snapped = Snap(proposed, workspace, existing.Where(item => item.Id != movingId).ToArray());
        var clamped = ClampInside(snapped, workspace);
        return ResolveMoveOverlap(clamped, existing.Where(item => item.Id != movingId).ToArray());
    }

    public CanvasRect Resize(Guid movingId, CanvasRect original, CanvasRect proposed, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var rect = proposed.WithSize(
            Math.Max(_options.MinWidth, proposed.Width),
            Math.Max(_options.MinHeight, proposed.Height));

        if (proposed.Left != original.Left && rect.Width == _options.MinWidth)
        {
            rect = rect.WithPosition(original.Right - rect.Width, rect.Y);
        }

        if (proposed.Top != original.Top && rect.Height == _options.MinHeight)
        {
            rect = rect.WithPosition(rect.X, original.Bottom - rect.Height);
        }

        rect = ClampInside(rect, workspace);

        foreach (var item in existing.Where(item => item.Id != movingId))
        {
            if (!rect.Intersects(item.Rect))
            {
                continue;
            }

            if (proposed.Left < item.Rect.Left && proposed.Right > item.Rect.Left)
            {
                rect = rect.WithSize(Math.Max(_options.MinWidth, item.Rect.Left - rect.Left - _options.SnapThreshold), rect.Height);
            }

            if (proposed.Left < item.Rect.Right && proposed.Right > item.Rect.Right && proposed.Left != original.Left)
            {
                var left = item.Rect.Right + _options.SnapThreshold;
                rect = rect.WithLeft(left);
            }

            if (proposed.Top < item.Rect.Top && proposed.Bottom > item.Rect.Top)
            {
                rect = rect.WithSize(rect.Width, Math.Max(_options.MinHeight, item.Rect.Top - rect.Top - _options.SnapThreshold));
            }

            if (proposed.Top < item.Rect.Bottom && proposed.Bottom > item.Rect.Bottom && proposed.Top != original.Top)
            {
                var top = item.Rect.Bottom + _options.SnapThreshold;
                rect = rect.WithTop(top);
            }
        }

        return ClampInside(rect, workspace);
    }

    private CanvasRect Snap(CanvasRect rect, CanvasRect workspace, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var x = rect.X;
        var y = rect.Y;

        if (Near(rect.Left, workspace.Left))
        {
            x = workspace.Left;
        }
        else if (Near(rect.Right, workspace.Right))
        {
            x = workspace.Right - rect.Width;
        }

        if (Near(rect.Top, workspace.Top))
        {
            y = workspace.Top;
        }
        else if (Near(rect.Bottom, workspace.Bottom))
        {
            y = workspace.Bottom - rect.Height;
        }

        foreach (var item in existing)
        {
            if (Near(rect.Left, item.Rect.Right))
            {
                x = item.Rect.Right;
            }
            else if (Near(rect.Right, item.Rect.Left))
            {
                x = item.Rect.Left - rect.Width;
            }

            if (Near(rect.Top, item.Rect.Bottom))
            {
                y = item.Rect.Bottom;
            }
            else if (Near(rect.Bottom, item.Rect.Top))
            {
                y = item.Rect.Top - rect.Height;
            }
        }

        return rect.WithPosition(x, y);
    }

    private CanvasRect ClampInside(CanvasRect rect, CanvasRect workspace)
    {
        var x = Math.Clamp(rect.X, workspace.Left, workspace.Right - rect.Width);
        var y = Math.Clamp(rect.Y, workspace.Top, workspace.Bottom - rect.Height);
        return rect.WithPosition(x, y);
    }

    private CanvasRect ResolveMoveOverlap(CanvasRect rect, IReadOnlyList<CanvasLayoutItem> existing)
    {
        var result = rect;

        foreach (var item in existing)
        {
            if (!result.Intersects(item.Rect))
            {
                continue;
            }

            var leftCandidate = item.Rect.Left - result.Width;
            var rightCandidate = item.Rect.Right;
            var topCandidate = item.Rect.Top - result.Height;
            var bottomCandidate = item.Rect.Bottom;

            var candidates = new[]
            {
                result.WithPosition(leftCandidate, result.Y),
                result.WithPosition(rightCandidate, result.Y),
                result.WithPosition(result.X, topCandidate),
                result.WithPosition(result.X, bottomCandidate)
            };

            result = candidates
                .Where(candidate => existing.All(other => !candidate.Intersects(other.Rect)))
                .OrderBy(candidate => DistanceSquared(candidate.X, candidate.Y, rect.X, rect.Y))
                .FirstOrDefault(result);
        }

        return result;
    }

    private bool Near(double value, double target)
    {
        return Math.Abs(value - target) <= _options.SnapThreshold;
    }

    private static double DistanceSquared(double x1, double y1, double x2, double y2)
    {
        var dx = x1 - x2;
        var dy = y1 - y2;
        return dx * dx + dy * dy;
    }
}
```

- [ ] **Step 4: Run layout tests**

Run:

```powershell
dotnet test tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj --filter CanvasLayoutServiceTests
```

Expected: all `CanvasLayoutServiceTests` pass.

- [ ] **Step 5: Run all core tests**

Run:

```powershell
dotnet test tests/DesktopCanvas.Core.Tests/DesktopCanvas.Core.Tests.csproj
```

Expected: all tests pass.

- [ ] **Step 6: Commit layout service**

Run:

```powershell
git add src/DesktopCanvas.Core tests/DesktopCanvas.Core.Tests
git commit -m "feat: add canvas layout rules"
```

---

### Task 4: Add WPF Application Shell And Workspace View Models

**Files:**
- Modify: `src/DesktopCanvas.App/App.xaml`
- Modify: `src/DesktopCanvas.App/App.xaml.cs`
- Modify: `src/DesktopCanvas.App/MainWindow.xaml`
- Modify: `src/DesktopCanvas.App/MainWindow.xaml.cs`
- Create: `src/DesktopCanvas.App/ViewModels/ObservableObject.cs`
- Create: `src/DesktopCanvas.App/ViewModels/RelayCommand.cs`
- Create: `src/DesktopCanvas.App/ViewModels/CanvasPanelViewModel.cs`
- Create: `src/DesktopCanvas.App/ViewModels/CanvasWorkspaceViewModel.cs`

- [ ] **Step 1: Add view model infrastructure**

Create `src/DesktopCanvas.App/ViewModels/ObservableObject.cs`:

```csharp
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DesktopCanvas.App.ViewModels;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    protected void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
```

Create `src/DesktopCanvas.App/ViewModels/RelayCommand.cs`:

```csharp
using System.Windows.Input;

namespace DesktopCanvas.App.ViewModels;

public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Predicate<object?>? _canExecute;

    public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
```

- [ ] **Step 2: Add canvas panel view model**

Create `src/DesktopCanvas.App/ViewModels/CanvasPanelViewModel.cs`:

```csharp
using DesktopCanvas.Core;

namespace DesktopCanvas.App.ViewModels;

public sealed class CanvasPanelViewModel : ObservableObject
{
    private double _x;
    private double _y;
    private double _width;
    private double _height;
    private string _text;
    private double _fontSize;
    private string _textColor;
    private bool _isSelected;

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

    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public double Width { get => _width; set => SetProperty(ref _width, value); }
    public double Height { get => _height; set => SetProperty(ref _height, value); }
    public string Text { get => _text; set => SetProperty(ref _text, value); }
    public double FontSize { get => _fontSize; set => SetProperty(ref _fontSize, value); }
    public string TextColor { get => _textColor; set => SetProperty(ref _textColor, value); }
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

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
```

- [ ] **Step 3: Add workspace view model**

Create `src/DesktopCanvas.App/ViewModels/CanvasWorkspaceViewModel.cs`:

```csharp
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using DesktopCanvas.Core;

namespace DesktopCanvas.App.ViewModels;

public sealed class CanvasWorkspaceViewModel : ObservableObject
{
    private readonly CanvasLayoutService _layoutService;
    private readonly CanvasStore _store;
    private readonly DispatcherTimer _saveTimer;
    private CanvasRect _workspaceRect;
    private CanvasPanelViewModel? _selectedCanvas;

    public CanvasWorkspaceViewModel(CanvasStore store)
    {
        _store = store;
        _layoutService = new CanvasLayoutService(new CanvasLayoutOptions());
        _workspaceRect = new CanvasRect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveTimer.Tick += async (_, _) => await SaveNowAsync();

        AddCanvasCommand = new RelayCommand(_ => AddCanvas());
        DeleteCanvasCommand = new RelayCommand(_ => DeleteSelectedCanvas(), _ => SelectedCanvas is not null);
        IncreaseFontCommand = new RelayCommand(_ => ChangeFontSize(1), _ => SelectedCanvas is not null);
        DecreaseFontCommand = new RelayCommand(_ => ChangeFontSize(-1), _ => SelectedCanvas is not null);
        SetColorCommand = new RelayCommand(color => SetSelectedColor(color as string), _ => SelectedCanvas is not null);
    }

    public ObservableCollection<CanvasPanelViewModel> Canvases { get; } = [];
    public ICommand AddCanvasCommand { get; }
    public ICommand DeleteCanvasCommand { get; }
    public ICommand IncreaseFontCommand { get; }
    public ICommand DecreaseFontCommand { get; }
    public ICommand SetColorCommand { get; }

    public CanvasPanelViewModel? SelectedCanvas
    {
        get => _selectedCanvas;
        set
        {
            if (_selectedCanvas == value)
            {
                return;
            }

            if (_selectedCanvas is not null)
            {
                _selectedCanvas.IsSelected = false;
            }

            _selectedCanvas = value;

            if (_selectedCanvas is not null)
            {
                _selectedCanvas.IsSelected = true;
            }

            RaisePropertyChanged();
            RaiseCommandStates();
        }
    }

    public async Task LoadAsync()
    {
        var document = await _store.LoadAsync(CancellationToken.None);
        Canvases.Clear();

        foreach (var item in document.Canvases)
        {
            AddCanvasViewModel(new CanvasPanelViewModel(item));
        }
    }

    public void SetWorkspaceSize(double width, double height)
    {
        _workspaceRect = new CanvasRect(0, 0, width, height);
    }

    public void AddCanvas()
    {
        var item = new CanvasItem
        {
            X = 40 + Canvases.Count * 24,
            Y = 40 + Canvases.Count * 24
        };

        var vm = new CanvasPanelViewModel(item);
        AddCanvasViewModel(vm);
        SelectedCanvas = vm;
        QueueSave();
    }

    public void DeleteSelectedCanvas()
    {
        if (SelectedCanvas is null)
        {
            return;
        }

        var canvas = SelectedCanvas;
        Canvases.Remove(canvas);
        SelectedCanvas = null;
        QueueSave();
    }

    public void MoveCanvas(CanvasPanelViewModel canvas, CanvasRect proposed)
    {
        var rect = _layoutService.Move(canvas.Id, proposed, _workspaceRect, ToLayoutItems());
        canvas.ApplyRect(rect);
    }

    public void ResizeCanvas(CanvasPanelViewModel canvas, CanvasRect proposed)
    {
        var rect = _layoutService.Resize(canvas.Id, canvas.ToRect(), proposed, _workspaceRect, ToLayoutItems());
        canvas.ApplyRect(rect);
    }

    public void CommitInteraction()
    {
        QueueSave();
    }

    private void AddCanvasViewModel(CanvasPanelViewModel vm)
    {
        vm.PropertyChanged += CanvasPropertyChanged;
        Canvases.Add(vm);
    }

    private void CanvasPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CanvasPanelViewModel.Text) or nameof(CanvasPanelViewModel.FontSize) or nameof(CanvasPanelViewModel.TextColor))
        {
            QueueSave();
        }
    }

    private IReadOnlyList<CanvasLayoutItem> ToLayoutItems()
    {
        return Canvases.Select(canvas => new CanvasLayoutItem(canvas.Id, canvas.ToRect())).ToArray();
    }

    private void ChangeFontSize(double delta)
    {
        if (SelectedCanvas is null)
        {
            return;
        }

        SelectedCanvas.FontSize = Math.Clamp(SelectedCanvas.FontSize + delta, 10, 72);
        QueueSave();
    }

    private void SetSelectedColor(string? color)
    {
        if (SelectedCanvas is null || string.IsNullOrWhiteSpace(color))
        {
            return;
        }

        SelectedCanvas.TextColor = color;
        QueueSave();
    }

    private void QueueSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private async Task SaveNowAsync()
    {
        _saveTimer.Stop();
        var document = new CanvasDocument
        {
            Canvases = Canvases.Select(canvas => canvas.ToModel()).ToList()
        };
        await _store.SaveAsync(document, CancellationToken.None);
    }

    private void RaiseCommandStates()
    {
        ((RelayCommand)DeleteCanvasCommand).RaiseCanExecuteChanged();
        ((RelayCommand)IncreaseFontCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DecreaseFontCommand).RaiseCanExecuteChanged();
        ((RelayCommand)SetColorCommand).RaiseCanExecuteChanged();
    }
}
```

- [ ] **Step 4: Add main WPF shell**

Replace `src/DesktopCanvas.App/MainWindow.xaml`:

```xml
<Window x:Class="DesktopCanvas.App.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:views="clr-namespace:DesktopCanvas.App.Views"
        Title="Desktop Canvas"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        ResizeMode="NoResize"
        ShowInTaskbar="False"
        Topmost="False">
    <Canvas Background="Transparent"
            Width="{Binding RelativeSource={RelativeSource AncestorType=Window}, Path=ActualWidth}"
            Height="{Binding RelativeSource={RelativeSource AncestorType=Window}, Path=ActualHeight}">
        <ItemsControl ItemsSource="{Binding Canvases}">
            <ItemsControl.ItemsPanel>
                <ItemsPanelTemplate>
                    <Canvas />
                </ItemsPanelTemplate>
            </ItemsControl.ItemsPanel>
            <ItemsControl.ItemContainerStyle>
                <Style TargetType="ContentPresenter">
                    <Setter Property="Canvas.Left" Value="{Binding X}" />
                    <Setter Property="Canvas.Top" Value="{Binding Y}" />
                </Style>
            </ItemsControl.ItemContainerStyle>
            <ItemsControl.ItemTemplate>
                <DataTemplate>
                    <views:CanvasPanelView />
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>
    </Canvas>
</Window>
```

Replace `src/DesktopCanvas.App/MainWindow.xaml.cs`:

```csharp
using System.Windows;
using DesktopCanvas.App.ViewModels;

namespace DesktopCanvas.App;

public partial class MainWindow : Window
{
    private readonly CanvasWorkspaceViewModel _workspace;

    public MainWindow(CanvasWorkspaceViewModel workspace)
    {
        InitializeComponent();
        _workspace = workspace;
        DataContext = workspace;
        Loaded += OnLoaded;
        SizeChanged += OnSizeChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        _workspace.SetWorkspaceSize(Width, Height);
        await _workspace.LoadAsync();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _workspace.SetWorkspaceSize(e.NewSize.Width, e.NewSize.Height);
    }
}
```

- [ ] **Step 5: Wire app startup**

Replace `src/DesktopCanvas.App/App.xaml`:

```xml
<Application x:Class="DesktopCanvas.App.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             ShutdownMode="OnExplicitShutdown">
    <Application.Resources />
</Application>
```

Replace `src/DesktopCanvas.App/App.xaml.cs`:

```csharp
using System.IO;
using System.Windows;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : Application
{
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        var workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        _mainWindow = new MainWindow(workspace);
        _mainWindow.Show();
    }
}
```

- [ ] **Step 6: Build shell**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build fails until `CanvasPanelView` is added in Task 5. This task is complete when all files above exist and the only compile error names `CanvasPanelView`.

- [ ] **Step 7: Commit shell and view models**

Run:

```powershell
git add src/DesktopCanvas.App
git commit -m "feat: add desktop canvas workspace shell"
```

---

### Task 5: Add Canvas Panel UI And Editing Controls

**Files:**
- Create: `src/DesktopCanvas.App/Views/CanvasPanelView.xaml`
- Create: `src/DesktopCanvas.App/Views/CanvasPanelView.xaml.cs`

- [ ] **Step 1: Add canvas panel XAML**

Create `src/DesktopCanvas.App/Views/CanvasPanelView.xaml`:

```xml
<UserControl x:Class="DesktopCanvas.App.Views.CanvasPanelView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Width="{Binding Width}"
             Height="{Binding Height}">
    <Border x:Name="PanelBorder"
            BorderThickness="1"
            BorderBrush="#80374151"
            Background="#EAF8FAFC"
            CornerRadius="6"
            MouseLeftButtonDown="PanelBorder_OnMouseLeftButtonDown">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="28" />
                <RowDefinition Height="*" />
            </Grid.RowDefinitions>

            <DockPanel Grid.Row="0"
                       Background="#DDE5E7EB"
                       LastChildFill="False"
                       MouseLeftButtonDown="Header_OnMouseLeftButtonDown"
                       MouseMove="Header_OnMouseMove"
                       MouseLeftButtonUp="Header_OnMouseLeftButtonUp">
                <Button Content="×"
                        Width="26"
                        Height="22"
                        Margin="3"
                        Command="{Binding DataContext.DeleteCanvasCommand, RelativeSource={RelativeSource AncestorType=Window}}" />
                <Button Content="A+"
                        Width="34"
                        Height="22"
                        Margin="3"
                        Command="{Binding DataContext.IncreaseFontCommand, RelativeSource={RelativeSource AncestorType=Window}}" />
                <Button Content="A-"
                        Width="34"
                        Height="22"
                        Margin="3"
                        Command="{Binding DataContext.DecreaseFontCommand, RelativeSource={RelativeSource AncestorType=Window}}" />
                <ComboBox Width="86"
                          Height="22"
                          Margin="3"
                          SelectedValue="{Binding TextColor}"
                          SelectedValuePath="Tag">
                    <ComboBoxItem Content="深灰" Tag="#FF1F2937" />
                    <ComboBoxItem Content="蓝色" Tag="#FF2563EB" />
                    <ComboBoxItem Content="绿色" Tag="#FF047857" />
                    <ComboBoxItem Content="红色" Tag="#FFDC2626" />
                    <ComboBoxItem Content="紫色" Tag="#FF7C3AED" />
                </ComboBox>
            </DockPanel>

            <TextBox Grid.Row="1"
                     Text="{Binding Text, UpdateSourceTrigger=PropertyChanged}"
                     FontSize="{Binding FontSize}"
                     Foreground="{Binding TextColor}"
                     Background="Transparent"
                     BorderThickness="0"
                     TextWrapping="Wrap"
                     AcceptsReturn="True"
                     VerticalScrollBarVisibility="Auto"
                     Padding="10"
                     GotKeyboardFocus="TextBox_OnGotKeyboardFocus" />

            <Button Width="32"
                    Height="22"
                    HorizontalAlignment="Right"
                    VerticalAlignment="Bottom"
                    Margin="0,0,20,2"
                    Content="⤢"
                    ToolTip="整体缩放"
                    Click="ScaleButton_OnClick" />

            <Border Width="16"
                    Height="16"
                    HorizontalAlignment="Right"
                    VerticalAlignment="Bottom"
                    Background="#66374151"
                    Cursor="SizeNWSE"
                    Tag="BottomRight"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
        </Grid>
    </Border>
</UserControl>
```

- [ ] **Step 2: Add the remaining edge and corner handles**

Add these handle elements inside the same `Grid`, after the bottom-right handle:

```xml
            <Border Width="16"
                    Height="16"
                    HorizontalAlignment="Left"
                    VerticalAlignment="Bottom"
                    Background="#66374151"
                    Cursor="SizeNESW"
                    Tag="BottomLeft"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Width="16"
                    Height="16"
                    HorizontalAlignment="Right"
                    VerticalAlignment="Top"
                    Background="#66374151"
                    Cursor="SizeNESW"
                    Tag="TopRight"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Width="16"
                    Height="16"
                    HorizontalAlignment="Left"
                    VerticalAlignment="Top"
                    Background="#66374151"
                    Cursor="SizeNWSE"
                    Tag="TopLeft"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Height="8"
                    HorizontalAlignment="Stretch"
                    VerticalAlignment="Top"
                    Background="Transparent"
                    Cursor="SizeNS"
                    Tag="Top"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Height="8"
                    HorizontalAlignment="Stretch"
                    VerticalAlignment="Bottom"
                    Background="Transparent"
                    Cursor="SizeNS"
                    Tag="Bottom"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Width="8"
                    HorizontalAlignment="Left"
                    VerticalAlignment="Stretch"
                    Background="Transparent"
                    Cursor="SizeWE"
                    Tag="Left"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
            <Border Width="8"
                    HorizontalAlignment="Right"
                    VerticalAlignment="Stretch"
                    Background="Transparent"
                    Cursor="SizeWE"
                    Tag="Right"
                    MouseLeftButtonDown="ResizeHandle_OnMouseLeftButtonDown"
                    MouseMove="ResizeHandle_OnMouseMove"
                    MouseLeftButtonUp="ResizeHandle_OnMouseLeftButtonUp" />
```

- [ ] **Step 3: Add panel interaction code-behind**

Create `src/DesktopCanvas.App/Views/CanvasPanelView.xaml.cs`:

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App.Views;

public partial class CanvasPanelView : UserControl
{
    private Point _startMouse;
    private CanvasRect _startRect;
    private string _resizeMode = "";
    private bool _isDragging;
    private bool _isResizing;

    public CanvasPanelView()
    {
        InitializeComponent();
    }

    private CanvasPanelViewModel? Panel => DataContext as CanvasPanelViewModel;
    private CanvasWorkspaceViewModel? Workspace => Window.GetWindow(this)?.DataContext as CanvasWorkspaceViewModel;

    private void PanelBorder_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        SelectPanel();
    }

    private void TextBox_OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        SelectPanel();
    }

    private void Header_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Panel is null)
        {
            return;
        }

        SelectPanel();
        _isDragging = true;
        _startMouse = e.GetPosition(Window.GetWindow(this));
        _startRect = Panel.ToRect();
        Mouse.Capture((IInputElement)sender);
        e.Handled = true;
    }

    private void Header_OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || Panel is null || Workspace is null)
        {
            return;
        }

        var current = e.GetPosition(Window.GetWindow(this));
        var dx = current.X - _startMouse.X;
        var dy = current.Y - _startMouse.Y;
        Workspace.MoveCanvas(Panel, _startRect.WithPosition(_startRect.X + dx, _startRect.Y + dy));
    }

    private void Header_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        Mouse.Capture(null);
        Workspace?.CommitInteraction();
        e.Handled = true;
    }

    private void ResizeHandle_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Panel is null)
        {
            return;
        }

        SelectPanel();
        _isResizing = true;
        _resizeMode = (sender as FrameworkElement)?.Tag as string ?? "BottomRight";
        _startMouse = e.GetPosition(Window.GetWindow(this));
        _startRect = Panel.ToRect();
        Mouse.Capture((IInputElement)sender);
        e.Handled = true;
    }

    private void ResizeHandle_OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isResizing || Panel is null || Workspace is null)
        {
            return;
        }

        var current = e.GetPosition(Window.GetWindow(this));
        var dx = current.X - _startMouse.X;
        var dy = current.Y - _startMouse.Y;
        Workspace.ResizeCanvas(Panel, BuildResizedRect(dx, dy));
    }

    private void ResizeHandle_OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isResizing)
        {
            return;
        }

        _isResizing = false;
        Mouse.Capture(null);
        Workspace?.CommitInteraction();
        e.Handled = true;
    }

    private void ScaleButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (Panel is null || Workspace is null)
        {
            return;
        }

        SelectPanel();
        var rect = Panel.ToRect();
        Workspace.ResizeCanvas(Panel, rect.WithSize(rect.Width * 1.1, rect.Height * 1.1));
        Workspace.CommitInteraction();
    }

    private CanvasRect BuildResizedRect(double dx, double dy)
    {
        var x = _startRect.X;
        var y = _startRect.Y;
        var width = _startRect.Width;
        var height = _startRect.Height;

        if (_resizeMode.Contains("Left", StringComparison.Ordinal))
        {
            x = _startRect.X + dx;
            width = _startRect.Width - dx;
        }
        else if (_resizeMode.Contains("Right", StringComparison.Ordinal))
        {
            width = _startRect.Width + dx;
        }

        if (_resizeMode.Contains("Top", StringComparison.Ordinal))
        {
            y = _startRect.Y + dy;
            height = _startRect.Height - dy;
        }
        else if (_resizeMode.Contains("Bottom", StringComparison.Ordinal))
        {
            height = _startRect.Height + dy;
        }

        return new CanvasRect(x, y, width, height);
    }

    private void SelectPanel()
    {
        if (Panel is not null && Workspace is not null)
        {
            Workspace.SelectedCanvas = Panel;
        }
    }
}
```

- [ ] **Step 4: Build UI**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build succeeds.

- [ ] **Step 5: Run the app in normal mode**

Run:

```powershell
dotnet run --project src/DesktopCanvas.App/DesktopCanvas.App.csproj
```

Expected: transparent WPF host window opens. The tray is not present yet, so close through debugger or stop the process from terminal.

- [ ] **Step 6: Commit canvas panel UI**

Run:

```powershell
git add src/DesktopCanvas.App/Views src/DesktopCanvas.App/MainWindow.xaml
git commit -m "feat: add editable canvas panel UI"
```

---

### Task 6: Add Win32 Desktop Host Service

**Files:**
- Create: `src/DesktopCanvas.App/Interop/NativeMethods.cs`
- Create: `src/DesktopCanvas.App/Services/DesktopHostService.cs`
- Modify: `src/DesktopCanvas.App/MainWindow.xaml.cs`
- Modify: `src/DesktopCanvas.App/App.xaml.cs`

- [ ] **Step 1: Add native methods**

Create `src/DesktopCanvas.App/Interop/NativeMethods.cs`:

```csharp
using System.Runtime.InteropServices;

namespace DesktopCanvas.App.Interop;

internal static partial class NativeMethods
{
    internal const int WM_SPAWN_WORKERW = 0x052C;

    internal delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    [LibraryImport("user32.dll")]
    internal static partial IntPtr SendMessageTimeoutW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    [LibraryImport("user32.dll")]
    internal static partial IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsWindow(IntPtr hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}
```

- [ ] **Step 2: Add desktop host service**

Create `src/DesktopCanvas.App/Services/DesktopHostService.cs`:

```csharp
using System.Windows;
using System.Windows.Interop;
using DesktopCanvas.App.Interop;

namespace DesktopCanvas.App.Services;

public sealed class DesktopHostService
{
    private IntPtr _workerW;
    private IntPtr _hostWindow;

    public bool IsEmbedded => _workerW != IntPtr.Zero && _hostWindow != IntPtr.Zero && NativeMethods.IsWindow(_workerW);

    public bool Embed(Window window)
    {
        _hostWindow = new WindowInteropHelper(window).Handle;
        if (_hostWindow == IntPtr.Zero)
        {
            return false;
        }

        _workerW = FindDesktopWorkerW();
        if (_workerW == IntPtr.Zero)
        {
            return false;
        }

        NativeMethods.SetParent(_hostWindow, _workerW);
        NativeMethods.SetWindowPos(_hostWindow, IntPtr.Zero, 0, 0, (int)SystemParameters.PrimaryScreenWidth, (int)SystemParameters.PrimaryScreenHeight, 0x0040);
        return true;
    }

    public bool ValidateOrReembed(Window window)
    {
        if (IsEmbedded)
        {
            return true;
        }

        return Embed(window);
    }

    private static IntPtr FindDesktopWorkerW()
    {
        var progman = NativeMethods.FindWindow("Progman", null);
        if (progman != IntPtr.Zero)
        {
            NativeMethods.SendMessageTimeoutW(progman, NativeMethods.WM_SPAWN_WORKERW, IntPtr.Zero, IntPtr.Zero, 0, 1000, out _);
        }

        var foundWorkerW = IntPtr.Zero;

        NativeMethods.EnumWindows((topHandle, _) =>
        {
            var shellView = NativeMethods.FindWindowEx(topHandle, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView == IntPtr.Zero)
            {
                return true;
            }

            foundWorkerW = NativeMethods.FindWindowEx(IntPtr.Zero, topHandle, "WorkerW", null);
            return false;
        }, IntPtr.Zero);

        if (foundWorkerW != IntPtr.Zero)
        {
            return foundWorkerW;
        }

        return progman;
    }
}
```

- [ ] **Step 3: Embed after window source is initialized**

Modify `src/DesktopCanvas.App/MainWindow.xaml.cs`:

```csharp
using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;

namespace DesktopCanvas.App;

public partial class MainWindow : Window
{
    private readonly CanvasWorkspaceViewModel _workspace;
    private readonly DesktopHostService _desktopHostService;

    public MainWindow(CanvasWorkspaceViewModel workspace, DesktopHostService desktopHostService)
    {
        InitializeComponent();
        _workspace = workspace;
        _desktopHostService = desktopHostService;
        DataContext = workspace;
        Loaded += OnLoaded;
        SourceInitialized += OnSourceInitialized;
        SizeChanged += OnSizeChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        _workspace.SetWorkspaceSize(Width, Height);
        await _workspace.LoadAsync();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _desktopHostService.Embed(this);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _workspace.SetWorkspaceSize(e.NewSize.Width, e.NewSize.Height);
    }
}
```

- [ ] **Step 4: Wire service in app startup**

Modify `src/DesktopCanvas.App/App.xaml.cs` constructor call:

```csharp
var desktopHost = new DesktopHostService();
_mainWindow = new MainWindow(workspace, desktopHost);
```

Add this using:

```csharp
using DesktopCanvas.App.Services;
```

- [ ] **Step 5: Build desktop host**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build succeeds.

- [ ] **Step 6: Manually verify WorkerW behavior**

Run:

```powershell
dotnet run --project src/DesktopCanvas.App/DesktopCanvas.App.csproj
```

Expected:

- App starts.
- Host window is visually on the desktop layer.
- Pressing `Win + D` does not hide the canvas host in the same way as a normal taskbar window.
- If WorkerW embedding fails, the normal transparent host still appears.

- [ ] **Step 7: Commit desktop host service**

Run:

```powershell
git add src/DesktopCanvas.App
git commit -m "feat: embed canvas host in desktop layer"
```

---

### Task 7: Add Tray Menu, Add Command, Hide, Reload, And Exit

**Files:**
- Create: `src/DesktopCanvas.App/Services/TrayService.cs`
- Modify: `src/DesktopCanvas.App/App.xaml.cs`

- [ ] **Step 1: Add tray service**

Create `src/DesktopCanvas.App/Services/TrayService.cs`:

```csharp
using System.Drawing;
using System.Windows;
using DesktopCanvas.App.ViewModels;
using Forms = System.Windows.Forms;

namespace DesktopCanvas.App.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly MainWindow _window;
    private readonly CanvasWorkspaceViewModel _workspace;
    private readonly DesktopHostService _desktopHostService;

    public TrayService(MainWindow window, CanvasWorkspaceViewModel workspace, DesktopHostService desktopHostService)
    {
        _window = window;
        _workspace = workspace;
        _desktopHostService = desktopHostService;

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Desktop Canvas",
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
    }

    private Forms.ContextMenuStrip BuildMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("新增画布", null, (_, _) => _window.Dispatcher.Invoke(_workspace.AddCanvas));
        menu.Items.Add("显示/隐藏", null, (_, _) => _window.Dispatcher.Invoke(ToggleWindow));
        menu.Items.Add("重载桌面层", null, (_, _) => _window.Dispatcher.Invoke(() => _desktopHostService.Embed(_window)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => _window.Dispatcher.Invoke(ExitApplication));
        return menu;
    }

    private void ToggleWindow()
    {
        if (_window.IsVisible)
        {
            _window.Hide();
        }
        else
        {
            _window.Show();
            _desktopHostService.Embed(_window);
        }
    }

    private void ExitApplication()
    {
        Dispose();
        Application.Current.Shutdown();
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
```

- [ ] **Step 2: Enable Windows Forms reference**

Modify `src/DesktopCanvas.App/DesktopCanvas.App.csproj`:

```xml
<UseWindowsForms>true</UseWindowsForms>
```

Keep the existing `<UseWPF>true</UseWPF>` line.

- [ ] **Step 3: Wire tray service lifecycle**

Modify `src/DesktopCanvas.App/App.xaml.cs`:

```csharp
using System.IO;
using System.Windows;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : Application
{
    private MainWindow? _mainWindow;
    private TrayService? _trayService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        var workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        var desktopHost = new DesktopHostService();
        _mainWindow = new MainWindow(workspace, desktopHost);
        _trayService = new TrayService(_mainWindow, workspace, desktopHost);
        _mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayService?.Dispose();
        base.OnExit(e);
    }
}
```

- [ ] **Step 4: Build tray service**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build succeeds.

- [ ] **Step 5: Manually verify tray commands**

Run:

```powershell
dotnet run --project src/DesktopCanvas.App/DesktopCanvas.App.csproj
```

Expected:

- Tray icon appears.
- `新增画布` adds a canvas.
- `显示/隐藏` toggles all canvases.
- `重载桌面层` calls desktop embedding again.
- `退出` closes the app and removes the tray icon.

- [ ] **Step 6: Commit tray integration**

Run:

```powershell
git add src/DesktopCanvas.App
git commit -m "feat: add tray controls"
```

---

### Task 8: Add Explorer Re-Embed Timer And Save Error Reporting

**Files:**
- Modify: `src/DesktopCanvas.App/Services/DesktopHostService.cs`
- Modify: `src/DesktopCanvas.App/ViewModels/CanvasWorkspaceViewModel.cs`
- Modify: `src/DesktopCanvas.App/App.xaml.cs`

- [ ] **Step 1: Add a re-embed timer in app startup**

Modify `src/DesktopCanvas.App/App.xaml.cs`:

```csharp
using System.IO;
using System.Windows;
using System.Windows.Threading;
using DesktopCanvas.App.Services;
using DesktopCanvas.App.ViewModels;
using DesktopCanvas.Core;

namespace DesktopCanvas.App;

public partial class App : Application
{
    private MainWindow? _mainWindow;
    private TrayService? _trayService;
    private DispatcherTimer? _desktopHostTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var storePath = Path.Combine(appData, "DesktopCanvas", "canvases.json");
        var workspace = new CanvasWorkspaceViewModel(new CanvasStore(storePath));
        var desktopHost = new DesktopHostService();
        _mainWindow = new MainWindow(workspace, desktopHost);
        _trayService = new TrayService(_mainWindow, workspace, desktopHost);
        _mainWindow.Show();

        _desktopHostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _desktopHostTimer.Tick += (_, _) =>
        {
            if (_mainWindow is not null && _mainWindow.IsVisible)
            {
                desktopHost.ValidateOrReembed(_mainWindow);
            }
        };
        _desktopHostTimer.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _desktopHostTimer?.Stop();
        _trayService?.Dispose();
        base.OnExit(e);
    }
}
```

- [ ] **Step 2: Add save error event to workspace**

Modify `src/DesktopCanvas.App/ViewModels/CanvasWorkspaceViewModel.cs` by adding this event:

```csharp
public event EventHandler<string>? SaveFailed;
```

Replace `SaveNowAsync`:

```csharp
private async Task SaveNowAsync()
{
    _saveTimer.Stop();
    var document = new CanvasDocument
    {
        Canvases = Canvases.Select(canvas => canvas.ToModel()).ToList()
    };

    try
    {
        await _store.SaveAsync(document, CancellationToken.None);
    }
    catch (IOException ex)
    {
        SaveFailed?.Invoke(this, ex.Message);
    }
    catch (UnauthorizedAccessException ex)
    {
        SaveFailed?.Invoke(this, ex.Message);
    }
}
```

- [ ] **Step 3: Show save failure balloon in tray service**

Modify `src/DesktopCanvas.App/Services/TrayService.cs` constructor:

```csharp
_workspace.SaveFailed += (_, message) =>
{
    _notifyIcon.ShowBalloonTip(3000, "Desktop Canvas 保存失败", message, Forms.ToolTipIcon.Warning);
};
```

Place the subscription after `_notifyIcon` is created.

- [ ] **Step 4: Build resilience updates**

Run:

```powershell
dotnet build DesktopCanvas.sln
```

Expected: build succeeds.

- [ ] **Step 5: Manually verify Explorer recovery**

Run the app, then restart Explorer:

```powershell
Stop-Process -Name explorer -Force
Start-Process explorer.exe
```

Expected: app keeps in-memory canvases and attempts to re-embed within 5 seconds after Explorer returns.

- [ ] **Step 6: Commit resilience updates**

Run:

```powershell
git add src/DesktopCanvas.App
git commit -m "feat: recover desktop embedding"
```

---

### Task 9: Add Final Publish And Manual Verification

**Files:**
- Modify: `README.md`

- [ ] **Step 1: Add README**

Create `README.md`:

```markdown
# Desktop Canvas

Windows 11 desktop canvas panels embedded into the desktop WorkerW/Progman layer.

## Build

Requires .NET 9 SDK.

```powershell
dotnet build DesktopCanvas.sln
```

## Run

```powershell
dotnet run --project src/DesktopCanvas.App/DesktopCanvas.App.csproj
```

## Publish

```powershell
dotnet publish src/DesktopCanvas.App/DesktopCanvas.App.csproj -c Release -r win-x64 --self-contained false
```

The published executable is under:

`src/DesktopCanvas.App/bin/Release/net9.0-windows/win-x64/publish/`

## Data

Canvas state is stored at:

`%LOCALAPPDATA%\DesktopCanvas\canvases.json`

## Version 1 Limits

- Primary monitor only.
- WorkerW/Progman embedding is a best-effort desktop integration technique.
- Rich text, images, and multi-monitor support are not included.
```

- [ ] **Step 2: Run all automated tests**

Run:

```powershell
dotnet test DesktopCanvas.sln
```

Expected: all tests pass.

- [ ] **Step 3: Build release**

Run:

```powershell
dotnet publish src/DesktopCanvas.App/DesktopCanvas.App.csproj -c Release -r win-x64 --self-contained false
```

Expected: publish succeeds and creates `DesktopCanvas.App.exe` in the publish folder.

- [ ] **Step 4: Manual verification checklist**

Run:

```powershell
src\DesktopCanvas.App\bin\Release\net9.0-windows\win-x64\publish\DesktopCanvas.App.exe
```

Verify:

- Tray icon appears.
- Add at least two canvases.
- Drag one canvas near the screen edge and confirm snap.
- Drag one canvas near another canvas edge and confirm snap.
- Drag a canvas into another canvas and confirm overlap is prevented.
- Resize from each edge and each corner and confirm minimum size.
- Use the proportional scale button and confirm width and height increase together.
- Resize toward another canvas and confirm overlap is prevented.
- Type long text and confirm automatic wrapping.
- Copy and paste text inside a canvas.
- Change font size.
- Change text color.
- Exit and restart the app, then confirm canvas state restores.
- Press `Win + D` and confirm canvas behavior matches the WorkerW desktop-layer target on this Windows 11 machine.

- [ ] **Step 5: Commit README and final verification**

Run:

```powershell
git add README.md
git commit -m "docs: add desktop canvas usage"
```

---

## Self-Review

- Spec coverage: WorkerW desktop embedding is covered by Task 6 and Task 8. Canvas add, delete, edit, copy, paste, font size, color, move, edge resize, corner resize, proportional scale, snap, no overlap, and primary-screen bounds are covered by Tasks 3 through 7. Persistence and corrupt-file handling are covered by Task 2. Tray commands are covered by Task 7. Manual `Win + D` and Explorer restart checks are covered by Tasks 6, 8, and 9.
- Placeholder scan: no `TBD`, `TODO`, or unspecified implementation sections are present.
- Type consistency: `CanvasItem`, `CanvasDocument`, `CanvasRect`, `CanvasLayoutService`, `CanvasStore`, `CanvasPanelViewModel`, `CanvasWorkspaceViewModel`, `DesktopHostService`, and `TrayService` names are consistent across tasks.
