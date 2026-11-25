namespace AetherView.App.Features.Feedback;

public partial class FeedbackPage : ContentPage, IQueryAttributable
{
    private readonly FeedbackViewModel viewModel;

    public FeedbackPage(FeedbackViewModel viewModel)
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
