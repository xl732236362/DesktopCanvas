using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using DesktopCanvas.Core;

namespace DesktopCanvas.App.ViewModels;

public sealed class CanvasWorkspaceViewModel : ObservableObject
{
    private const double InitialCanvasOffset = 24;
    private const double InitialCanvasX = 40;
    private const double InitialCanvasY = 40;

    private readonly CanvasLayoutService _layoutService;
    private readonly SemaphoreSlim _saveSemaphore = new(1, 1);
    private readonly DispatcherTimer _saveTimer;
    private readonly CanvasStore _store;
    private CanvasPanelViewModel? _selectedCanvas;
    private int _saveVersion;
    private CanvasRect _workspaceRect;

    public CanvasWorkspaceViewModel(CanvasStore store)
    {
        _store = store;
        _layoutService = new CanvasLayoutService(new CanvasLayoutOptions());
        _workspaceRect = new CanvasRect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _saveTimer.Tick += async (_, _) => await SaveNowAsync();

        AddCanvasCommand = new RelayCommand(_ => TryAddCanvas());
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

    public event EventHandler<string>? SaveFailed;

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
        ClearCanvases();

        foreach (var item in document.Canvases)
        {
            AddCanvasViewModel(new CanvasPanelViewModel(item));
        }
    }

    public void SetWorkspaceSize(double width, double height)
    {
        _workspaceRect = new CanvasRect(0, 0, width, height);
    }

    public bool TryAddCanvas()
    {
        var rect = FindInitialCanvasRect();
        if (rect is null)
        {
            return false;
        }

        var item = new CanvasItem
        {
            X = rect.Value.X,
            Y = rect.Value.Y,
            Width = rect.Value.Width,
            Height = rect.Value.Height
        };

        var vm = new CanvasPanelViewModel(item);
        AddCanvasViewModel(vm);
        SelectedCanvas = vm;
        QueueSave();
        return true;
    }

    public void DeleteSelectedCanvas()
    {
        if (SelectedCanvas is null)
        {
            return;
        }

        var canvas = SelectedCanvas;
        canvas.PropertyChanged -= CanvasPropertyChanged;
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

    public void ScaleCanvas(CanvasPanelViewModel canvas, CanvasRect baseline, double requestedScale)
    {
        var rect = _layoutService.ScaleProportionally(canvas.Id, baseline, requestedScale, _workspaceRect, ToLayoutItems());
        canvas.ApplyRect(rect);
    }

    public void CommitInteraction()
    {
        QueueSave();
    }

    public Task FlushSaveAsync()
    {
        return SaveNowAsync(force: true);
    }

    private void AddCanvasViewModel(CanvasPanelViewModel vm)
    {
        vm.PropertyChanged += CanvasPropertyChanged;
        Canvases.Add(vm);
    }

    private void CanvasPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CanvasPanelViewModel.Text) or
            nameof(CanvasPanelViewModel.FontSize) or
            nameof(CanvasPanelViewModel.TextColor))
        {
            QueueSave();
        }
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

    private void ClearCanvases()
    {
        foreach (var canvas in Canvases)
        {
            canvas.PropertyChanged -= CanvasPropertyChanged;
        }

        Canvases.Clear();
        SelectedCanvas = null;
    }

    private CanvasRect? FindInitialCanvasRect()
    {
        var template = new CanvasItem();
        var existing = ToLayoutItems();

        foreach (var candidate in CreateInitialCanvasCandidates(template.Width, template.Height))
        {
            if (IsInsideWorkspace(candidate) && !OverlapsExisting(candidate, existing))
            {
                return candidate;
            }
        }

        try
        {
            var fallback = _layoutService.Move(
                template.Id,
                new CanvasRect(InitialCanvasX, InitialCanvasY, template.Width, template.Height),
                _workspaceRect,
                existing);

            return IsInsideWorkspace(fallback) && !OverlapsExisting(fallback, existing) ? fallback : null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private IEnumerable<CanvasRect> CreateInitialCanvasCandidates(double width, double height)
    {
        var maxX = Math.Max(_workspaceRect.Left, _workspaceRect.Right - width);
        var maxY = Math.Max(_workspaceRect.Top, _workspaceRect.Bottom - height);

        for (var y = InitialCanvasY; y <= maxY; y += InitialCanvasOffset)
        {
            for (var x = InitialCanvasX; x <= maxX; x += InitialCanvasOffset)
            {
                yield return new CanvasRect(x, y, width, height);
            }
        }

        for (var y = _workspaceRect.Top; y <= maxY; y += height + InitialCanvasOffset)
        {
            for (var x = _workspaceRect.Left; x <= maxX; x += width + InitialCanvasOffset)
            {
                yield return new CanvasRect(x, y, width, height);
            }
        }
    }

    private IReadOnlyList<CanvasLayoutItem> ToLayoutItems()
    {
        return Canvases.Select(canvas => new CanvasLayoutItem(canvas.Id, canvas.ToRect())).ToArray();
    }

    private bool IsInsideWorkspace(CanvasRect rect)
    {
        return rect.Left >= _workspaceRect.Left &&
               rect.Right <= _workspaceRect.Right &&
               rect.Top >= _workspaceRect.Top &&
               rect.Bottom <= _workspaceRect.Bottom;
    }

    private static bool OverlapsExisting(CanvasRect rect, IReadOnlyList<CanvasLayoutItem> existing)
    {
        return existing.Any(item => rect.Intersects(item.Rect));
    }

    private void QueueSave()
    {
        Interlocked.Increment(ref _saveVersion);
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private Task SaveNowAsync(bool force = false)
    {
        _saveTimer.Stop();
        var saveVersion = Volatile.Read(ref _saveVersion);
        var document = CreateSaveDocument();

        return SaveDocumentAsync(document, saveVersion, force);
    }

    private CanvasDocument CreateSaveDocument()
    {
        return new CanvasDocument
        {
            Canvases = Canvases.Select(canvas => canvas.ToModel()).ToList()
        };
    }

    private Task SaveDocumentAsync(CanvasDocument document, int saveVersion, bool force)
    {
        return Task.Run(async () =>
        {
            await _saveSemaphore.WaitAsync();

            try
            {
                if (!force && saveVersion != Volatile.Read(ref _saveVersion))
                {
                    return;
                }

                await _store.SaveAsync(document, CancellationToken.None);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                RaiseSaveFailed(ex.Message);
            }
            finally
            {
                _saveSemaphore.Release();
            }
        });
    }

    private void RaiseSaveFailed(string message)
    {
        var saveFailed = SaveFailed;
        if (saveFailed is null)
        {
            return;
        }

        foreach (EventHandler<string> handler in saveFailed.GetInvocationList())
        {
            try
            {
                handler(this, message);
            }
            catch (Exception)
            {
            }
        }
    }

    private void RaiseCommandStates()
    {
        ((RelayCommand)DeleteCanvasCommand).RaiseCanExecuteChanged();
        ((RelayCommand)IncreaseFontCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DecreaseFontCommand).RaiseCanExecuteChanged();
        ((RelayCommand)SetColorCommand).RaiseCanExecuteChanged();
    }
}
