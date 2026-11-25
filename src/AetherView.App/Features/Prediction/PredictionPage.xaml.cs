namespace AetherView.App.Features.Prediction;

public partial class PredictionPage : ContentPage, IQueryAttributable
{
    private readonly PredictionViewModel viewModel;

    public PredictionPage(PredictionViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();

        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("projectId", out object? value) && Guid.TryParse(value?.ToString(), out Guid projectId))
        {
            _ = viewModel.LoadAsync(projectId);
        }
    }
}
