using System.Collections.ObjectModel;
using System.Globalization;
using AetherView.App.Features.Projects;
using AetherView.App.Features.Statistics;
using AetherView.App.Services.Feedback;
using AetherView.App.Services.Navigation;
using AetherView.App.Services.Projects;
using AetherView.App.Services.Statistics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AetherView.App.Features.Home;

public partial class HomeViewModel : ObservableObject
{
    internal const int RecentSessionLimit = 5;

    private readonly IRecentProjectService recentProjectService;
    private readonly IWorkflowPreviewNavigationService? navigationService;
    private readonly IFeedbackService? feedbackService;
    private readonly IStatisticsService? statisticsService;

    public HomeViewModel(IRecentProjectService recentProjectService)
        : this(recentProjectService, null)
    {
    }

    public HomeViewModel(
        IRecentProjectService recentProjectService,
        IWorkflowPreviewNavigationService? navigationService,
        IFeedbackService? feedbackService = null,
        IStatisticsService? statisticsService = null)
    {
        ArgumentNullException.ThrowIfNull(recentProjectService);

        this.recentProjectService = recentProjectService;
        this.navigationService = navigationService;
        this.feedbackService = feedbackService;
        this.statisticsService = statisticsService;
    }

    public bool HasNoActiveProjects => ActiveProjects.Count == 0;

    public ObservableCollection<RecentSessionItemViewModel> RecentSessions { get; } = [];

    public ObservableCollection<ProjectListItemViewModel> ActiveProjects { get; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<HomeSummaryItemViewModel> Summary { get; set; } = BuildSummary(StatisticsSnapshot.Empty);

    [ObservableProperty]
    public partial IReadOnlyList<double> HitRateTrend { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<HomeResultItemViewModel> RecentResults { get; set; } = [];

    [ObservableProperty]
    public partial string HitRateLabel { get; set; } = "—";

    [ObservableProperty]
    public partial bool HasNoResults { get; set; } = true;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActionMessage))]
    public partial string? ActionMessage { get; set; }

    public bool HasActionMessage => !string.IsNullOrWhiteSpace(ActionMessage);

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task OpenFeedbackAsync(CancellationToken cancellationToken)
    {
        if (feedbackService is null || navigationService is null)
        {
            await NavigateAsync(WorkflowPreviewDestination.Feedback, cancellationToken);

            return;
        }

        try
        {
            Guid? projectId = await feedbackService.FindPendingProjectAsync(cancellationToken);

            if (projectId is null)
            {
                ActionMessage = "No project is waiting for feedback yet.";

                return;
            }

            ActionMessage = null;
            await navigationService.NavigateToProjectPageAsync(
                ProjectPage.Feedback,
                projectId.Value,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            ActionMessage = "Feedback could not be opened. Nothing was changed.";
        }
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

            ActiveProjects.Clear();

            foreach (ProjectListItemViewModel project in projects
                .OrderByDescending(project => project.UpdatedAt)
                .Select(ProjectListItemViewModel.FromSummary)
                .Where(project => project.Group is not ProjectFilterGroup.Completed)
                .Take(3))
            {
                ActiveProjects.Add(project);
            }

            OnPropertyChanged(nameof(HasNoActiveProjects));
            OnPropertyChanged(nameof(HasEmptyState));

            await LoadStatisticsAsync(cancellationToken);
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

    private async Task LoadStatisticsAsync(CancellationToken cancellationToken)
    {
        if (statisticsService is null)
        {
            return;
        }

        try
        {
            StatisticsSnapshot snapshot = await statisticsService.GetAsync(null, cancellationToken);

            Summary = BuildSummary(snapshot);
            HitRateTrend = snapshot.HitRateTrend.TakeLast(10).ToArray();
            HitRateLabel = StatisticsViewModel.FormatPercent(snapshot.HitRate);
            RecentResults = snapshot.Recent.Take(2).Select(ToResultItem).ToArray();
            HasNoResults = RecentResults.Count == 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            // Statistics are secondary on Home; the project lists above remain usable.
        }
    }

    private static HomeResultItemViewModel ToResultItem(ProjectOutcomeRecord record)
    {
        (string outcome, string accent) = record.Kind switch
        {
            ProjectOutcomeKind.Hit => ("Hit", "#52D7A7"),
            ProjectOutcomeKind.Miss => ("Miss", "#FF7084"),
            _ => ("No Prediction", "#8F9BB8")
        };

        return new HomeResultItemViewModel(
            record.Name,
            $"Completed {record.RevealedAt.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}",
            outcome,
            record.Kind == ProjectOutcomeKind.NoPrediction
                ? "—"
                : StatisticsViewModel.FormatPercent((double)record.SignalDifference),
            record.Kind == ProjectOutcomeKind.Hit,
            accent,
            "◎");
    }

    private static IReadOnlyList<HomeSummaryItemViewModel> BuildSummary(StatisticsSnapshot snapshot) =>
    [
        new(0, "✓", "Completed Projects", snapshot.CompletedProjects.ToString(CultureInfo.CurrentCulture), "Total", "#5AA8FF"),
        new(1, "◎", "Hit Rate", StatisticsViewModel.FormatPercent(snapshot.HitRate), "Overall", "#39D8FF"),
        new(2, "▭", "Pending Feedback", snapshot.PendingFeedback.ToString(CultureInfo.CurrentCulture), "Projects", "#B69BFF"),
        new(3, "◌", "No Prediction", StatisticsViewModel.FormatPercent(snapshot.NoPredictionRate), "Of Projects", "#7EA6FF")
    ];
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
