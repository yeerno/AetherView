using AetherView.App.Services.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Projects;

public sealed partial class ProjectsViewModel : ObservableObject
{
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public ProjectsViewModel()
    {
    }

    public ProjectsViewModel(IWorkflowPreviewNavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        this.navigationService = navigationService;
    }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    public IReadOnlyList<string> Filters { get; } =
        ["All", "Active", "Awaiting Feedback", "Completed"];

    public IReadOnlyList<ProjectListItemViewModel> Projects { get; } =
    [
        new("Wimbledon Final", "Tennis", "Awaiting Feedback", "14 Jul · 15:00", "Feedback 18:30", "8 / 8 trials", 1.0, "#FFB65A"),
        new("Market Close Direction", "Finance", "Judging", "15 Jul · 16:00", "Feedback 17:15", "6 / 8 trials", 0.75, "#B69BFF"),
        new("Championship Match", "Football", "Session Active", "16 Jul · 20:00", "Feedback 22:30", "3 / 10 trials", 0.3, "#52D7A7"),
        new("Election Runoff", "Politics", "Protocol Locked", "18 Jul · 08:00", "Feedback 23:00", "0 / 6 trials", 0.05, "#7892FF"),
        new("Training Session 12", "Training", "Draft", "20 Jul · 12:00", "Not scheduled", "0 / 8 trials", 0.0, "#96A3BE"),
        new("Wimbledon Semi-final", "Tennis", "Completed · Hit", "11 Jul · 14:00", "Revealed 17:42", "8 / 8 trials", 1.0, "#52D7A7")
    ];

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateProjectAsync(CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(
            WorkflowPreviewDestination.NewProject,
            cancellationToken) ?? Task.CompletedTask;
    }
}

public sealed record ProjectListItemViewModel(
    string Name,
    string EventType,
    string Status,
    string EventTime,
    string FeedbackTime,
    string TrialProgress,
    double Progress,
    string Accent);
