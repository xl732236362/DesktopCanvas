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
    private readonly DispatcherTimer _saveTimer;
    private readonly CanvasStore _store;
    private CanvasPanelViewModel? _selectedCanvas;
    private CanvasRect _workspaceRect;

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

    private IReadOnlyList<CanvasLayoutItem> ToLayoutItems()
    {
        return Canvases.Select(canvas => new CanvasLayoutItem(canvas.Id, canvas.ToRect())).ToArray();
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
