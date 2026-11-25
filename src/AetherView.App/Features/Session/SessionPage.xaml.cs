using AetherView.App.Controls;

namespace AetherView.App.Features.Session;

public partial class SessionPage : ContentPage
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
        else if (e.PropertyName == nameof(SessionViewModel.CurrentTrial))
        {
            Sketch.Clear();
        }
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
