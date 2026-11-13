using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Judging;

public sealed partial class JudgingViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public JudgingViewModel()
    {
    }

    public JudgingViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConfidenceDisplay))]
    public partial double Confidence { get; set; } = 2.8;

    [ObservableProperty]
    public partial bool FirstImageSelected { get; set; } = true;

    [ObservableProperty]
    public partial bool SecondImageSelected { get; set; }

    public string ProjectName { get; } = "Wimbledon Final";

    public string TrialCounter { get; } = "Trial 1 of 12";

    public string TrialNotes { get; } =
        "Cool surface · open space · rising movement · bright point";

    public string ConfidenceDisplay => Confidence.ToString("0.0");

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenPredictionAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.Prediction,
            cancellationToken) ?? Task.CompletedTask;
    }
}
