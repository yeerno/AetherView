using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Prediction;

public sealed partial class PredictionViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public PredictionViewModel()
    {
    }

    public PredictionViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    public string ProjectName { get; } = "Wimbledon Final";

    public string Question { get; } = "Who will win the Wimbledon men's final?";

    public string PredictedOutcome { get; } = "Outcome A · Carlos Alcaraz";

    public string FeedbackAvailableAt { get; } = "Feedback available 14 Jul · 18:30";

    public IReadOnlyList<PredictionScoreViewModel> Scores { get; } =
    [
        new("Image 1", "18.6", "4 selections · avg 3.1"),
        new("Image 2", "11.2", "4 selections · avg 2.0")
    ];

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenFeedbackAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.Feedback,
            cancellationToken) ?? Task.CompletedTask;
    }
}

public sealed record PredictionScoreViewModel(string ImageLabel, string Total, string Detail);
