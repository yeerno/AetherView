using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class LockProtocolViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public LockProtocolViewModel()
    {
    }

    public LockProtocolViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    public partial bool IsConfirmationAccepted { get; set; }

    public string ProjectName { get; } = "Wimbledon Final";

    public string Question { get; } = "Who will win the Wimbledon men's final?";

    public string OutcomeAName { get; } = "Carlos Alcaraz";

    public string OutcomeBName { get; } = "Novak Djokovic";

    public string EventStartsAt { get; } = "14 Jul 2026 · 15:00";

    public string FeedbackAvailableAt { get; } = "14 Jul 2026 · 18:30";

    public string PlannedTrials { get; } = "8 trials";

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ContinueAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.Preparation,
            cancellationToken) ?? Task.CompletedTask;
    }
}
