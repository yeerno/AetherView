using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class PreparationSessionViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public PreparationSessionViewModel()
    {
    }

    public PreparationSessionViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    public partial double SessionDuration { get; set; } = 20;

    [ObservableProperty]
    public partial bool IsQuietPlaceReady { get; set; } = true;

    [ObservableProperty]
    public partial bool AreNotificationsOff { get; set; }

    [ObservableProperty]
    public partial bool IsWaterReady { get; set; }

    public string ProjectName { get; } = "Wimbledon Final";

    public string PlannedTrials { get; } = "8 trials";

    public string AudioTrack { get; } = "Deep Focus · Preview only";

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task StartSessionAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.Session,
            cancellationToken) ?? Task.CompletedTask;
    }
}
