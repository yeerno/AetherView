using AetherView.App.Controls;
using AetherView.App.Services.Sessions;

namespace AetherView.App.Features.Session;

public partial class SessionPage : ContentPage, IQueryAttributable
{
    private readonly SessionViewModel viewModel;
    private IDispatcherTimer? timer;

    public SessionPage(SessionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.DrawingLoaded += OnDrawingLoaded;
        Sketch.Changed += OnSketchChanged;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("projectId", out object? idValue)
            && Guid.TryParse(idValue?.ToString(), out Guid projectId))
        {
            int trialSeconds = query.TryGetValue("trialSeconds", out object? secondsValue)
                && int.TryParse(secondsValue?.ToString(), out int parsed)
                    ? parsed
                    : 0;

            _ = viewModel.LoadAsync(projectId, trialSeconds);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        timer ??= CreateTimer();
        timer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        timer?.Stop();
        _ = viewModel.SaveNowAsync();
    }

    private IDispatcherTimer CreateTimer()
    {
        IDispatcherTimer created = Dispatcher.CreateTimer();
        created.Interval = TimeSpan.FromSeconds(1);
        created.Tick += (_, _) => viewModel.Tick();

        return created;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SessionViewModel.IsEraserActive))
        {
            Sketch.Tool = viewModel.IsEraserActive ? SketchTool.Eraser : SketchTool.Pen;
        }
    }

    private void OnDrawingLoaded(object? sender, string? drawingJson)
    {
        Dispatcher.Dispatch(() => Sketch.Load(SketchDocument.FromJson(drawingJson)));
    }

    private void OnSketchChanged(object? sender, EventArgs e)
    {
        viewModel.UpdateDrawing(Sketch.Export().ToJson());
    }

    private void OnClearTapped(object? sender, TappedEventArgs e)
    {
        Sketch.Clear();
    }

    private void OnUndoTapped(object? sender, TappedEventArgs e)
    {
        Sketch.Undo();
    }
}
