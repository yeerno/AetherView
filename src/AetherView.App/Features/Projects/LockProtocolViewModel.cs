using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class LockProtocolViewModel : WorkflowViewModelBase
{
    public LockProtocolViewModel()
        : this(null)
    {
    }

    public LockProtocolViewModel(IWorkflowPreviewNavigationService? navigationService)
        : base(navigationService)
    {
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LockProtocolCommand))]
    public partial bool IsConfirmationAccepted { get; set; }

    public string Question { get; } = "Who will win? Djokovic vs Alcaraz";

    public string OutcomeAName { get; } = "Djokovic";

    public string OutcomeBName { get; } = "Alcaraz";

    public string EventStartsAt { get; } = "May 22, 2025  ·  10:00 AM";

    public string FeedbackAvailableAt { get; } = "24 Hours";

    public string PlannedTrials { get; } = "30";

    public string ImagePool { get; } = "1 Warm + 1 Cold image";

    public IReadOnlyList<string> ValidationChecks { get; } =
    [
        "Outcomes are different",
        "Feedback time is valid",
        "Image library available",
        "Ready for trials"
    ];

    [RelayCommand(CanExecute = nameof(IsConfirmationAccepted), AllowConcurrentExecutions = false)]
    private Task LockProtocolAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(WorkflowPreviewDestination.Preparation, cancellationToken);
    }
}
