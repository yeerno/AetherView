using AetherView.App.Services.Sessions;

namespace AetherView.App.Features.Judging;

public partial class JudgingPage : ContentPage, IQueryAttributable
{
    private readonly JudgingViewModel viewModel;

    public JudgingPage(JudgingViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.DrawingChanged += OnDrawingChanged;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("projectId", out object? value) && Guid.TryParse(value?.ToString(), out Guid projectId))
        {
            _ = viewModel.LoadAsync(projectId);
        }
    }

    private void OnDrawingChanged(object? sender, string? drawingJson)
    {
        Dispatcher.Dispatch(() => SketchPreview.Load(SketchDocument.FromJson(drawingJson)));
    }
}
