using System.Collections.ObjectModel;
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
    }

    public ObservableCollection<RecentSessionItemViewModel> RecentSessions { get; } = [];

    public IReadOnlyList<HomeMetricViewModel> Metrics { get; } =
    [
        new("24", "Completed Projects", "#8EA6FF"),
        new("67%", "Hit Rate", "#52D7A7"),
        new("8", "Pending Feedback", "#FFB65A"),
        new("12%", "No Prediction", "#B69BFF")
    ];

    public IReadOnlyList<HomeQuickActionViewModel> QuickActions { get; } =
    [
        new("+", "New Project", "Define a binary event", "#536FFF"),
        new("▶", "Resume Session", "Continue the latest trial", "#8B5CF6"),
        new("◇", "Reveal Feedback", "2 projects are ready", "#23AFCF")
    ];

    public IReadOnlyList<HomeResultViewModel> RecentResults { get; } =
    [
        new("Wimbledon Semi-final", "HIT", "Outcome A · 24 Jul", "#52D7A7"),
        new("Training Session 11", "MISS", "Outcome B · 21 Jul", "#FF7084")
    ];

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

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

public sealed record HomeMetricViewModel(string Value, string Label, string Accent);

public sealed record HomeQuickActionViewModel(
    string Icon,
    string Title,
    string Subtitle,
    string Accent);

public sealed record HomeResultViewModel(
    string Name,
    string Result,
    string Detail,
    string Accent);
