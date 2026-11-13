using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Session;

public sealed partial class SessionViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public SessionViewModel()
    {
    }

    public SessionViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    public partial string Notes { get; set; } =
        "Lekki ruch w lewo, chłodna powierzchnia, wrażenie otwartej przestrzeni…";

    public string ProjectName { get; } = "Wimbledon Final";

    public string TrialCounter { get; } = "Trial 4 of 12";

    public string ElapsedTime { get; } = "02:37";

    public double Progress { get; } = 0.333;

    public IReadOnlyList<string> SensoryTags { get; } =
        ["Cool", "Open", "Metallic", "Motion"];

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenJudgingAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.Judging,
            cancellationToken) ?? Task.CompletedTask;
    }
}
