using System.Collections.ObjectModel;
using AetherView.App.Features.Projects;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Home;

public partial class HomeViewModel : ObservableObject
{
    internal const int RecentSessionLimit = 5;

    private readonly IRecentProjectService recentProjectService;
    private readonly IWorkflowPreviewNavigationService? navigationService;

    public HomeViewModel(IRecentProjectService recentProjectService)
        : this(recentProjectService, null)
    {
    }

    public HomeViewModel(
        IRecentProjectService recentProjectService,
        IWorkflowPreviewNavigationService? navigationService)
    {
        ArgumentNullException.ThrowIfNull(recentProjectService);

        this.recentProjectService = recentProjectService;
        this.navigationService = navigationService;

        foreach (ProjectListItemViewModel sample in SampleProjects.All
            .Where(project => project.Group is not ProjectFilterGroup.Completed)
            .Take(3))
        {
            ActiveProjects.Add(sample);
        }
    }

    public ObservableCollection<RecentSessionItemViewModel> RecentSessions { get; } = [];

    public ObservableCollection<ProjectListItemViewModel> ActiveProjects { get; } = [];

    public IReadOnlyList<HomeSummaryItemViewModel> Summary { get; } =
    [
        new(0, "✓", "Completed Projects", "24", "Total", "#5AA8FF"),
        new(1, "◎", "Hit Rate", "67%", "Overall", "#39D8FF"),
        new(2, "▭", "Pending Feedback", "8", "Projects", "#B69BFF"),
        new(3, "◌", "No Prediction", "12%", "Of Trials", "#7EA6FF")
    ];

    public IReadOnlyList<double> HitRateTrend { get; } =
        [0.38, 0.45, 0.58, 0.72, 0.55, 0.43, 0.5, 0.58, 0.67, 0.6, 0.67, 0.72];

    public IReadOnlyList<HomeResultItemViewModel> RecentResults { get; } =
    [
        new("Renewable Energy Policy", "Completed May 18, 2025", "Hit", "72%", true, "#52D7A7", "❦"),
        new("Mars Mission Launch Window", "Completed May 15, 2025", "Miss", "38%", false, "#FF7084", "➶")
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEmptyState))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(HasEmptyState))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasEmptyState => !IsBusy && !HasError && RecentSessions.Count == 0;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task CreateProjectAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.NewProject,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ResumeSessionAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.Preparation,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenFeedbackAsync(CancellationToken cancellationToken)
    {
        return NavigateAsync(
            WorkflowPreviewDestination.Feedback,
            cancellationToken);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            IReadOnlyList<RecentProjectSummary> projects =
                await recentProjectService.GetRecentAsync(
                    RecentSessionLimit,
                    cancellationToken);

            RecentSessionItemViewModel[] recentSessions = projects
                .OrderByDescending(project => project.UpdatedAt)
                .Take(RecentSessionLimit)
                .Select(project => new RecentSessionItemViewModel(project))
                .ToArray();

            RecentSessions.Clear();

            foreach (RecentSessionItemViewModel session in recentSessions)
            {
                RecentSessions.Add(session);
            }

            if (projects.Count > 0)
            {
                ActiveProjects.Clear();

                foreach (RecentProjectSummary project in projects
                    .OrderByDescending(project => project.UpdatedAt)
                    .Take(3))
                {
                    ActiveProjects.Add(ProjectListItemViewModel.FromSummary(project));
                }
            }

            OnPropertyChanged(nameof(HasEmptyState));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            ErrorMessage =
                "Nie udało się wczytać ostatnich sesji. Spróbuj odświeżyć ekran.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private Task NavigateAsync(
        WorkflowPreviewDestination destination,
        CancellationToken cancellationToken)
    {
        return navigationService?.NavigateAsync(destination, cancellationToken)
            ?? Task.CompletedTask;
    }
}

public sealed record HomeSummaryItemViewModel(
    int Column,
    string Glyph,
    string Title,
    string Value,
    string Caption,
    string Accent);

public sealed record HomeResultItemViewModel(
    string Name,
    string CompletedOn,
    string Outcome,
    string Score,
    bool IsHit,
    string Accent,
    string Glyph);
